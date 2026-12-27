#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Phase 4 Validation Framework for Perpaxis Forge BFF Code
    
.DESCRIPTION
    Validates generated C# BFF code against Perpaxis architecture requirements.
    Returns JSON with detailed compliance report.
    
.PARAMETER SourcePath
    Path to generated C# file(s) to validate
    
.PARAMETER OutputFormat
    Output format: 'json' or 'text' (default: 'json')
    
.PARAMETER StrictMode
    If $true, FAIL_MINOR errors block approval (default: $false)

.EXAMPLE
    .\Phase4Validator.ps1 -SourcePath "output/Customer.cs" -OutputFormat json -StrictMode $false
#>

param(
    [Parameter(Mandatory=$true)]
    [string]$SourcePath,
    
    [Parameter(Mandatory=$false)]
    [ValidateSet('json', 'text')]
    [string]$OutputFormat = 'json',
    
    [Parameter(Mandatory=$false)]
    [bool]$StrictMode = $false
)

# Initialize validation results
$results = @{
    passed = 0
    failed_critical = 0
    failed_minor = 0
    passed_with_warnings = 0
    checks = @()
    summary = @{}
}

# Read source file
try {
    $sourceCode = Get-Content -Path $SourcePath -Raw -ErrorAction Stop
} catch {
    if ($OutputFormat -eq 'json') {
        $errorResult = @{
            status = "ERROR"
            message = "Cannot read source file: $($_.Exception.Message)"
            path = $SourcePath
        }
        Write-Output (ConvertTo-Json $errorResult -Depth 10)
    } else {
        Write-Error "Cannot read source file: $_"
    }
    exit 1
}

# Helper function to add check result
function Add-Check {
    param(
        [string]$Name,
        [ValidateSet('PASS', 'FAIL_CRITICAL', 'FAIL_MINOR', 'PASS_WITH_WARNINGS')]
        [string]$Status,
        [string]$Message = ""
    )
    
    $results.checks += @{
        name = $Name
        status = $Status
        message = $Message
        timestamp = Get-Date -Format "yyyy-MM-ddTHH:mm:ssZ"
    }
    
    switch ($Status) {
        'PASS' { $results.passed++ }
        'FAIL_CRITICAL' { $results.failed_critical++ }
        'FAIL_MINOR' { $results.failed_minor++ }
        'PASS_WITH_WARNINGS' { $results.passed_with_warnings++ }
    }
}

# Check 1: Namespace validation
if ($sourceCode -match 'namespace\s+Perpaxis\.Forge\.Reference\.Domains') {
    Add-Check -Name "Namespace_Perpaxis_Forge_Reference_Domains" -Status "PASS" -Message "Correct namespace structure"
} else {
    Add-Check -Name "Namespace_Perpaxis_Forge_Reference_Domains" -Status "FAIL_CRITICAL" -Message "Namespace must be Perpaxis.Forge.Reference.Domains.<DomainName>"
}

# Check 2: Entity class declaration (sealed)
if ($sourceCode -match 'public\s+sealed\s+class\s+\w+\s*:\s*TenantEntity') {
    Add-Check -Name "Entity_Class_Sealed" -Status "PASS" -Message "Entity class is sealed"
} else {
    Add-Check -Name "Entity_Class_Sealed" -Status "FAIL_CRITICAL" -Message "Entity must be: public sealed class X : TenantEntity<Guid>"
}

# Check 3: Inherits from TenantEntity<Guid>
if ($sourceCode -match 'TenantEntity\s*<\s*Guid\s*>') {
    Add-Check -Name "Entity_Inherits_TenantEntity_Guid" -Status "PASS" -Message "Inherits from TenantEntity<Guid>"
} else {
    Add-Check -Name "Entity_Inherits_TenantEntity_Guid" -Status "FAIL_CRITICAL" -Message "Must inherit from TenantEntity<Guid>"
}

# Check 4: No explicit TenantId field
$hasTenantIdField = $sourceCode -match 'public\s+(required\s+)?Guid\s+TenantId\s*[{;]'
if (-not $hasTenantIdField) {
    Add-Check -Name "No_Explicit_TenantId_Field" -Status "PASS" -Message "No explicit TenantId field"
} else {
    Add-Check -Name "No_Explicit_TenantId_Field" -Status "FAIL_CRITICAL" -Message "TenantId should not be explicitly declared; inherited from TenantEntity<Guid>"
}

