'use strict';
choices('performance',
    'Сравните три способа адаптации. Смотрите, какой элемент меняет размер и кто на него подписан.|Compare three approaches. Identify the element being measured and what listens to it.', [
    ['Меню|Menu',['AppShell','MinWidth','Rail / Sidebar'],
        `<shell:AppShell.NavigationLayouts>
  <shell:NavigationLayout Menu="Rail" Width="72" Placement="Left" />
  <shell:NavigationLayout MinWidth="1040" Menu="Sidebar"
                          Placement="Left" Width="224" />
</shell:AppShell.NavigationLayouts>`,
        'AppShell проверяет собственную ширину. При 1040 DIP срабатывает второе правило. В обоих вариантах остаётся тот же раздел.|AppShell checks its own width. The second rule takes effect at 1040 DIP. The same section stays active in both layouts.'],
    ['Шапка|Header',['Grid.Styles','SearchBar','TextBlock.caption'],localSearchBar,
        'Стиль действует только в поддереве шапки. Список находится за его пределами, даже если в нём встречаются элементы с классом caption.|The style is scoped to the header. The list sits outside it, even if a list item has the caption class.'],
    ['Класс|Class',['SizeChanged','compact','TextBlock.caption'],resizeHandler,
        'Обработчик получает изменение ширины. Класс добавляется и снимается при переходе через порог. Разметка приведена ниже.|The handler receives width changes. Crossing the threshold adds or removes the class. The matching XAML is shown below.']
]);
