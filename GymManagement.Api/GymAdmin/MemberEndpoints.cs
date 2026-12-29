using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.GymAdmin;

/// <param name="Password">A temporary password. Required for a new member; on an update, null keeps the current one.</param>
public record MemberRequest(
    [Required, MaxLength(200)] string FullName,
    [Required, EmailAddress, MaxLength(200)] string Email,
    [MaxLength(200)] string? Phone,
    int BranchId,
    int? TrainerId,
    Gender? Gender,
    DateOnly? DateOfBirth,
    [Range(30, 300)] decimal? HeightCm,
    [MaxLength(200)] string? Address,
    [MaxLength(200)] string? EmergencyContactName,
    [MaxLength(200)] string? EmergencyContactPhone,
    [MaxLength(2000)] string? MedicalNotes,
    DateOnly JoinedOn,
    bool IsActive,
    [MinLength(8), MaxLength(128)] string? Password);

public static class MemberEndpoints
{
    public static void MapMembers(this IEndpointRouteBuilder app)
    {
        var members = app.Area(AccessArea.Members);
        members.MapGet("/members", (AppDbContext db, CancellationToken ct) =>
            db.Members.OrderBy(m => m.User.FullName).Select(m => new
            {
                m.Id, m.MemberCode, m.User.FullName, m.User.Email, m.User.Phone, m.User.IsActive,
                m.BranchId, BranchName = m.Branch.Name, m.TrainerId, TrainerName = m.Trainer!.FullName,
                m.Gender, m.DateOfBirth, m.HeightCm, m.Address, m.EmergencyContactName, m.EmergencyContactPhone,
                m.MedicalNotes, m.JoinedOn,
                MembershipEndsOn = db.Memberships.Where(s => s.MemberId == m.Id && s.Status != MembershipStatus.Cancelled)
                    .Max(s => (DateOnly?)s.EndDate),
                MembershipStatus = db.Memberships.Where(s => s.MemberId == m.Id && s.Status != MembershipStatus.Cancelled)
                    .OrderByDescending(s => s.EndDate).Select(s => (MembershipStatus?)s.Status).FirstOrDefault(),
            }).ToListAsync(ct));
        members.MapPost("/members", SaveMember);
        members.MapPut("/members/{id:int}", SaveMember);
    }

    private static async Task<IResult> SaveMember(
        int? id, MemberRequest request, AppDbContext db, IPasswordHasher<AppUser> hasher, CancellationToken ct)
    {
        if ((id == null || id == 0) && request.Password == null)
        {
            return Invalid(nameof(request.Password), "Enter a temporary password.");
        }

        await using var transaction = await db.LockGym(ct);
        Member? member;
        if (id == null || id == 0)
        {
            // Members are never deleted, so the count gives the next number.
            var number = await db.Members.CountAsync(ct) + 1;
            member = db.Members.Add(new Member
            {
                MemberCode = $"M{number:D4}",
                User = new AppUser { Email = "", FullName = "", Role = UserRole.User, IsActive = false },
            }).Entity;
        }
        else
        {
            member = await db.Members.Include(m => m.User).SingleOrDefaultAsync(m => m.Id == id, ct);
        }

        if (member == null)
        {
            return Results.NotFound();
        }

        if (request.IsActive && !member.User.IsActive)
        {
            var max = await db.Gyms.Select(g => g.PlatformPlan.MaxMembers).SingleAsync(ct);
            if (await db.Members.CountAsync(m => m.User.IsActive, ct) >= max)
            {
                return Results.Problem($"Your gym's plan allows {max} active members.", statusCode: 409);
            }
        }

        var user = member.User;
        user.FullName = request.FullName.Trim();
        user.Email = request.Email.Trim();
        user.Phone = request.Phone;
        user.IsActive = request.IsActive;
        if (request.Password != null)
        {
            user.PasswordHash = hasher.HashPassword(user, request.Password);
            user.MustChangePassword = true;
            user.TokenVersion++;
        }
        member.BranchId = request.BranchId;
        member.TrainerId = request.TrainerId;
        member.Gender = request.Gender;
        member.DateOfBirth = request.DateOfBirth;
        member.HeightCm = request.HeightCm;
        member.Address = request.Address;
        member.EmergencyContactName = request.EmergencyContactName;
        member.EmergencyContactPhone = request.EmergencyContactPhone;
        member.MedicalNotes = request.MedicalNotes;
        member.JoinedOn = request.JoinedOn;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(member.Id));
    }
}
