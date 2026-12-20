namespace AppShell.Avalonia.Inventory.Domain;

/// <summary>One revision of the ledger. Changes create a candidate revision before it is saved.</summary>
public sealed class StockBook
{
    private const string InvalidProduct = "Укажите название, артикул, цены и корректный минимальный остаток.";
    private const string Duplicate = "Такой артикул уже есть в каталоге.";
    private const string InvalidLines = "Проверьте товары, количество и цены. Товар можно добавить только один раз.";
    private const string InvalidWarehouse = "Выберите разные склады отправления и получения.";
    private const string NoStock = "Недостаточно свободного товара «{0}». Доступно {1} шт.";
    private const string Locked = "Нельзя установить остаток ниже резерва. В резерве {0} шт.";
    private const string Closed = "Заказ уже закрыт или отменён.";
    private const string Corrupt = "Нарушена целостность складского журнала.";
    private const string Capacity = "С учётом ожидаемых поставок превышен лимит остатка по товару.";
    private const string MissingParty = "Укажите контрагента.";
    public const int Limit = 999999;
    public const decimal PriceLimit = 999999999m;

    private readonly Dictionary<int, Product> _catalog;
    private readonly Dictionary<(Warehouse, int), Position> _positions = [];

    public StockBook(StockData data)
    {
        Data = data;
        if (data.Products is not { Length: > 0 } || data.Documents is null || data.Revision == Guid.Empty ||
            data.Products.Any(p => p is null || p.Id <= 0 || !Valid(p)) ||
            data.Products.DistinctBy(p => p.Sku, StringComparer.OrdinalIgnoreCase).Count() != data.Products.Length ||
            data.Products.DistinctBy(p => p.Id).Count() != data.Products.Length)
        {
            throw new InvalidDataException(Corrupt);
        }

        _catalog = data.Products.ToDictionary(p => p.Id);
        var unmatched = new Dictionary<int, Document>();
        var previousId = 0;
        foreach (var doc in data.Documents)
        {
            if (doc is null || doc.Id <= previousId || !Enum.IsDefined(doc.Kind) || !Enum.IsDefined(doc.State) ||
                !Enum.IsDefined(doc.Warehouse) || !ValidRoute(doc) || doc.Lines is not { Length: > 0 } ||
                doc.Party is null || doc.Note is null ||
                (doc.Kind is Operation.Purchase or Operation.Reserve) != (doc.State != DocumentState.Posted))
            {
                throw new InvalidDataException(Corrupt);
            }

            previousId = doc.Id;
            foreach (var line in doc.Lines)
            {
                if (line is null || !_catalog.ContainsKey(line.ProductId) || !ValidLine(doc.Kind, line))
                {
                    throw new InvalidDataException(Corrupt);
                }

                Apply(doc, line);
            }

            if (doc.OriginId is { } origin &&
                (!unmatched.Remove(origin, out var order) || !Matches(order, doc)))
            {
                throw new InvalidDataException(Corrupt);
            }

            if (doc.State == DocumentState.Fulfilled)
            {
                unmatched.Add(doc.Id, doc);
            }
        }

        if (unmatched.Count > 0 ||
            _positions.Values.Any(p => p.Available < 0 || (long)p.OnHand + p.Expected > int.MaxValue))
        {
            throw new InvalidDataException(Corrupt);
        }
    }

    public StockData Data { get; }
    public Product ProductById(int id) => _catalog[id];
    public Position At(Warehouse location, int id) => _positions.GetValueOrDefault((location, id));

    private void Apply(Document doc, StockLine line)
    {
        var key = (doc.Warehouse, line.ProductId);
        var current = _positions.GetValueOrDefault(key);
        checked
        {
            if (doc.State == DocumentState.Pending)
            {
                _positions[key] = doc.Kind == Operation.Reserve
                    ? current with { Reserved = current.Reserved + line.Quantity }
                    : current with { Expected = current.Expected + line.Quantity };
            }
            else if (doc.State == DocumentState.Posted)
            {
                var delta = Delta(doc.Kind, line.Quantity, current.OnHand);
                if (line.Delta != delta || current.OnHand + delta < 0)
                {
                    throw new InvalidDataException(Corrupt);
                }

                _positions[key] = current with { OnHand = current.OnHand + delta };
                if (doc.Destination is { } destination)
                {
                    var target = At(destination, line.ProductId);
                    _positions[(destination, line.ProductId)] = target with { OnHand = target.OnHand + line.Quantity };
                }
            }
        }
    }

    public Change SaveProduct(Product product)
    {
        if (!Valid(product) || product.Id != 0 && !_catalog.ContainsKey(product.Id))
        {
            return Change.Reject(InvalidProduct);
        }

        product = product with { Name = product.Name.Trim(), Sku = product.Sku.Trim().ToUpperInvariant() };
        if (Data.Products.Any(p => p.Id != product.Id && p.Sku.Equals(product.Sku, StringComparison.OrdinalIgnoreCase)))
        {
            return Change.Reject(Duplicate);
        }

        Product[] products = product.Id == 0
            ? [.. Data.Products, product with { Id = Data.Products.Max(p => p.Id) + 1 }]
            : Data.Products.Select(p => p.Id == product.Id ? product : p).ToArray();
        return Change.Accept(Data with { Products = products });
    }

