using Microsoft.AspNetCore.Http;
using PlacementPortal.Api.Domain.Entities;
using PlacementPortal.Api.Dtos;

namespace PlacementPortal.Api.Common;

public static class CurrentUserExtensions
{
    public const string ItemKey = "CurrentUser";

    public static User GetCurrentUser(this HttpContext context)
    {
        if (context.Items.TryGetValue(ItemKey, out var value) && value is User user)
        {
            return user;
        }

        throw new ApiException(ErrorCodes.Unauthorized, "A valid session token is required.", StatusCodes.Status401Unauthorized);
    }
}
