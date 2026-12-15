namespace AppShell.Avalonia.Benchmarks.Reporting;

using System.Globalization;
using System.Runtime.InteropServices;
using global::AppShell.Avalonia.Navigation.Session;

internal sealed class RunDirectory
{
    private const string OutputOption = "--output";
    private const string InvalidPath = "Provide an empty output directory after --output.";
#if ANDROID
    private const string MissingStorage = "No Android external files directory is available.";
#endif
    private const string RunName = "yyyyMMdd-HHmmss-fffffff";
    private const string Complete = "complete.txt";
    private const string Pending = "complete.tmp";
    private const string Failure = "failed.txt";
    private const string Navigation = "navigation.csv";
    private const string Frames = "frames.csv";
    private const string Summary = "summary.csv";
    private const string Metadata = "run.txt";

    private RunDirectory(string directory)
    {
        DirectoryPath = directory;
    }

    public string DirectoryPath { get; }

    public static RunDirectory Open(string[] args)
    {
#if ANDROID
        var root = global::Android.App.Application.Context.GetExternalFilesDir(null)?.AbsolutePath
                   ?? throw new InvalidOperationException(MissingStorage);
#else
        var root = Path.Combine(Environment.CurrentDirectory, "artifacts", "benchmarks");
#endif
        var index = Array.IndexOf(args, OutputOption);
        if (index >= 0 && (index + 1 == args.Length || string.IsNullOrWhiteSpace(args[index + 1])))
        {
            throw new ArgumentException(InvalidPath);
        }

        var path = index < 0
            ? Path.Combine(root, DateTime.UtcNow.ToString(RunName, CultureInfo.InvariantCulture))
            : Path.GetFullPath(args[index + 1]);
        if (Directory.Exists(path) && Directory.EnumerateFileSystemEntries(path).Any())
        {
            throw new IOException(InvalidPath);
        }

        Directory.CreateDirectory(path);
#if ANDROID
        File.WriteAllText(Path.Combine(root, "current.txt"), Path.GetFileName(path));
#endif
        return new RunDirectory(path);
    }

    public async Task SaveAsync(Reports reports, bool smoke, CancellationToken token)
    {
        var assembly = typeof(AppShellSession).Assembly;
        var metadata = string.Join(Environment.NewLine,
            $"runtime={RuntimeInformation.FrameworkDescription}",
            $"rid={RuntimeInformation.RuntimeIdentifier}",
            $"architecture={RuntimeInformation.ProcessArchitecture}",
            $"shell_mvid={assembly.ManifestModule.ModuleVersionId}",
            $"smoke={smoke}",
#if DEBUG
            "configuration=Debug"
#else
            "configuration=Release"
#endif
        );
        await WriteAsync(Metadata, metadata, token);
        await WriteAsync(Navigation, reports.Navigation, token);
        await WriteAsync(Frames, reports.Frames, token);
        await WriteAsync(Summary, reports.Summary, token);
        await WriteAsync(Pending, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), token);
        token.ThrowIfCancellationRequested();
        File.Move(Path.Combine(DirectoryPath, Pending), Path.Combine(DirectoryPath, Complete));
    }

    public Task FailAsync(Exception error) => WriteAsync(Failure, error.ToString(), CancellationToken.None);

    private Task WriteAsync(string file, string value, CancellationToken token) =>
        File.WriteAllTextAsync(Path.Combine(DirectoryPath, file), value, token);
}