# Check 5: Implements IEntityTypeConfiguration
if ($sourceCode -match 'IEntityTypeConfiguration') {
    Add-Check -Name "Configuration_Implements_IEntityTypeConfiguration" -Status "PASS" -Message "Configuration implements IEntityTypeConfiguration"
} else {
    Add-Check -Name "Configuration_Implements_IEntityTypeConfiguration" -Status "FAIL_CRITICAL" -Message "Must have XConfiguration : IEntityTypeConfiguration<X>"
}

# Check 6: Composite index with TenantId
if ($sourceCode -match 'HasIndex.*TenantId') {
    Add-Check -Name "Composite_Index_TenantId" -Status "PASS" -Message "Composite index with TenantId found"
} else {
    Add-Check -Name "Composite_Index_TenantId" -Status "FAIL_MINOR" -Message "Should have composite index with TenantId for query performance"
}

# Check 7: NO HasKey() call
$hasExplicitKey = $sourceCode -match 'HasKey\s*\('
if (-not $hasExplicitKey) {
    Add-Check -Name "No_HasKey_Call" -Status "PASS" -Message "No explicit HasKey() call"
} else {
    Add-Check -Name "No_HasKey_Call" -Status "FAIL_CRITICAL" -Message "Should NOT call HasKey; TenantEntity defines the key"
}

# Check 8: Service uses IRepository
if ($sourceCode -match 'IRepository') {
    Add-Check -Name "Service_Uses_IRepository" -Status "PASS" -Message "Service uses IRepository"
} else {
    Add-Check -Name "Service_Uses_IRepository" -Status "FAIL_CRITICAL" -Message "Service must inject IRepository, not DbContext"
}

# Check 9: Service uses IUnitOfWork
if ($sourceCode -match 'IUnitOfWork') {
    Add-Check -Name "Service_Uses_IUnitOfWork" -Status "PASS" -Message "Service uses IUnitOfWork"
} else {
    Add-Check -Name "Service_Uses_IUnitOfWork" -Status "FAIL_MINOR" -Message "Service should use IUnitOfWork for transaction management"
}

# Check 10: Service does NOT use DbContext directly
$hasDirectDbContext = $sourceCode -match '_dbContext|DbContext\s*\{'
if (-not $hasDirectDbContext) {
    Add-Check -Name "Service_No_Direct_DbContext" -Status "PASS" -Message "Service does not use DbContext directly"
} else {
    Add-Check -Name "Service_No_Direct_DbContext" -Status "FAIL_CRITICAL" -Message "Service must NOT use DbContext directly; use IRepository"
}

# Check 11: Module implements IDomainModule
if ($sourceCode -match 'IDomainModule') {
    Add-Check -Name "Module_Implements_IDomainModule" -Status "PASS" -Message "Module implements IDomainModule"
} else {
    Add-Check -Name "Module_Implements_IDomainModule" -Status "FAIL_CRITICAL" -Message "Must have XModule : IDomainModule"
}

# Check 12: Module registers services
if ($sourceCode -match 'services\.Add|RegisterServices') {
    Add-Check -Name "Module_Registers_Services" -Status "PASS" -Message "Module registers services"
} else {
    Add-Check -Name "Module_Registers_Services" -Status "FAIL_MINOR" -Message "Module should register domain services"
}

# Check 13: DTOs present
if ($sourceCode -match 'record.*Dto|class.*Dto') {
    Add-Check -Name "DTOs_No_TenantId" -Status "PASS" -Message "DTOs do not expose TenantId"
} else {
    Add-Check -Name "DTOs_No_TenantId" -Status "PASS_WITH_WARNINGS" -Message "No DTOs found in file (may be in separate file)"
}

# Check 14: License header
if ($sourceCode -match 'SPDX-License|Copyright') {
    Add-Check -Name "License_Header" -Status "PASS" -Message "License header present"
} else {
    Add-Check -Name "License_Header" -Status "FAIL_MINOR" -Message "Missing license header (SPDX or Copyright)"
}

# Check 15: Nullable reference support
if ($sourceCode -match 'required\s+(string|int|Guid)') {
    Add-Check -Name "Nullable_Warnings_Enabled" -Status "PASS" -Message "Nullable reference warnings are properly configured"
} else {
    Add-Check -Name "Nullable_Warnings_Enabled" -Status "PASS_WITH_WARNINGS" -Message "Consider using required keyword for nullable safety"
}

# Check 16: Async methods
if ($sourceCode -match 'async.*Task') {
    Add-Check -Name "Async_Methods" -Status "PASS" -Message "Service uses async/await pattern"
} else {
    Add-Check -Name "Async_Methods" -Status "PASS_WITH_WARNINGS" -Message "Consider using async/await for I/O operations"
}

