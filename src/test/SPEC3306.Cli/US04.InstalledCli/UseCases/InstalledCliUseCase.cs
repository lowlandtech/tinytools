#if NET10_0_OR_GREATER

namespace LowlandTech.TinyTools.Tests.SPEC3306.Cli.US04.InstalledCli.UseCases;

/// <summary>
/// Packs the CLI as a tool, installs it outside the repository, and runs it from a directory that is not the
/// checkout.
///
/// It shells out to `dotnet tool` and to the installed executable because the claim being proven is about an
/// artefact, not about code that can be called in-process. A template that rendered correctly inside the test host
/// would say nothing about whether a consumer with no checkout can render.
/// </summary>
public sealed class InstalledCliUseCase : IDisposable
{
    private readonly string toolHome = Path.Combine(Path.GetTempPath(), $"tinytools-tool-{Guid.NewGuid():N}");
    private readonly string work = Path.Combine(Path.GetTempPath(), $"tinytools-work-{Guid.NewGuid():N}");
    private readonly string packageDir = Path.Combine(Path.GetTempPath(), $"tinytools-pack-{Guid.NewGuid():N}");
    private bool captured;

    public InstalledCliUseCase()
    {
        Directory.CreateDirectory(toolHome);
        Directory.CreateDirectory(work);
        Directory.CreateDirectory(packageDir);
        Capture();
    }

    public Dictionary<string, object?> Results { get; } = new(StringComparer.Ordinal);

    /// <summary>The repository root, so the CLI project can be packed regardless of the test's own path.</summary>
    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "tinytools.slnx")))
            directory = directory.Parent;

        return directory?.FullName ?? throw new InvalidOperationException("Repository root not reachable.");
    }

    private void Capture()
    {
        if (captured) return;
        captured = true;

        var root = Root();

        // ── pack the tool ───────────────────────────────────────────────────────
        var pack = Run("dotnet",
            ["pack", Path.Combine(root, "src", "cli", "LowlandTech.TinyTools.Cli.csproj"),
             "-c", "Release", "-o", packageDir, "--nologo"],
            root);

        var package = Directory.Exists(packageDir)
            ? Directory.GetFiles(packageDir, "LowlandTech.TinyTools.Cli.*.nupkg").FirstOrDefault()
            : null;

        if (pack.Exit != 0 || package is null)
        {
            Results["Installed"] = false;
            Results["VersionReported"] = false;
            Results["FileOutput"] = string.Empty;
            Results["StdinOutput"] = string.Empty;
            Results["NoCheckout"] = false;
            Results["TreeIndependent"] = false;
            return;
        }

        // A config without source mapping, so the local folder can be added as a source.
        var nugetConfig = Path.Combine(toolHome, "nuget.config");
        File.WriteAllText(nugetConfig,
            $"""
            <?xml version="1.0" encoding="utf-8"?>
            <configuration>
              <packageSources>
                <clear />
                <add key="local" value="{packageDir}" />
              </packageSources>
            </configuration>
            """);

        // ── install it outside the checkout ─────────────────────────────────────
        // The file name is LowlandTech.TinyTools.Cli.<version>, and the version itself has dots, so the prefix is
        // removed rather than the name split - splitting and taking the last segment yields "6".
        var version = Path.GetFileNameWithoutExtension(package)["LowlandTech.TinyTools.Cli.".Length..];
        var install = Run("dotnet",
            ["tool", "install", "--tool-path", toolHome, "--configfile", nugetConfig,
             "LowlandTech.TinyTools.Cli", "--version", version],
            work);

        // The launcher name carries the platform suffix: `tinytools.exe` on Windows, `tinytools` elsewhere, and on
        // Unix it is the extensionless file that is executable. Hard-coding one name made this fact fail on Linux
        // while passing on Windows, which is a defect in the test rather than in the tool.
        var exe = Path.Combine(toolHome, OperatingSystem.IsWindows() ? "tinytools.exe" : "tinytools");
        Results["Installed"] = install.Exit == 0 && File.Exists(exe);

        if (!Results.Equals(true) && !File.Exists(exe))
        {
            Results["VersionReported"] = false;
            Results["FileOutput"] = string.Empty;
            Results["StdinOutput"] = string.Empty;
            Results["NoCheckout"] = false;
            Results["TreeIndependent"] = false;
            return;
        }

        // ── inputs live outside the repository ──────────────────────────────────
        var template = Path.Combine(work, "greeting.tpl");
        var model = Path.Combine(work, "model.json");
        var output = Path.Combine(work, "out.txt");

        File.WriteAllText(template, "Hello ${Context.Model.Name}");
        File.WriteAllText(model, """{"Name":"Ada"}""");

        var reported = Run(exe, ["--version"], work);
        Results["VersionReported"] = reported.Exit == 0
            && reported.Output.Contains(version, StringComparison.Ordinal);

        var rendered = Run(exe,
            ["render", template, "--output", output, "--model", model, "--root", work], work);

        Results["FileOutput"] = File.Exists(output) ? File.ReadAllText(output) : string.Empty;

        // ── stdin, which a tool provides for a pipeline ─────────────────────────
        var stdinOut = Path.Combine(work, "stdin.txt");
        var piped = Run(exe,
            ["render", "-", "--output", stdinOut, "--model", model, "--root", work],
            work, input: "Piped ${Context.Model.Name}");

        Results["StdinOutput"] = File.Exists(stdinOut) ? File.ReadAllText(stdinOut) : string.Empty;

        // ── no checkout: the tool directory holds no project and no source ──────
        var entries = Directory.GetFiles(toolHome).Select(Path.GetFileName).ToList();
        Results["NoCheckout"] = rendered.Exit == 0
            && !entries.Any(name => name?.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) == true)
            && !Directory.Exists(Path.Combine(toolHome, "src"));

        // ── a broken tree cannot affect an installed tool ───────────────────────
        // The failure the evidence describes was a build of src/cli failing mid-edit. An installed tool cannot be
        // affected by that at all, which is shown by its working directory holding no project to build.
        Results["TreeIndependent"] = Results["NoCheckout"].Equals(true)
            && !File.Exists(Path.Combine(work, "tinytools.slnx"))
            && piped.Exit == 0;
    }

    private static (int Exit, string Output) Run(
        string file, IReadOnlyList<string> arguments, string workingDirectory, string? input = null)
    {
        var startInfo = new ProcessStartInfo(file)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            RedirectStandardInput = input is not null,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
        };

        foreach (var argument in arguments) startInfo.ArgumentList.Add(argument);

        using var process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Could not start {file}.");

        if (input is not null)
        {
            process.StandardInput.Write(input);
            process.StandardInput.Close();
        }

        var standardOutput = process.StandardOutput.ReadToEnd();
        var standardError = process.StandardError.ReadToEnd();
        process.WaitForExit();

        return (process.ExitCode, standardOutput + standardError);
    }

    public void Dispose()
    {
        foreach (var directory in new[] { toolHome, work, packageDir })
        {
            try
            {
                if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
            }
            catch (IOException)
            {
                // A locked file on a slow runner is not worth failing a test over.
            }
        }
    }
}

#endif
