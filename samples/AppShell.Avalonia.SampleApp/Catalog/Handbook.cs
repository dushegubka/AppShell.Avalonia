using System.Text.Json;
using AppShell.Avalonia.SampleApp.Examples;

namespace AppShell.Avalonia.SampleApp.Catalog;

internal sealed class Handbook
{
    private const string ResourceName = "Sample.Handbook.json";
    private const string CatalogError = "Состав каталога не совпадает с набором примеров.";
    private const int RecentLimit = 8;
    private static readonly Lazy<Recipe[]> _entries = new(Load);

    private static readonly RecipeId[] _featured =
    [
        RecipeId.Filters, RecipeId.Rail, RecipeId.Guard, RecipeId.TwoRegions, RecipeId.FourEdges,
        RecipeId.Progress, RecipeId.NestedChain, RecipeId.Mail, RecipeId.SheetStops, RecipeId.FormLink,
        RecipeId.Picker, RecipeId.Restore, RecipeId.MenuDesign, RecipeId.Confirm, RecipeId.Anchor,
        RecipeId.ThreeOperations, RecipeId.ToastInput, RecipeId.GestureSet, RecipeId.DocumentWindow
    ];

    private readonly HashSet<RecipeId> _saved = [];
    private readonly List<Recipe> _recent = [];
    private readonly Dictionary<RecipeId, Recipe> _byId = _entries.Value.ToDictionary(item => item.Id);
    internal IReadOnlyList<Recipe> Recipes => _entries.Value;

    internal IEnumerable<Recipe> Gallery => _featured.Select(id => _byId[id])
        .Concat(Recipes.Where(item => item.Level >= 3 && !IsFeatured(item.Id)));

    internal int FavoritesVersion { get; private set; }
    internal IEnumerable<Recipe> Favorites => Recipes.Where(item => IsSaved(item.Id));
    internal IReadOnlyList<Recipe> Recent => _recent;
    internal bool IsSaved(RecipeId id) => _saved.Contains(id);
    internal bool IsFeatured(RecipeId id) => _featured.Contains(id);

    internal void Remember(Recipe recipe)
    {
        _recent.Remove(recipe);
        _recent.Insert(0, recipe);
        if (_recent.Count > RecentLimit)
        {
            _recent.RemoveAt(RecentLimit);
        }
    }

    internal bool Toggle(RecipeId id)
    {
        FavoritesVersion++;
        if (_saved.Remove(id))
        {
            return false;
        }

        return _saved.Add(id);
    }

    internal IEnumerable<Recipe> Search(IEnumerable<Recipe> source, string query)
    {
        var words = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length == 0)
        {
            return source;
        }

        var terms = words.Select(word => (Word: word, Level: LevelFor(word))).ToArray();
        return source.Where(recipe => terms.All(term => term.Level is { } level
                ? recipe.Level == level
                : Matches(recipe, term.Word)))
            .OrderByDescending(recipe => Has(recipe.RussianTitle, query) || Has(recipe.EnglishTitle, query))
            .ThenByDescending(recipe => Has(recipe.Keywords, query));
    }

    private static int? LevelFor(string word) => word.ToLowerInvariant() switch
    {
        "основы" or "basics" => 1,
        "практика" or "practice" => 2,
        "сложный" or "сложные" or "продвинутый" or "продвинутые" or "advanced" => 3,
        "эксперт" or "expert" => 4,
        _ => null
    };

    private static bool Matches(Recipe recipe, string word) =>
        Has(recipe.RussianTitle, word) ||
        Has(recipe.EnglishTitle, word) ||
        Has(recipe.Slug, word) || Has(recipe.Group, word) || Has(recipe.Keywords, word) ||
        Has(recipe.RussianDescription, word) || Has(recipe.EnglishDescription, word) ||
        Has(recipe.Code, word) || Has(recipe.Xaml, word);

    private static bool Has(string value, string term) => value.Contains(term, StringComparison.OrdinalIgnoreCase);

    private static Recipe[] Load()
    {
        using var stream = typeof(Handbook).Assembly.GetManifestResourceStream(ResourceName)
                           ?? throw new InvalidOperationException(CatalogError);
        var recipes = JsonSerializer.Deserialize(stream, HandbookJson.Default.RecipeArray)
                      ?? throw new InvalidOperationException(CatalogError);
        if (!recipes.Select(item => item.Id).Order().SequenceEqual(Enum.GetValues<RecipeId>()))
        {
            throw new InvalidOperationException(CatalogError);
        }

        return recipes;
    }
}
