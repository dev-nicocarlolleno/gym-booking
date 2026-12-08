using Microsoft.AspNetCore.Authentication;
using Microsoft.OpenApi;

namespace GymBooking.Api.Identity;

internal static class IdentityExtensions
{
    public static IServiceCollection AddGymIdentity(this IServiceCollection services)
    {
        services.AddAuthentication(DevelopmentHeaderAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, DevelopmentHeaderAuthenticationHandler>(DevelopmentHeaderAuthenticationHandler.SchemeName, configureOptions: null);

        services.AddAuthorizationBuilder()
            .AddPolicy(GymPolicies.Member, policy => policy.RequireRole(GymRoles.Member).RequireClaim(GymClaims.MemberId))
            .AddPolicy(GymPolicies.Staff, policy => policy.RequireRole(GymRoles.Staff));

        return services;
    }

    /// <summary>Lets Scalar send the Development headers, so every endpoint can be tried from the browser.</summary>
    public static Microsoft.AspNetCore.OpenApi.OpenApiOptions AddDevelopmentHeaderSchemes(this Microsoft.AspNetCore.OpenApi.OpenApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
            document.Security ??= [];

            AddHeaderScheme(document, "MemberId", DevelopmentHeaderAuthenticationHandler.MemberIdHeader, "Development only: the id of the member to act as.");
            AddHeaderScheme(document, "Staff", DevelopmentHeaderAuthenticationHandler.StaffHeader, "Development only: 'true' to act as staff.");

            return Task.CompletedTask;
        });

        return options;
    }

    private static void AddHeaderScheme(OpenApiDocument document, string id, string header, string description)
    {
        document.Components!.SecuritySchemes![id] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = header,
            Description = description,
        };

        document.Security!.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(id, document)] = [] });
    }
}