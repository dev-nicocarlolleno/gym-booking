using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace GymBooking.Api.Identity;

/// <summary>
/// Temporary sign-in until Keycloak arrives in v0.3. In Development only, <c>X-Member-Id: {guid}</c>
/// acts as that member and <c>X-Staff: true</c> grants the staff role. In every other environment
/// the headers are ignored and every request is anonymous, so this can never open a deployed app.
/// v0.3 swaps this scheme for JWT bearer tokens; controllers and policies stay as they are.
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
    public const string StaffHeader = "X-Staff";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!environment.IsDevelopment())
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim>();

        if (Request.Headers.TryGetValue(MemberIdHeader, out var memberHeader))
        {
            if (!Guid.TryParse(memberHeader.ToString(), out var memberId))
            {
                return Task.FromResult(AuthenticateResult.Fail($"{MemberIdHeader} must be a member id (GUID)."));
            }

            claims.Add(new Claim(GymClaims.MemberId, memberId.ToString()));
            claims.Add(new Claim(ClaimTypes.Role, GymRoles.Member));
        }

        if (string.Equals(Request.Headers[StaffHeader].ToString(), "true", StringComparison.OrdinalIgnoreCase))
        {
            claims.Add(new Claim(ClaimTypes.Role, GymRoles.Staff));
        }

        if (claims.Count == 0)
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}