'use strict';
const customCases=[
    ['custom','Material 3'],['steps','Polaris'],['launcher','Apple HIG'],['desk','Carbon']
];
const studios={
    custom:{title:'Wayline',labels:['Routes','Tickets','Saved','Profile'],colors:['#F4F2FF','#161622','#FFFFFF','#292739','#201F33','#F7F5FF','#655F79','#BAB5D2','#DFDAF4','#45425C']},
    steps:{title:'North &amp; Pine',labels:['Customer','Delivery','Payment','Review'],colors:['#F1F1F1','#191B1A','#FFFFFF','#262927','#1B201E','#F3F4F3','#686E6B','#B6BFBA','#DCDFDD','#424744']},
    launcher:{title:'Home',labels:['Living room','Kitchen','Bedroom','Studio'],colors:['#EEF1F7','#101421','#FFFFFF','#22293C','#151E32','#F9F9FF','#616983','#B5BDD6','#E3E7F1','#3E475D']},
    desk:{title:'Delivery',labels:['Overview','Services','Deployments','Events'],colors:['#F4F4F4','#161616','#FFFFFF','#262626','#161616','#F4F4F4','#525252','#C6C6C6','#DCDCDC','#454545']}
};
const area='{DynamicResource CanvasBrush}',paper='{DynamicResource CardBrush}',ink='{DynamicResource InkBrush}',hint='{DynamicResource HintBrush}',edge='{DynamicResource LineBrush}';
const sectionButton=`Command="{Binding $parent[shell:AppShell].SelectItemCommand}"
                    CommandParameter="{Binding Item}"`;
