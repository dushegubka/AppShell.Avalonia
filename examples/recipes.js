'use strict';
function compareRecipe(id, task, ...cases) {
    const sections = recipes.find(recipe => recipe.id === id).sections;
    choices(id, task, cases.map(([label, trace, section, outcome]) =>
        [label, trace.split(' > '), sections[section][2], outcome]));
}
compareRecipe('checkout','Разрешите или запретите уход со страницы доставки.|Allow or block leaving the shipping step.',
    ['Разрешить|Allow','ReplaceStackAsync > Completed > Чек|Receipt',0,'Чек стал корнем. В истории больше нет оплаты.|The receipt is the root. Payment has left the stack.'],
    ['Запретить|Block','Rejected > Корзина|Basket > Доставка|Shipping > Оплата|Payment',1,'Платёж уже прошёл. Восстановите доступ к чеку по его номеру.|Payment already succeeded. Recover the receipt using its ID.']);
compareRecipe('section-return','Сравните, куда ведёт Back из одной и той же настройки.|Compare Back destinations from the same setting.',
    ['С возвратом|Return enabled','Signature > Back > Settings > Back > Заявка|Request',0,'Первый Back снимает подпись, второй с корня настроек возвращает к заявке.|Back pops Signature first. Back at the settings root returns to the request.'],
    ['Без флага|Default','Signature > Back > Настройки|Settings',1,'В этом примере под страницей подписи была главная страница настроек.|In this example the settings root was under Signature.']);
compareRecipe('menu-history','Измените ширину с открытой карточкой товара № 17.|Resize while item 17 is open.',
    ['719 DIP','Compact > Catalog > #17',0,'Пользовательская рамка окружает штатные пункты.|The custom border wraps the standard items.'],
    ['720 DIP','Rail > Catalog > #17',1,'Изменилась только навигация. Back откроет каталог.|Only the menu changed. Back returns to the catalog.']);
compareRecipe('document-window','Проследите, где остаётся смета при работе со вторым окном.|Track the estimate while using a second window.',
    ['Открыть|Open','A · Смета|A · Estimate > B · Договор|B · Contract',0,'Окно B получило отдельную сессию.|Window B received a dedicated session.'],
    ['Закрыть B|Close B','B · Closed > A · Смета|A · Estimate',1,'Завершилась задача closed. История A сохранена.|The closed task completed. History in A is intact.']);
compareRecipe('adaptive-address','Сравните размещение формы на границе ширины хоста.|Compare the two placements at the host width threshold.',
    ['699 DIP','699 > BottomSheet > Cancel',0,'Закрытие без подтверждения оставляет прежнюю строку.|Canceling leaves the original string unchanged.'],
    ['700 DIP','700 > Dialog > Completed',1,'На пороге включается широкий режим. В этом сценарии адрес подтверждён.|The threshold activates wide mode. Here the user accepts the address.']);
compareRecipe('child-draft','В накладной три позиции. Выберите исход дочерней формы.|The waybill has three lines. Choose how the child form ends.',
    ['Отменить|Cancel','3 × A > Cancel > 3 × A',0,'Родитель снова виден. Адрес A не менялся.|The parent is visible again. Address A is unchanged.'],
    ['Выбрать B|Choose B','3 × A > Completed > 3 × B',1,'Обновился только адрес. Все три позиции сохранились.|Only the address changed. All three lines remain.']);
compareRecipe('toast-hover','Сравните отсчёт при наведении на первой секунде.|Compare countdowns when hovering after one second.',
    ['Удерживать|Hover','4 s > 3 s > 3 s',0,'Пока указатель над тостом, три секунды остаются в запасе.|Three seconds remain while hovering.'],
    ['Увести мышь|Leave','3 s > 2 s > 1 s > 0 s',1,'Отсчёт продолжается с остатка без перезапуска.|The timer resumes without resetting.']);
compareRecipe('toast-overload','Отправьте уведомление при разных состояниях одного слота.|Send a notification with one slot available or occupied.',
    ['Свободно|Free','0/1 > 1/1 > Toast',0,'Сообщение видно на экране и доступно в журнале.|The message appears on screen and stays in the log.'],
    ['Занято|Occupied','1/1 > QueueFull > +1',1,'Первый тост остаётся на экране. Для второго увеличился счётчик.|The first toast stays visible. The second increments the badge.']);
