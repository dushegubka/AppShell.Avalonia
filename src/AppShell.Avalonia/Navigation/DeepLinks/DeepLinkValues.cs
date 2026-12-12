namespace AppShell.Avalonia.Navigation.DeepLinks;

using System.Globalization;

/// <summary>Named values shared by generated bindings and manual routes. The key "#" represents the fragment.</summary>
public sealed class DeepLinkValues
{
    private readonly Dictionary<string, List<string>> _items = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _read = new(StringComparer.OrdinalIgnoreCase);
    private readonly DeepLinkOptions _options;

    internal DeepLinkValues(DeepLinkOptions options)
    {
        _options = options;
    }

    public bool IsValid { get; private set; } = true;
    internal IEnumerable<KeyValuePair<string, List<string>>> Items => _items;
    internal bool AllRead => _options.IgnoreUnknownParameters || _read.Count == _items.Count;
    internal bool HasDuplicates => _items.Values.Any(static item => item.Count > 1);

    public bool Has(string key) => _items.ContainsKey(key);

    /// <summary>A bare query key represents an empty collection, distinct from null and a single empty string.</summary>
    public void SetEmptyList(string key)
    {
        if (!_items.TryAdd(key, []))
        {
            IsValid = false;
        }
    }

    internal void Add(string key, string value)
    {
        if (!_items.TryGetValue(key, out var values))
        {
            values = [];
            _items.Add(key, values);
        }
        else if (values.Count == 0)
        {
            IsValid = false;
        }

        values.Add(value);
    }

    public string Get(string key)
    {
        if (!_items.TryGetValue(key, out var values) || values.Count == 0 ||
            values.Count > 1 && _options.Duplicates == DeepLinkDuplicates.Reject)
        {
            IsValid = false;
            return string.Empty;
        }

        _read.Add(key);
        return _options.Duplicates == DeepLinkDuplicates.Last ? values[^1] : values[0];
    }

    public Uri GetUri(string key) => ParseUri(Get(key));

    public Uri[] GetUriArray(string key) => ReadArray(key, ParseUri);

    private Uri ParseUri(string text)
    {
        if (Uri.TryCreate(text, UriKind.Absolute, out var uri) && uri.IsWellFormedOriginalString())
        {
            return uri;
        }

        IsValid = false;
        return null!;
    }

    public T Get<T>(string key) where T : IParsable<T> =>
        Parse<T>(Get(key));

    public T GetEnum<T>(string key) where T : struct, Enum =>
        ParseEnum<T>(Get(key));

    public T Get<T, TConverter>(string key) where TConverter : IDeepLinkConverter<T> =>
        ConvertValue<T, TConverter>(Get(key));

    public T[] GetArray<T>(string key) where T : IParsable<T> => ReadArray(key, Parse<T>);

    public T[] GetEnumArray<T>(string key) where T : struct, Enum => ReadArray(key, ParseEnum<T>);

    public T[] GetArray<T, TConverter>(string key) where TConverter : IDeepLinkConverter<T> =>
        ReadArray(key, ConvertValue<T, TConverter>);

    private T[] ReadArray<T>(string key, Func<string, T> parse)
    {
        if (!_items.TryGetValue(key, out var values))
        {
            IsValid = false;
            return [];
        }

        _read.Add(key);
        var result = new T[values.Count];
        for (var index = 0; index < result.Length; index++)
        {
            result[index] = parse(values[index]);
        }

        return result;
    }

    private T Parse<T>(string value) where T : IParsable<T>
    {
        if (T.TryParse(value, CultureInfo.InvariantCulture, out var result))
        {
            return result;
        }

        IsValid = false;
        return default!;
    }

    private T ParseEnum<T>(string value) where T : struct, Enum
    {
        if (Enum.TryParse<T>(value, true, out var result) && Enum.IsDefined(result))
        {
            return result;
        }

        IsValid = false;
        return default;
    }

    private T ConvertValue<T, TConverter>(string value) where TConverter : IDeepLinkConverter<T>
    {
        if (TConverter.TryParse(value, out var result))
        {
            return result;
        }

        IsValid = false;
        return default!;
    }

    public void Set<T>(string key, T value)
    {
        if (value is not null)
        {
            Add(key, value switch
            {
                Uri uri => uri.OriginalString,
                DateOnly date => date.ToString("O", CultureInfo.InvariantCulture),
                TimeOnly time => time.ToString("O", CultureInfo.InvariantCulture),
                DateTime dateTime => dateTime.ToString("O", CultureInfo.InvariantCulture),
                DateTimeOffset offset => offset.ToString("O", CultureInfo.InvariantCulture),
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString() ?? string.Empty
            });
        }
    }

    public void Set<T, TConverter>(string key, T value) where TConverter : IDeepLinkConverter<T> =>
        Add(key, TConverter.Format(value));
}
