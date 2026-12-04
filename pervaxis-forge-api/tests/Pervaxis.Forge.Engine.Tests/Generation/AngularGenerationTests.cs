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
using FluentAssertions;
using Pervaxis.Forge.Engine.Generation;
using Pervaxis.Forge.Engine.Manifest;
using Pervaxis.Forge.Engine.Validation;
using Xunit;

namespace Pervaxis.Forge.Engine.Tests.Generation;

public class AngularGenerationTests
{
    private readonly ManifestValidator validator = new();
    private readonly PrintGenerator generator = new();

    [Fact]
    public async Task GenerateAsync_AngularShell_WithCanvasModules_ReturnsZip()
    {
        var manifest = new ForgeManifest
        {
            Product = "mat",
            VerticalSlug = "matrimony",
            ServiceName = "matr-shell",
            ServiceType = ServiceType.AngularShell,
            ComponentPrefix = "mat",
            CloudProvider = "AWS",
            GenesisModules = [],
            CanvasModules = ["Workspace", "Shell", "Layout", "Navigation", "Auth"],
        };

        var zipBytes = await generator.GenerateAsync(manifest, "AWS");

        using var archive = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        var entries = archive.Entries.Select(e => e.FullName).ToList();
        entries.Should().Contain("package.json");
        entries.Should().Contain("angular.json");
        entries.Should().Contain("apps/matr-shell/src/app/app.config.ts");
        entries.Should().Contain("apps/matr-shell/src/app/app.component.ts");
        entries.Should().Contain("apps/matr-shell/src/app/app.routes.ts");
        entries.Should().Contain("apps/matr-shell/src/app/chat/chat-api.service.ts");
        entries.Should().Contain("apps/matr-shell/src/app/chat/chat-launcher.component.ts");
        entries.Should().Contain("apps/matr-shell/src/app/chat/chat-panel.component.ts");

        using var configStream = new StreamReader(archive.GetEntry("apps/matr-shell/src/app/app.config.ts")!.Open());
        var configContent = await configStream.ReadToEndAsync();
        configContent.Should().Contain("CanvasNavigationModule");
        configContent.Should().Contain("@pervaxis/canvas-navigation");

        using var packageStream = new StreamReader(archive.GetEntry("package.json")!.Open());
        var packageContent = await packageStream.ReadToEndAsync();
        packageContent.Should().Contain("\"deep-chat\": \"2.5.1\"");

        using var launcherStream = new StreamReader(archive.GetEntry("apps/matr-shell/src/app/chat/chat-launcher.component.ts")!.Open());
        var launcherContent = await launcherStream.ReadToEndAsync();
        launcherContent.Should().Contain("@defer (when isOpen())");

        using var componentStream = new StreamReader(archive.GetEntry("apps/matr-shell/src/app/chat/chat-panel.component.ts")!.Open());
        var componentContent = await componentStream.ReadToEndAsync();
        componentContent.Should().Contain("import('deep-chat')");
        componentContent.Should().Contain("sendMessage");
    }

    [Fact]
    public async Task GenerateAsync_AngularMfe_WithCanvasModules_ReturnsZip()
    {
        var manifest = new ForgeManifest
        {
            Product = "mat",
            VerticalSlug = "matrimony",
            ServiceName = "intake-profile",
            ServiceType = ServiceType.AngularMfe,
            ComponentPrefix = "mat",
            CloudProvider = "AWS",
            GenesisModules = [],
            CanvasModules = ["Dashboard", "Notifications"],
        };

        var zipBytes = await generator.GenerateAsync(manifest, "AWS");

        using var archive = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        var entries = archive.Entries.Select(e => e.FullName).ToList();
        entries.Should().Contain("libs/intake-profile/src/lib/routes.ts");
        entries.Should().Contain("libs/intake-profile/src/lib/component.ts");
        entries.Should().Contain("libs/intake-profile/src/index.ts");

        using var componentStream = new StreamReader(archive.GetEntry("libs/intake-profile/src/lib/component.ts")!.Open());
        var componentContent = await componentStream.ReadToEndAsync();
        componentContent.Should().Contain("CanvasDashboardModule");
        componentContent.Should().Contain("@pervaxis/canvas-dashboard");
    }

