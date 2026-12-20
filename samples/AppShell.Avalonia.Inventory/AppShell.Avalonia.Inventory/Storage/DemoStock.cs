namespace AppShell.Avalonia.Inventory.Storage;

using Domain;

/// <summary>Reproducible sample transactions, dated relative to the first start or manual reset.</summary>
public static class DemoStock
{
    private static readonly string[] _customers =
        ["Студия Форма", "ИП Соловьёв", "Розничная продажа", "ООО Вектор", "Бюро Север", "Технопарк", "Группа Орбита"];

    private static readonly string[] _suppliers = ["Техносфера", "Микролайн", "Норд Дистрибуция"];

    public static StockBook Create(DateOnly today)
    {
        var products = Catalog();
        var journal = new List<Document>();
        var random = new Random(178);
        foreach (var warehouse in Enum.GetValues<Warehouse>())
        {
            var sales = new List<Document>();
            for (var days = 59; days >= 0; days--)
            {
                var count = (days % 7) switch { 0 => 6, 1 => 3, 2 => 5, 3 => 4, 4 => 2, 5 => 4, _ => 3 };
                for (var order = 0; order < count; order++)
                {
                    var item = products[random.Next(products.Length)];
                    sales.Add(new Document
                    {
                        Warehouse = warehouse, Date = today.AddDays(-days), Kind = Operation.Sale,
                        Party = _customers[random.Next(_customers.Length)],
                        Lines = [Line(item, random.Next(1, 4), Operation.Sale)]
                    });
                }
            }

            var opening = products.Select(p =>
            {
                var sold = sales.SelectMany(d => d.Lines).Where(l => l.ProductId == p.Id).Sum(l => l.Quantity);
                var remaining = p.Id switch { 1 => 2, 2 => 4, 3 => 0, 4 => 3, 5 => 6, _ => random.Next(16, 95) };
                return Line(p, sold + remaining, Operation.Receipt);
            }).ToArray();
            journal.Add(new Document
            {
                Warehouse = warehouse, Date = today.AddDays(-60), Kind = Operation.Receipt,
                Party = "Начальные остатки", Lines = opening
            });
            journal.AddRange(sales);

            foreach (var days in new[] { 6, 4, 2, 1, 0 })
            {
                journal.Add(new Document
                {
                    Warehouse = warehouse, Date = today.AddDays(-days), Kind = Operation.Receipt,
                    Party = _suppliers[days % _suppliers.Length],
                    Lines = [Line(products[8 + days], days + 3, Operation.Receipt)]
                });
            }

            foreach (var kind in new[] { Operation.Reserve, Operation.Purchase, Operation.Reserve })
            {
                var item = kind == Operation.Purchase ? products[2] : products[random.Next(6, products.Length)];
                journal.Add(new Document
                {
                    Warehouse = warehouse, Date = today, Kind = kind, State = DocumentState.Pending,
                    Party = kind == Operation.Purchase
                        ? _suppliers[(int)warehouse]
                        : _customers[random.Next(_customers.Length)],
                    Lines = [Line(item, kind == Operation.Purchase ? 12 : 4, kind)]
                });
            }
        }

        var documents = journal.OrderBy(d => d.Date).Select((d, index) => d with { Id = 1001 + index }).ToArray();
        return new StockBook(new StockData { Products = products, Documents = documents });
    }

    private static StockLine Line(Product item, int quantity, Operation kind) => new()
    {
        ProductId = item.Id, Cost = item.Cost, Quantity = quantity,
        Delta = kind switch { Operation.Receipt => quantity, Operation.Sale => -quantity, _ => 0 },
        Price = kind is Operation.Sale or Operation.Reserve ? item.Price : item.Cost
    };

