using System.ComponentModel.DataAnnotations;
using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.GymAdmin;

public record TrainerRequest(
    [Required, MaxLength(200)] string FullName,
    int BranchId,
    [EmailAddress, MaxLength(200)] string? Email,
    [MaxLength(200)] string? Phone,
    [MaxLength(200)] string? Specialization,
    [Range(0, 999_999_999)] decimal? MonthlySalary,
    DateOnly JoinedOn,
    bool IsActive);

public static class TrainerEndpoints
{
    public static void MapTrainers(this IEndpointRouteBuilder app)
    {
        var trainers = app.Area(AccessArea.Trainers);
        trainers.MapGet("/trainers", (AppDbContext db, CancellationToken ct) =>
            db.Trainers.OrderBy(t => t.FullName).Select(t => new
            {
                t.Id, t.FullName, t.BranchId, BranchName = t.Branch.Name, t.Email, t.Phone, t.Specialization,
                t.MonthlySalary, t.JoinedOn, t.IsActive,
            }).ToListAsync(ct));
        trainers.MapPost("/trainers", SaveTrainer);
        trainers.MapPut("/trainers/{id:int}", SaveTrainer);
    }

    private static async Task<IResult> SaveTrainer(int? id, TrainerRequest request, AppDbContext db, CancellationToken ct)
    {
        var trainer = id == null || id == 0
            ? db.Trainers.Add(new Trainer { FullName = "" }).Entity
            : await db.Trainers.SingleOrDefaultAsync(t => t.Id == id, ct);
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
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(trainer.Id));
    }
}
