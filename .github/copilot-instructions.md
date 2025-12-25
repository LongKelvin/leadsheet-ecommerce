LeadSheet E-Commerce – GitHub Copilot Coding Instructions
=========================================================

> These rules are **authoritative**.Generated code must comply unless explicitly overridden.

1\. System Context (Read First)
-------------------------------

This repository is a **.NET 9 microservices e-commerce platform** using:

*   Clean Architecture
    
*   CQRS with MediatR
    
*   DDD (Entities, Value Objects, Domain Events)
    
*   Event-driven integration (RabbitMQ)
    
*   MinIO (S3-compatible) for file storage
    
*   Angular SPA via ApiGateway (Ocelot)
    

Each microservice is autonomous and owns:

*   Its database
    
*   Its domain logic
    
*   Its integration contracts
    

2\. Priority Rules (Most Important)
-----------------------------------

### P0 — Configuration (Critical)

**Never put real values in appsettings.json.**

Configuration uses **double-indirection** only.

Plain textANTLR4BashCC#CSSCoffeeScriptCMakeDartDjangoDockerEJSErlangGitGoGraphQLGroovyHTMLJavaJavaScriptJSONJSXKotlinLaTeXLessLuaMakefileMarkdownMATLABMarkupObjective-CPerlPHPPowerShell.propertiesProtocol BuffersPythonRRubySass (Sass)Sass (Scss)SchemeSQLShellSwiftSVGTSXTypeScriptWebAssemblyYAMLXML`   // appsettings.json (keys only)  "RabbitMQ": {    "Host": "RABBITMQ_HOST",    "Port": "RABBITMQ_PORT"  }   `

Plain textANTLR4BashCC#CSSCoffeeScriptCMakeDartDjangoDockerEJSErlangGitGoGraphQLGroovyHTMLJavaJavaScriptJSONJSXKotlinLaTeXLessLuaMakefileMarkdownMATLABMarkupObjective-CPerlPHPPowerShell.propertiesProtocol BuffersPythonRRubySass (Sass)Sass (Scss)SchemeSQLShellSwiftSVGTSXTypeScriptWebAssemblyYAMLXML`   RABBITMQ_HOST=localhost  RABBITMQ_PORT=5672   `

Plain textANTLR4BashCC#CSSCoffeeScriptCMakeDartDjangoDockerEJSErlangGitGoGraphQLGroovyHTMLJavaJavaScriptJSONJSXKotlinLaTeXLessLuaMakefileMarkdownMATLABMarkupObjective-CPerlPHPPowerShell.propertiesProtocol BuffersPythonRRubySass (Sass)Sass (Scss)SchemeSQLShellSwiftSVGTSXTypeScriptWebAssemblyYAMLXML`   var hostKey = config["RabbitMQ:Host"];  var host = config[hostKey];   `

Violating this rule is a defect.

### P0 — Service Communication

*   ❌ No hardcoded URLs
    
*   ❌ No localhost references
    
*   ✅ Always use IServiceUriProvider
    
*   ✅ Always use ServiceNames constants
    
*   ✅ Always use HttpClientFactory
    

Plain textANTLR4BashCC#CSSCoffeeScriptCMakeDartDjangoDockerEJSErlangGitGoGraphQLGroovyHTMLJavaJavaScriptJSONJSXKotlinLaTeXLessLuaMakefileMarkdownMATLABMarkupObjective-CPerlPHPPowerShell.propertiesProtocol BuffersPythonRRubySass (Sass)Sass (Scss)SchemeSQLShellSwiftSVGTSXTypeScriptWebAssemblyYAMLXML`   client.BaseAddress =      new Uri(uriProvider.GetServiceUri(ServiceNames.UserService));   `

### P0 — Architecture Boundaries

*   Controllers contain **no business logic**
    
*   All business logic lives in **MediatR handlers**
    
*   No cross-service database access
    
*   No cross-layer shortcuts
    

Layer order is strict:

Plain textANTLR4BashCC#CSSCoffeeScriptCMakeDartDjangoDockerEJSErlangGitGoGraphQLGroovyHTMLJavaJavaScriptJSONJSXKotlinLaTeXLessLuaMakefileMarkdownMATLABMarkupObjective-CPerlPHPPowerShell.propertiesProtocol BuffersPythonRRubySass (Sass)Sass (Scss)SchemeSQLShellSwiftSVGTSXTypeScriptWebAssemblyYAMLXML`   API → Application → Domain → Infrastructure   `

3\. CQRS & Application Layer Rules
----------------------------------

### Handler Structure

*   One action = one handler
    
*   Folder structure:
    

Plain textANTLR4BashCC#CSSCoffeeScriptCMakeDartDjangoDockerEJSErlangGitGoGraphQLGroovyHTMLJavaJavaScriptJSONJSXKotlinLaTeXLessLuaMakefileMarkdownMATLABMarkupObjective-CPerlPHPPowerShell.propertiesProtocol BuffersPythonRRubySass (Sass)Sass (Scss)SchemeSQLShellSwiftSVGTSXTypeScriptWebAssemblyYAMLXML`   Application/Features/{Domain}/{Action}/   `

Example:

Plain textANTLR4BashCC#CSSCoffeeScriptCMakeDartDjangoDockerEJSErlangGitGoGraphQLGroovyHTMLJavaJavaScriptJSONJSXKotlinLaTeXLessLuaMakefileMarkdownMATLABMarkupObjective-CPerlPHPPowerShell.propertiesProtocol BuffersPythonRRubySass (Sass)Sass (Scss)SchemeSQLShellSwiftSVGTSXTypeScriptWebAssemblyYAMLXML`   UserService.Application.Features.Auth.Login.LoginUserHandler   `

