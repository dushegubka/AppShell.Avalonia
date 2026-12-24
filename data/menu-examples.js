'use strict';
const insetPanel=`    <ControlTheme x:Key="InsetPanel" TargetType="Border">
      <Setter Property="Background" Value="{DynamicResource Shell.Control}" />
      <Setter Property="BorderBrush" Value="{DynamicResource Shell.Edge}" />
      <Setter Property="BorderThickness" Value="1" />
      <Setter Property="CornerRadius" Value="20" />
    </ControlTheme>`;
const projectRow=`    <DataTemplate x:Key="ProjectRow" x:DataType="sections:ShellNavigationItem">
      <Grid ColumnDefinitions="Auto,*,Auto" ColumnSpacing="10">
        <ContentPresenter Content="{Binding Section.Icon}"
                          ContentTemplate="{Binding Section.IconTemplate}" />
        <TextBlock Grid.Column="1" Text="{Binding Section.Header}"
                   TextTrimming="CharacterEllipsis" FontWeight="SemiBold" />
        <TextBlock Grid.Column="2" Text="{Binding Section.Badge}"
                   Foreground="{DynamicResource Shell.Accent}" />
      </Grid>
    </DataTemplate>`;
const fullRow=`    <shell:AppShell.ItemContainerTheme>
      <ControlTheme TargetType="TabItem"
                    BasedOn="{StaticResource AppShell.NavigationTabTheme}">
        <Style Selector="^:sidebar /template/ ContentPresenter#PART_HeaderPresenter">
          <Setter Property="HorizontalContentAlignment" Value="Stretch" />
        </Style>
      </ControlTheme>
    </shell:AppShell.ItemContainerTheme>`;
const outlined=`    <shell:AppShell.ItemContainerTheme>
      <ControlTheme TargetType="TabItem"
                    BasedOn="{StaticResource AppShell.NavigationTabTheme}">
        <Setter Property="BorderThickness" Value="2" />
        <Setter Property="BorderBrush" Value="Transparent" />
        <Style Selector="^:selected">
          <Setter Property="BorderBrush" Value="{DynamicResource Shell.Accent}" />
          <Setter Property="Background" Value="{DynamicResource Shell.Selected}" />
        </Style>
      </ControlTheme>
    </shell:AppShell.ItemContainerTheme>`;
const stripe=`    <shell:AppShell.ItemContainerTheme>
      <ControlTheme TargetType="TabItem"
                    BasedOn="{StaticResource AppShell.NavigationTabTheme}">
        <Setter Property="BorderThickness" Value="3,0,0,0" />
        <Setter Property="BorderBrush" Value="Transparent" />
        <Setter Property="CornerRadius" Value="0,10,10,0" />
        <Style Selector="^:selected">
          <Setter Property="BorderBrush" Value="{DynamicResource Shell.Accent}" />
        </Style>
      </ControlTheme>
    </shell:AppShell.ItemContainerTheme>`;
const pills=`    <shell:AppShell.ItemContainerTheme>
      <ControlTheme TargetType="TabItem"
                    BasedOn="{StaticResource AppShell.NavigationTabTheme}">
        <Style Selector="^:tabs">
          <Setter Property="CornerRadius" Value="22" />
          <Setter Property="BorderThickness" Value="0" />
          <Setter Property="Padding" Value="18,9" />
        </Style>
        <Style Selector="^:tabs:selected">
          <Setter Property="Background" Value="{DynamicResource Shell.Selected}" />
        </Style>
      </ControlTheme>
    </shell:AppShell.ItemContainerTheme>`;
