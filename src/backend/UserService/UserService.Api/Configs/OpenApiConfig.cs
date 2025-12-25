// Ignore Spelling: Api

using NSwag;

namespace UserService.Api.Configs
{
    public static class OpenApiConfig
    {
        public static IServiceCollection AddOpenApiConfigure(this IServiceCollection services)
        {
            // config auth api
            services.AddOpenApiDocument(config =>
            {
                config.DocumentName = "auth";
                config.Title = "Auth API";
                config.Version = "v1";
                config.AddSecurity("Bearer", [], new NSwag.OpenApiSecurityScheme
                {
                    Type = NSwag.OpenApiSecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Enter 'Bearer <your_token>' to authenticate requests."
                });

                config.ApiGroupNames = ["auth"];
                config.OperationProcessors.Add(
                    new NSwag.Generation.Processors.Security.OperationSecurityScopeProcessor("Bearer"));
            });

            // config user api
            services.AddOpenApiDocument(config =>
            {
                config.DocumentName = "user";
                config.Title = "User API";
                config.Version = "v1";
                config.AddSecurity("Bearer", new OpenApiSecurityScheme
                {
                    Type = OpenApiSecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT"
                });
                config.AddSecurity("Bearer", [], new NSwag.OpenApiSecurityScheme
                {
                    Type = NSwag.OpenApiSecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Enter 'Bearer <your_token>' to authenticate requests."
                });

                config.ApiGroupNames = ["user"];
                config.OperationProcessors.Add(
                    new NSwag.Generation.Processors.Security.OperationSecurityScopeProcessor("Bearer"));
            });

            return services;
        }
    }
}