### Handler Responsibilities

*   Validate input
    
*   Enforce business rules
    
*   Call repositories or services
    
*   Publish domain events
    
*   Return DTOs or Result objects
    

No HTTP, no EF tracking logic, no framework coupling.

4\. FileStorageService (Strict Rules)
-------------------------------------

### 4.1 File Ownership

*   Only **FileStorageService** talks to MinIO
    
*   Other services interact via HTTP + events
    
*   Never upload files directly from other services
    

### 4.2 Object Key Pattern (Mandatory)

All files follow:

Plain textANTLR4BashCC#CSSCoffeeScriptCMakeDartDjangoDockerEJSErlangGitGoGraphQLGroovyHTMLJavaJavaScriptJSONJSXKotlinLaTeXLessLuaMakefileMarkdownMATLABMarkupObjective-CPerlPHPPowerShell.propertiesProtocol BuffersPythonRRubySass (Sass)Sass (Scss)SchemeSQLShellSwiftSVGTSXTypeScriptWebAssemblyYAMLXML`   {entityType}/{entityId}/{purpose}/{fileId}.{ext}   `

Examples:

*   users/{userId}/avatar/{fileId}.png
    
*   leadsheets/{leadsheetId}/main/{fileId}.pdf
    
*   orders/{orderId}/delivery/{leadsheetId}/{fileId}.pdf
    

❌ Avoid deep, date-based, or generic folders.

### 4.3 Domain-Driven Files

Files are domain objects, not raw blobs.

Use:

*   ObjectKey
    
*   FilePurpose
    
*   EntityReference
    
*   AccessPolicy
    

File lifecycle must be explicit:

*   replaceable vs permanent
    
*   temporary vs persistent
    
*   expiration rules
    

### 4.4 Events (Required)

Every meaningful file operation emits events:

*   Uploaded
    
*   Replaced
    
*   Deleted
    
*   Expired
    
*   Watermarked
    

Events are used for:

*   Cleanup
    
*   Cross-service coordination
    
*   State synchronization
    

5\. Logging & Comments (Enforced)
---------------------------------

### Forbidden Everywhere (Code & Config)

*   Icons / emojis
    
*   Decorative symbols
    

Plain textANTLR4BashCC#CSSCoffeeScriptCMakeDartDjangoDockerEJSErlangGitGoGraphQLGroovyHTMLJavaJavaScriptJSONJSXKotlinLaTeXLessLuaMakefileMarkdownMATLABMarkupObjective-CPerlPHPPowerShell.propertiesProtocol BuffersPythonRRubySass (Sass)Sass (Scss)SchemeSQLShellSwiftSVGTSXTypeScriptWebAssemblyYAMLXML`   // ❌ Bad  _logger.LogInformation("✅ File uploaded");  // ✅ Good  _logger.LogInformation("File uploaded successfully");   `

Icons are allowed **only** in .md documentation.

6\. Dependency Injection Rules
------------------------------

*   Registration via extension methods only
    
*   No service registration in Program.cs directly
    

Plain textANTLR4BashCC#CSSCoffeeScriptCMakeDartDjangoDockerEJSErlangGitGoGraphQLGroovyHTMLJavaJavaScriptJSONJSXKotlinLaTeXLessLuaMakefileMarkdownMATLABMarkupObjective-CPerlPHPPowerShell.propertiesProtocol BuffersPythonRRubySass (Sass)Sass (Scss)SchemeSQLShellSwiftSVGTSXTypeScriptWebAssemblyYAMLXML`   builder.Services.AddApplication();  builder.Services.AddInfrastructure(config);  builder.Services.AddServiceCommunication(config);   `

7\. Database & EF Core
----------------------

*   One PostgreSQL container
    
*   One logical database per service
    
*   One DbContext per service
    
*   Each service owns its migrations
    
*   No shared schemas
    

8\. Docker & Environment
------------------------

*   Use Docker Compose profiles:
    
    *   infrastructure
        
    *   per-service
        
    *   all
        
*   Ports must match across:
    
    *   ServicePorts
        
    *   launchSettings.json
        
    *   appsettings.Development.json
        

Environment detection:

Plain textANTLR4BashCC#CSSCoffeeScriptCMakeDartDjangoDockerEJSErlangGitGoGraphQLGroovyHTMLJavaJavaScriptJSONJSXKotlinLaTeXLessLuaMakefileMarkdownMATLABMarkupObjective-CPerlPHPPowerShell.propertiesProtocol BuffersPythonRRubySass (Sass)Sass (Scss)SchemeSQLShellSwiftSVGTSXTypeScriptWebAssemblyYAMLXML`   Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER") == "true"   `

9\. What Copilot Must NOT Do
----------------------------

*   Do not hardcode credentials, ports, or URLs
    
*   Do not bypass FileStorageService
    
*   Do not put logic in controllers
    
*   Do not skip MediatR
    
*   Do not introduce shared databases
    
*   Do not add emojis to code or logs
    

10\. When Unsure
----------------

When requirements are unclear:

1.  Follow existing service patterns
    
2.  Prefer domain events over direct calls
    
3.  Prefer value objects over primitives
    
4.  Prefer explicit intent over convenience