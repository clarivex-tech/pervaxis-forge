// Copyright Clarivex Technologies - All Rights Reserved.
// Licensed under the Proprietary License v1.0
// See LICENSE file at root of repository for license information.

using System.Reflection;
using System.Text;
using Scriban;
using Scriban.Runtime;

namespace Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates;

/// <summary>
/// Scriban template engine for rendering module generation templates.
/// Handles escaping of Angular and GitHub Actions syntax to avoid conflicts with Scriban delimiters.
/// </summary>
public sealed class ScribanTemplateEngine
{
    private const string ResourcePrefix = "Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates.";

    // Placeholders for Scriban escape sequences
    private const string GitHubExprPlaceholder = " __GH_EXPR__ ";
    private const string AngularExprPlaceholder = " __NG_EXPR__ ";
    private const string AngularIfPlaceholder = " __NG_IF__ ";
    private const string AngularForPlaceholder = " __NG_FOR__ ";
    private const string AngularSwitchPlaceholder = " __NG_SWITCH__ ";
    private const string AngularOptionalChainPlaceholder = " __NG_OPTCHAIN__ ";
    private const string AngularNonNullPlaceholder = " __NG_NONNULL__ ";
    private const string AngularInterpOpenPlaceholder = "__NG_OPEN__";
    private const string AngularInterpClosePlaceholder = "__NG_CLOSE__";
    // Only these names are bound from the model; any other {{ ... }} is Angular interpolation and must pass through.
    private static readonly System.Text.RegularExpressions.Regex AngularInterpolation = new(
        @"\{\{(?!\s*(?:module_name\w*|f\.\w+|v|namespace|table_name|timestamp|page_size|api_version|description|vertical)\b)(?<expr>.*?)\}\}",
        System.Text.RegularExpressions.RegexOptions.Compiled | System.Text.RegularExpressions.RegexOptions.Singleline);

    /// <summary>
    /// Render a Scriban template with the given model.
    /// </summary>
    /// <param name="templateText">Raw template text with Scriban syntax.</param>
    /// <param name="model">Model object for template binding.</param>
    /// <returns>Rendered template output.</returns>
    /// <exception cref="ScriptRuntimeException">If template rendering fails.</exception>
    public string Render(string templateText, object model)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(templateText, nameof(templateText));
        ArgumentNullException.ThrowIfNull(model, nameof(model));

        // Step 1: Escape Angular and GitHub syntax before parsing
        var escaped = EscapeAngularAndGithubSyntax(templateText);

        // Step 2: Parse and render with Scriban
        var template = Template.ParseLiquid(escaped);
        var result = template.Render(model);

        // Step 3: Restore Angular and GitHub syntax
        var restored = RestoreAngularAndGithubSyntax(result);

        return restored;
    }

    /// <summary>
    /// Render a Scriban template from an embedded resource.
    /// </summary>
    /// <param name="resourceName">Embedded resource name (e.g., "Templates.rest_api.module.cstemplate.sbn").</param>
    /// <param name="assembly">Assembly containing the resource (default: this assembly).</param>
    /// <param name="model">Model object for template binding.</param>
    /// <returns>Rendered template output.</returns>
    /// <exception cref="FileNotFoundException">If resource not found.</exception>
    public string RenderFromResource(string resourceName, object model, Assembly? assembly = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resourceName, nameof(resourceName));
        ArgumentNullException.ThrowIfNull(model, nameof(model));

        assembly ??= typeof(ScribanTemplateEngine).Assembly;

        // Load template from embedded resource
        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new FileNotFoundException($"Template resource not found: {resourceName}");

        using var reader = new StreamReader(stream, Encoding.UTF8);
        var templateText = reader.ReadToEnd();

        return Render(templateText, model);
    }

    /// <summary>
    /// Render an embedded template identified by its folder and file name (for example "Models", "{{ module_name }}.cstemplate.sbn").
    /// </summary>
    public string RenderTemplate(string folder, string fileName, object model)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        return RenderFromResource($"{ResourcePrefix}{folder}.{fileName}", model);
    }
    /// <summary>
    /// Get list of all embedded template resources matching pattern.
    /// </summary>
    public IEnumerable<string> GetAvailableTemplates(string pattern = "")
    {
        var assembly = typeof(ScribanTemplateEngine).Assembly;
        var allResources = assembly.GetManifestResourceNames();

        return allResources
            .Where(r => r.StartsWith("Pervaxis.Forge.Api.Domains.ModuleGenerator.Core.Templates", StringComparison.OrdinalIgnoreCase))
            .Where(r => string.IsNullOrEmpty(pattern) || r.Contains(pattern, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Escape Angular template syntax (@if, @for, etc.) and GitHub Actions syntax (${{ }})
    /// to prevent conflicts with Scriban delimiters {{ }}.
    /// </summary>
    private static string EscapeAngularAndGithubSyntax(string text)
    {
        var protectedText = text
            .Replace("${{", GitHubExprPlaceholder)
            .Replace("{{ '", AngularExprPlaceholder)
            .Replace("@if ", AngularIfPlaceholder)
            .Replace("@for ", AngularForPlaceholder)
            .Replace("@switch ", AngularSwitchPlaceholder)
            .Replace("?.", AngularOptionalChainPlaceholder)
            .Replace(")!", AngularNonNullPlaceholder);
        return AngularInterpolation.Replace(protectedText, m => AngularInterpOpenPlaceholder + m.Groups["expr"].Value + AngularInterpClosePlaceholder);
    }

    /// <summary>
    /// Restore Angular and GitHub syntax after Scriban rendering.
    /// </summary>
    private static string RestoreAngularAndGithubSyntax(string text)
    {
        return text
            .Replace(GitHubExprPlaceholder, "${{")
            .Replace(AngularExprPlaceholder, "{{ '")
            .Replace(AngularIfPlaceholder, "@if ")
            .Replace(AngularForPlaceholder, "@for ")
            .Replace(AngularSwitchPlaceholder, "@switch ")
            .Replace(AngularOptionalChainPlaceholder, "?.")
            .Replace(AngularNonNullPlaceholder, ")!")
            .Replace(AngularInterpOpenPlaceholder, "{{")
            .Replace(AngularInterpClosePlaceholder, "}}");
    }
}
