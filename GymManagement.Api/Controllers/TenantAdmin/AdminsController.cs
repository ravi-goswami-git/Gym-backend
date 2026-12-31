using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Dtos;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace GymManagement.Api.Controllers;

/// <summary>The tenant admin adds Admins to the own gym and gives each one a role.</summary>
[ApiController]
[Route("api/admin/admins")]
[Authorize(Roles = nameof(UserRole.TenantAdmin))]
public class AdminsController(AppDbContext db, IPasswordHasher<AppUser> hasher) : ControllerBase
{
    [HttpGet]
    public Task<IResult> ListAdmins(CancellationToken ct) => GymPeople.ListPeople(UserRole.Admin, db, ct);

    [HttpPost]
    [HttpPut("{id:int}")]
    public Task<IResult> SaveAdmin(int? id, AdminRequest request, CancellationToken ct) =>
        GymPeople.SavePerson(id, request, UserRole.Admin, db, hasher, ct);
}
