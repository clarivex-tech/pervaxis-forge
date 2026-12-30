// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

namespace Perpaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

/// <summary>
/// Defines which BFF template files are generated.
/// Maps template resource names to output file paths.
/// </summary>
public sealed class BffTemplateDefinitions
{
    /// <summary>
    /// Get list of all BFF template definitions (21 files).
    /// </summary>
    public static IEnumerable<BffTemplateDefinition> GetAll()
    {
        return new[]
        {
            // 1. Module Orchestrator
            new BffTemplateDefinition
            {
                Name = "Module",
                ResourceName = "module.cstemplate.sbn",
                OutputPath = "{ModuleName}Module.cs"
            },

            // 2. Controller (HTTP endpoints)
            new BffTemplateDefinition
            {
                Name = "Controller",
                ResourceName = "controllers/entity_controller.cstemplate.sbn",
                OutputPath = "Core/Controllers/{ModuleNamePlural}Controller.cs"
            },

            // 3. Service Interface
            new BffTemplateDefinition
            {
                Name = "ServiceInterface",
                ResourceName = "services/iservice.cstemplate.sbn",
                OutputPath = "Core/Services/I{ModuleName}Service.cs"
            },

            // 4. Service Implementation
            new BffTemplateDefinition
            {
                Name = "ServiceImplementation",
                ResourceName = "services/service.cstemplate.sbn",
                OutputPath = "Core/Services/{ModuleName}Service.cs"
            },

            // 5. Repository Interface
            new BffTemplateDefinition
            {
                Name = "RepositoryInterface",
                ResourceName = "data/repositories/irepository.cstemplate.sbn",
                OutputPath = "Core/Data/Repositories/I{ModuleName}Repository.cs"
            },

            // 6. Repository Implementation
            new BffTemplateDefinition
            {
                Name = "RepositoryImplementation",
                ResourceName = "data/repositories/repository.cstemplate.sbn",
                OutputPath = "Core/Data/Repositories/{ModuleName}Repository.cs"
            },

            // 7. Entity
            new BffTemplateDefinition
            {
                Name = "Entity",
                ResourceName = "data/entities/entity.cstemplate.sbn",
                OutputPath = "Core/Data/Entities/{ModuleName}.cs"
            },

            // 8. Status Enum
            new BffTemplateDefinition
            {
                Name = "StatusEnum",
                ResourceName = "data/entities/status_enum.cstemplate.sbn",
                OutputPath = "Core/Data/Entities/{ModuleName}Status.cs"
            },

            // 9. Entity Configuration
            new BffTemplateDefinition
            {
                Name = "EntityConfiguration",
                ResourceName = "data/configurations/entity_configuration.cstemplate.sbn",
                OutputPath = "Core/Data/Configurations/{ModuleName}Configuration.cs"
            },

            // 10. Create Request DTO
            new BffTemplateDefinition
            {
                Name = "CreateRequest",
                ResourceName = "contracts/requests/create_request.cstemplate.sbn",
                OutputPath = "Core/Contracts/Requests/Create{ModuleName}Request.cs"
            },

            // 11. Update Request DTO
            new BffTemplateDefinition
            {
                Name = "UpdateRequest",
                ResourceName = "contracts/requests/update_request.cstemplate.sbn",
                OutputPath = "Core/Contracts/Requests/Update{ModuleName}Request.cs"
            },

            // 12. List Request DTO
            new BffTemplateDefinition
            {
                Name = "ListRequest",
                ResourceName = "contracts/requests/list_request.cstemplate.sbn",
                OutputPath = "Core/Contracts/Requests/List{ModuleNamePlural}Request.cs"
            },

            // 13. Response DTO
            new BffTemplateDefinition
            {
                Name = "ResponseDto",
                ResourceName = "contracts/responses/response_dto.cstemplate.sbn",
                OutputPath = "Core/Contracts/Responses/{ModuleName}Dto.cs"
            },

            // 14. Paginated Response DTO
            new BffTemplateDefinition
            {
                Name = "PageResponse",
                ResourceName = "contracts/responses/page_response.cstemplate.sbn",
                OutputPath = "Core/Contracts/Responses/{ModuleName}PageResponse.cs"
            },

            // 15. Create Validator
            new BffTemplateDefinition
            {
                Name = "CreateValidator",
                ResourceName = "validators/create_validator.cstemplate.sbn",
                OutputPath = "Core/Validators/Create{ModuleName}Validator.cs"
            },

            // 16. Update Validator
            new BffTemplateDefinition
            {
                Name = "UpdateValidator",
                ResourceName = "validators/update_validator.cstemplate.sbn",
                OutputPath = "Core/Validators/Update{ModuleName}Validator.cs"
            },

            // 17. List Validator
            new BffTemplateDefinition
            {
                Name = "ListValidator",
                ResourceName = "validators/list_validator.cstemplate.sbn",
                OutputPath = "Core/Validators/List{ModuleNamePlural}Validator.cs"
            },

            // 18. Mappings
            new BffTemplateDefinition
            {
                Name = "Mappings",
                ResourceName = "mappings/mappings.cstemplate.sbn",
                OutputPath = "Core/Mappings/{ModuleName}Mappings.cs"
            },

            // 19. Chat Tools
            new BffTemplateDefinition
            {
                Name = "ChatTools",
                ResourceName = "chat/chat_tools.cstemplate.sbn",
                OutputPath = "Core/Chat/{ModuleName}ChatTools.cs"
            },

            // 20. Constants
            new BffTemplateDefinition
            {
                Name = "Constants",
                ResourceName = "constants/constants.cstemplate.sbn",
                OutputPath = "Core/Constants/{ModuleName}Constants.cs"
            },

            // 21. README
            new BffTemplateDefinition
            {
                Name = "Readme",
                ResourceName = "readme.sbn",
                OutputPath = "README.md"
            }
        };
    }
}

/// <summary>
/// Definition of a single template file.
/// </summary>
public sealed record BffTemplateDefinition
{
    /// <summary>
    /// Human-readable name of template.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Embedded resource name in assembly.
    /// Format: "template_folder/template_name.ext.sbn"
    /// </summary>
    public required string ResourceName { get; init; }

    /// <summary>
    /// Output file path with placeholders.
    /// Placeholders: {ModuleName}, {ModuleNamePlural}, {ModuleNameKebab}, etc.
    /// </summary>
    public required string OutputPath { get; init; }
}
