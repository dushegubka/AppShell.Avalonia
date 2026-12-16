namespace AppShell.Avalonia.Orbita.Tests.Journal;

using global::AppShell.Avalonia.Orbita.Telemetry;
using global::AppShell.Avalonia.Orbita.Journal;
using global::AppShell.Avalonia.Orbita.ViewModels.Journal;
using AwesomeAssertions;

public sealed class JournalTests
{
    [Fact]
    public void Submit_ThenUndoFirstOfTwo_KeepsSecondEntryAndSeedHistory()
    {
        // Arrange
        var log = new JournalViewModel();
        var original = log.Entries.ToArray();

        // Act
        var first = log.Add(CreateReport("Первое", false));
        var last = log.Add(CreateReport("Второе", true));
        log.Undo(first);

        // Assert
        log.Entries.Should().Equal(new[] { last }.Concat(original));
        last.IsExpanded.Should().BeTrue();
        last.HasChart.Should().BeTrue();
        first.HasChart.Should().BeFalse();
    }

    [Fact]
    public void Search_WhileShiftIsSelected_FiltersWithoutLosingEntries()
    {
        // Arrange
        var log = new JournalViewModel();
        var sent = log.Add(CreateReport("Проверить на следующем витке.", true));
        log.Filter = JournalFilter.ShiftB;

        // Act
        log.Query = "ПРОВЕРИТЬ";
        var filtered = log.Entries.ToArray();
        log.Query = "отсутствует";
        var empty = log.IsEmpty;
        log.Query = string.Empty;

        // Assert
        filtered.Should().Equal(sent);
        empty.Should().BeTrue();
        log.Entries.Should().Contain(sent);
    }

    [Fact]
    public void Filter_OnlyWithChart_ExcludesUnattachedObservations()
    {
        // Arrange
        var log = new JournalViewModel();
        log.Add(CreateReport("Без графика", false));
        var chart = log.Add(CreateReport("С графиком", true));

        // Act
        log.WithChartOnly = true;
        var filtered = log.Entries.ToArray();
        log.ResetCommand.Execute(null);

        // Assert
        filtered.Should().Equal(chart);
        log.WithChartOnly.Should().BeFalse();
        log.Entries.Should().HaveCount(4);
    }

    private static Observation CreateReport(string comment, bool chart) =>
        new(Fleet.Vector12, SolarPanel.B, EventKind.PowerDrop, Shift.B, comment, chart);
}
