using System.IO.Compression;

using Build.Options;

using Microsoft.Extensions.Options;

using ModularPipelines;
using ModularPipelines.Context;
using ModularPipelines.FileSystem;

namespace Build.Modules;

[DependsOn<BuildModule>]
public sealed class PackageModule : Module {
    private readonly BuildOptions _options;

    public PackageModule(IOptions<BuildOptions> options) {
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken) {
        foreach(string revitVersion in _options.RevitVersions) {
            string output = _options.GetOutputDirectory(revitVersion);
            if(!Directory.Exists(output)) {
                throw new DirectoryNotFoundException($"Build output was not found: {output}");
            }
        }

        FolderPath source = context.Files.GetFolder(_options.BinDirectory);
        Directory.CreateDirectory(_options.ArtifactsDirectory);

        // upload-artifact creates the ZIP in GitHub Actions
        if(context.Environment.BuildSystem.IsCI) {
            await source.CopyToAsync(_options.ArtifactsDirectory, cancellationToken);
            return;
        }

        await context.Files.Zip.CreateFromDirectoryAsync(
            source,
            context.Files.GetFolder(_options.ArchivePath),
            CompressionLevel.Optimal,
            cancellationToken);
    }
}