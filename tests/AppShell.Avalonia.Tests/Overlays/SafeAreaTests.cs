namespace AppShell.Avalonia.Tests.Overlays;

using System.Reflection;
using System.Runtime.ExceptionServices;
using global::Avalonia;
using global::Avalonia.Controls;
using global::Avalonia.Controls.Platform;
using global::Avalonia.Headless.XUnit;
using global::Avalonia.Markup.Xaml.Styling;
using global::Avalonia.Platform;
using global::Avalonia.Styling;
using global::Avalonia.Themes.Fluent;
using global::Avalonia.VisualTree;
using global::AppShell.Avalonia.Overlays;

public sealed class SafeAreaTests
{
    [AvaloniaFact]
    public void OverlayHost_TracksPlatformInsetsUntilDetached()
    {
        var insets = new TestInsets();
        var platform = PlatformManager.CreateWindow();
        var platformWithInsets = TestProxy.Wrap<IWindowImpl>((method, args) =>
        {
            if (method.Name == "TryGetFeature" && args is [Type feature] && feature == typeof(IInsetsManager))
            {
                return insets.Feature;
            }

            try
            {
                return method.Invoke(platform, args);
            }
            catch (TargetInvocationException error) when (error.InnerException is { } cause)
            {
                ExceptionDispatchInfo.Throw(cause);
                throw;
            }
        });
        var host = new AppShellOverlayHost();
        TopLevel.SetAutoSafeAreaPadding(host, false);
        var window = new Window(platformWithInsets) { Width = 480, Height = 400, Content = host };
        window.Styles.Add(new FluentTheme());
        var theme = new Uri("avares://AppShell.Avalonia/Themes/OverlayTheme.axaml");
        window.Resources.MergedDictionaries.Add(new ResourceInclude(theme) { Source = theme });
        host.Theme = Assert.IsType<ControlTheme>(window.FindResource(typeof(AppShellOverlayHost)));
        var portrait = new Thickness(0, 24, 0, 16);
        var landscape = new Thickness(28, 0, 12, 8);
        insets.Change(portrait);

        window.Show();
        try
        {
            var surface = Assert.IsType<Grid>(Assert.Single(host.GetVisualChildren()));
            Assert.Equal(default, surface.Margin);
            Assert.Equal(new Rect(host.Bounds.Size), surface.Bounds);

            host.ApplySafeAreaPadding = true;
            window.UpdateLayout();
            Assert.Equal(portrait, host.SafeAreaPadding);
            Assert.Equal(portrait, surface.Margin);
            Assert.Equal(new Rect(0, 24, host.Bounds.Width, host.Bounds.Height - 40), surface.Bounds);

            insets.Change(landscape);
            window.UpdateLayout();
            Assert.Equal(landscape, host.SafeAreaPadding);
            Assert.Equal(landscape, surface.Margin);
            Assert.Equal(new Rect(28, 0, host.Bounds.Width - 40, host.Bounds.Height - 8), surface.Bounds);
            Assert.True(insets.HasSubscriber(host));

            window.Content = null;
            window.UpdateLayout();
            Assert.False(insets.HasSubscriber(host));
            insets.Change(portrait);
            Assert.Equal(default, host.SafeAreaPadding);
        }
        finally
        {
            window.Close();
        }
    }

    private sealed class TestInsets
    {
        private EventHandler<SafeAreaChangedArgs>? _changed;
        private Thickness _padding;

        public TestInsets()
        {
            Feature = TestProxy.Wrap<IInsetsManager>(Invoke);
        }

        public IInsetsManager Feature { get; }
        public bool HasSubscriber(object target) =>
            _changed?.GetInvocationList().Any(handler => ReferenceEquals(handler.Target, target)) == true;

        public void Change(Thickness padding)
        {
            _padding = padding;
            _changed?.Invoke(this, new SafeAreaChangedArgs(padding));
        }

        private object? Invoke(MethodInfo method, object?[]? args)
        {
            switch (method.Name)
            {
                case "get_SafeAreaPadding":
                    return _padding;
                case "add_SafeAreaChanged":
                    _changed += (EventHandler<SafeAreaChangedArgs>)args![0]!;
                    return null;
                case "remove_SafeAreaChanged":
                    _changed -= (EventHandler<SafeAreaChangedArgs>)args![0]!;
                    return null;
                case "get_DisplayEdgeToEdgePreference":
                case "get_DisplaysEdgeToEdge":
                    return false;
                default:
                    return null;
            }
        }
    }

    public class TestProxy : DispatchProxy
    {
        private Func<MethodInfo, object?[]?, object?> _invoke = null!;

        public static T Wrap<T>(Func<MethodInfo, object?[]?, object?> invoke) where T : class
        {
            var proxy = Create<T, TestProxy>();
            ((TestProxy)(object)proxy)._invoke = invoke;
            return proxy;
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => _invoke(targetMethod!, args);
    }
}
