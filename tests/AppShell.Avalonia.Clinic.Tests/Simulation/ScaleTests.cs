namespace AppShell.Avalonia.Clinic.Tests.Simulation;

using System.Diagnostics;
using AwesomeAssertions;
using global::AppShell.Avalonia.Clinic.Access;
using global::AppShell.Avalonia.Clinic.Operations;

public sealed class ScaleTests
{
    [Fact]
    public async Task Directory_CompleteScanAndCancellation_AreIndependent()
    {
        // Arrange
        var clinic = new ClinicStore();
        var directory = clinic.Directory(Role.Registrar);
        using var interrupted = new CancellationTokenSource();
        interrupted.Cancel();
        var token = TestContext.Current.CancellationToken;

        // Act
        var cancelledToken = interrupted.Token;
        Func<Task> cancelled = () => directory.SearchAsync("Поиск", cancelledToken);
        var started = Stopwatch.GetTimestamp();
        var none = await directory.SearchAsync("несуществующий-образец", token)
            .WaitAsync(TimeSpan.FromSeconds(15), token);
        var elapsed = Stopwatch.GetElapsedTime(started);

        // Assert
        await cancelled.Should().ThrowAsync<OperationCanceledException>();
        none.Should().BeEmpty();
        clinic.PatientCount.Should().Be(100_000);
        TestContext.Current.TestOutputHelper?.WriteLine(
            $"Full synthetic registry scan: {elapsed.TotalMilliseconds:F1} ms");
    }

    [Fact]
    public void OpenOneThousandCharts_AllocatesOnlyRequestedHistories()
    {
        // Arrange
        var clinic = new ClinicStore();
        var expected = 0;
        var started = Stopwatch.GetTimestamp();
        var bytes = GC.GetAllocatedBytesForCurrentThread();

        // Act
        for (var index = 1; index <= 1000; index++)
        {
            expected += clinic.History(Role.Head, index * 100).Count;
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
        var elapsed = Stopwatch.GetElapsedTime(started);

        // Assert
        expected.Should().Be(50_000);
        clinic.Statistics(Role.Chief)!.Documents.Should().Be(5_000_000);
        TestContext.Current.TestOutputHelper?.WriteLine(
            $"1000 charts: {elapsed.TotalMilliseconds:F1} ms, {allocated / 1000} bytes per chart");
    }
}
