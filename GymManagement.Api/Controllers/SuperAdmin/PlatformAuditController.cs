using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GymManagement.Api.Controllers;

[ApiController]
[Route("api/super-admin/audit")]
[Authorize(Roles = nameof(UserRole.SuperAdmin))]
public class PlatformAuditController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public Task<IResult> ListAudit(CancellationToken ct) => AuditList.Read(db, ct);
}
