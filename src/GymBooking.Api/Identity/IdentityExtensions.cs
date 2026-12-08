using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;

namespace GymBooking.Api.Identity;

internal static class IdentityExtensions
{
    private const string MemberSchemeId = "MemberId";
    private const string StaffSchemeId = "StaffGymId";

    public static IServiceCollection AddGymIdentity(this IServiceCollection services)
    {
        services.AddAuthentication(DevelopmentHeaderAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, DevelopmentHeaderAuthenticationHandler>(DevelopmentHeaderAuthenticationHandler.SchemeName, configureOptions: null);

        services.AddAuthorizationBuilder()
            .AddPolicy(GymPolicies.Member, policy => policy.RequireRole(GymRoles.Member).RequireClaim(GymClaims.MemberId))
            .AddPolicy(GymPolicies.Staff, policy => policy.RequireRole(GymRoles.Staff).RequireClaim(GymClaims.StaffGymId));

        return services;
    }

    /// <summary>
    /// Lets Scalar send the Development headers, so every endpoint can be tried from the browser.
    /// Each operation lists only the header its policy needs; anonymous operations list none.
    /// </summary>
    public static Microsoft.AspNetCore.OpenApi.OpenApiOptions AddDevelopmentHeaderSchemes(this Microsoft.AspNetCore.OpenApi.OpenApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Components ??= new OpenApiComponents();
            document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();

            AddHeaderScheme(document, MemberSchemeId, DevelopmentHeaderAuthenticationHandler.MemberIdHeader, "Development only: the id of the member to act as.");
            AddHeaderScheme(document, StaffSchemeId, DevelopmentHeaderAuthenticationHandler.StaffGymIdHeader, "Development only: the id of the gym to act as staff of.");

            return Task.CompletedTask;
        });

        options.AddOperationTransformer((operation, context, _) =>
        {
            var policies = context.Description.ActionDescriptor.EndpointMetadata
                .OfType<IAuthorizeData>()
                .Select(data => data.Policy)
                .ToHashSet(StringComparer.Ordinal);

            var schemeId = policies.Contains(GymPolicies.Staff) ? StaffSchemeId
                : policies.Contains(GymPolicies.Member) ? MemberSchemeId
                : null;

            if (schemeId is not null)
            {
                operation.Security ??= [];
                operation.Security.Add(new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(schemeId, context.Document)] = [] });
            }

            return Task.CompletedTask;
        });

        return options;
    }

    private static void AddHeaderScheme(OpenApiDocument document, string id, string header, string description) =>
        document.Components!.SecuritySchemes![id] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = header,
            Description = description,
        };
}