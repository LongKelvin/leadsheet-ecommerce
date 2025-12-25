using NSwag;

namespace FileStorageService.Api.Configs
{
    public static class OpenApiConfig
    {
        public static IServiceCollection AddOpenApiConfigure(this IServiceCollection services)
        {
            // Configure FileStorage API documentation
            services.AddOpenApiDocument(config =>
            {
                config.DocumentName = "filestorage";
                config.Title = "FileStorage API";
                config.Version = "v1";
                config.Description = "API for file upload, download, sharing, and management";
                
                config.AddSecurity("Bearer", [], new OpenApiSecurityScheme
                {
                    Type = OpenApiSecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    Description = "Enter 'Bearer <your_token>' to authenticate requests."
                });

                // Remove ApiGroupNames restriction to include all controllers
                config.OperationProcessors.Add(
                    new NSwag.Generation.Processors.Security.OperationSecurityScopeProcessor("Bearer"));
            });

            return services;
        }
    }
}
