namespace AppShell.Avalonia.Inventory.ViewModels;

using System.Globalization;
using Domain;

public static class Words
{
    internal static CultureInfo Culture { get; } = CultureInfo.GetCultureInfo("ru-RU");
    public const string InvalidLine = "Проверьте количество и цену в каждой строке.";
    public const string EmptyDraft = "Сначала добавьте товары в документ.";
    public const string Receipt = "Приёмка";
    public const string Sale = "Продажа";
    public const string Purchase = "Закупка";
    public const string Reserve = "Резерв";
    public const string Transfer = "Перемещение";
    public const string Count = "Инвентаризация";
    public const string WriteOff = "Списание";
    public const string PriceLabel = "Цена, ₽";
    public const string SupplierLabel = "Поставщик";
    public const string ClientLabel = "Покупатель";
    public const string ReasonLabel = "Основание";
    public const string SaveError = "Не удалось записать изменения. Обновите журнал и проверьте доступ к файлу.";

    public const string LoadError =
        "Не удалось прочитать данные. Проверьте доступ к файлу или запустите приложение повторно.";

    public const string ResetPrompt = "Удалить все изменения на этом устройстве и вернуть демоданные?";
    public const string DiscardPrompt = "В документе есть изменения. Выйти без сохранения?";
    public const string CancelPrompt = "Отменить заказ? Связанные резервы и ожидания будут сняты.";
    public const string Completed = "Документ проведён";
    public const string Cancelled = "Заказ отменён";
    public const string ProductSaved = "Карточка товара сохранена";
    public const string NeedsRefresh = "Журнал изменился. Откройте документ заново.";
    public const string MoneyFormat = "{0} ₽";
    public const string PiecesFormat = "{0} шт.";
    public const string FreeFormat = "Доступно {0} шт.";
    public const string ExpectedFormat = "В пути {0} шт.";
    public const string ShortageFormat = "Минимум {0} шт.";
    public const string TotalFormat = "{0} поз. · {1} шт.";
    public const string TransferFormat = "{0} → {1}";
    public const string NumberFormat = "№ {0:0000}";
    public const string DatesFormat = "{0} – {1}";
    public const string MarginFormat = "{0:0.#}%";
    public const string ChangeFormat = "{0:+0.#;-0.#;0}%";
    public const string AddItem = "Новый товар";
    public const string EditItem = "Изменить товар";

    public static string Money(decimal amount) => string.Format(MoneyFormat,
        amount.ToString(amount == decimal.Truncate(amount) ? "N0" : "N2", Culture));

    public static string Number(decimal amount) => amount.ToString("0.##", Culture);
    public static string Pcs(long count) => string.Format(PiecesFormat, count.ToString("N0", Culture));
    public static string Date(DateOnly day) => day.ToString("d MMM", Culture).TrimEnd('.');
    public static string LongDate(DateOnly day) => day.ToString("dddd, d MMMM yyyy", Culture);

    public static decimal? ReadPrice(string value) =>
        decimal.TryParse(value.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture,
            out var price) && price <= StockBook.PriceLimit && decimal.Round(price, 2) == price
            ? price
            : null;

    public static string Label(this Warehouse warehouse) => warehouse switch
    {
        Warehouse.Central => "Центральный",
        Warehouse.Shop => "Шоурум",
        Warehouse.Distribution => "Северный",
        _ => throw new ArgumentOutOfRangeException(nameof(warehouse))
    };

    public static string Label(this Operation kind) => kind switch
    {
        Operation.Receipt => Receipt, Operation.Purchase => Purchase, Operation.Sale => Sale,
        Operation.Transfer => Transfer, Operation.Reserve => Reserve, Operation.Count => Count,
        Operation.WriteOff => WriteOff, _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    public static string Label(this Category category) => category switch
    {
        Category.Network => "Сети", Category.Audio => "Аудио", Category.Peripherals => "Периферия",
        Category.Power => "Питание", Category.Storage => "Накопители", Category.Displays => "Мониторы",
        _ => throw new ArgumentOutOfRangeException(nameof(category))
    };
}
