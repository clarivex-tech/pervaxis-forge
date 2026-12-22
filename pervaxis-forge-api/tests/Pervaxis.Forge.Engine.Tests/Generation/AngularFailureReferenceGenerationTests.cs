/*
 ************************************************************************
 * Copyright (C) 2026 Clarivex Technologies Private Limited
 * All Rights Reserved.
 *
 * NOTICE: All intellectual and technical concepts contained
 * herein are proprietary to Clarivex Technologies Private Limited
 * and may be covered by Indian and Foreign Patents,
 * patents in process, and are protected by trade secret or
 * copyright law. Dissemination of this information or reproduction
 * of this material is strictly forbidden unless prior written
 * permission is obtained from Clarivex Technologies Private Limited.
 *
 * Product:   Pervaxis Platform
 * Website:   https://clarivex.tech
 ************************************************************************
 */
using System.IO.Compression;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Xunit;
namespace Pervaxis.Forge.Engine.Tests.Generation;
/// <summary>
/// Error messages carry the request's correlation ID, the key to the BFF logs in CloudWatch (#422). Verified at
/// runtime in a generated print (its Karma tests, lint and production build); this checks the generated wiring.
/// </summary>
public sealed class AngularFailureReferenceGenerationTests
{
    [Fact]
    public async Task Monolith_shows_the_correlation_id_in_error_messages()
    {
        var manifest = new ForgeManifest
        {
            Product = "loans", VerticalSlug = "lending", ServiceName = "lending-ui", ComponentPrefix = "len",
            ServiceType = ServiceType.Monolithic, CloudProvider = "AWS", UiTargets = ["web"], AngularAuth = TestTenancy.AngularAuth,
        };
        using var zip = new ZipArchive(new MemoryStream(await new PrintGenerator().GenerateAsync(manifest, "AWS")));
        string Read(string suffix)
        {
            var entry = Assert.Single(zip.Entries, e => ("/" + e.FullName).EndsWith(suffix, StringComparison.Ordinal));
            using var reader = new StreamReader(entry.Open());
            return reader.ReadToEnd();
        }

        var helper = Read("/platform/core/http/failure-reference.ts");
        Assert.Contains("export function withFailureReference", helper);
        Assert.DoesNotContain("{{", helper);
        Assert.Contains("describe('failureReference'", Read("/platform/core/http/failure-reference.spec.ts"));
        var interceptor = Read("/platform/core/interceptors/error.interceptor.ts");
        Assert.Contains("throwError(() => withCorrelationHeader(error, diagnostics.correlationId))", interceptor);
        Assert.Contains("withFailureReference(", Read("/platform/features/administration/administration.component.ts"));
        Assert.Contains("withFailureReference(", Read("/platform/features/roles/roles.component.ts"));
        var tasks = Read("/domains/workspace/tasks/state/workspace-task.state.ts");
        Assert.Contains("withReference(message, error)", tasks);
        // Domains import only the UI contracts, never platform internals.
        Assert.DoesNotContain("platform/core/http", tasks);
        Assert.Contains("`${message} Reference: ${id}`", tasks);
    }
}