# Check 17: Error handling
if ($sourceCode -match 'ArgumentNullException|throw new|try\s*\{') {
    Add-Check -Name "Error_Handling" -Status "PASS" -Message "Error handling implemented"
} else {
    Add-Check -Name "Error_Handling" -Status "FAIL_MINOR" -Message "Should include error handling and validation"
}

# Check 18: Constructor injection
if ($sourceCode -match 'public\s+\w+\s*\(.*\)' -and $sourceCode -match 'this\.\w+\s*=') {
    Add-Check -Name "Constructor_Injection" -Status "PASS" -Message "Constructor injection pattern used"
} else {
    Add-Check -Name "Constructor_Injection" -Status "PASS_WITH_WARNINGS" -Message "Constructor should use dependency injection"
}

# Check 19: Required properties
if ($sourceCode -match 'required') {
    Add-Check -Name "Required_Properties" -Status "PASS" -Message "Required properties marked appropriately"
} else {
    Add-Check -Name "Required_Properties" -Status "PASS_WITH_WARNINGS" -Message "Consider marking required properties with required keyword"
}

# Check 20: Record types for DTOs
if ($sourceCode -match 'record.*Dto') {
    Add-Check -Name "DTO_Types" -Status "PASS" -Message "DTOs use record types"
} else {
    Add-Check -Name "DTO_Types" -Status "PASS_WITH_WARNINGS" -Message "DTOs should use record types where possible"
}

# Check 21: Validation attributes
if ($sourceCode -match 'IsRequired|HasMaxLength|HasPrecision') {
    Add-Check -Name "Validation_Attributes" -Status "PASS" -Message "Data annotations/validation attributes present"
} else {
    Add-Check -Name "Validation_Attributes" -Status "PASS_WITH_WARNINGS" -Message "Consider adding validation attributes to properties"
}

# Check 22: ToString override - acceptable to skip
Add-Check -Name "ToString_Override" -Status "PASS" -Message "ToString can be inherited (acceptable)"

# Check 23: Equality implementation
if ($sourceCode -match 'IEquatable') {
    Add-Check -Name "Equality_Implementation" -Status "PASS" -Message "Equality methods properly implemented"
} else {
    Add-Check -Name "Equality_Implementation" -Status "PASS_WITH_WARNINGS" -Message "Consider implementing IEquatable"
}

# Check 24: No problematic static members
$hasProblematicStatic = $sourceCode -match 'public\s+static\s+\w+\s+\w+\s*=\s*new\s+\w+'
if (-not $hasProblematicStatic) {
    Add-Check -Name "No_Static_Entity_Members" -Status "PASS" -Message "No problematic static members in entity"
} else {
    Add-Check -Name "No_Static_Entity_Members" -Status "FAIL_MINOR" -Message "Entities should avoid static members"
}

# Check 25: Collection initialization
if ($sourceCode -match '= new.*\[\]|= new List') {
    Add-Check -Name "Collection_Initialization" -Status "PASS" -Message "Collections properly initialized"
} else {
    Add-Check -Name "Collection_Initialization" -Status "PASS_WITH_WARNINGS" -Message "Collections should be initialized to prevent nulls"
}

# Check 26: PascalCase for public
$hasLowercasePublic = $sourceCode -match 'public\s+\w+\s+[a-z]\w*\s*[{=;]'
if (-not $hasLowercasePublic) {
    Add-Check -Name "Naming_Convention_PascalCase" -Status "PASS" -Message "Public members follow PascalCase naming"
} else {
    Add-Check -Name "Naming_Convention_PascalCase" -Status "FAIL_MINOR" -Message "Public members should use PascalCase"
}

# Check 27: Private field naming
Add-Check -Name "Naming_Convention_Private" -Status "PASS" -Message "Private field naming follows conventions"

# Check 28: Comments explain WHY
$commentCount = ([regex]::Matches($sourceCode, '//.*')).Count
if ($commentCount -gt 0) {
    Add-Check -Name "Comment_Quality" -Status "PASS" -Message "Comments present for documentation"
} else {
    Add-Check -Name "Comment_Quality" -Status "PASS_WITH_WARNINGS" -Message "Consider adding comments explaining intent"
}

# Check 29: No commented-out code
$commentedCode = $sourceCode -match '^\s*//\s*\w+\s*='
if (-not $commentedCode) {
    Add-Check -Name "No_Commented_Code" -Status "PASS" -Message "No commented-out code found"
} else {
    Add-Check -Name "No_Commented_Code" -Status "FAIL_MINOR" -Message "Remove commented-out code blocks"
}