    public Change Post(Document draft, DateOnly day)
    {
        if (!Enum.IsDefined(draft.Warehouse) || !ValidRoute(draft))
        {
            return Change.Reject(InvalidWarehouse);
        }

        if (!Enum.IsDefined(draft.Kind) || draft.Lines.Length == 0)
        {
            return Change.Reject(InvalidLines);
        }

        if (draft.Kind is Operation.Reserve or Operation.Purchase && string.IsNullOrWhiteSpace(draft.Party))
        {
            return Change.Reject(MissingParty);
        }

        var lines = new StockLine[draft.Lines.Length];
        var seen = new HashSet<int>();
        for (var index = 0; index < lines.Length; index++)
        {
            var line = draft.Lines[index];
            if (!_catalog.TryGetValue(line.ProductId, out var item) || !seen.Add(item.Id) ||
                !ValidLine(draft.Kind, line))
            {
                return Change.Reject(InvalidLines);
            }

            var stock = At(draft.Warehouse, item.Id);
            var delta = Delta(draft.Kind, line.Quantity, stock.OnHand);
            if (draft.Kind == Operation.Count && line.Quantity < stock.Reserved)
            {
                return Change.Reject(string.Format(Locked, stock.Reserved));
            }

            if (delta < -stock.Available || draft.Kind == Operation.Reserve && line.Quantity > stock.Available)
            {
                return Change.Reject(string.Format(NoStock, item.Name, stock.Available));
            }

            var target = draft.Destination is { } to ? At(to, item.Id) : stock;
            var incoming = draft.Kind is Operation.Purchase or Operation.Transfer ? line.Quantity : delta;
            if ((long)target.OnHand + target.Expected + incoming > int.MaxValue)
            {
                return Change.Reject(Capacity);
            }

            lines[index] = line with { Delta = delta, Cost = item.Cost };
        }

        var document = draft with
        {
            Id = NextId, OriginId = null, Lines = lines, Date = day, Party = draft.Party.Trim(),
            Note = draft.Note.Trim(),
            State = draft.Kind is Operation.Reserve or Operation.Purchase ? DocumentState.Pending : DocumentState.Posted
        };
        return Change.Accept(Data with { Documents = [.. Data.Documents, document] });
    }

    public Change Resolve(int id, bool fulfill, DateOnly day)
    {
        var index = Array.FindIndex(Data.Documents, d => d.Id == id);
        if (index < 0 || Data.Documents[index].State != DocumentState.Pending)
        {
            return Change.Reject(Closed);
        }

        var order = Data.Documents[index];
        var documents = Data.Documents.ToArray();
        documents[index] = order with { State = fulfill ? DocumentState.Fulfilled : DocumentState.Cancelled };
        if (fulfill)
        {
            var kind = order.Kind == Operation.Purchase ? Operation.Receipt : Operation.Sale;
            var lines = order.Lines.Select(line => line with
            {
                Delta = Delta(kind, line.Quantity, 0), Cost = _catalog[line.ProductId].Cost
            }).ToArray();
            var posted = order with
            {
                Id = NextId, Date = day, State = DocumentState.Posted, Kind = kind, OriginId = id, Lines = lines
            };
            documents = [.. documents, posted];
        }

        return Change.Accept(Data with { Documents = documents });
    }

    private static bool Matches(Document order, Document posted)
    {
        var expected = order.Kind == Operation.Purchase ? Operation.Receipt : Operation.Sale;
        return posted.Kind == expected && posted.Warehouse == order.Warehouse &&
               order.Lines.Select(l => (l.ProductId, l.Price, l.Quantity))
                   .SequenceEqual(posted.Lines.Select(l => (l.ProductId, l.Price, l.Quantity)));
    }

    private int NextId => Data.Documents.Length == 0 ? 1 : Data.Documents[^1].Id + 1;

    private static int Delta(Operation kind, int quantity, int current) => kind switch
    {
        Operation.Receipt => quantity,
        Operation.Transfer or Operation.Sale or Operation.WriteOff => -quantity,
        Operation.Count => quantity - current,
        _ => 0
    };

    private static bool ValidRoute(Document doc) => doc.Kind == Operation.Transfer
        ? doc.Destination is { } target && Enum.IsDefined(target) && target != doc.Warehouse
        : doc.Destination is null;

    private static bool Valid(Product p) => !string.IsNullOrWhiteSpace(p.Name) && !string.IsNullOrWhiteSpace(p.Sku) &&
                                            Enum.IsDefined(p.Category) && p.Minimum is >= 0 and <= Limit &&
                                            ValidPrice(p.Price) && ValidPrice(p.Cost);

    private static bool ValidLine(Operation kind, StockLine line) =>
        line.Quantity >= (kind == Operation.Count ? 0 : 1) && (kind == Operation.Count || line.Quantity <= Limit) &&
        ValidPrice(line.Price);

    private static bool ValidPrice(decimal price) =>
        price is >= 0 and <= PriceLimit && decimal.Round(price, 2) == price;
}
