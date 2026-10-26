using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Common;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireRegisteredUserAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.GetCurrentUser();
        if (user.IsGuest)
        {
            context.Result = new ObjectResult(
                new ApiErrorResponse(new ApiError(ErrorCodes.GuestAccessRestricted, "A registered account is required to access this resource.")))
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
            return;
        }

        await next();
    }
}
