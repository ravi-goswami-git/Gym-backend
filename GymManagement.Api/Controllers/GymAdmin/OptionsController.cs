using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/admin/options")]
[Authorize(Roles = GymAccess.AdminRoles)]
public class OptionsController(AppDbContext db) : ControllerBase
{
    /// <summary>Names for the choices in forms, limited to what the Admin's role needs.</summary>
    [HttpGet]
    public async Task<IResult> GetOptions(CancellationToken ct)
    {
        var access = await GymAccess.AccessOf(User, db, ct);
        bool Any(params AccessArea[] areas) => areas.Any(access.ContainsKey);

        var branches = await db.Branches.Where(b => b.IsActive).OrderBy(b => b.Name)
            .Select(b => new { b.Id, b.Name }).ToListAsync(ct);
        var trainers = Any(AccessArea.Trainers, AccessArea.Members, AccessArea.Classes, AccessArea.Training, AccessArea.Staff)
            ? await db.Trainers.Where(t => t.IsActive).OrderBy(t => t.FullName)
                .Select(t => new { t.Id, Name = t.FullName }).ToListAsync(ct)
            : [];
        var members = Any(AccessArea.Members, AccessArea.Payments, AccessArea.Attendance, AccessArea.Classes, AccessArea.Training)
            ? await db.Members.Where(m => m.User.IsActive).OrderBy(m => m.User.FullName)
                .Select(m => new { m.Id, Name = m.User.FullName + " (" + m.MemberCode + ")", m.BranchId }).ToListAsync(ct)
            : [];
        var plans = Any(AccessArea.MembershipPlans, AccessArea.Payments)
            ? await db.MembershipPlans.Where(p => p.IsActive).OrderBy(p => p.Name)
                .Select(p => new { p.Id, p.Name, p.Price, p.DurationMonths }).ToListAsync(ct)
            : [];
        var staff = Any(AccessArea.Staff, AccessArea.Leads)
            ? await db.Employees.Where(e => e.IsActive).OrderBy(e => e.FullName)
                .Select(e => new { e.Id, Name = e.FullName }).ToListAsync(ct)
            : [];
        var today = (await GymClock.Load(db, ct)).Today;
        return Results.Ok(new { today, branches, trainers, members, plans, staff });
    }
}
