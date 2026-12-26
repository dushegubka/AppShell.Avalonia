namespace AppShell.Avalonia.SampleApp.Examples.StateLabs;

using static global::AppShell.Avalonia.SampleApp.Localization.Strings;

internal sealed class StaffDirectory
{
    internal string Id { get; } = Guid.NewGuid().ToString("N")[..6];

    internal string[] Members(int team) => team == 1
        ? [Pick("Анна Левина", "Anna Levin"), Pick("Максим Орлов", "Max Orlov")]
        : [Pick("Мария Лукина", "Maria Lukina"), Pick("Павел Ким", "Paul Kim")];
}
