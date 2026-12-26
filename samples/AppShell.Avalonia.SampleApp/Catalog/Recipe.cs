using System.Text.Json.Serialization;
using AppShell.Avalonia.SampleApp.Examples;
using static AppShell.Avalonia.SampleApp.Localization.Strings;

namespace AppShell.Avalonia.SampleApp.Catalog;

internal sealed class Recipe
{
    public required RecipeId Id { get; init; }
    public required string Slug { get; init; }
    public required string Keywords { get; init; }

    [JsonPropertyName("Title")] public required string RussianTitle { get; init; }
    public required string EnglishTitle { get; init; }
    [JsonPropertyName("Description")] public required string RussianDescription { get; init; }
    public required string EnglishDescription { get; init; }
    [JsonPropertyName("Explanation")] public required string RussianExplanation { get; init; }
    public required string EnglishExplanation { get; init; }
    [JsonPropertyName("Group")] public required string RussianGroup { get; init; }
    public required string EnglishGroup { get; init; }
    public required string Xaml { get; init; }
    public required string Code { get; init; }

    [JsonIgnore] public string Title => Pick(RussianTitle, EnglishTitle);
    [JsonIgnore] public string Description => Pick(RussianDescription, EnglishDescription);
    [JsonIgnore] public string Explanation => Pick(RussianExplanation, EnglishExplanation);
    [JsonIgnore] public string Group => Pick(RussianGroup, EnglishGroup);

    [JsonIgnore] public bool IsExpert => Level == 4;
    [JsonIgnore] public bool CanRun => !DesktopOnly || OperatingSystem.IsWindows();

    [JsonIgnore]
    public string PlatformMessage => Pick(
        "Для демонстрации нужны отдельные окна Windows. Здесь доступны код и разбор.",
        "This demo requires separate windows on Windows. You can still read the code and walkthrough.");

    public bool DesktopOnly { get; init; }
    public int Level { get; init; }
    public string RussianHint { get; init; } = string.Empty;
    public string EnglishHint { get; init; } = string.Empty;
    [JsonIgnore] public string Hint => EnglishHint.Length > 0 ? Pick(RussianHint, EnglishHint) : Description;
}
