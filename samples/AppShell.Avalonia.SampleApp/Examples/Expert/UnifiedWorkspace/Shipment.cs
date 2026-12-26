namespace AppShell.Avalonia.SampleApp.Examples.Expert.UnifiedWorkspace;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class Shipment
{
    internal Shipment(int number, string customer, string destination, string cargo, int crates, int weight)
    {
        Number = number;
        Customer = customer;
        Destination = destination;
        Cargo = cargo;
        Crates = crates;
        Weight = weight;
    }

    internal int Number { get; }
    internal string Customer { get; }
    internal string Cargo { get; }
    internal int Crates { get; }
    internal int Weight { get; }
    internal string Destination { get; set; }
    internal string? ApprovedBy { get; set; }

    internal string Status => ApprovedBy is { } reviewer
        ? Pick($"Подтвердил: {reviewer}", $"Approved by {reviewer}")
        : Pick("Ожидает проверки", "Awaiting review");

    internal string Summary => Pick($"{Crates} мест   •   {Weight} кг", $"{Crates} crates   •   {Weight} kg");
}
