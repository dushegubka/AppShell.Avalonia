namespace AppShell.Avalonia.Tests.Overlays.Registration;

using AwesomeAssertions;
using global::AppShell.Avalonia.Overlays.Registration;
using global::Avalonia.Controls;

public sealed class OverlayAddressTests
{
    [Theory]
    [InlineData(typeof(string))]
    [InlineData(typeof(TopLevel))]
    public void Constructor_RejectsViewTypesThatCannotProduceAControl(Type viewType)
    {
        Action create = () => _ = new ShellOverlayTarget<int, bool>(viewType);

        create.Should().Throw<ArgumentException>().WithParameterName(nameof(viewType));
    }
}