const menuPalettes={
    mint:['#006557','#CFF3E9','#E0F5EF','#72E2C7','#16483F','#1B3836'],
    violet:['#6036BA','#EEE6FF','#F4EFFF','#D0B8FF','#492D78','#382E56'],
    ember:['#A03D0B','#FFE3CE','#FFF0E6','#FFB984','#612F1B','#48291F']
};
function paletteXaml(name){
    if(!name)return '';
    const brushes=['Shell.Accent','Shell.Selected','Shell.Hover'];
    const variants=['Light','Dark'].map((theme,i)=>`      <ResourceDictionary x:Key="${theme}">
${brushes.map((key,j)=>`        <SolidColorBrush x:Key="${key}" Color="${menuPalettes[name][3*i+j]}" />`).join('\n')}
      </ResourceDictionary>`);
    return `    <ResourceDictionary.ThemeDictionaries>
${variants.join('\n')}
    </ResourceDictionary.ThemeDictionaries>`;
}
window.menuExamples=[
    {id:'even',menu:'Bar',title:'На всю ширину|Full width',palette:'mint',
        note:'Каждый раздел получает одинаковое место. Уберите Stretch и панель сможет сузиться до своего содержимого. На тесном экране проверьте кнопку «Ещё».|Each destination gets an equal slot. Omitting Stretch lets the bar shrink to its content. Check the overflow button on narrow screens.',
        layout:`<shell:NavigationLayout Menu="Bar" Placement="Bottom"
    HorizontalAlignment="Stretch" Distribution="Equal"
    Labels="Always" Padding="8" Spacing="6" />`},
    {id:'float',menu:'Bar',title:'Плавающая панель|Floating bar',palette:'violet',resources:insetPanel,
        note:'Панель центрирована и отделена от краёв окна. Подпись видна только у выбранного раздела. При собственной теме поверхности выравнивание задано явно.|The bar is centered and inset from the window edges. Only the selected tab shows a label. Alignment is explicit because the surface has a custom theme.',
        layout:`<shell:NavigationLayout Menu="Bar" Placement="Bottom"
    IsFloating="True" HorizontalAlignment="Center"
    Theme="{StaticResource InsetPanel}" Labels="SelectedOnly"
    Distribution="Compact" Margin="12" Padding="6" Spacing="8" />`},
    {id:'line',menu:'Tabs',title:'Подчёркивание|Underline',palette:'ember',noIcons:true,
        note:'Встроенная тема Tabs рисует линию у выбранной вкладки цветом Shell.Accent. Текстовые заголовки занимают столько места, сколько им нужно.|The built-in Tabs theme uses Shell.Accent for the active underline. Text headers take their natural width.',
        layout:`<shell:NavigationLayout Menu="Tabs" Placement="Top"
    Distribution="Compact" Spacing="8" Padding="12,4" />`},
    {id:'pills',menu:'Tabs',title:'Скруглённые вкладки|Rounded tabs',palette:'violet',container:pills,noIcons:true,
        note:'У выбранной вкладки вместо линии появилась заливка. Радиус и рамка заданы у TabItem, поэтому соседние элементы не сдвигаются при выборе.|The current tab has a filled background. Each TabItem has the same radius and border width, so selection keeps neighboring tabs in place.',
        layout:`<shell:NavigationLayout Menu="Tabs" Placement="Top"
    HorizontalAlignment="Center" Distribution="Compact"
    Spacing="6" Margin="12" Padding="5" CornerRadius="26" />`},
    {id:'compact',menu:'Rail',title:'Слева, со сдвигом|Left, inline',palette:'mint',
        note:'Раскройте Rail. Ширина меняется с 76 до 208 DIP и рабочая область сужается. Подписи появляются при раскрытии.|Expand the rail. Its width changes from 76 to 208 DIP, making the content narrower. Labels appear on expansion.',
        layout:`<shell:NavigationLayout Menu="Rail" Placement="Left"
    Width="76" ExpandedWidth="208" Labels="Never"
    ShowExpandButton="True" ExpansionMode="Inline" Spacing="6" />`},
    {id:'right',menu:'Rail',title:'Справа, поверх|Right, overlay',palette:'violet',resources:insetPanel,
        note:'В свёрнутом виде справа остаётся узкая полоса. Раскрытое меню накрывает страницу. Back сначала сворачивает меню.|The compact strip stays on the right. Expanding covers the page. Back collapses the menu first.',
        layout:`<shell:NavigationLayout Menu="Rail" Placement="Right"
    IsFloating="True" Theme="{StaticResource InsetPanel}"
    Width="92" ExpandedWidth="236" Labels="Never" Margin="8" Padding="6"
    ShowExpandButton="True" ExpansionMode="Overlay" Spacing="4" />`},
    {id:'list',menu:'Sidebar',title:'Слева с индикатором|Left indicator',palette:'ember',container:stripe,
        note:'Полоса слева выделяет активную строку. У всех строк есть одинаковое место для границы, меняется только её цвет.|A stripe marks the active row. All rows reserve the same space for their border. Only its color changes.',
        layout:`<shell:NavigationLayout Menu="Sidebar" Placement="Left"
    Width="198" Padding="10" Spacing="4" />`},
    {id:'counts',menu:'Sidebar',title:'Со счётчиками|With counts',palette:'mint',resources:insetPanel+'\n'+projectRow,badges:true,container:fullRow,
        note:'В этой раскладке внешний Border получает тему InsetPanel, а шаблон ProjectRow выравнивает счётчики по правому краю. У Settings нет счётчика.|The outer Border uses InsetPanel and ProjectRow aligns counts on the right. Settings has no count.',
        layout:`<shell:NavigationLayout Menu="Sidebar" Placement="Left"
    Theme="{StaticResource InsetPanel}" ItemTemplate="{StaticResource ProjectRow}"
    Width="226" Margin="10" Padding="8" Spacing="4" />`},
    {id:'plain',menu:'Drawer',title:'Слева, с подписями|Left, with labels',palette:'mint',
        note:'Кнопка меню показывает список слева. Страница остаётся под ним. Нажатие Back закрывает меню и сохраняет текущую страницу.|The menu button reveals a list on the left. The page stays underneath. Back closes the menu and keeps the current page.',
        layout:`<shell:NavigationLayout Menu="Drawer" Placement="Left"
    Width="228" Labels="Always" Padding="12" Spacing="6" />`},
    {id:'outline',menu:'Drawer',title:'Справа, с рамкой|Right, outlined',palette:'violet',container:outlined,badges:true,
        note:'Меню выезжает справа. Вокруг выбранного пункта рисуется рамка. При смене раздела её толщина остаётся постоянной.|The drawer opens on the right. A border outlines the current item and keeps the same thickness when the selection changes.',
        layout:`<shell:NavigationLayout Menu="Drawer" Placement="Right"
    Width="252" Padding="14" Spacing="8" />`}
];

