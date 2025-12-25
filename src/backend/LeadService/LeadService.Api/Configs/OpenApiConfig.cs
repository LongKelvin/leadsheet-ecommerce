using NSwag;

namespace LeadService.Api.Configs;

public static class OpenApiConfig
{
    public static IServiceCollection AddOpenApiConfigure(this IServiceCollection services)
    {
        // Configure LeadSheets API
        services.AddOpenApiDocument(config =>
        {
            config.DocumentName = "leadsheets";
            config.Title = "LeadSheets API";
            config.Version = "v1";
            config.Description = "API for managing lead sheets, composers, and musical content";
            
            config.AddSecurity("Bearer", [], new OpenApiSecurityScheme
            {
                Type = OpenApiSecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Enter 'Bearer <your_token>' to authenticate requests."
            });

            config.ApiGroupNames = ["leadsheets"];
            config.OperationProcessors.Add(
                new NSwag.Generation.Processors.Security.OperationSecurityScopeProcessor("Bearer"));
        });

        // Configure Files API (for FileStorageService integration)
        services.AddOpenApiDocument(config =>
        {
            config.DocumentName = "files";
            config.Title = "Files API";
            config.Version = "v1";
            config.Description = "API for managing leadsheet files (PDFs, audio previews, thumbnails)";
            
            config.AddSecurity("Bearer", [], new OpenApiSecurityScheme
            {
                Type = OpenApiSecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Enter 'Bearer <your_token>' to authenticate requests."
            });

            config.ApiGroupNames = ["files"];
            config.OperationProcessors.Add(
                new NSwag.Generation.Processors.Security.OperationSecurityScopeProcessor("Bearer"));
        });

        // Configure Reference Data API (for genres, musical keys, musicians)
        services.AddOpenApiDocument(config =>
        {
            config.DocumentName = "referencedata";
            config.Title = "Reference Data API";
            config.Version = "v1";
            config.Description = "API for managing reference data: genres, musical keys, musicians, time signatures, and difficulty levels";
            
            config.AddSecurity("Bearer", [], new OpenApiSecurityScheme
            {
                Type = OpenApiSecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Enter 'Bearer <your_token>' to authenticate requests."
            });

            config.ApiGroupNames = ["referencedata"];
            config.OperationProcessors.Add(
                new NSwag.Generation.Processors.Security.OperationSecurityScopeProcessor("Bearer"));
        });

        // Configure Public LeadSheets API (no authentication required)
        services.AddOpenApiDocument(config =>
        {
            config.DocumentName = "public";
            config.Title = "Public LeadSheets API";
            config.Version = "v1";
            config.Description = "Public API for browsing and viewing published leadsheets. No authentication required.";
            
            // No security scheme for public endpoints
            config.ApiGroupNames = ["public"];
        });

        return services;
    }
}