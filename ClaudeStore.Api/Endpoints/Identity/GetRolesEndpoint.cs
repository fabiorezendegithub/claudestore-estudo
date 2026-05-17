using System.Security.Claims;
using ClaudeStore.Api.Common.Api;

namespace ClaudeStore.Api.Endpoints.Identity;

public class GetRolesEndpoint : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/roles", Handle)
            .RequireAuthorization();
    }

    private static Task<IResult> Handle(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true)
            return Task.FromResult(Results.Unauthorized()  );

        var identity = (ClaimsIdentity)user.Identity;
        var roles = identity
            .FindAll(identity.RoleClaimType)
            .Select(c => new
            {
                c.Issuer,
                c.OriginalIssuer,
                c.Type,
                c.Value,
                c.ValueType
            }).ToList();

        return Task.FromResult<IResult>(TypedResults.Json(roles));
    }
}
