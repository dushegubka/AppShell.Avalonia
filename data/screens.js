'use strict';
const screens={
    'policy-duration':[
        ['notify-both','После Show both видны оба тоста.|Both notices are visible after Show both.'],
        ['notify-long','Через три секунды Saved исчезает. Review requested остаётся до конца своих 12 секунд.|Saved expires after three seconds. Review requested stays for its 12-second duration.']
    ],
    toolkit:[
        ['toolkit-empty','Введите номер заказа|Enter an order number'],
        ['toolkit-ready','Заказ 42, выбор доступен|Order 42, selection enabled'],
        ['toolkit-choice','Выбор доставки|Delivery options'],
        ['toolkit-courier','Выбран курьер|Courier selected'],
        ['toolkit-pickup','Выбран самовывоз|Pickup selected']
    ],
    'rail': [["iris-inline","Windows · Раскрытое меню Inline оставляет место странице.|Windows · The expanded inline menu shares space with the page."],["iris-overlay","Windows · В режиме Overlay разделы показаны поверх документа.|Windows · Overlay draws the menu above the document."]],
    'search': [["iris-search","Windows · Поиск открыт поверх документа. Видны границы панели и затемнение.|Windows · The search drawer covers the document. Note the panel bounds and dimmed background."]],
    'motion': [["iris-search","Windows · Поиск открыт поверх документа. Видны границы панели и затемнение.|Windows · The search drawer covers the document. Note the panel bounds and dimmed background."]],
    'drawers': [["iris-search","Windows · Поиск открыт поверх документа. Видны границы панели и затемнение.|Windows · The search drawer covers the document. Note the panel bounds and dimmed background."]],
    'filters': [["iris-sheet","Windows · Нижняя панель ограничена по ширине. Сверху видна ручка.|Windows · A sheet with a width cap and a visible handle."],["iris-narrow","Windows · При ширине 560 DIP панель фильтров занимает всю ширину окна.|Windows · At 560 DIP the filters span the width of the window."]],
    'sheets': [["iris-sheet","Windows · Нижняя панель ограничена по ширине. Сверху видна ручка.|Windows · A sheet with a width cap and a visible handle."],["iris-narrow","Windows · При ширине 560 DIP панель фильтров занимает всю ширину окна.|Windows · At 560 DIP the filters span the width of the window."]],
    'mail': [["iris-message","Windows · Выбрано письмо Weekend trip. Такое состояние можно сохранить перед закрытием окна.|Windows · Weekend trip is selected. This is a state to capture before closing the window."],["iris-attachment","Windows · После перехода из письма видно вложение с деталями поездки.|Windows · The itinerary attachment is open in the reader."]],
    'debounce': [["iris-retry","Windows · После ошибки поиска доступна кнопка Retry.|Windows · A failed city search enables Retry."],["iris-success","Windows · Результат поиска появился после паузы во вводе.|Windows · A pause after typing triggers a city lookup."]],
    'restarts': [["iris-retry","Windows · После ошибки поиска доступна кнопка Retry.|Windows · A failed city search enables Retry."]],
    'lifecycle': [["iris-success","Windows · Результат поиска появился после паузы во вводе.|Windows · A pause after typing triggers a city lookup."]],
    'restore': [["iris-message","Windows · Выбрано письмо Weekend trip. Такое состояние можно сохранить перед закрытием окна.|Windows · Weekend trip is selected. This is a state to capture before closing the window."]],
    'state': [["iris-message","Windows · Выбрано письмо Weekend trip. Такое состояние можно сохранить перед закрытием окна.|Windows · Weekend trip is selected. This is a state to capture before closing the window."]],
    'forward': [["iris-inbox","Windows · Пока письмо не выбрано, область чтения свободна. Кнопки истории находятся справа сверху.|Windows · The reading pane is empty until a message is selected. History controls are at the top right."]],
    'form-link': [["iris-delivery","Windows · Форма адреса доставки открылась с заполненным полем.|Windows · The delivery form opened with a prefilled field."]],
    'dispatch': [["iris-delivery","Windows · Форма адреса доставки открылась с заполненным полем.|Windows · The delivery form opened with a prefilled field."]],
    'shortcut': [["iris-dialog","Открытый диалог переименования. Документ под ним остаётся на экране.|The rename dialog keeps the underlying document on screen."]],
    'dialogs': [["iris-dialog","Открытый диалог переименования. Документ под ним остаётся на экране.|The rename dialog keeps the underlying document on screen."]],
    'dismissal': [["iris-dialog","Открытый диалог переименования. Документ под ним остаётся на экране.|The rename dialog keeps the underlying document on screen."]],
    'anchor': [["iris-small","Windows · В узком окне кнопка Rename in popup служит точкой привязки редактора.|Windows · In a narrow window, Rename in popup anchors the editor."]],
    'popups': [["iris-small","Windows · В узком окне кнопка Rename in popup служит точкой привязки редактора.|Windows · In a narrow window, Rename in popup anchors the editor."]],
    'scope': [["iris-toast","Поле ввода в тосте над текущей страницей.|An interactive toast with an input field over the page."]],
    'toasts': [["iris-toast","Поле ввода в тосте над текущей страницей.|An interactive toast with an input field over the page."]],
    'position': [["iris-position","Windows · Координаты тоста отсчитываются от левого верхнего угла.|Windows · Toast coordinates start at the upper left."]],
    'grip': [["iris-sheet","Windows · Нижняя панель ограничена по ширине. Сверху видна ручка.|Windows · A sheet with a width cap and a visible handle."],["iris-narrow","Windows · При ширине 560 DIP панель фильтров занимает всю ширину окна.|Windows · At 560 DIP the filters span the width of the window."]],
    'surface-styles': [["iris-sheet","Windows · Нижняя панель ограничена по ширине. Сверху видна ручка.|Windows · A sheet with a width cap and a visible handle."]],
    'reports': [["iris-report","Windows · Отчёт о доставке в разделе Reports.|Windows · Delivery details in the Reports section."]],
    'windows': [["iris-report","Windows · Отчёт о доставке в разделе Reports.|Windows · Delivery details in the Reports section."]],
    'lazy': [["iris-report","Windows · Отчёт о доставке в разделе Reports.|Windows · Delivery details in the Reports section."]],
    'minimal': [["iris-home","Windows · Несколько разделов соседствуют с одной открытой страницей.|Windows · Several sections share a shell with one active page."]],
    'start': [["orders","Orders · Начальная страница с кнопкой заказа|Orders · Start page with the order button"],["order42","Orders · Открытая карточка заказа № 42|Orders · Order #42 details"],["settings","Settings · Настройки приложения|Settings · Application settings"]],
    'layouts': [["iris-rail","Windows · Rail оставляет видимыми значки разделов.|Windows · Rail keeps section icons visible."],["iris-bar","Windows · Bar размещает основные разделы у нижнего края.|Windows · Bar places frequent destinations at the bottom."],["iris-drawer","Windows · Drawer раскрыт у правого края.|Windows · Drawer opens on the right."],["iris-tabs","Windows · Tabs в верхней части окна.|Windows · Tabs at the top."],["iris-wide","Windows · Sidebar показывает значки вместе с названиями.|Windows · Sidebar displays icons and labels."]],
    'sections': [["iris-expanded","Windows · В боковой панели раскрыта группа разделов.|Windows · An expanded group in the sidebar."]],
    'secondary': [["iris-secondary","Windows · Внизу выбран Section. Переключатель работает внутри области с собственным списком вкладок.|Windows · Section is selected at the bottom. This switcher has its own set of tabs."]],
    'guard': [["iris-page","Редактор открытого документа. Его можно защитить проверкой ухода.|An open document editor where a leave guard can protect changes."]],
    'adaptive-address': [["iris-adaptive","Windows · Адрес доставки в нижней панели узкого окна.|Windows · The delivery address in a narrow window’s bottom sheet."],["iris-delivery","Windows · Форма адреса доставки открылась с заполненным полем.|Windows · The delivery form opened with a prefilled field."]],
    'toast-hover': [["iris-notice","Windows · Временное уведомление справа внизу. Наведите мышь в SampleApp, чтобы остановить отсчёт.|Windows · A timed notification at the lower right. Hover in SampleApp to pause it."]],
    'members': [["iris-meeting","Windows · Родительская форма встречи до открытия списка участников.|Windows · The meeting form before opening participant selection."],["iris-participants","Windows · Выбор участников во вложенном диалоге.|Windows · Selecting participants in a child dialog."]],
    'child-draft': [["iris-meeting","Windows · Родительская форма встречи до открытия списка участников.|Windows · The meeting form before opening participant selection."],["iris-participants","Windows · Выбор участников во вложенном диалоге.|Windows · Selecting participants in a child dialog."]],
    'menu-history': [["iris-bar","Windows · Bar размещает основные разделы у нижнего края.|Windows · Bar places frequent destinations at the bottom."],["iris-rail","Windows · Rail оставляет видимыми значки разделов.|Windows · Rail keeps section icons visible."]]
};
function gallery(id){
    const example=recipes.find(r=>r.id===id && r.photo);
    const photos=example ? example.photo.split(',').map(key=>irisPhotos.get('iris-'+key)) : screens[id];
    if(!photos)return '';
    const html=photos.map(([name,caption])=>{
        const src='assets/screens/'+name+'.png';
        return `<figure><a href="${src}" target="_blank" rel="noopener"><img src="${src}" alt="${esc(t(caption))}"></a>
           <figcaption>${esc(t(caption))}</figcaption></figure>`;
    }).join('');
    return `<section class="captures"><h2>${['start','policy-duration','toolkit'].includes(id)?'OrderDesk · Windows · Light':'SampleApp · Windows · Iris'}</h2>
      <p>${example?T('Пример того же механизма в SampleApp. Содержимое и настройки могут отличаться от рецепта.','The same mechanism in SampleApp. Content and settings may differ from this recipe.'):T('Нажмите на изображение, чтобы открыть его в полном размере.','Select an image to open it at full size.')}</p>
      <div>${html}</div></section>`;
}
const irisPhotos=new Map(Object.values(screens).flat().map(pair=>[pair[0],pair]));
