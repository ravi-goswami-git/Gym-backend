using GymManagement.Api.Data.Converters;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace GymManagement.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentGym currentGym) : DbContext(options)
{
    // Query filters must read this through the context so that EF evaluates it on every query.
    private int? CurrentGymId => currentGym.GymId;

    public DbSet<PlatformPlan> PlatformPlans => Set<PlatformPlan>();
    public DbSet<AdminRole> AdminRoles => Set<AdminRole>();
    public DbSet<Gym> Gyms => Set<Gym>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<Trainer> Trainers => Set<Trainer>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<GymClass> GymClasses => Set<GymClass>();
    public DbSet<ClassSession> ClassSessions => Set<ClassSession>();
    public DbSet<ClassBooking> ClassBookings => Set<ClassBooking>();
    public DbSet<WorkoutPlan> WorkoutPlans => Set<WorkoutPlan>();
    public DbSet<WorkoutExercise> WorkoutExercises => Set<WorkoutExercise>();
    public DbSet<DietPlan> DietPlans => Set<DietPlan>();
    public DbSet<DietMeal> DietMeals => Set<DietMeal>();
    public DbSet<ProgressRecord> ProgressRecords => Set<ProgressRecord>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<EquipmentEvent> EquipmentEvents => Set<EquipmentEvent>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Post> Posts => Set<Post>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<RefusedEntry> RefusedEntries => Set<RefusedEntry>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Leave> Leaves => Set<Leave>();
    public DbSet<Payslip> Payslips => Set<Payslip>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<TrainerAttendance> TrainerAttendances => Set<TrainerAttendance>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<GymPayment> GymPayments => Set<GymPayment>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<string>().HaveMaxLength(200);
        configuration.Properties<decimal>().HavePrecision(12, 2);
        configuration.Properties<Enum>().HaveConversion<string>().HaveMaxLength(20);
        configuration.Properties<DateTime>().HaveConversion<UtcConverter>();
        // MySql.EntityFrameworkCore 10.0.12 writes these types but cannot read them back.
        configuration.Properties<DateOnly>().HaveConversion<DateConverter>().HaveColumnType("date");
        configuration.Properties<TimeOnly>().HaveConversion<TimeConverter>().HaveColumnType("time");
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<PlatformPlan>().HasIndex(p => p.Name).IsUnique();

        model.Entity<AdminRole>(role =>
        {
            role.HasIndex(r => r.Name).IsUnique();
            role.HasData(new AdminRole { Id = 1, Name = "Full Access", Description = "Everything in the gym." });
        });
        model.Entity<AdminRoleAccess>(access =>
        {
            access.HasKey(a => new { a.AdminRoleId, a.Area });
            access.HasData(Enum.GetValues<AccessArea>()
                .Select(area => new AdminRoleAccess { AdminRoleId = 1, Area = area, Level = AccessLevel.Manage }));
        });

        model.Entity<Gym>(gym =>
        {
            gym.HasQueryFilter(g => CurrentGymId == null || g.Id == CurrentGymId);
            gym.HasIndex(g => g.Slug).IsUnique();
            gym.Property(g => g.Slug).HasMaxLength(40);
            gym.Property(g => g.InvoicePrefix).HasDefaultValue("INV");
        });
        model.Entity<GymPayment>().HasQueryFilter(p => CurrentGymId == null || p.GymId == CurrentGymId);
        model.Entity<AuditLog>(log =>
        {
            log.HasQueryFilter(a => CurrentGymId == null || a.GymId == CurrentGymId);
            log.HasIndex(a => new { a.GymId, a.At });
            log.Property(a => a.Details).HasMaxLength(AuditTrail.MaxDetails);
        });

        model.Entity<AppUser>(user =>
        {
            // Open when no gym is set: sign-in and Super Admin screens need every user.
            user.HasQueryFilter(u => CurrentGymId == null || u.GymId == CurrentGymId);
            user.HasIndex(u => u.Email).IsUnique();
            user.ToTable(t => t.HasCheckConstraint("CK_Users_GymMatchesRole",
                "(Role = 'SuperAdmin') = (GymId IS NULL)"));
        });

        model.Entity<Member>(member =>
        {
            member.HasIndex(m => m.UserId).IsUnique();
            member.HasIndex(m => new { m.GymId, m.MemberCode }).IsUnique();
            member.Property(m => m.MedicalNotes).HasMaxLength(2000);
        });

        model.Entity<Trainer>().HasIndex(t => t.UserId).IsUnique();
        model.Entity<TrainerAttendance>().HasIndex(a => new { a.GymId, a.CheckInAt });
        model.Entity<Attendance>().HasIndex(a => new { a.GymId, a.CheckInAt });
        model.Entity<MembershipPlan>().ToTable(t =>
            t.HasCheckConstraint("CK_MembershipPlans_Values", "DurationMonths > 0 AND Price >= 0"));
        model.Entity<Membership>(membership =>
        {
            membership.HasIndex(m => new { m.GymId, m.EndDate });
            membership.ToTable(t => t.HasCheckConstraint("CK_Memberships_Dates", "EndDate >= StartDate"));
        });
        model.Entity<Invoice>(invoice =>
        {
            invoice.HasIndex(i => new { i.GymId, i.InvoiceNumber }).IsUnique();
            invoice.HasIndex(i => new { i.GymId, i.IssuedOn });
            invoice.ToTable(t => t.HasCheckConstraint("CK_Invoices_Total",
                "Total >= 0 AND Total = Subtotal - Discount + Tax"));
        });
        model.Entity<Payment>(payment =>
        {
            payment.HasIndex(p => new { p.GymId, p.PaidAt });
            payment.ToTable(t => t.HasCheckConstraint("CK_Payments_Amount", "Amount > 0"));
        });

        model.Entity<ClassSession>(session =>
        {
            session.HasIndex(s => new { s.GymId, s.StartsAt });
            session.ToTable(t => t.HasCheckConstraint("CK_ClassSessions_Values",
                "EndsAt > StartsAt AND Capacity > 0"));
        });
        model.Entity<ClassBooking>().HasIndex(b => new { b.ClassSessionId, b.MemberId }).IsUnique();

        model.Entity<WorkoutPlan>().Property(w => w.Notes).HasMaxLength(2000);
        model.Entity<DietPlan>().Property(d => d.Notes).HasMaxLength(2000);
        model.Entity<DietMeal>().Property(d => d.Items).HasMaxLength(1000);
        model.Entity<EquipmentEvent>(e =>
        {
            e.HasIndex(x => new { x.GymId, x.HappenedOn });
            e.Property(x => x.Details).HasMaxLength(1000);
        });
        model.Entity<Refund>().ToTable(t => t.HasCheckConstraint("CK_Refunds_Amount", "Amount > 0"));
        model.Entity<RefusedEntry>().HasIndex(r => new { r.GymId, r.At });
        model.Entity<Lead>(lead =>
        {
            lead.HasIndex(l => new { l.GymId, l.FollowUpOn });
            lead.Property(l => l.Notes).HasMaxLength(2000);
        });
        model.Entity<Leave>().ToTable(t => t.HasCheckConstraint("CK_Leaves_Values",
            "ToDate >= FromDate AND (EmployeeId IS NULL) <> (TrainerId IS NULL)"));
        model.Entity<Payslip>(payslip =>
        {
            payslip.HasIndex(p => new { p.EmployeeId, p.Month }).IsUnique();
            payslip.HasIndex(p => new { p.TrainerId, p.Month }).IsUnique();
            payslip.ToTable(t => t.HasCheckConstraint("CK_Payslips_Values",
                "Basic + Extra >= Deductions AND (EmployeeId IS NULL) <> (TrainerId IS NULL)"));
        });
        model.Entity<Expense>().HasIndex(e => new { e.GymId, e.SpentOn });
        model.Entity<Post>(post =>
        {
            post.HasIndex(p => new { p.GymId, p.PostedAt });
            post.Property(p => p.Body).HasMaxLength(2000);
            post.Property(p => p.Image).HasColumnType("mediumblob");
        });

        SeparateGyms(model);
    }

    private void SeparateGyms(ModelBuilder model)
    {
        foreach (var entity in model.Model.GetEntityTypes().ToList())
        {
            foreach (var foreignKey in entity.GetForeignKeys().ToList())
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;

                // (GymId, XId) -> (GymId, Id): the database itself refuses links between gyms.
                var principal = foreignKey.PrincipalEntityType;
                if (IsGymOwned(entity.ClrType) && IsGymOwned(principal.ClrType))
                {
                    IReadOnlyList<IMutableProperty> gymKey =
                        [principal.FindProperty(nameof(IGymOwned.GymId))!, principal.FindProperty(nameof(IGymOwned.Id))!];
                    var key = principal.FindKey(gymKey) ?? principal.AddKey(gymKey)!;
                    foreignKey.SetProperties(
                        [entity.FindProperty(nameof(IGymOwned.GymId))!, foreignKey.Properties[0]], key);
                }
            }

            if (IsGymOwned(entity.ClrType))
            {
                typeof(AppDbContext)
                    .GetMethod(nameof(ConfigureGymOwned), System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                    .MakeGenericMethod(entity.ClrType)
                    .Invoke(this, [model]);
            }
        }
    }

    private static bool IsGymOwned(Type type) => typeof(IGymOwned).IsAssignableFrom(type);

    private void ConfigureGymOwned<T>(ModelBuilder model) where T : class, IGymOwned
    {
        model.Entity<T>().HasQueryFilter(e => e.GymId == CurrentGymId);
        model.Entity<T>().HasOne<Gym>().WithMany().HasForeignKey(e => e.GymId).OnDelete(DeleteBehavior.Restrict);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        GuardGym();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    /// <summary>Also writes the audit log, in the same transaction, so no change is saved without its record.</summary>
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        GuardGym();
        var changes = AuditTrail.Read(ChangeTracker, currentGym.UserId);
        if (changes.Count == 0)
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        await using var own = Database.CurrentTransaction == null ? await Database.BeginTransactionAsync(cancellationToken) : null;
        var saved = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        AuditLogs.AddRange(AuditTrail.Finish(changes));
        await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        if (own != null)
        {
            await own.CommitAsync(cancellationToken);
        }

        return saved;
    }

    /// <summary>Gives new records the current gym and refuses any write to another gym's records.</summary>
    private void GuardGym()
    {
        var changed = ChangeTracker.Entries()
            .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        foreach (var entry in changed)
        {
            if (entry.Entity is IGymOwned owned)
            {
                var gymId = CurrentGymId
                    ?? throw new InvalidOperationException($"Cannot save {entry.Metadata.ClrType.Name} without a current gym.");
                if (entry.State == EntityState.Added && owned.GymId == 0)
                {
                    owned.GymId = gymId;
                }

                if (owned.GymId != gymId)
                {
                    throw OtherGym(entry.Metadata.ClrType);
                }
            }
            else if (entry.Entity is AppUser user && CurrentGymId is { } gymId)
            {
                if (entry.State == EntityState.Added)
                {
                    user.GymId ??= gymId;
                }

                if (user.GymId != gymId)
                {
                    throw OtherGym(entry.Metadata.ClrType);
                }
            }
        }
    }

    private static InvalidOperationException OtherGym(Type type) =>
        new($"Refused to save {type.Name}: it belongs to another gym.");
}
