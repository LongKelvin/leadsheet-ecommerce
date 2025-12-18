using NSwag;

namespace OrderService.Api.Configs;

public static class OpenApiConfig
{
    public static IServiceCollection AddOpenApiConfigure(this IServiceCollection services)
    {
        // Configure Orders API
        services.AddOpenApiDocument(config =>
        {
            config.DocumentName = "orders";
            config.Title = "Orders API";
            config.Version = "v1";
            config.Description = "API for managing orders, order creation, and order status tracking";
            
            config.AddSecurity("Bearer", [], new OpenApiSecurityScheme
            {
                Type = OpenApiSecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Enter 'Bearer <your_token>' to authenticate requests."
            });

            config.ApiGroupNames = ["orders"];
            config.OperationProcessors.Add(
                new NSwag.Generation.Processors.Security.OperationSecurityScopeProcessor("Bearer"));
        });

        return services;
    }
}
