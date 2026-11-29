using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace ClaimsHub.Api.Users;

// Adds an "Authorize" box to Swagger UI, so you can send X-User-Id with each request.
public class UserIdOpenApiTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[UserIdAuthenticationHandler.SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = UserIdAuthenticationHandler.HeaderName,
            Description = "Seed users: 1-2 claimants, 3-4 officers.",
        };
        document.Security =
        [
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(UserIdAuthenticationHandler.SchemeName, document)] = [],
            },
        ];
        return Task.CompletedTask;
    }
}
