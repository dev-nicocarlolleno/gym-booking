using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace GymBooking.Api.Identity;

/// <summary>
/// Temporary sign-in until Keycloak arrives in v0.3. In Development only, <c>X-Member-Id: {guid}</c>
/// acts as that member and <c>X-Staff-Gym-Id: {guid}</c> acts as staff of that gym. In every other
/// environment the headers are ignored and every request is anonymous, so this can never open a
/// deployed app. v0.3 swaps this scheme for JWT bearer tokens that carry the same claims;
/// controllers and policies stay as they are.
/// </summary>
internal sealed class DevelopmentHeaderAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IHostEnvironment environment)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "DevelopmentHeaders";
    public const string MemberIdHeader = "X-Member-Id";
    public const string StaffGymIdHeader = "X-Staff-Gym-Id";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!environment.IsDevelopment())
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim>();

        // An empty header counts as not sent: Scalar keeps sending a header after its value is cleared.
        if (ReadHeader(MemberIdHeader) is { } memberHeader)
        {
            if (!Guid.TryParse(memberHeader, out var memberId))
            {
                return Task.FromResult(AuthenticateResult.Fail($"{MemberIdHeader} must be a member id (GUID)."));
            }

            claims.Add(new Claim(GymClaims.MemberId, memberId.ToString()));
            claims.Add(new Claim(ClaimTypes.Role, GymRoles.Member));
        }

        if (ReadHeader(StaffGymIdHeader) is { } staffHeader)
        {
            if (!Guid.TryParse(staffHeader, out var gymId))
            {
                return Task.FromResult(AuthenticateResult.Fail($"{StaffGymIdHeader} must be a gym id (GUID)."));
            }

            claims.Add(new Claim(GymClaims.StaffGymId, gymId.ToString()));
            claims.Add(new Claim(ClaimTypes.Role, GymRoles.Staff));
        }

        if (claims.Count == 0)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }

    private string? ReadHeader(string name)
    {
        var value = Request.Headers[name].ToString().Trim();
        return value.Length == 0 ? null : value;
    }
}