'use strict';

// Short samples that change as the reader uses the simulator.
const labPlaces = {
    shell:'ViewModels/OrdersViewModel.cs · OpenAsync', minimal:'MainWindow.axaml.cs · OpenOrder',
    layouts:'MainWindow.axaml · AppShell.NavigationLayouts', rail:'MainWindow.axaml · AppShell.NavigationLayouts',
    sections:'MainWindow.axaml.cs · MainWindow()', lazy:'MainWindow.axaml.cs · MainWindow()',
    drawers:'MainWindow.axaml · AppShell.Drawers',search:'MainWindow.axaml · AppShell.Drawers',
    secondary:'MainWindow.axaml · AppShell.Header', panes:'Views/FlightsPage.axaml.cs · PaneGroup',
    navigation:'ViewModels/LibraryViewModel.cs · NavigateAsync',forward:'ViewModels/LibraryViewModel.cs · NavigateAsync',
    options:'ViewModels/ProductsViewModel.cs · OpenAsync',double:'ViewModels/ProductsViewModel.cs · OpenAsync',
    back:'Views/EditorPage.axaml.cs · EditorPage()', guard:'Views/DraftPage.axaml.cs · DraftPage()',
    selection:'ViewModels/FolderViewModel.cs · ClearSelectionCommand',
    regions:'ViewModels/MapViewModel.cs · Details', mail:'ViewModels/MailboxViewModel.cs · Reader',
    events:'Services/NavigationObserver.cs · Subscribe',telemetry:'Services/NavigationObserver.cs · Subscribe',
    generator:'ViewModels/CatalogViewModel.cs · OpenAsync',view:'ViewModels/CatalogViewModel.cs · OpenAsync',
    results:'ViewModels/TeamViewModel.cs · ChooseOwnerAsync',picker:'ViewModels/DatePickerViewModel.cs · SelectAsync',
    state:'Services/NoteState.cs · SaveAsync / RestoreAsync',restore:'Services/NoteState.cs · SaveAsync / RestoreAsync',
    lifecycle:'ViewModels/QuoteViewModel.cs · QuoteViewModel()',policies:'ViewModels/QuoteViewModel.cs · QuoteViewModel()',
    restarts:'ViewModels/SearchViewModel.cs · Search',debounce:'ViewModels/SearchViewModel.cs · Configure',
    links:'Composition/LinkRoutes.cs · Configure',route:'Composition/LinkRoutes.cs · Configure',
    binding:'ViewModels/OrderViewModel.cs · Share',dispatch:'Services/LinkRouter.cs · OpenAsync',
    overlays:'ViewModels/ArchiveViewModel.cs · ConfirmAsync',dialogs:'ViewModels/ArchiveViewModel.cs · ConfirmAsync',
    confirm:'ViewModels/ArchiveViewModel.cs · ConfirmAsync',members:'ViewModels/ProjectViewModel.cs · ChooseMembersAsync',
    dismissal:'MainWindow.axaml · AppShell.Dialogs',shortcut:'MainWindow.axaml · AppShell.Dialogs',
    sheets:'ViewModels/CatalogViewModel.cs · EditFiltersAsync',filters:'ViewModels/CatalogViewModel.cs · EditFiltersAsync',
    popups:'ViewModels/FilterViewModel.cs · EditAsync',anchor:'ViewModels/FilterViewModel.cs · EditAsync',
    toasts:'ViewModels/ExportViewModel.cs · ExportAsync',progress:'ViewModels/ExportViewModel.cs · ExportAsync',
    scope:'ViewModels/DraftViewModel.cs · NotifyAsync', position:'MainWindow.axaml.cs · UpdatePosition',
    policy:'MainWindow.axaml.cs · MainWindow()', 'form-link':'ViewModels/DeliveryAddressViewModel.cs · Submit',
    di:'Composition/Services.cs · ConfigureServices',service:'Composition/Services.cs · ConfigureServices',
    windows:'Services/ReportWindows.cs · OpenAsync',reports:'Services/ReportWindows.cs · OpenAsync',
    aot:'Terminal · .csproj','aot-check':'Terminal · .csproj',
    themes:'Views/DocumentPage.axaml · ContentPage',fullscreen:'Views/DocumentPage.axaml · ContentPage',
    resources:'MainWindow.axaml · ResourceDictionary.ThemeDictionaries',brand:'MainWindow.axaml · ResourceDictionary.ThemeDictionaries',
    'surface-styles':'MainWindow.axaml · Window.Resources',grip:'MainWindow.axaml · Window.Resources',
    motion:'MainWindow.axaml · AppShell.Drawers → DrawerPage',split:'ViewModels/OrdersViewModel.cs · Selected',
    performance:'MainWindow.axaml · Window'
};
function labPlace(id,frame,state){
    const code=frame.code.trim();
    if(id==='toolkit'||id==='start')return frame.label;
    if(code.startsWith('<sections:ShellSection'))return 'MainWindow.axaml · AppShell';
    if(id==='menu-design'||id==='menu-styles'||id==='custom-menu'){
        if(code.startsWith('<Window '))return 'MainWindow.axaml';
        if(code.startsWith('<Window.Resources'))return 'MainWindow.axaml · Window.Resources';
        if(id==='custom-menu')return 'MainWindow.axaml · AppShell → ControlTemplate';
        return 'MainWindow.axaml · AppShell';
    }
    if(code.startsWith('dotnet '))return 'Terminal · .csproj';
    if(code.includes('--verify-shutdown'))return 'Terminal · SampleApp.exe';
    if(code.startsWith('services.'))return 'Composition/Services.cs · ConfigureServices';
    if(code.includes('provider.OpenShellWindowAsync'))return 'App.axaml.cs · OpenReportsAsync';
    if(code.startsWith('[AppShellPage<NoteViewModel>'))return 'Views/NotePage.axaml.cs';
    if(code.startsWith('Draft ='))return 'ViewModels/NoteViewModel.cs · Draft';
    if(code.startsWith('nav.Links.Intercept')||code.startsWith('links.Intercept'))return 'Composition/LinkRoutes.cs · Configure';
    if(id==='results'&&code.includes('context.'))return 'ViewModels/PickerViewModel.cs · ChooseAsync / CancelAsync';
    if((id==='sheets'||id==='filters')&&/^(editedFilters|context\.)/.test(code))return 'ViewModels/FilterEditorViewModel.cs · Apply';
    if(id==='performance'&&code.includes('ResizeSearch(object'))return 'MainWindow.axaml.cs · ResizeSearch';
    if(code.startsWith('<shell:AppShell.NavigationLayouts'))return 'MainWindow.axaml · AppShell';
    if(code.startsWith('await nav.GoBackAsync'))return 'ViewModels/WorkspaceViewModel.cs · BackAsync';
    if(labPlaces[id])return labPlaces[id];
    return snippetPlaces[id]?.[state.index]||frame.label;
}
// Use the lightweight topic index. Full API signatures load only on the API page.
const namespacesByType=new Map();
for(const topic of topics){
    if(topic.system||topic.ns==='Overlays.Modals.ModalPresentation')continue;
    const type=topic.name.slice(topic.ns.length+1);
    if(type.includes('.'))continue;
    const name=type.split('<')[0].replace(/Attribute$/,'');
    namespacesByType.set(name,'AppShell.Avalonia.'+topic.ns);
}
function snippetImports(code){
    const symbols=new Set(code.replace(/^using .*;|^\s*\/\/.*$/gm,'').split(/\W+/));
    const imports=new Set();
    if(/\b(Guid|Action|Func|TimeSpan|DateOnly|DateTime|Uri|IDisposable|IAsyncDisposable|ReferenceEquals|Exception|OperationCanceledException|NotSupportedException)\b/.test(code))imports.add('System');
    if(/\b(List|HashSet|Dictionary|IEnumerable|IReadOnlyList)\b/.test(code))imports.add('System.Collections.Generic');
    if(/\b(Task|ValueTask|TaskCompletionSource)\b/.test(code))imports.add('System.Threading.Tasks');
    if(/\b(CancellationToken|CancellationTokenSource|PeriodicTimer|Interlocked|SemaphoreSlim)\b/.test(code))imports.add('System.Threading');
    if(/\.(Contains|Select|Any|Where|OrderBy|OrderByDescending|ToArray|ToList)\(/.test(code))imports.add('System.Linq');
    if(/\b(Thickness|Point|Size)\b/.test(code))imports.add('Avalonia');
    for(const symbol of symbols){
        if(symbol!=='AppShell'&&namespacesByType.has(symbol))imports.add(namespacesByType.get(symbol));
    }
    if(/\.(PushAsync|ReplaceAsync|ReplaceStackAsync|PushForResultAsync|PushViewModelAsync)\b/.test(code))
        imports.add('AppShell.Avalonia.Navigation.Contracts');
    if(/\.OpenShellWindowAsync|\.WhenShellWindowClosedAsync/.test(code))imports.add('AppShell.Avalonia.Navigation.Windows');
    if(/\b(ObservableObject|ObservableProperty)\b/.test(code))imports.add('CommunityToolkit.Mvvm.ComponentModel');
    if(/\b(RelayCommand|NotifyCanExecuteChangedFor)\b/.test(code))imports.add('CommunityToolkit.Mvvm.Input');
    if(/\b(WindowClosingEventArgs|UserControl|ContentPage|Button|TextBlock|ListBox)\b/.test(code))imports.add('Avalonia.Controls');
    if(/\bSelectionChangedEventArgs\b/.test(code))imports.add('Avalonia.Controls');
    if(/\bRoutedEventArgs\b/.test(code))imports.add('Avalonia.Interactivity');
    if(/\b(services|ActivatorUtilitiesConstructor|IServiceScopeFactory)\b/.test(code))imports.add('Microsoft.Extensions.DependencyInjection');
    return [...imports].sort().map(ns=>'using '+ns+';').filter(line=>!code.includes(line));
}
function snippetHelp(code,place){
    const hints=[];
    const link=(slug,label)=>go('docs/'+slug,label,'text-link');
    if(place.startsWith('Terminal'))return '';
    if(code.trim().startsWith('<')&&!code.includes('xmlns="')){
        const aliases={shell:'AppShell.Avalonia.Controls',sections:'AppShell.Avalonia.Controls.Sections',
            hosting:'AppShell.Avalonia.Overlays.Hosting',modals:'AppShell.Avalonia.Overlays.Modals',
            panes:'AppShell.Avalonia.Navigation.Panes',vm:'OrderDesk.ViewModels',views:'OrderDesk.Views',
            local:'OrderDesk',converters:'Avalonia.Data.Converters'};
        const used=Object.keys(aliases).filter(a=>code.includes(a+':'));
        if(used.length)hints.push(T('Объявите используемые префиксы на корневом элементе XAML. Если в примере указан OrderDesk, подставьте пространство имён вашего проекта.','Declare the prefixes on the XAML root. If the example refers to OrderDesk, substitute your project namespace.')+
            '<pre>'+used.map(a=>esc('xmlns:'+a+'="using:'+aliases[a]+'"')).join('\n')+'</pre>');
        if(code.includes('Binding '))hints.push(T('Задайте DataContext в представлении. Для компилируемых привязок укажите x:DataType там, где задаёте контекст данных.','Set DataContext in the view. Provide x:DataType for the corresponding compiled binding scope.')+' '+link('toolkit','CommunityToolkit.Mvvm'));
    }else if(!code.trim().startsWith('<')&&!code.startsWith('xmlns:')){
        const imports=snippetImports(code);
        if(imports.length)hints.push(T('В начале файла C#','At the top of the C# file')+'<pre>'+esc(imports.join('\n'))+'</pre>');
        if(/\bawait\b/.test(code)&&!code.includes('async Task'))hints.push(T('Поместите вызов в асинхронный метод, который возвращает Task.','Put the call in an async method that returns Task.'));
        if(/\b(_store|_api|_catalog|store|repository|codec|_directory|_market)\b/.test(code))hints.push(T('Хранилище, кодек и клиенты данных в примерах предоставляет приложение. Передайте нужную зависимость через конструктор.','The app supplies storage, codecs and data clients. Pass the required service through the constructor.'));
        if(code.includes('context.Complete')||code.includes('context.ShowChildAsync')||code.includes('context.Dismissal'))hints.push(T('Контекст передаёт AppShell при создании ViewModel. Используйте PageContext для страницы и OverlayContext для формы.','AppShell supplies the context when constructing the ViewModel. Use PageContext for pages and OverlayContext for forms.'));
    }
    if(/\b(nav|_nav|navigation|session|owner|host|dialogs|_dialogs|sheets|links)\b/.test(code)&&!code.startsWith('<')){
        if(/\b(nav|_nav|navigation)\b/.test(code))hints.push(T('nav — INavigator текущего стека. В ViewModel примите его через конструктор. В окне он доступен через Shell.ShellNavigation после InitializeComponent().','nav is the current stack’s INavigator. Inject it into the ViewModel constructor. In a window use Shell.ShellNavigation after InitializeComponent().')+' '+link('toolkit','OrderDesk'));
        if(/\b(session|owner|host|dialogs|_dialogs|sheets|links)\b/.test(code)){
            const names=[['session','AppShellSession'],['dialogs','session.Dialogs'],['_dialogs','session.Dialogs'],['sheets','session.BottomSheets'],['links','nav.Links'],['owner','await nav.GetCurrentPageScopeAsync(ct)']];
            const vars=names.filter(([n])=>new RegExp('\\b'+n+'\\b').test(code)).map(([n,v])=>n+' → '+v);
            if(vars.length)hints.push(esc(vars.join(' · '))+' '+link('shell',T('Сессия окна','Window session')));
            if(/\bhost\b/.test(code))hints.push(code.includes('host.CurrentPage')?'host → NavigationPage':T('host — AppShellOverlayHost этого окна. Задайте x:Name="host" и передайте ту же сессию, что и AppShell.','host is this window’s AppShellOverlayHost. Set x:Name="host" and use the same session as AppShell.')+' '+link('overlays','AppShellOverlayHost'));
        }
    }
    if(/\bct\b/.test(code))hints.push(T('ct — токен отмены типа CancellationToken. Для асинхронной команды с параметром CancellationToken его передаёт CommunityToolkit.Mvvm.','ct is a CancellationToken. CommunityToolkit.Mvvm passes it to async commands that accept a cancellation token.'));
    if(code.includes('AppShellPages.')||code.includes('AppShellOverlays.'))hints.push(T('AppShellPages и AppShellOverlays генерируются в корневом пространстве имён проекта. Отметьте свою страницу или форму атрибутом AppShellPage или AppShellOverlay.','AppShellPages and AppShellOverlays are generated in your project’s root namespace. Annotate your page or form with AppShellPage or AppShellOverlay.')+' '+link('generator',T('Регистрация','Registration')));
    if(/\b(Lifecycle|lifecycle)\./.test(code))hints.push(T('В ViewModel создайте ShellLifecycle и привяжите его к AppShell.Lifecycle на странице.','Create a ShellLifecycle on the ViewModel and bind it to AppShell.Lifecycle on the page.')+' '+link('lifecycle','Lifecycle'));
    if(/\bservices\./.test(code))hints.push('services → IServiceCollection · '+link('di','Microsoft.Extensions.DependencyInjection'));
    if(!hints.length)return '';
    return '<details class="snippet-help"><summary>'+T('Что подключить','Setup')+'</summary>'+hints.map(h=>'<div>'+h+'</div>').join('')+'</details>';
}
function placedCode(code,place,full=false){
    const terminal=place.startsWith('Terminal');
    const label=terminal?T('Терминал · папка с ','Terminal · folder containing ')+place.split(' · ')[1]:
        (full?T('Весь файл','Full file'):T('Фрагмент','Excerpt'))+' · '+place;
    return block(code,label,full?'':snippetHelp(code,place));
}
