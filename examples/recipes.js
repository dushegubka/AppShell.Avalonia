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
    ['С возвратом|Return enabled','Signature > Back > Settings > Back > Заявка|Request',0,'Первое нажатие Back вернёт со страницы подписи к настройкам, второе — к заявке.|Press Back once to return from Signature to Settings and again to return to the request.'],
    ['Без флага|Default','Signature > Back > Настройки|Settings',1,'Back вернёт к настройкам. Без флага возврата переход к заявке не задан.|Back returns to Settings. Without the return flag, Back has no route from Settings to the request.']);
compareRecipe('menu-history','Измените ширину с открытой карточкой товара № 17.|Resize while item 17 is open.',
    ['719 DIP','Compact > Catalog > #17',0,'В режиме Compact рамка окружает стандартные пункты меню. Карточка № 17 остаётся открытой.|In Compact mode, the border surrounds the standard menu items. Item 17 stays open.'],
    ['720 DIP','Rail > Catalog > #17',1,'Изменилась только навигация. Back откроет каталог.|Only the menu changed. Back returns to the catalog.']);
compareRecipe('document-window','Проследите, где остаётся смета при работе со вторым окном.|Track the estimate while using a second window.',
    ['Открыть|Open','A · Смета|A · Estimate > B · Договор|B · Contract',0,'Окно B получило отдельную сессию.|Window B received a dedicated session.'],
    ['Закрыть B|Close B','B · Closed > A · Смета|A · Estimate',1,'Завершилась задача closed. История A сохранена.|The closed task completed. History in A is intact.']);
compareRecipe('adaptive-address','Сравните размещение формы на границе ширины хоста.|Compare the two placements at the host width threshold.',
    ['699 DIP','699 > BottomSheet > Cancel',0,'После отмены адрес остался прежним.|Cancel kept the original address.'],
    ['700 DIP','700 > Dialog > Completed',1,'На пороге включается широкий режим. В этом сценарии адрес подтверждён.|The threshold activates wide mode. Here the user accepts the address.']);
compareRecipe('child-draft','В накладной три позиции. Выберите исход дочерней формы.|The waybill has three lines. Choose how the child form ends.',
    ['Отменить|Cancel','3 × A > Cancel > 3 × A',0,'В накладной по-прежнему три позиции с адресом A.|All three lines on the waybill still use address A.'],
    ['Выбрать B|Choose B','3 × A > Completed > 3 × B',1,'Обновился только адрес. Все три позиции сохранились.|Only the address changed. All three lines remain.']);
compareRecipe('toast-hover','Сравните, как идёт отсчёт, пока указатель над тостом и после того, как его отвели.|Compare the countdown while the pointer is over the toast and after it leaves.',
    ['Удерживать|Hover','4 s > 3 s > 3 s',0,'Пока указатель над тостом, таймер стоит на отметке 3 с.|The timer pauses at three seconds while the pointer is over the toast.'],
    ['Увести мышь|Leave','3 s > 2 s > 1 s > 0 s',1,'Отсчёт продолжается с остатка без перезапуска.|The timer resumes without resetting.']);
compareRecipe('toast-overload','Сравните доставку уведомлений, когда место на экране свободно и когда оно занято.|Send a notification with one slot available or occupied.',
    ['Свободно|Free','0/1 > 1/1 > Toast',0,'Сообщение видно на экране и доступно в журнале.|The message appears on screen and stays in the log.'],
    ['Занято|Occupied','1/1 > QueueFull > +1',1,'Первый тост остаётся на экране. Для второго увеличился счётчик.|The first toast stays visible. The second increments the badge.']);
