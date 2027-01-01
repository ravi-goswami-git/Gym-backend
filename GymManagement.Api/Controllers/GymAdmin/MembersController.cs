using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Filters;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/admin/members")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Members)]
public class MembersController(AppDbContext db, IPasswordHasher<AppUser> hasher) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListMembers(CancellationToken ct) =>
        Results.Ok(await db.Members.OrderBy(m => m.User.FullName).Select(m => new
        {
            m.Id, m.MemberCode, m.User.FullName, m.User.Email, m.User.Phone, m.User.IsActive,
            m.BranchId, BranchName = m.Branch.Name, m.TrainerId, TrainerName = m.Trainer!.FullName,
            m.Gender, m.DateOfBirth, m.HeightCm, m.Address, m.EmergencyContactName, m.EmergencyContactPhone,
            m.MedicalNotes, m.JoinedOn, m.FitnessGoal, m.PreferredTime,
            MembershipEndsOn = db.Memberships.Where(s => s.MemberId == m.Id && s.Status != MembershipStatus.Cancelled)
                .Max(s => (DateOnly?)s.EndDate),
            MembershipStatus = db.Memberships.Where(s => s.MemberId == m.Id && s.Status != MembershipStatus.Cancelled)
                .OrderByDescending(s => s.EndDate).Select(s => (MembershipStatus?)s.Status).FirstOrDefault(),
        }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveMember(int? id, MemberRequest request, CancellationToken ct)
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
        member.FitnessGoal = request.FitnessGoal;
        member.PreferredTime = request.PreferredTime;
        var isNew = member.Id == 0;
        if (await Save(db, ct) is { } problem)
        {
            return problem;
        }

        // After the member is saved: linking an unsaved member would clear the lead's gym.
        if (isNew && request.LeadId != null
            && await db.Leads.SingleOrDefaultAsync(l => l.Id == request.LeadId && l.MemberId == null, ct) is { } lead)
        {
            lead.MemberId = member.Id;
            lead.Status = LeadStatus.Converted;
            lead.FollowUpOn = null;
            await db.SaveChangesAsync(ct);
        }

        await transaction.CommitAsync(ct);
        return Results.Ok(new SavedResponse(member.Id));
    }

    /// <summary>What happened with one member. A list is null when the Admin's role has no access to its area.</summary>
    [HttpGet("{id:int}/history")]
    public async Task<IResult> History(int id, CancellationToken ct)
    {
        const int newest = 50;
        var member = await db.Members.Where(m => m.Id == id).Select(m => new
        {
            m.Id, m.MemberCode, m.User.FullName, m.User.Email, m.User.Phone, m.User.IsActive, m.JoinedOn, m.FitnessGoal, m.PreferredTime,
            m.MedicalNotes, m.EmergencyContactName, m.EmergencyContactPhone, BranchName = m.Branch.Name, TrainerName = m.Trainer!.FullName,
        }).SingleOrDefaultAsync(ct);
        if (member == null)
        {
            return Results.NotFound();
        }

        var access = await GymAccess.AccessOf(User, db, ct);
        var clock = await GymClock.Load(db, ct);
        var payments = access.ContainsKey(AccessArea.Payments);
        var memberships = !payments ? null : await db.Memberships.Where(m => m.MemberId == id).OrderByDescending(m => m.EndDate).Take(newest)
            .Select(m => new { m.Id, PlanName = m.MembershipPlan.Name, m.StartDate, m.EndDate, m.Price, m.Status }).ToListAsync(ct);
        var paid = !payments ? null : await db.Payments.Where(p => p.Invoice.MemberId == id).OrderByDescending(p => p.PaidAt).Take(newest)
            .Select(p => new { p.Id, p.Invoice.InvoiceNumber, p.Amount, p.Method, At = p.PaidAt }).ToListAsync(ct);
        var visits = !access.ContainsKey(AccessArea.Attendance) ? null
            : await db.Attendances.Where(a => a.MemberId == id).OrderByDescending(a => a.CheckInAt).Take(newest)
                .Select(a => new { a.Id, BranchName = a.Branch.Name, a.CheckInAt, a.CheckOutAt }).ToListAsync(ct);
        var bookings = !access.ContainsKey(AccessArea.Classes) ? null
            : await db.ClassBookings.Where(b => b.MemberId == id).OrderByDescending(b => b.ClassSession.StartsAt).Take(newest)
                .Select(b => new { b.Id, ClassName = b.ClassSession.GymClass.Name, b.ClassSession.StartsAt, b.Status }).ToListAsync(ct);
        var training = access.ContainsKey(AccessArea.Training);
        var workouts = !training ? null : await db.WorkoutPlans.Where(w => w.MemberId == id).OrderByDescending(w => w.StartsOn).Take(newest)
            .Select(w => new { w.Id, w.Name, w.StartsOn, w.EndsOn }).ToListAsync(ct);
        var diets = !training ? null : await db.DietPlans.Where(d => d.MemberId == id).OrderByDescending(d => d.StartsOn).Take(newest)
            .Select(d => new { d.Id, d.Name, d.StartsOn, d.EndsOn }).ToListAsync(ct);
        var progress = !training ? null : await db.ProgressRecords.Where(p => p.MemberId == id).OrderByDescending(p => p.RecordedOn).ThenByDescending(p => p.Id)
            .Take(newest).Select(p => new { p.Id, p.RecordedOn, p.WeightKg, p.BodyFatPercent, p.ChestCm, p.WaistCm, p.HipCm, p.ArmCm, p.Notes }).ToListAsync(ct);
        return Results.Ok(new
        {
            member, memberships, workouts, diets, progress,
            payments = paid?.Select(p => new { p.Id, p.InvoiceNumber, p.Amount, p.Method, At = clock.Local(p.At) }),
            visits = visits?.Select(a => new
            {
                a.Id, a.BranchName, CheckInAt = clock.Local(a.CheckInAt), CheckOutAt = a.CheckOutAt is { } at ? clock.Local(at) : (DateTime?)null,
            }),
            bookings = bookings?.Select(b => new { b.Id, b.ClassName, StartsAt = clock.Local(b.StartsAt), b.Status }),
        });
    }
}