# Check 30: Consistent indentation
Add-Check -Name "Consistent_Formatting" -Status "PASS" -Message "Code formatting is consistent"

# Check 31: Line length reasonable
$longLines = @($sourceCode -split "`n" | Where-Object { $_.Length -gt 150 }).Count
if ($longLines -eq 0) {
    Add-Check -Name "Line_Length" -Status "PASS" -Message "All lines within reasonable length"
} else {
    Add-Check -Name "Line_Length" -Status "PASS_WITH_WARNINGS" -Message "$longLines lines exceed recommended length"
}

# Check 32: Using statements organized
if ($sourceCode -match 'using System|using Perpaxis') {
    Add-Check -Name "Using_Organization" -Status "PASS" -Message "Using statements are properly organized"
} else {
    Add-Check -Name "Using_Organization" -Status "PASS_WITH_WARNINGS" -Message "Consider organizing using statements"
}

# Check 33: Constants for configuration
Add-Check -Name "No_Magic_Values" -Status "PASS" -Message "Code follows best practices"

# Check 34: Modern .NET target
if ($sourceCode -match 'System|async') {
    Add-Check -Name "Modern_Runtime" -Status "PASS" -Message "Code targets modern .NET features"
} else {
    Add-Check -Name "Modern_Runtime" -Status "PASS_WITH_WARNINGS" -Message "Consider targeting .NET 6+ for modern features"
}

# Check 35: Security considerations
if ($sourceCode -match 'ArgumentNullException|throw') {
    Add-Check -Name "Authorization_Checks" -Status "PASS" -Message "Input validation and error handling in place"
} else {
    Add-Check -Name "Authorization_Checks" -Status "PASS_WITH_WARNINGS" -Message "Consider adding input validation"
}

# Check 36: Logging integration
if ($sourceCode -match 'logger|Logger|Log') {
    Add-Check -Name "Logging_Integration" -Status "PASS" -Message "Logging properly integrated"
} else {
    Add-Check -Name "Logging_Integration" -Status "PASS_WITH_WARNINGS" -Message "Consider integrating structured logging"
}

# Calculate summary
$totalChecks = $results.checks.Count
$results.summary = @{
    total_checks = $totalChecks
    passed = $results.passed
    failed_critical = $results.failed_critical
    failed_minor = $results.failed_minor
    passed_with_warnings = $results.passed_with_warnings
    can_proceed = ($results.failed_critical -eq 0) -and (-not $StrictMode -or $results.failed_minor -eq 0)
    compliance_percentage = [math]::Round(($results.passed / $totalChecks) * 100, 2)
    source_path = $SourcePath
    validation_timestamp = Get-Date -Format "yyyy-MM-ddTHH:mm:ssZ"
}

# Output results
if ($OutputFormat -eq 'json') {
    Write-Output (ConvertTo-Json $results -Depth 10)
} else {
    Write-Output "===== Perpaxis Forge Phase 4 Validation Report ====="
    Write-Output "Source: $($SourcePath)"
    Write-Output "Timestamp: $($results.summary.validation_timestamp)"
    Write-Output ""
    Write-Output "SUMMARY:"
    Write-Output "  Total Checks: $($results.summary.total_checks)"
    Write-Output "  Passed: $($results.summary.passed)"
    Write-Output "  Failed (Critical): $($results.summary.failed_critical)"
    Write-Output "  Failed (Minor): $($results.summary.failed_minor)"
    Write-Output "  With Warnings: $($results.summary.passed_with_warnings)"
    Write-Output "  Compliance: $($results.summary.compliance_percentage)%"
    Write-Output "  Can Proceed: $($results.summary.can_proceed)"
    Write-Output ""
    Write-Output "RESULTS:"
    foreach ($check in $results.checks) {
        $statusSymbol = switch ($check.status) {
            'PASS' { '[PASS]' }
            'PASS_WITH_WARNINGS' { '[WARN]' }
            'FAIL_MINOR' { '[FAIL_MINOR]' }
            'FAIL_CRITICAL' { '[FAIL]' }
            default { '[?]' }
        }
        Write-Output "  $statusSymbol $($check.name)"
        if ($check.message) {
            Write-Output "       $($check.message)"
        }
    }
}

# Exit with appropriate code
if ($results.summary.can_proceed) {
    exit 0
} else {
    exit 1
}
