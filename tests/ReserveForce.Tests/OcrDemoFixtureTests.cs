using System.Diagnostics;
using ReserveForce.Import;

namespace ReserveForce.Tests;

public sealed class OcrDemoFixtureTests
{
    [Theory]
    [InlineData(".png")]
    [InlineData(".jpg")]
    [InlineData(".pdf")]
    public async Task SyntheticDemoFileRunsThroughLocalSidecar(string extension)
    {
        var sidecarPath = Path.Combine(FindRepoRoot(), "tools", "ocr-sidecar", "ocr_sidecar.py");
        var outputDirectory = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);

        try
        {
            await RunPythonAsync(sidecarPath, "generate-fixtures", "--out", outputDirectory);
            var sourcePath = Path.Combine(outputDirectory, $"qndb-ocr-demo{extension}");
            var response = await new OcrSidecarProcessAnalyzer("python3", sidecarPath)
                .AnalyzeAsync(new OcrSidecarRequest(sourcePath));

            Assert.True(response.IsOk);
            Assert.Equal(extension == ".pdf" ? "pdf-scan" : "image", response.SourceKind);
            Assert.Equal(2, response.DraftRows.Count);
            Assert.Equal("Nguyen Van A", response.DraftRows[0].FullNameRaw);
            Assert.Equal("079123456789", response.DraftRows[1].CitizenIdRaw);
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    [Fact]
    public async Task NonManifestFileReportsMissingRealBackend()
    {
        var sidecarPath = Path.Combine(FindRepoRoot(), "tools", "ocr-sidecar", "ocr_sidecar.py");
        var outputDirectory = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}");
        Directory.CreateDirectory(outputDirectory);

        try
        {
            await RunPythonAsync(sidecarPath, "generate-fixtures", "--out", outputDirectory);
            var sourcePath = Path.Combine(outputDirectory, "nonmanifest.png");
            File.Copy(Path.Combine(outputDirectory, "qndb-ocr-demo.png"), sourcePath);

            var response = await new OcrSidecarProcessAnalyzer("python3", sidecarPath)
                .AnalyzeAsync(new OcrSidecarRequest(sourcePath));

            Assert.False(response.IsOk);
            Assert.Contains("missing_vietocr", response.Errors);
            Assert.Contains("missing_ragflow_deepdoc_root", response.Errors);
            Assert.Empty(response.DraftRows);
        }
        finally
        {
            Directory.Delete(outputDirectory, recursive: true);
        }
    }

    private static async Task RunPythonAsync(string scriptPath, params string[] arguments)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "python3",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false
            }
        };
        process.StartInfo.ArgumentList.Add(scriptPath);
        foreach (var argument in arguments)
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        process.Start();
        var stderrTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var stderr = await stderrTask;
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(stderr);
        }
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "ReserveForce.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Cannot find repository root.");
    }
}
