using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Filters;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/admin/audit")]
[Authorize(Roles = GymAccess.AdminRoles)]
[NeedsAccess(AccessArea.AuditLog)]
public class AuditController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<IResult> ListAudit(CancellationToken ct) => AuditList.Read(db, ct);
}