function indentXaml(text,spaces){
    return text.split('\n').map(line=>line?' '.repeat(spaces)+line:'').join('\n');
}
function studioBrushes(colors){
    const keys=['CanvasBrush','CardBrush','InkBrush','HintBrush','LineBrush'];
    return `  <Window.Resources>
    <ResourceDictionary>
      <ResourceDictionary.ThemeDictionaries>
${['Light','Dark'].map((mode,i)=>`        <ResourceDictionary x:Key="${mode}">
${keys.map((key,j)=>`          <SolidColorBrush x:Key="${key}" Color="${colors[2*j+i]}" />`).join('\n')}
        </ResourceDictionary>`).join('\n')}
      </ResourceDictionary.ThemeDictionaries>
    </ResourceDictionary>
  </Window.Resources>`;
}
function lineIcon(data,stroke,size=22){
    return `<Path Width="${size}" Height="${size}" Stretch="Uniform" Stroke="${stroke}" StrokeThickness="1.8"
      StrokeLineCap="Round" StrokeJoin="Round" Data="${data}" />`;
}
const dockTemplate=`<Grid>
  <ContentPresenter Content="{TemplateBinding SelectedSection}" />
  <Border HorizontalAlignment="Center" VerticalAlignment="Bottom"
          IsVisible="{TemplateBinding IsNavigationEffectivelyVisible}"
          Margin="12,0,12,16" Padding="8" Background="#211E35" CornerRadius="38"
          BoxShadow="0 6 18 0 #30241D49">
    <ScrollViewer HorizontalScrollBarVisibility="Auto" VerticalScrollBarVisibility="Disabled">
      <ItemsControl ItemsSource="{TemplateBinding NavigationItems}">
        <ItemsControl.ItemsPanel>
          <ItemsPanelTemplate><StackPanel Orientation="Horizontal" Spacing="6" /></ItemsPanelTemplate>
        </ItemsControl.ItemsPanel>
        <ItemsControl.ItemTemplate>
          <DataTemplate x:DataType="sections:ShellNavigationItem">
            <Button Background="Transparent" BorderThickness="0" Padding="0"
                    MinHeight="52" CornerRadius="26" AutomationProperties.Name="{Binding Section.Header}"
                    ${sectionButton}>
              <Grid>
                <Border Background="#6552BB" CornerRadius="26">
                  <Border.IsVisible>
                    <MultiBinding Converter="{x:Static converters:ObjectConverters.AreAllEqual}">
                      <Binding Path="Section" />
                      <Binding Path="$parent[shell:AppShell].SelectedSection" />
                    </MultiBinding>
                  </Border.IsVisible>
                </Border>
                <StackPanel Orientation="Horizontal" Spacing="9" Margin="18,14">
                  <ContentPresenter Content="{Binding Section.Icon}" />
                  <TextBlock Text="{Binding Section.Header}" FontWeight="SemiBold" Foreground="White" />
                </StackPanel>
              </Grid>
            </Button>
          </DataTemplate>
        </ItemsControl.ItemTemplate>
      </ItemsControl>
    </ScrollViewer>
  </Border>
</Grid>`;
const wayIcons=['M3 4H11L18 17H23 M3 20H9L15 7H22','M2 4H22V9A3 3 0 0 0 22 15V20H2V15A3 3 0 0 0 2 9Z M15 5V8 M15 12V13 M15 16V19','M5 3H19V21L12 16L5 21Z','M12 2 A5 5 0 1 1 11.99 2 M3 22Q4 14 12 14Q20 14 21 22'];
function transitPage(index){
    const routes=[['Central Station','Harbor Park','18 min','07'],['West Market','Botanical Garden','26 min','12'],['North Pier','Old Town','11 min','03'],['Arts District','West Market','14 min','15']];
    const [from,to,time,num]=routes[index];
    return `<Grid RowDefinitions="Auto,*,Auto" Margin="28,22,28,0">
  <DockPanel Margin="0,0,0,18">
    <Border DockPanel.Dock="Right" Background="#D7F5BC" CornerRadius="17" Padding="16,8">
      <TextBlock Foreground="#254E1A" FontWeight="SemiBold" Text="●   On time" />
    </Border>
    <TextBlock FontSize="26" FontWeight="Bold" Text="Wayline  /  ${studios.custom.labels[index]}" />
  </DockPanel>
  <Grid Grid.Row="1" ColumnDefinitions="*,0.85*" ColumnSpacing="16">
    <Border CornerRadius="32" Background="#DDD6FF" Padding="24">
      <Grid RowDefinitions="Auto,*,Auto">
        <StackPanel Orientation="Horizontal" Spacing="12">
          <Border CornerRadius="16" Background="#4C369E" Padding="14,7">
            <TextBlock Text="M ${num}" FontWeight="Bold" Foreground="White" />
          </Border>
          <TextBlock Text="${['Metro  ·  Direct','Day ticket  ·  Valid','Saved  ·  Metro','Last trip  ·  Metro'][index]}" VerticalAlignment="Center" Foreground="#46367A" />
        </StackPanel>
        <Grid Grid.Row="1" ColumnDefinitions="25,*" Margin="0,18,0,16">
          <Border Width="4" Margin="0,16" HorizontalAlignment="Left" Background="#6749C9" />
          <Ellipse Width="14" Height="14" Margin="-5,10,0,0" Stroke="#6749C9" StrokeThickness="4" Fill="White" HorizontalAlignment="Left" VerticalAlignment="Top" />
          <Ellipse Width="14" Height="14" Margin="-5,0,0,10" Fill="#6749C9" HorizontalAlignment="Left" VerticalAlignment="Bottom" />
          <TextBlock Grid.Column="1" Text="${from}" VerticalAlignment="Top" Foreground="#221947" FontSize="22" FontWeight="SemiBold" />
          <TextBlock Grid.Column="1" Text="${to}" VerticalAlignment="Bottom" Foreground="#221947" FontSize="22" FontWeight="SemiBold" />
        </Grid>
        <Grid Grid.Row="2" ColumnDefinitions="*,Auto">
          <TextBlock Text="${time}" Foreground="#251C4E" FontSize="38" FontWeight="Bold" />
          <TextBlock Grid.Column="1" Text="Platform 2" Foreground="#46367A" VerticalAlignment="Center" />
        </Grid>
      </Grid>
    </Border>
    <Border Grid.Column="1" Background="#291F57" CornerRadius="32" ClipToBounds="True">
      <Grid>
        <Viewbox Stretch="UniformToFill">
          <Canvas Width="354" Height="300">
            <Path Stroke="#443775" StrokeThickness="19" Data="M-10 42H245L370 167 M-5 180H153L277 300 M-20 240H120L330 30 M70 -5V340 M237 -8V334" />
            <Path Stroke="#A894FF" StrokeThickness="9" Data="M-10 280L128 142H206L360 -12" />
            <Path Stroke="#D5FFA9" StrokeThickness="9" Data="M-20 76H101L230 205H380" />
            <Path Stroke="#FFB795" StrokeThickness="9" Data="M302 -30V92L157 237V320" />
            <Ellipse Canvas.Left="89" Canvas.Top="64" Width="24" Height="24" Stroke="#D5FFA9" StrokeThickness="6" Fill="#21183D" />
            <Ellipse Canvas.Left="152" Canvas.Top="129" Width="26" Height="26" Stroke="White" StrokeThickness="6" Fill="#21183D" />
            <Ellipse Canvas.Left="276" Canvas.Top="193" Width="24" Height="24" Stroke="#D5FFA9" StrokeThickness="6" Fill="#21183D" />
          </Canvas>
        </Viewbox>
        <TextBlock Text="Line ${num}" Foreground="White" FontWeight="SemiBold" Margin="24,16" VerticalAlignment="Top" />
      </Grid>
    </Border>
  </Grid>
  <Border Grid.Row="2" Height="106" />
</Grid>`;
}
const stepsTemplate=`<DockPanel>
  <Border DockPanel.Dock="Top" Background="#1B1B1B" Padding="24,16">
    <DockPanel>
      <TextBlock DockPanel.Dock="Right" Text="Draft   /   #1048" Foreground="#C5C5C5" VerticalAlignment="Center" />
      <TextBlock Text="North &amp; Pine" Foreground="White" FontSize="20" FontWeight="Bold" />
    </DockPanel>
  </Border>
  <ScrollViewer DockPanel.Dock="Top" HorizontalScrollBarVisibility="Auto"
                VerticalScrollBarVisibility="Disabled" IsVisible="{TemplateBinding IsNavigationEffectivelyVisible}">
    <ItemsControl ItemsSource="{TemplateBinding NavigationTree}" Margin="24,12">
      <ItemsControl.ItemsPanel>
        <ItemsPanelTemplate><StackPanel Orientation="Horizontal" Spacing="8" /></ItemsPanelTemplate>
      </ItemsControl.ItemsPanel>
      <ItemsControl.ItemTemplate>
        <DataTemplate x:DataType="sections:NavigationNode">
          <Button Classes.current="{Binding IsActive}" IsEnabled="{Binding IsEnabled}"
                  Background="Transparent" BorderThickness="0" Padding="8,4"
                  ${sectionButton}>
            <StackPanel Orientation="Horizontal" Spacing="10">
              <Border Classes="number" Width="28" Height="28" CornerRadius="14">
                <TextBlock Text="{Binding Section.Badge}" HorizontalAlignment="Center"
                           VerticalAlignment="Center" FontWeight="Bold" />
              </Border>
              <TextBlock Text="{Binding Section.Header}" VerticalAlignment="Center" FontWeight="SemiBold" />
            </StackPanel>
            <Button.Styles>
              <Style Selector="Border.number">
                <Setter Property="Background" Value="${edge}" />
              </Style>
              <Style Selector="Button.current Border.number">
                <Setter Property="Background" Value="#00745D" />
                <Setter Property="TextElement.Foreground" Value="White" />
              </Style>
            </Button.Styles>
          </Button>
        </DataTemplate>
      </ItemsControl.ItemTemplate>
    </ItemsControl>
  </ScrollViewer>
  <ContentPresenter Content="{TemplateBinding SelectedSection}" />
</DockPanel>`;
function checkoutPage(index){
    const labels=[['Contact','Full name','Email address','Mira Thomas','mira@example.com'],['Shipping address','Address','City','48 Willow Avenue','Portland'],['Payment details','Billing name','Reference','Mira Thomas','INV-1048'],['Review order','Contact','Shipping to','Mira Thomas','48 Willow Avenue']][index];
    return `<Grid ColumnDefinitions="1.45*,*" ColumnSpacing="16" Margin="24,0,24,24">
  <Border CornerRadius="16" Background="${paper}" Padding="22" BorderBrush="${edge}" BorderThickness="1">
    <StackPanel Spacing="10">
      <TextBlock Text="${labels[0]}" FontSize="20" FontWeight="SemiBold" Margin="0,0,0,4" />
      <TextBlock Text="${labels[1]}" />
      <TextBox Text="${labels[3]}" Padding="12,8" CornerRadius="9" />
      <TextBlock Text="${labels[2]}" />
      <TextBox Text="${labels[4]}" Padding="12,8" CornerRadius="9" />
      <Border Background="${area}" Padding="12" CornerRadius="8" Margin="0,8,0,0">
        <TextBlock Text="Standard delivery    ·    3–5 days" Foreground="${hint}" />
      </Border>
    </StackPanel>
  </Border>
  <Border Grid.Column="1" CornerRadius="16" Background="${paper}" Padding="20" BorderBrush="${edge}" BorderThickness="1">
    <StackPanel Spacing="14">
      <TextBlock Text="Order summary" FontWeight="SemiBold" FontSize="18" />
      <Grid ColumnDefinitions="Auto,*,Auto" ColumnSpacing="10">
        <Border Background="#F3E9D8" Width="54" Height="58" CornerRadius="10">
          <Canvas Width="40" Height="46">
            <Path Fill="#729B77" Data="M19 18Q-1 16 3 2Q21 3 19 18 M21 18Q19 2 37 2Q38 19 21 18" />
            <Path Fill="#A46543" Data="M3 19H37L32 44H8Z" />
            <Path Fill="#CB845D" Data="M1 18H39V25H1Z" />
          </Canvas>
        </Border>
        <StackPanel Grid.Column="1" VerticalAlignment="Center">
          <TextBlock Text="Clay pot" FontWeight="SemiBold" />
          <TextBlock Text="Sage  ·  16 cm" Foreground="${hint}" FontSize="12" />
        </StackPanel>
        <TextBlock Grid.Column="2" Text="$36" VerticalAlignment="Center" />
      </Grid>
      <Border Height="1" Background="${edge}" />
${[['Subtotal','$36.00'],['Shipping','$4.00'],['Total','$40.00']].map(([label,price],i)=>`      <DockPanel>
        <TextBlock DockPanel.Dock="Right" Text="${price}" FontWeight="${i===2?'Bold':'Normal'}" />
        <TextBlock Text="${label}" />
      </DockPanel>`).join('\n')}
      <Border Background="#C7F5D7" HorizontalAlignment="Left" CornerRadius="9" Padding="10,4">
        <TextBlock Text="In stock" FontSize="13" Foreground="#005B38" FontWeight="SemiBold" />
      </Border>
    </StackPanel>
  </Border>
</Grid>`;
}
const launcherTemplate=`<Grid>
  <Grid.Background>
    <LinearGradientBrush StartPoint="0%,0%" EndPoint="100%,100%">
      <GradientStop Color="#112847" Offset="0" />
      <GradientStop Color="#364970" Offset="0.5" />
      <GradientStop Color="#A86F70" Offset="1" />
    </LinearGradientBrush>
  </Grid.Background>
  <Viewbox Stretch="UniformToFill" ClipToBounds="True">
    <Canvas Width="840" Height="520">
      <Ellipse Canvas.Left="548" Canvas.Top="56" Width="184" Height="184" Fill="#FFCF9D" />
      <Path Fill="#AA7585" Data="M0 316L220 156L341 205L515 80L657 200L840 121V520H0Z" />
      <Path Fill="#53658B" Data="M0 351L193 251L292 302L502 194L662 248L840 170V520H0Z" />
      <Path Fill="#1F3455" Data="M0 497L250 326L430 402L546 353L790 244L850 267V520H0Z" />
    </Canvas>
  </Viewbox>
  <DockPanel>
    <Button DockPanel.Dock="Top" Content="‹   All rooms" Margin="32,20,0,0" Background="#EEFFFFFF"
            Foreground="#1F3455" CornerRadius="25" Padding="20,8" HorizontalAlignment="Left"
            Command="{TemplateBinding SelectItemCommand}"
            CommandParameter="{Binding $parent[shell:AppShell].NavigationItems[0].Item}">
      <Button.IsVisible>
        <MultiBinding Converter="{x:Static converters:BoolConverters.And}">
          <Binding Path="$parent[shell:AppShell].IsNavigationEffectivelyVisible" />
          <Binding Path="!$parent[shell:AppShell].NavigationTree[0].IsActive" />
        </MultiBinding>
      </Button.IsVisible>
    </Button>
    <ContentPresenter Content="{TemplateBinding SelectedSection}" />
  </DockPanel>
</Grid>`;
const homeSection=`<sections:ShellSection Id="home" Header="Home">
  <ContentPage NavigationPage.HasNavigationBar="False" Background="Transparent">
    <ScrollViewer>
      <StackPanel Margin="36,38" Spacing="10">
        <TextBlock Text="Orchard House" FontSize="36" FontWeight="Bold" Foreground="White" />
        <TextBlock Text="Home   /   4 rooms" FontSize="17" Foreground="#EBF0FF" Margin="0,0,0,24" />
        <ItemsControl ItemsSource="{Binding $parent[shell:AppShell].NavigationTree}">
          <ItemsControl.ItemsPanel>
            <ItemsPanelTemplate><WrapPanel /></ItemsPanelTemplate>
          </ItemsControl.ItemsPanel>
          <ItemsControl.ItemTemplate>
            <DataTemplate x:DataType="sections:NavigationNode">
              <Button IsVisible="{Binding !IsActive}" IsEnabled="{Binding IsEnabled}"
                      Width="364" Margin="0,0,16,16" Padding="20" CornerRadius="24"
                      Background="${paper}" BorderThickness="0" HorizontalContentAlignment="Stretch"
                      ${sectionButton}>
                <Grid RowDefinitions="Auto,Auto,Auto">
                  <ContentPresenter Content="{Binding Section.Icon}" HorizontalAlignment="Left" />
                  <TextBlock Text="›" HorizontalAlignment="Right" FontSize="25" Foreground="${hint}" />
                  <TextBlock Grid.Row="1" Text="{Binding Section.Header}" FontSize="19" Margin="0,16,0,3" FontWeight="SemiBold" />
                  <TextBlock Grid.Row="2" Text="{Binding Section.Badge}" Foreground="${hint}" />
                </Grid>
              </Button>
            </DataTemplate>
          </ItemsControl.ItemTemplate>
        </ItemsControl>
      </StackPanel>
    </ScrollViewer>
  </ContentPage>
</sections:ShellSection>`;
const homeIcons=['M3 11V5Q3 2 6 2H18Q21 2 21 5V11 M6 13H18V10Q18 7 22 8V19H2V8Q6 7 6 10Z M5 19V22 M19 19V22','M2 5H18V14Q18 20 12 20H8Q2 20 2 14Z M18 6H21Q25 12 18 13 M2 23H21','M2 4V21 M22 11V21 M2 17H22 M2 11H22 M7 11V7H12V11','M2 3H22V17H2Z M12 17V22 M7 22H17'];
const roomStatus=['3 lights on  ·  22°','2 devices  ·  21°','Quiet mode  ·  19°','Desk lamp on  ·  20°'];
function roomPage(index){
    return `<Border Background="${paper}" Padding="32" CornerRadius="28" Margin="32" VerticalAlignment="Center">
  <StackPanel Spacing="12">
    <TextBlock Text="${studios.launcher.labels[index]}" FontSize="34" FontWeight="Bold" />
    <TextBlock Text="${roomStatus[index]}" Foreground="${hint}" FontSize="18" />
    <TextBlock Text="Evening scene" Margin="0,24,0,0" FontWeight="SemiBold" />
    <ToggleSwitch IsChecked="True" />
  </StackPanel>
</Border>`;
}
const deskTemplate=`<DockPanel>
  <Border DockPanel.Dock="Top" Background="#111111" Padding="20,0" IsVisible="{TemplateBinding IsNavigationEffectivelyVisible}">
    <DockPanel>
      <StackPanel Orientation="Horizontal" Spacing="12" VerticalAlignment="Center">
        ${lineIcon("M1 7L12 1L23 7L12 13Z M1 12L12 18L23 12 M1 17L12 23L23 17",'#93B9FF')}
        <TextBlock Text="Flux  /  Platform" Foreground="White" FontSize="17" FontWeight="SemiBold" />
      </StackPanel>
      <ThemeVariantScope RequestedThemeVariant="Dark" HorizontalAlignment="Right">
        <shell:ShellNavigationView x:Name="Mode" SelectedIndex="0" Menu="Tabs" Placement="Top">
        <TabItem Header="Overview" />
        <TabItem x:Name="Audit" Header="Audit" />
        </shell:ShellNavigationView>
      </ThemeVariantScope>
    </DockPanel>
  </Border>
  <Border DockPanel.Dock="Bottom" Background="#111111" Padding="18,9">
    <DockPanel>
      <TextBlock DockPanel.Dock="Right" Text="{Binding #Mode.((TabItem)SelectedItem).Header}" Foreground="#A1C5FF" />
      <TextBlock Text="●    Production    /    eu-west-1" Foreground="#8DE8AD" />
    </DockPanel>
  </Border>
  <Border DockPanel.Dock="Right" Width="184" Padding="18,24" Background="${paper}"
          IsVisible="{Binding #Audit.IsSelected}">
    <StackPanel Spacing="12">
      <TextBlock Text="Audit log" FontSize="18" FontWeight="SemiBold" />
      <TextBlock Text="{Binding $parent[shell:AppShell].SelectedSection.Header}" Foreground="${hint}" />
      <Border Background="${edge}" Height="1" />
      <TextBlock Text="14:36   Rollout" FontWeight="SemiBold" />
      <TextBlock Text="Worker · v2.9.4" Foreground="${hint}" />
      <TextBlock Text="14:22   Updated" FontWeight="SemiBold" />
      <TextBlock Text="Gateway · v1.8.2" Foreground="${hint}" />
    </StackPanel>
  </Border>
  <Border DockPanel.Dock="Left" Width="162" Background="${paper}" IsVisible="{TemplateBinding IsNavigationEffectivelyVisible}">
    <StackPanel Margin="0,22,0,0" Spacing="14">
      <TextBlock Text="WORKSPACE" FontSize="12" LetterSpacing="1.5" Foreground="${hint}" Margin="16,0" />
      <ItemsControl ItemsSource="{TemplateBinding NavigationTree}">
        <ItemsControl.ItemTemplate>
          <DataTemplate x:DataType="sections:NavigationNode">
            <Button Classes.current="{Binding IsActive}" IsEnabled="{Binding IsEnabled}"
                    HorizontalAlignment="Stretch" HorizontalContentAlignment="Left"
                    Content="{Binding Section.Header}" Padding="16,12"
                    CornerRadius="0" BorderThickness="0" ${sectionButton}>
              <Button.Styles>
                <Style Selector="Button">
                  <Setter Property="Background" Value="Transparent" />
                </Style>
                <Style Selector="Button.current">
                  <Setter Property="Background" Value="{DynamicResource Shell.Selected}" />
                  <Setter Property="FontWeight" Value="Bold" />
                </Style>
              </Button.Styles>
            </Button>
          </DataTemplate>
        </ItemsControl.ItemTemplate>
      </ItemsControl>
    </StackPanel>
  </Border>
  <ContentPresenter Content="{TemplateBinding SelectedSection}" />
</DockPanel>`;
function consolePage(i){
    const labels=['Request volume','Service traffic','Deploy frequency','Event stream'];
    const values=['28,941','12,089','168','1,289'];
    return `<StackPanel Margin="20" Spacing="14">
  <TextBlock Text="${studios.desk.labels[i]}" FontSize="28" FontWeight="SemiLight" />
  <Border Padding="18" Background="#0F62FE">
    <Grid RowDefinitions="Auto,Auto" ColumnDefinitions="*,Auto">
      <TextBlock Text="${labels[i]}" Foreground="White" />
      <TextBlock Grid.Row="1" Text="${values[i]}" FontSize="32" Foreground="White" />
      <TextBlock Grid.Column="1" Text="24 h" Foreground="White" />
      <Path Grid.Row="1" Grid.Column="1" Width="140" Height="36" Stretch="Fill"
            Stroke="White" StrokeThickness="2"
            Data="M0 29L15 24L21 31L36 12L45 18L61 15L72 25L84 10L95 20L114 3L126 11L140 1" />
    </Grid>
  </Border>
  <Border Background="${paper}" Padding="16">
    <StackPanel Spacing="10">
      <TextBlock Text="Runtime status" FontWeight="SemiBold" FontSize="16" />
${[['gateway','42 ms'],['worker','16 ms'],['storage','24 ms']].map(([label,ms])=>`      <Border Background="${edge}" Height="1" />
      <Grid ColumnDefinitions="*,Auto,Auto" ColumnSpacing="20">
        <TextBlock Text="${label}" />
        <TextBlock Grid.Column="1" Text="${ms}" Foreground="${hint}" />
        <TextBlock Grid.Column="2" Text="●  Online" Foreground="${hint}" />
      </Grid>`).join('\n')}
    </StackPanel>
  </Border>
</StackPanel>`;
}
const customTemplates={custom:dockTemplate,steps:stepsTemplate,launcher:launcherTemplate,desk:deskTemplate};
function customWindow(key,theme='Light'){
    const design=studios[key];
    const makePage={custom:transitPage,steps:checkoutPage,launcher:roomPage,desk:consolePage}[key];
    const pages=design.labels.map((title,i)=>{
        const id=title.toLowerCase().replaceAll(' ','-');
        const badge=key==='steps'?i+1:key==='launcher'?roomStatus[i]:null;
        let icon='';
        if(key==='custom')icon=lineIcon(wayIcons[i],'White',19);
        if(key==='launcher')icon=`<Border Background="${['#FF8935','#2287DB','#7753D9','#049C86'][i]}" Width="42" Height="42" CornerRadius="21">
      ${lineIcon(homeIcons[i],'White')}
    </Border>`;
        return `<sections:ShellSection Id="${id}" Header="${title}"${badge?` Badge="${badge}"`:''}>${icon?`
  <sections:ShellSection.Icon>
    ${icon}
  </sections:ShellSection.Icon>`:''}
  <ContentPage NavigationPage.HasNavigationBar="False" Background="Transparent">
${indentXaml(makePage(i),4)}
  </ContentPage>
</sections:ShellSection>`;
    });
    if(key==='launcher')pages.unshift(homeSection);
    return `<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:shell="using:AppShell.Avalonia.Controls"
        xmlns:sections="using:AppShell.Avalonia.Controls.Sections"
        xmlns:converters="using:Avalonia.Data.Converters"
        x:Class="OrderDesk.MainWindow"
        Title="${design.title}" Width="840" Height="520"
        RequestedThemeVariant="${theme}">
${studioBrushes(design.colors)}
  <shell:AppShell x:Name="Shell" Background="${area}" Foreground="${ink}">
    <shell:AppShell.Theme>
      <ControlTheme TargetType="shell:AppShell">
        <Setter Property="Template">
          <ControlTemplate>
            <Border Background="{TemplateBinding Background}">
${indentXaml(customTemplates[key],14)}
            </Border>
          </ControlTemplate>
        </Setter>
      </ControlTheme>
    </shell:AppShell.Theme>

${indentXaml(pages.join('\n'),4)}
  </shell:AppShell>
</Window>`;
}

