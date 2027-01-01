using GymManagement.Api.Data;
using GymManagement.Api.Data.Entities;
using GymManagement.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GymManagement.Api.Filters;

/// <summary>Needs View to read and Manage to change. Read from the database, so role edits apply at once.</summary>
[AttributeUsage(AttributeTargets.Class)]
public class NeedsAccessAttribute(AccessArea area) : Attribute, IAsyncActionFilter, IOrderedFilter
{
    // Before the check of the request body, which has order -2000.
    public int Order => -3000;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var access = await GymAccess.AccessOf(http.User, http.RequestServices.GetRequiredService<AppDbContext>(), http.RequestAborted);
        var allowed = access.TryGetValue(area, out var level)
            && (level == AccessLevel.Manage || HttpMethods.IsGet(http.Request.Method));
        if (!allowed)
        {
            await Results.Problem("Your role does not allow this.", statusCode: 403).ExecuteAsync(http);
            context.Result = new EmptyResult();
            return;
        }

        await next();
    }
}