    private static Product[] Catalog()
    {
        var products = new List<Product>();

        void Add(Category category, string sku, string name, decimal cost, decimal retail, int minimum)
        {
            products.Add(new Product
            {
                Id = products.Count + 1, Sku = sku, Name = name, Category = category,
                Cost = cost, Price = retail, Minimum = minimum
            });
        }

        Add(Category.Audio, "AU-1092", "Наушники Sony WH-1000XM5", 23800, 31990, 8);
        Add(Category.Peripherals, "PC-1105", "Мышь Logitech MX Master 3S", 6900, 9990, 9);
        Add(Category.Storage, "SD-1118", "SSD Samsung 990 Pro 2 ТБ", 11500, 15890, 10);
        Add(Category.Power, "PW-1131", "Зарядная станция Baseus 100 Вт", 3790, 5490, 11);
        Add(Category.Network, "NW-1144", "Роутер Keenetic Hopper", 6100, 8490, 12);
        Add(Category.Displays, "DS-1157", "Монитор LG UltraGear 27″", 23800, 30990, 8);
        Add(Category.Audio, "AU-1170", "Колонка JBL Flip 6", 7700, 10990, 9);
        Add(Category.Peripherals, "PC-1183", "Клавиатура Keychron K3", 6700, 9990, 10);
        Add(Category.Power, "PW-1196", "Кабель USB-C Anker 1,8 м", 650, 1290, 11);
        Add(Category.Storage, "SD-1209", "SSD Kingston NV3 1 ТБ", 4520, 6490, 12);
        Add(Category.Network, "NW-1222", "Коммутатор TP-Link SG108", 2640, 3690, 8);
        Add(Category.Audio, "AU-1235", "Микрофон HyperX SoloCast", 3900, 5790, 9);
        Add(Category.Displays, "DS-1248", "Монитор Dell UltraSharp 24″", 18000, 24990, 10);
        Add(Category.Power, "PW-1261", "Аккумулятор Xiaomi 20 000", 2200, 3790, 11);
        Add(Category.Peripherals, "PC-1274", "Мышь Razer Basilisk V3", 3500, 5190, 12);
        Add(Category.Network, "NW-1287", "Точка доступа UniFi U6+", 9200, 13990, 8);
        Add(Category.Audio, "AU-1300", "Наушники Nothing Ear", 7600, 10990, 9);
        Add(Category.Storage, "SD-1313", "Карта SanDisk Extreme 256 ГБ", 1560, 2390, 10);
        Add(Category.Peripherals, "PC-1326", "Геймпад Xbox Wireless", 3990, 5890, 11);
        Add(Category.Displays, "DS-1339", "Монитор Xiaomi A27i", 9300, 12490, 12);
        Add(Category.Network, "NW-1352", "Wi-Fi адаптер ASUS AX56", 3600, 5190, 8);
        Add(Category.Power, "PW-1365", "Зарядка Ugreen Nexode 65 Вт", 2450, 3690, 9);
        Add(Category.Storage, "SD-1378", "Внешний диск WD 4 ТБ", 9000, 12990, 10);
        Add(Category.Audio, "AU-1391", "Гарнитура Logitech G Pro X", 8900, 12990, 11);
        Add(Category.Peripherals, "PC-1404", "Веб-камера Logitech C920", 4280, 6350, 12);
        Add(Category.Power, "PW-1417", "Кабель HDMI 2.1 2 м", 440, 990, 8);
        Add(Category.Network, "NW-1430", "Роутер TP-Link Archer AX55", 5120, 7490, 9);
        Add(Category.Storage, "SD-1443", "Флешка Kingston 128 ГБ", 810, 1290, 10);
        Add(Category.Displays, "DS-1456", "Монитор ASUS ProArt 27″", 36500, 49990, 11);
        Add(Category.Peripherals, "PC-1469", "Трекпад Magic Trackpad", 8700, 12990, 12);
        Add(Category.Audio, "AU-1482", "Колонка Marshall Emberton", 12200, 16890, 8);
        Add(Category.Power, "PW-1495", "Сетевой фильтр APC", 1940, 2890, 9);
        Add(Category.Storage, "SD-1508", "SSD WD Black SN850X", 12170, 17090, 10);
        Add(Category.Network, "NW-1521", "Патч-корд Cat 6 3 м", 180, 490, 11);
        Add(Category.Peripherals, "PC-1534", "Клавиатура Logitech MX Keys", 7800, 11490, 12);
        Add(Category.Audio, "AU-1547", "Аудиоинтерфейс Scarlett Solo", 10320, 14990, 8);
        return products.ToArray();
    }
}