    [Fact]
    public async Task GenerateAsync_AngularMfeRemote_WithCanvasModules_ReturnsZip()
    {
        var manifest = new ForgeManifest
        {
            Product = "mat",
            VerticalSlug = "matrimony",
            ServiceName = "intake-profile",
            ServiceType = ServiceType.AngularMfeRemote,
            ComponentPrefix = "mat",
            CloudProvider = "AWS",
            CanvasModules = ["Dashboard"],
        };

        var zipBytes = await generator.GenerateAsync(manifest, "AWS");

        using var archive = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        archive.Entries.Select(e => e.FullName).Should().Contain("libs/intake-profile/src/lib/component.ts");
    }

    [Fact]
    public async Task GenerateAsync_Monolithic_ReturnsZip()
    {
        var manifest = new ForgeManifest
        {
            Product = "clarivolt",
            VerticalSlug = "clarivolt",
            ServiceName = "claims-web",
            ServiceType = ServiceType.Monolithic,
        AngularAuth = TestTenancy.AngularAuth,
            ComponentPrefix = "clv",
            CloudProvider = "AWS",
            UiTargets = ["web", "mobile"],
        };

        var zipBytes = await generator.GenerateAsync(manifest, "AWS");

        using var archive = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        var entries = archive.Entries.Select(e => e.FullName).ToList();
        entries.Should().Contain("manifest.json");
        Assert.DoesNotContain(entries, path => path.Contains("/platform/chat/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task GenerateAsync_MonolithicWebIncludesAuthenticatedPervaxisChat()
    {
        var manifest = new ForgeManifest
        {
            Product = "clarivolt",
            VerticalSlug = "clarivolt",
            ServiceName = "claims-web",
            ServiceType = ServiceType.Monolithic,
            AngularAuth = TestTenancy.AngularAuth,
            ComponentPrefix = "clv",
            CloudProvider = "AWS",
            UiTargets = ["web"],
        };

        using var archive = new ZipArchive(new MemoryStream(await generator.GenerateAsync(manifest, "AWS")));
        var entries = archive.Entries.Select(entry => entry.FullName).ToList();
        Assert.Contains("apps/claims-web/src/app/platform/chat/chat-api.service.ts", entries);
        Assert.Contains("apps/claims-web/src/app/platform/chat/chat-launcher.component.ts", entries);
        Assert.Contains("apps/claims-web/src/app/platform/chat/chat-panel.component.ts", entries);
        Assert.Contains("apps/claims-web/src/app/platform/chat/chat-launcher.component.spec.ts", entries);
        Assert.Contains("apps/claims-web/src/app/platform/chat/chat-panel.component.spec.ts", entries);

        using var packageReader = new StreamReader(archive.GetEntry("package.json")!.Open());
        var packageJson = await packageReader.ReadToEndAsync();
        Assert.Contains("\"deep-chat\": \"2.5.1\"", packageJson, StringComparison.Ordinal);

        using var developmentEnvironmentReader = new StreamReader(archive.GetEntry("apps/claims-web/src/environments/environment.ts")!.Open());
        var developmentEnvironment = await developmentEnvironmentReader.ReadToEndAsync();
        Assert.Contains("chatPreview: false", developmentEnvironment, StringComparison.Ordinal);

        using var productionEnvironmentReader = new StreamReader(archive.GetEntry("apps/claims-web/src/environments/environment.prod.ts")!.Open());
        var productionEnvironment = await productionEnvironmentReader.ReadToEndAsync();
        Assert.Contains("chatPreview: false", productionEnvironment, StringComparison.Ordinal);

        using var shellReader = new StreamReader(archive.GetEntry("apps/claims-web/src/app/platform/shell/app.component.html")!.Open());
        var shell = await shellReader.ReadToEndAsync();
        Assert.Contains("@if (auth.isAuthenticated())", shell, StringComparison.Ordinal);
        Assert.Contains("<clv-chat-launcher />", shell, StringComparison.Ordinal);

        using var launcherReader = new StreamReader(archive.GetEntry("apps/claims-web/src/app/platform/chat/chat-launcher.component.ts")!.Open());
        var chatLauncher = await launcherReader.ReadToEndAsync();
        Assert.Contains("width: 3.75rem", chatLauncher, StringComparison.Ordinal);
        Assert.Contains("height: 3.75rem", chatLauncher, StringComparison.Ordinal);
        Assert.Contains("width: min(26.25rem", chatLauncher, StringComparison.Ordinal);
        Assert.Contains("height: min(40rem", chatLauncher, StringComparison.Ordinal);
        Assert.Contains("toggleMaximize()", chatLauncher, StringComparison.Ordinal);

        using var chatReader = new StreamReader(archive.GetEntry("apps/claims-web/src/app/platform/chat/chat-api.service.ts")!.Open());
        var chatService = await chatReader.ReadToEndAsync();
        Assert.Contains("isApiRequest", chatService, StringComparison.Ordinal);
        Assert.Contains("getAccessToken()", chatService, StringComparison.Ordinal);

        using var panelReader = new StreamReader(archive.GetEntry("apps/claims-web/src/app/platform/chat/chat-panel.component.ts")!.Open());
        var chatPanel = await panelReader.ReadToEndAsync();
        Assert.Contains("This is a local visual preview.", chatPanel, StringComparison.Ordinal);
        Assert.Contains("Your message was not sent to a backend.", chatPanel, StringComparison.Ordinal);
        Assert.Contains("[textContent]=\"previewMode ? 'LOCAL PREVIEW' : 'BETA'\"", chatPanel, StringComparison.Ordinal);
        Assert.Contains("chat-panel--maximized", chatPanel, StringComparison.Ordinal);
        Assert.Contains("minimize.emit()", chatPanel, StringComparison.Ordinal);
        Assert.Contains("maximize.emit()", chatPanel, StringComparison.Ordinal);
        Assert.Contains("disabled title=\"New conversation coming soon\"", chatPanel, StringComparison.Ordinal);
        Assert.Contains("Voice input coming soon", chatPanel, StringComparison.Ordinal);
        Assert.Contains("Responses are AI-generated", chatPanel, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GenerateAsync_MonolithicCombinedTargetsDoNotIncludeWebChat()
    {
        var manifest = new ForgeManifest
        {
            Product = "clarivolt",
            VerticalSlug = "clarivolt",
            ServiceName = "claims-mobile",
            ServiceType = ServiceType.Monolithic,
            AngularAuth = TestTenancy.AngularAuth,
            ComponentPrefix = "clv",
            CloudProvider = "AWS",
            UiTargets = ["web", "mobile"],
        };

        using var archive = new ZipArchive(new MemoryStream(await generator.GenerateAsync(manifest, "AWS")));
        var entries = archive.Entries.Select(entry => entry.FullName).ToList();
        Assert.DoesNotContain(entries, path => path.Contains("/platform/chat/", StringComparison.Ordinal));

        using var packageReader = new StreamReader(archive.GetEntry("package.json")!.Open());
        var packageJson = await packageReader.ReadToEndAsync();
        Assert.DoesNotContain("deep-chat", packageJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task GenerateAsync_Ionic_ReturnsZip()
    {
        var manifest = new ForgeManifest
        {
            Product = "clarivolt",
            VerticalSlug = "clarivolt",
            ServiceName = "claims-mobile",
            ServiceType = ServiceType.Ionic,
            ComponentPrefix = "clv",
            CloudProvider = "AWS",
            UiTargets = ["mobile"],
        };

        var zipBytes = await generator.GenerateAsync(manifest, "AWS");

        using var archive = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read);
        var entries = archive.Entries.Select(e => e.FullName).ToList();
        entries.Should().Contain("manifest.json");
        entries.Should().Contain("src/app/features/chat/chat-api.service.ts");
        entries.Should().Contain("src/app/features/chat/chat-page.component.ts");

        using var packageStream = new StreamReader(archive.GetEntry("package.json")!.Open());
        var packageContent = await packageStream.ReadToEndAsync();
        packageContent.Should().NotContain("deep-chat");

        using var chatPageStream = new StreamReader(archive.GetEntry("src/app/features/chat/chat-page.component.ts")!.Open());
        var chatPageContent = await chatPageStream.ReadToEndAsync();
        chatPageContent.Should().Contain("<ion-textarea");
        chatPageContent.Should().NotContain("<deep-chat");

        using var appTsConfigStream = new StreamReader(archive.GetEntry("tsconfig.app.json")!.Open());
        var appTsConfigContent = await appTsConfigStream.ReadToEndAsync();
        appTsConfigContent.Should().Contain("\"exclude\": [\"src/**/*.spec.ts\"]");
    }

    [Fact]
    public void Validate_RejectsAngularShellNotEndingWithShell()
    {
        var manifest = new ForgeManifest
        {
            Product = "clarivolt",
            VerticalSlug = "clarivolt",
            ServiceName = "claims-overview",
            ServiceType = ServiceType.AngularShell,
            ComponentPrefix = "CLV",
            CloudProvider = "AWS",
            GenesisModules = [],
        };

        var result = validator.Validate(manifest);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.Contains("Angular Shell") && error.Contains("-shell"));
    }

    [Fact]
    public void Validate_AcceptsValidAngularShellNameEndingWithShell()
    {
        var manifest = new ForgeManifest
        {
            Product = "clarivolt",
            VerticalSlug = "clarivolt",
            ServiceName = "claims-shell",
            ServiceType = ServiceType.AngularShell,
            ComponentPrefix = "CLV",
            CloudProvider = "AWS",
            GenesisModules = [],
        };

        var result = validator.Validate(manifest);

        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_RejectsAngularMfeNameEndingWithShell()
    {
        var manifest = new ForgeManifest
        {
            Product = "clarivolt",
            VerticalSlug = "clarivolt",
            ServiceName = "claims-shell",
            ServiceType = ServiceType.AngularMfe,
            ComponentPrefix = "CLV",
            CloudProvider = "AWS",
            GenesisModules = [],
        };

        var result = validator.Validate(manifest);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.Contains("Angular MFE") && error.Contains("-shell"));
    }

    [Fact]
    public void Validate_AcceptsValidAngularMfeNameWithoutShellOrServiceSuffix()
    {
        var manifest = new ForgeManifest
        {
            Product = "clarivolt",
            VerticalSlug = "clarivolt",
            ServiceName = "claims-overview",
            ServiceType = ServiceType.AngularMfe,
            ComponentPrefix = "CLV",
            CloudProvider = "AWS",
            GenesisModules = [],
        };

        var result = validator.Validate(manifest);

        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_AcceptsMonolithicWithWebAndMobileTargets()
    {
        var manifest = new ForgeManifest
        {
            Product = "clarivolt",
            VerticalSlug = "clarivolt",
            ServiceName = "claims-web",
            ServiceType = ServiceType.Monolithic,
        AngularAuth = TestTenancy.AngularAuth,
            ComponentPrefix = "CLV",
            CloudProvider = "AWS",
            UiTargets = ["web", "mobile"],
        };

        var result = validator.Validate(manifest);

        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_AcceptsMonolithicWithWebOnlyTarget()
    {
        var manifest = new ForgeManifest
        {
            Product = "clarivolt",
            VerticalSlug = "clarivolt",
            ServiceName = "claims-web",
            ServiceType = ServiceType.Monolithic,
        AngularAuth = TestTenancy.AngularAuth,
            ComponentPrefix = "CLV",
            CloudProvider = "AWS",
            UiTargets = ["web"],
        };

        var result = validator.Validate(manifest);

        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_RejectsAngularShellWithUiTargets()
    {
        var manifest = new ForgeManifest
        {
            Product = "clarivolt",
            VerticalSlug = "clarivolt",
            ServiceName = "claims-shell",
            ServiceType = ServiceType.AngularShell,
            ComponentPrefix = "CLV",
            CloudProvider = "AWS",
            UiTargets = ["web"],
        };

        var result = validator.Validate(manifest);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.Contains("must not include uiTargets"));
    }

    [Fact]
    public void Validate_RejectsIonicWithoutMobileTarget()
    {
        var manifest = new ForgeManifest
        {
            Product = "clarivolt",
            VerticalSlug = "clarivolt",
            ServiceName = "claims-mobile",
            ServiceType = ServiceType.Ionic,
            ComponentPrefix = "CLV",
            CloudProvider = "AWS",
            UiTargets = ["web"],
        };

        var result = validator.Validate(manifest);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(error => error.Contains("Ionic requests must use uiTargets"));
    }
}
