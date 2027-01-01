using GymManagement.Api.Common;
using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Filters;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static GymManagement.Api.Common.ApiResults;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/admin/leads")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.Leads)]
public class LeadsController(AppDbContext db) : ControllerBase
{
    /// <summary>Open leads first, the most urgent follow-up on top.</summary>
    [HttpGet]
    public async Task<IResult> ListLeads(CancellationToken ct) =>
        Results.Ok(await db.Leads.OrderBy(l => l.Status == LeadStatus.Converted || l.Status == LeadStatus.Lost)
            .ThenBy(l => l.FollowUpOn == null).ThenBy(l => l.FollowUpOn).ThenByDescending(l => l.Id)
            .Take(GymAccess.MaxRows).Select(l => new
            {
                l.Id, l.FullName, l.Phone, l.Email, l.BranchId, BranchName = l.Branch!.Name, l.InterestedIn, l.Source, l.Status,
                l.EmployeeId, EmployeeName = l.Employee!.FullName, l.FollowUpOn, l.Notes, l.LostReason, l.CreatedOn,
            }).ToListAsync(ct));

    [HttpPost]
    [HttpPut("{id:int}")]
    public async Task<IResult> SaveLead(int? id, LeadRequest request, CancellationToken ct)
    {
        if (request.Phone == null && request.Email == null)
        {
            return Invalid(nameof(request.Phone), "Enter a phone number or an email.");
        }

        if (request.Status == LeadStatus.Lost && request.LostReason == null)
        {
            return Invalid(nameof(request.LostReason), "Enter why this lead was lost.");
        }

        var lead = id == null || id == 0
            ? db.Leads.Add(new Lead { FullName = "", CreatedOn = (await GymClock.Load(db, ct)).Today }).Entity
            : await db.Leads.SingleOrDefaultAsync(l => l.Id == id, ct);
        if (lead == null)
        {
            return Results.NotFound();
        }

        // Only adding the member converts a lead, so the two always match.
        if ((request.Status == LeadStatus.Converted) != (lead.MemberId != null))
        {
            return Invalid(nameof(request.Status), lead.MemberId == null
                ? "Use Make member to convert this lead." : "This lead is already a member.");
        }

        lead.FullName = request.FullName.Trim();
        lead.Phone = request.Phone;
        lead.Email = request.Email;
        lead.BranchId = request.BranchId;
        lead.InterestedIn = request.InterestedIn;
        lead.Source = request.Source;
        lead.Status = request.Status;
        lead.EmployeeId = request.EmployeeId;
        lead.FollowUpOn = request.Status is LeadStatus.Converted or LeadStatus.Lost ? null : request.FollowUpOn;
        lead.Notes = request.Notes;
        lead.LostReason = request.Status == LeadStatus.Lost ? request.LostReason : null;
        return await Save(db, ct) ?? Results.Ok(new SavedResponse(lead.Id));
    }
}
