using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace GymManagement.Api.Services;

/// <summary>Tells Admins and members about memberships that end soon. Worked out on each request, so nothing can be missed or go stale.</summary>
public static class MembershipExpiry
{
    private const int NoticeDays = 7;

    /// <summary>Memberships ending within the notice period. A member who has already renewed is left out.</summary>
    public static IQueryable<Membership> EndingSoon(this AppDbContext db, DateOnly today)
    {
        var last = today.AddDays(NoticeDays);
        return db.Latest().Where(m => m.EndDate >= today && m.EndDate <= last && m.Member.User.IsActive);
    }

    /// <summary>Each member's membership that ends last.</summary>
    public static IQueryable<Membership> Latest(this AppDbContext db) =>
        db.Memberships.Where(m => m.Status != MembershipStatus.Cancelled && !db.Memberships.Any(later =>
            later.MemberId == m.MemberId && later.Status != MembershipStatus.Cancelled && later.EndDate > m.EndDate));

    public static async Task<List<ExpiryResponse>> Read(IQueryable<Membership> memberships, DateOnly today, CancellationToken ct)
    {
        var rows = await memberships.OrderBy(m => m.EndDate).ThenBy(m => m.Member.User.FullName).Select(m => new
        {
            m.Id, m.Member.User.FullName, m.Member.MemberCode, m.Member.User.Phone, PlanName = m.MembershipPlan.Name, m.EndDate, m.Status,
        }).ToListAsync(ct);
        return rows.Select(m => new ExpiryResponse(m.Id, m.FullName, m.MemberCode, m.Phone, m.PlanName, m.EndDate,
            m.EndDate.DayNumber - today.DayNumber, m.Status)).ToList();
    }
}
