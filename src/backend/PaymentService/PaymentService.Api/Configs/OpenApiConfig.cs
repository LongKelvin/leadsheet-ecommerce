using NSwag;

namespace PaymentService.Api.Configs
{
    public static class OpenApiConfig
    {
        public static IServiceCollection AddOpenApiConfigure(this IServiceCollection services)
        {
            services.AddOpenApiDocument(config =>
            {
                config.DocumentName = "v1";
                config.Title = "PaymentService API";
                config.Version = "v1";
                config.Description = "Payment processing service with Stripe integration";
                
                config.AddSecurity("Bearer", [], new OpenApiSecurityScheme
                {
                    Type = OpenApiSecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Enter 'Bearer <your_token>' to authenticate requests."
                });

                config.OperationProcessors.Add(
                    new NSwag.Generation.Processors.Security.OperationSecurityScopeProcessor("Bearer"));
            });

            return services;
        }
    }
}
