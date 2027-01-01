using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace GymManagement.Api.Data;

/// <summary>Turns the changes about to be saved into audit records.</summary>
public static class AuditTrail
{
    public const int MaxDetails = 2000;

    /// <summary>Parts of another record, or rows that are a log themselves.</summary>
    private static readonly HashSet<Type> Skipped =
        [typeof(AuditLog), typeof(Attendance), typeof(TrainerAttendance), typeof(RefusedEntry), typeof(WorkoutExercise), typeof(DietMeal), typeof(EquipmentEvent)];

    /// <summary>The log says that these changed, but never shows the values.</summary>
    private static readonly HashSet<string> Private =
    [
        nameof(AppUser.PasswordHash), nameof(AppUser.Email), nameof(AppUser.Phone), nameof(Member.Address), nameof(Member.DateOfBirth),
        nameof(Member.MedicalNotes), nameof(Member.EmergencyContactName), nameof(Member.EmergencyContactPhone),
        nameof(Lead.Notes), nameof(Post.Body), nameof(Post.Image),
    ];

    /// <summary>Call before saving, while the old values are known. New records get their id from <see cref="Finish"/>.</summary>
    public static List<(EntityEntry Entry, AuditLog Log)> Read(ChangeTracker tracker, int? userId) =>
        tracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted && !Skipped.Contains(e.Metadata.ClrType))
            .Select(e => (e, new AuditLog
            {
                UserId = userId, Action = e.State.ToString(), Record = e.Metadata.ClrType.Name, Details = Details(e),
            })).ToList();

    /// <summary>Call after saving, when new records have an id.</summary>
    public static IEnumerable<AuditLog> Finish(List<(EntityEntry Entry, AuditLog Log)> changes) => changes.Select(change =>
    {
        var (entry, log) = change;
        log.RecordId = entry.Entity is AdminRoleAccess access ? access.AdminRoleId : (int)entry.Property("Id").CurrentValue!;
        log.GymId = entry.Entity switch
        {
            IGymOwned owned => owned.GymId,
            AppUser user => user.GymId,
            Gym gym => gym.Id,
            GymPayment payment => payment.GymId,
            _ => null,
        };
        return log;
    });

    private static string? Details(EntityEntry entry)
    {
        var area = entry.Entity is AdminRoleAccess access ? $"{access.Area}: {access.Level}" : null;
        if (entry.State != EntityState.Modified)
        {
            return area;
        }

        var changes = entry.Properties.Where(p => p.IsModified && !Equals(p.OriginalValue, p.CurrentValue)).Select(p =>
            Private.Contains(p.Metadata.Name)
                ? $"{p.Metadata.Name} changed"
                : $"{p.Metadata.Name}: {Show(p.OriginalValue)} → {Show(p.CurrentValue)}");
        var text = string.Join("; ", area == null ? changes : changes.Prepend(area));
        return text.Length > MaxDetails ? text[..MaxDetails] : text;
    }

    private static string Show(object? value) => value switch
    {
        null => "empty",
        IFormattable f => f.ToString(value is DateOnly ? "yyyy-MM-dd" : null, System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString()!,
    };
}
