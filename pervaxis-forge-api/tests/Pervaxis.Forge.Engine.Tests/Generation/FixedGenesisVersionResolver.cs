using Pervaxis.Forge.Engine.NuGet;

namespace Pervaxis.Forge.Engine.Tests.Generation;

/// <summary>Returns a fixed Genesis version, so generation tests do not reach nuget.org.</summary>
internal sealed class FixedGenesisVersionResolver(string version) : INuGetVersionResolver
{
    public Task<string> GetLatestVersionAsync(string packageId, CancellationToken cancellationToken = default) =>
        Task.FromResult(version);
}
