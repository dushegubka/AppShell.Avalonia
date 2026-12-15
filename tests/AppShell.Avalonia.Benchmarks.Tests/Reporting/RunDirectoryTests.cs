namespace AppShell.Avalonia.Benchmarks.Tests.Reporting;

using AwesomeAssertions;
using global::AppShell.Avalonia.Benchmarks.Reporting;

public sealed class RunDirectoryTests
{
    [Fact(Timeout = 10000)]
    public async Task SaveAsync_CanceledRun_CannotPublishCompletion()
    {
        // Arrange
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var output = RunDirectory.Open(["--output", directory.FullName]);
            var report = new Reports("raw", "frames", "summary");
            using var cancel = new CancellationTokenSource();
            await cancel.CancelAsync();
            var token = cancel.Token;

            // Act
            var write = () => output.SaveAsync(report, true, token);

            // Assert
            await write.Should().ThrowAsync<OperationCanceledException>();
            File.Exists(Path.Combine(directory.FullName, "complete.txt")).Should().BeFalse();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact(Timeout = 10000)]
    public async Task SaveAsync_PublishedRun_IsNeverOverwritten()
    {
        // Arrange
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var output = RunDirectory.Open(["--output", directory.FullName]);
            await output.SaveAsync(new Reports("raw", "frames", "summary"), true,
                TestContext.Current.CancellationToken);

            // Act
            var reopen = () => RunDirectory.Open(["--output", directory.FullName]);

            // Assert
            reopen.Should().Throw<IOException>();
            var summary = await File.ReadAllTextAsync(Path.Combine(directory.FullName, "summary.csv"),
                TestContext.Current.CancellationToken);
            summary.Should().Be("summary");
            File.Exists(Path.Combine(directory.FullName, "complete.txt")).Should().BeTrue();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