window.menuKeyGroups=[
    {title:'Кисти и размер области нажатия|Brushes and hit target size',rows:[
        ['Shell.Accent','Активная подпись, линия Tabs и контур фокуса. Значки используют эту кисть, если вы назначили её для Stroke или Fill.|Selected label, Tabs underline and focus outline. Icons use it if assigned to Stroke or Fill.'],
        ['Shell.Selected','Фон выделенного пункта. В стандартных Tabs фон прозрачный, видна нижняя линия.|Selection fill. Standard Tabs keep a transparent background and show an underline.'],
        ['Shell.Hover','Фон при наведении мыши или пера.|Pointer-over fill for mouse or pen.'],
        ['Shell.Text','Обычные подписи и линии кнопки меню.|Ordinary labels and menu button strokes.'],
        ['Shell.Control','Подложка штатной панели.|Standard navigation surface.'],
        ['Shell.Surface','Фон штатного плавающего меню.|Default floating menu background.'],
        ['Shell.Edge','Граница плавающей панели.|Floating surface border.'],
        ['Shell.Muted','Кисть второстепенного текста. Задайте её явно в шаблоне пункта.|Shared secondary text brush. Apply it explicitly in your item template.'],
        ['Shell.TouchTargetSize','Минимальный размер интерактивных элементов. Этот ключ используется и за пределами меню.|Minimum control hit size. This key is shared outside navigation too.'],
        ['SystemControlForegroundAccentBrush','Акцент «Ещё», когда выбран один из скрытых пунктов. Это отдельная кисть.|Accent on More when the active item is hidden. This is a separate brush.']
    ]},
    {title:'Размеры, затемнение и подписи|Geometry, scrim and labels',rows:[
        ['AppShell.NavigationItemSpacing','Зазор между подписью и бейджем, в ShellNavigationView — между значком и текстом. Для соседних кнопок используйте Spacing.|Label to badge gap, or icon to label in ShellNavigationView. Use Spacing between buttons.'],
        ['AppShell.RailWidth','Ширина узкого Rail, когда Width не задан в правиле.|Compact rail width unless overridden by Width.'],
        ['AppShell.SidebarWidth','Ширина Sidebar и запасное значение для ExpandedWidth раскрытого Rail.|Sidebar width and the default for an expanded rail without ExpandedWidth.'],
        ['AppShell.NavigationScrimBrush','Затемнение под раскрытым Rail в Overlay и меню Drawer.|Backdrop for an expanded overlay rail and a menu drawer.'],
        ['AppShell.NavigationOverflowLabel','Подпись «Ещё» по умолчанию и доступное имя кнопки без текста. Для своего содержимого в конкретной раскладке задайте OverflowButtonContent.|Default More label and accessible name for an icon-only button. Set OverflowButtonContent to override the content for one layout.'],
        ['AppShell.NavigationMenuLabel','Доступное имя кнопки открытия Drawer.|Accessible name of the button that opens the drawer.'],
        ['AppShell.ExpandRailLabel','Доступное имя кнопки раскрытия Rail.|Accessible rail expansion label.'],
        ['AppShell.CollapseRailLabel','Доступное имя кнопки сворачивания Rail.|Accessible rail collapse label.'],
        ['AppShell.RailTransitionDuration','StaticResource в переходе ширины. Для другой длительности замените переход в своей теме SplitView.|StaticResource in the width transition. Supply another transition in a SplitView theme to change duration.']
    ]},
    {title:'Темы и шаблоны|Themes and templates',rows:[
        ['AppShell.RailToggleTheme','Динамическая тема кнопки раскрытия. Сохраните доступное имя и состояния фокуса.|Dynamic rail toggle theme. Preserve the accessible name and focus states.'],
        ['AppShell.DefaultMenuHeader','Шаблон значка, названия и бейджа. Назначайте свой через NavigationItemTemplate или ItemTemplate правила.|Icon, label and badge template. Supply NavigationItemTemplate or the rule’s ItemTemplate.'],
        ['AppShell.NavigationTabTheme','Базовая тема TabItem. Укажите её в BasedOn у собственного ItemContainerTheme.|Base TabItem theme. Reference it in BasedOn for your own ItemContainerTheme.'],
        ['AppShell.SelectorTabTheme','Тема пункта дополнительного меню. Назначьте её свойству ItemContainerTheme у ShellNavigationView.|Theme for a secondary menu item. Assign it to ItemContainerTheme on ShellNavigationView.'],
        ['AppShell.NavigationOverflowPanelTemplate','Панель с «Ещё». Задайте через ItemsPanel, если сохраняете штатную логику горизонтального меню.|The panel with More. Assign it via ItemsPanel to retain the built-in horizontal layout.'],
        ['AppShell.NavigationTemplate','Штатный шаблон для TabControl. Для своего дерева назначьте отдельную тему типа AppShell.|Built-in template targeting TabControl. For a new visual tree supply a separate theme targeting AppShell.']
    ]},
    {title:'Группы разделов|Section groups',rows:[
        ['AppShell.NavigationTree','Тема дерева групп. Оболочка ищет её при создании дерева.|Group tree theme looked up when constructing the tree.'],
        ['AppShell.NavigationTreeItem','Контейнер узла. Данные предоставляет NavigationNode.|Node container with a NavigationNode as its data.'],
        ['AppShell.NavigationButton','Базовая тема кнопки. Готовые производные темы используют BasedOn со статической ссылкой.|Base button theme. Derived themes use a static BasedOn reference.'],
        ['AppShell.NavigationRow','Строка дерева или списка. Назначьте тему до создания строк.|Tree or list row. Set the theme before rows are created.'],
        ['AppShell.NavigationStep','Круглый номер шага. Класс active отмечает текущий раздел.|Step number. The active class indicates the current section.'],
        ['AppShell.NavigationBranch','Фон и отступы второй колонки DualRail.|Background and insets of the second DualRail column.'],
        ['AppShell.NavigationWheel','Фон колеса и его компактного варианта в колонках.|Surface of the wheel and its compact column fallback.'],
        ['AppShell.NavigationRadialButton','Кнопка, которая открывает круговое меню.|Button that opens the radial menu.'],
        ['AppShell.NavigationRadialFlyout','Оболочка всплывающей панели Radial.|Flyout presenter for Radial.'],
        ['AppShell.NavigationBack','Кнопка возврата на уровень выше внутри группы.|Returns to the parent level within a group.']
    ]}
];
function menuKeyIndex(){
    const byName=new Map(styleResources.map(row=>[row[2],row]));
    return menuKeyGroups.map(({title,rows},i)=>`<details class="key-group"${i===0?' open':''}>
        <summary>${esc(t(title))} · ${rows.length}</summary>
        ${rows.map(([key,hint])=>{
            const [file,type,,value]=byName.get(key);
            const colors=value.split(' · ').filter(x=>/^#[0-9A-F]{6,8}$/i.test(x)).map(c=>
                `<i style="background:${c.length===9?'#'+c.slice(3)+c.slice(1,3):c}"></i>`).join('');
            return `<div><div>${go('docs/resources/'+resourceAnchor(key),'<code>'+esc(key)+'</code>')}
                <small>${esc(type)} ${colors} ${esc(value)} · ${esc(file)}</small></div>
                <span>${esc(t(hint))}</span></div>`;
        }).join('')}</details>`).join('');
}