window.adaptiveMenu={
    id:'adaptive',palette:'mint',resources:insetPanel+'\n'+projectRow,container:fullRow,
    layout:`<shell:NavigationLayout Menu="Bar" Placement="Bottom"
    Distribution="Equal" HorizontalAlignment="Stretch"
    Labels="SelectedOnly" Padding="6" />
<shell:NavigationLayout MinWidth="600" Menu="Rail" Placement="Left"
    Width="76" ExpandedWidth="208" ShowExpandButton="True"
    ExpansionMode="Overlay" Labels="Never" />
<shell:NavigationLayout MinWidth="900" Menu="Sidebar" Placement="Left"
    Theme="{StaticResource InsetPanel}" ItemTemplate="{StaticResource ProjectRow}"
    Width="226" Margin="10" Padding="8" Spacing="4" />`
};
const menuSections=[
    ['orders','Orders','M3 4H21V20H3Z M7 9H17 M7 14H13','12'],
    ['stock','Stock','M2 7L12 2L22 7V17L12 22L2 17Z M2 7L12 12L22 7 M12 12V22','8'],
    ['reports','Reports','M3 3V21H22 M8 16V10 M14 16V5 M20 16V8','3'],
    ['settings','Settings','M2 7H8 M14 7H22 M2 17H12 M18 17H22 M8 7A3 3 0 1 0 14 7A3 3 0 1 0 8 7 M12 17A3 3 0 1 0 18 17A3 3 0 1 0 12 17','']
];
function menuSection(variant,[id,label,path,count]){
    const badge=variant.badges&&count?` Badge="${count}"`:'';
    const icon=variant.noIcons?'':`
      <sections:ShellSection.Icon>
        <Path Theme="{StaticResource MenuIcon}" Data="${path}" />
      </sections:ShellSection.Icon>`;
    const page=id==='orders'?`<StackPanel Margin="24,12" Spacing="12">
          <TextBlock Text="Open orders" FontSize="24" FontWeight="SemiBold" />
          <Border Background="{DynamicResource Shell.Control}" Padding="16" CornerRadius="12">
            <Grid ColumnDefinitions="*,Auto">
              <TextBlock Text="Order #42" />
              <TextBlock Grid.Column="1" Text="Ready to ship"
                         Foreground="{DynamicResource Shell.Accent}" />
            </Grid>
          </Border>
        </StackPanel>`:`<TextBlock Margin="24" Text="${label}" />`;
    return `    <sections:ShellSection Id="${id}" Header="${label}"${badge}>${icon}
      <ContentPage Header="${label}">
        ${page}
      </ContentPage>
    </sections:ShellSection>`;
}
function menuLayout(variant){
    const rules=variant.layout.split('\n').map(l=>'      '+l).join('\n');
    return `    <shell:AppShell.NavigationLayouts>
${rules}
    </shell:AppShell.NavigationLayouts>`;
}
function menuResources(variant){
    const icon=variant.noIcons?'':`    <ControlTheme x:Key="MenuIcon" TargetType="Path">
      <Setter Property="Width" Value="20" />
      <Setter Property="Height" Value="20" />
      <Setter Property="Stretch" Value="Uniform" />
      <Setter Property="Stroke" Value="{DynamicResource Shell.Accent}" />
      <Setter Property="StrokeThickness" Value="1.7" />
      <Setter Property="StrokeLineCap" Value="Round" />
      <Setter Property="StrokeJoin" Value="Round" />
    </ControlTheme>`;
    const body=[paletteXaml(variant.palette),icon,variant.resources].filter(Boolean).join('\n');
    return `  <Window.Resources>
    <ResourceDictionary>
${body.split('\n').map(line=>'  '+line).join('\n')}
    </ResourceDictionary>
  </Window.Resources>`;
}
function menuWindow(variant,theme='Light'){
    const root=`<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:shell="using:AppShell.Avalonia.Controls"
        xmlns:sections="using:AppShell.Avalonia.Controls.Sections"
        x:Class="OrderDesk.MainWindow"
        Title="OrderDesk" Width="${variant.width||640}" Height="352"
        RequestedThemeVariant="${theme}">`;
    return [root,menuResources(variant),'  <shell:AppShell x:Name="Shell">',
        menuLayout(variant),variant.container,...menuSections.map(row=>menuSection(variant,row)),
        '  </shell:AppShell>','</Window>'].filter(Boolean).join('\n');
}
function menuPhoto(variant,theme,open){
    return `menu-${variant.id}-${theme.toLowerCase()}${open?'-open':''}`;
}
