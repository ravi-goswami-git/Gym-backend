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
[Route("api/admin/trainers")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Trainers)]
public class TrainersController(AppDbContext db, IPasswordHasher<AppUser> hasher) : ControllerBase
{
    [HttpGet]
    public async Task<IResult> ListTrainers(CancellationToken ct) =>
        Results.Ok(await db.Trainers.OrderBy(t => t.FullName).Select(t => new
        {
            t.Id, t.FullName, t.BranchId, BranchName = t.Branch.Name, t.Email, t.Phone, t.Specialization,
            t.MonthlySalary, t.JoinedOn, t.IsActive, t.Qualifications, t.WorkingHours, HasLogin = t.UserId != null,
        }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveTrainer(int? id, TrainerRequest request, CancellationToken ct)
    {
        var trainer = id == null || id == 0
            ? db.Trainers.Add(new Trainer { FullName = "" }).Entity
            : await db.Trainers.Include(t => t.User).SingleOrDefaultAsync(t => t.Id == id, ct);
        if (trainer == null)
        {
            return Results.NotFound();
        }

        trainer.FullName = request.FullName.Trim();
        trainer.BranchId = request.BranchId;
        trainer.Email = request.Email;
        trainer.Phone = request.Phone;
        trainer.Specialization = request.Specialization;
        trainer.MonthlySalary = request.MonthlySalary;
        trainer.JoinedOn = request.JoinedOn;
        trainer.IsActive = request.IsActive;
        trainer.Qualifications = request.Qualifications;
        trainer.WorkingHours = request.WorkingHours;
        if (request.Password != null)
        {
            trainer.User ??= new AppUser { Email = "", FullName = "", Role = UserRole.Trainer };
            trainer.User.SetTemporaryPassword(request.Password, hasher);
        }
        if (trainer.User is { } user)
        {
            if (string.IsNullOrWhiteSpace(request.Email))
            {
                return Invalid(nameof(request.Email), "A trainer with a login needs an email.");
            }

            user.Email = request.Email.Trim();
            user.FullName = trainer.FullName;
            user.Phone = request.Phone;
            user.IsActive = request.IsActive;
        }

        return await Save(db, ct) ?? Results.Ok(new SavedResponse(trainer.Id));
    }
}
