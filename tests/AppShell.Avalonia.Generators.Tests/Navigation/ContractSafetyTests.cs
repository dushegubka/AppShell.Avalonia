namespace AppShell.Avalonia.Generators.Tests.Navigation;

using Analysis;
using AwesomeAssertions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

public sealed class ContractSafetyTests
{
    [Theory]
    [InlineData("events.Subscribe<PagePushed>(async e => await Task.Yield())", true)]
    [InlineData("events.Subscribe<PagePushed>(async delegate(PagePushed e) { await Task.Yield(); })", true)]
    [InlineData("events.Subscribe<PagePushed>((Action<PagePushed>)AsyncVoid)", true)]
    [InlineData("events.Subscribe<PagePushed>(handler: AsyncVoid)", true)]
    [InlineData("lifecycle.Subscribe<PagePushed>(events, AsyncVoid)", true)]
    [InlineData("events.Subscribe<PagePushed>(Sync)", false)]
    [InlineData(
        "events.Subscribe<PagePushed>(async (e, token) => await Task.Yield(), EventConcurrency.Sequential, EventExecution.Background)",
        false)]
    [InlineData("new Consumer().Subscribe<PagePushed>(AsyncVoid)", false)]
    public async Task NavigationSubscription_DiagnosesOnlyKnownAsyncVoidHandler(string call, bool expected)
    {
        var source = $$"""
                       using AppShell.Avalonia.Lifecycle;
                       using AppShell.Avalonia.Navigation.Events;
                       using System;
                       using System.Threading.Tasks;
                       class Consumer
                       {
                           static async void AsyncVoid(PagePushed e) => await Task.Yield();
                           static void Sync(PagePushed e) { }
                           void Subscribe<T>(Action<T> handler) { }
                           void Use(INavigationEvents events, ShellLifecycle lifecycle)
                           {
                               {{call}};
                           }
                       }
                       """;
        await AssertDiagnosticAsync(source, expected ? "ASHELL040" : null);
    }

    [Theory]
    [InlineData("ShellPageTarget.ForRegistration<TestViewModel>().WithRestoration<int>(\"editor\")", true)]
    [InlineData("ShellPageTarget<int>.ForRegistration<TestViewModel>().WithRestoration<int>(\"editor\")", true)]
    [InlineData("ShellPageTarget.Create(_ => new TestViewModel(), _ => new ContentPage()).WithRestoration<int>(\"editor\")",
        true)]
    [InlineData(
        "ShellPageTarget<int>.ForRegistration<TestViewModel>().WithRestoration(\"editor\").WithRestoration<int>(\"editor\")",
        true)]
    [InlineData("ShellPageTarget.ForRegistration<NoState>().WithRestoration<int>(\"editor\")", true)]
    [InlineData("ShellPageTarget.ForRegistration<TestViewModel>().WithRestoration<string>(\"editor\")", false)]
    [InlineData("ShellPageTarget.ForRegistration<IRestorable<string>>().WithRestoration<string>(\"editor\")", false)]
    [InlineData("ShellPageTarget.ForRegistration<TestViewModel>().WithRestoration(\"editor\")", false)]
    [InlineData("ShellPageTarget.ForRegistration<Base>().WithRestoration<int>(\"editor\")", true)]
    [InlineData("ShellPageTarget.ForRegistration<GenericViewModel<int>>().WithRestoration<string>(\"editor\")", true)]
    [InlineData("ShellPageTarget.ForRegistration<GenericViewModel<string>>().WithRestoration<string>(\"editor\")", false)]
    [InlineData("ShellPageTarget.ForRegistration<GenericViewModel<T>>().WithRestoration<string>(\"editor\")", false)]
    [InlineData("unknown.WithRestoration<int>(\"editor\")", false)]
    [InlineData("new Consumer().WithRestoration<int>(\"editor\")", false)]
    public async Task Restoration_DiagnosesOnlyKnownIncompatibleState(string expression, bool expected)
    {
        var source = $$"""
                       using AppShell.Avalonia.Navigation.Registration;
                       using AppShell.Avalonia.Navigation.State;
                       using Avalonia.Controls;
                       sealed class TestViewModel : Base, IRestorable<string>
                       {
                           public string Capture() => "";
                           public void Restore(string state) { }
                       }
                       class Base { }
                       class GenericViewModel<T> : IRestorable<T>
                       {
                           public T Capture() => default!;
                           public void Restore(T state) { }
                       }
                       sealed class NoState { }
                       class Consumer
                       {
                           public void WithRestoration<TState>(string key) { }
                           void Use<T>(ShellPageTarget unknown)
                           {
                               {{expression}};
                           }
                       }
                       """;
        await AssertDiagnosticAsync(source, expected ? "ASHELL041" : null);
    }

    [Theory]
    [InlineData("sealed class Policy : IToastStackPolicy { }", true)]
    [InlineData("readonly struct Policy : IToastStackPolicy { }", true)]
    [InlineData("sealed class Policy : MarkerBase { }", true)]
    [InlineData(
        "sealed class Policy : Ordering, IToastPlanPolicy { public ToastStackExecution Execution => default; public TimeSpan? DefaultDuration => null; public bool AppliesTo(ToastStackItem item) => true; public object SelectData(ToastStackItem item) => item; public ToastStackPlan Decide(ToastStackSnapshot snapshot, CancellationToken cancellationToken) => throw new NotImplementedException(); }",
        true)]
    [InlineData("sealed class Policy : Ordering { }", false)]
    [InlineData(
        "sealed class Policy : MarkerBase, IToastOrderPolicy { public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> items) => items; public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) => false; }",
        false)]
    [InlineData("interface Policy : IToastStackPolicy { }", false)]
    [InlineData("sealed class Policy : Other.IToastStackPolicy { }", false)]
    public async Task ToastPolicy_DiagnosesConcreteTypesWithInvalidContract(string declaration, bool expected)
    {
        var source = $$"""
                       using System;
                       using System.Collections.Generic;
                       using System.Threading;
                       using AppShell.Avalonia.Overlays.Toasts.Plans;
                       using AppShell.Avalonia.Overlays.Toasts.Stack;

                       abstract class MarkerBase : IToastStackPolicy { }
                       abstract class Ordering : IToastOrderPolicy
                       {
                           public IEnumerable<ToastStackItem> Order(IReadOnlyList<ToastStackItem> items) => items;
                           public bool CanPreempt(ToastStackItem incoming, ToastStackItem visible) => false;
                       }
                       namespace Other { interface IToastStackPolicy { } }

                       {{declaration}}
                       """;
        await AssertDiagnosticAsync(source, expected ? "ASHELL042" : null, "Policy");
    }

    [Theory]
    [InlineData("services.AddAppShellSession().AddScoped<AppShellSession>();", true)]
    [InlineData("services.AddAppShellSession(_ => { }).AddScoped<AppShellSession>();", true)]
    [InlineData("services.AddAppShellSession(); services.AddScoped<AppShellSession>();", true)]
    [InlineData("services.AddAppShellSession(RegisterPages); services.AddScoped<AppShellSession>();", true)]
    [InlineData("services.AddAppShellSession(static _ => { }); services.AddScoped<AppShellSession>();", true)]
    [InlineData(
        "static void RegisterLocal(AppShellPageRegistration _) { } services.AddAppShellSession(RegisterLocal); services.AddScoped<AppShellSession>();",
        true)]
    [InlineData("services.AddAppShell().AddScoped<AppShellSession>();", true)]
    [InlineData("services.AddAppShell(); services.AddScoped<AppShellSession>();", true)]
    [InlineData("ServiceCollectionServiceExtensions.AddScoped<AppShellSession>(services.AddAppShellSession());", true)]
    [InlineData("services.AddAppShellSession(); services.AddScoped(_ => new AppShellSession());", true)]
    [InlineData("services.AddAppShell().AddScoped(_ => new AppShellSession());", true)]
    [InlineData("services.AddAppShellSession(); services.AddSingleton(new AppShellSession());", true)]
    [InlineData("services.AddAppShellSession().AddSingleton(new AppShellSession());", true)]
    [InlineData("services.AddAppShellSession(); services.AddTransient<AppShellSession>();", true)]
    [InlineData("services.AddAppShell().AddTransient<AppShellSession>();", true)]
    [InlineData("services.AddAppShellSession().AddScoped<AppShellSession, AppShellSession>();", true)]
    [InlineData("services.AddScoped<AppShellSession>(); services.AddAppShellSession();", false)]
    [InlineData("services.AddScoped(_ => new AppShellSession()); services.AddAppShellSession();", false)]
    [InlineData("services.AddAppShellSession(); other.AddScoped<AppShellSession>();", false)]
    [InlineData("services.AddAppShellSession(); other.AddSingleton(new AppShellSession());", false)]
    [InlineData("if (flag) { services.AddAppShellSession(); } services.AddScoped<AppShellSession>();", false)]
    [InlineData("services.AddAppShell(_ => services = other); services.AddScoped<AppShellSession>();", false)]
    [InlineData("services.AddAppShellSession(_ => services = other); services.AddScoped<AppShellSession>();", false)]
    [InlineData(
        "void RegisterLocal(AppShellPageRegistration _) => services = other; services.AddAppShellSession(RegisterLocal); services.AddScoped<AppShellSession>();",
        false)]
    [InlineData("services.AddAppShellSession(RegisterPages); other.AddScoped<AppShellSession>();", false)]
    [InlineData("services.AddAppShellSession(); services.AddScoped<Consumer>();", false)]
    [InlineData("services.AddAppShellSession().AddSingleton<object>(new AppShellSession());", false)]
    [InlineData("services.AddAppShellSession().AddKeyedTransient<AppShellSession>(\"other\");", false)]
    [InlineData("services.AddAppShellSession(); services.TryAddScoped<AppShellSession>();", false)]
    [InlineData("services.AddAppShellSession(); AddScoped<AppShellSession>(services);", false)]
    public async Task DiRegistration_DiagnosesDirectLateReplacementOfAppShellSession(string statements, bool expected)
    {
        var source = $$"""
                       using AppShell.Avalonia.Navigation.Registration;
                       using AppShell.Avalonia.Navigation.Session;
                       using Microsoft.Extensions.DependencyInjection;
                       using Microsoft.Extensions.DependencyInjection.Extensions;
                       class Consumer
                       {
                           static void AddScoped<T>(IServiceCollection services) { }
                           static void RegisterPages(AppShellPageRegistration pages) { }
                           void Use(IServiceCollection services, IServiceCollection other, bool flag)
                           {
                               {{statements}}
                           }
                       }
                       """;
        await AssertDiagnosticAsync(source, expected ? "ASHELL043" : null, generateRegistration: true);
    }

    private static async Task AssertDiagnosticAsync(string source, string? expected, string? expectedSpan = null,
        bool generateRegistration = false)
    {
        var token = TestContext.Current.CancellationToken;
        Compilation compilation = NavigationApiTests.CompileSource(source);
        var sourceTree = compilation.SyntaxTrees.Single();
        if (generateRegistration)
        {
            GeneratorDriver driver = CSharpGeneratorDriver.Create(new AppShellPageGenerator());
            driver.RunGeneratorsAndUpdateCompilation(compilation, out compilation, out var generatorDiagnostics, token);
            generatorDiagnostics.Should().BeEmpty();
        }

        compilation.GetDiagnostics(token).Where(item => item.Severity == DiagnosticSeverity.Error).Should().BeEmpty();

        var diagnostics = await compilation
            .WithAnalyzers([new ContractSafetyAnalyzer(), new SessionRegistrationAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(token);

        if (expected is null)
        {
            diagnostics.Should().BeEmpty();
        }
        else
        {
            var diagnostic = diagnostics.Should().ContainSingle().Which;
            diagnostic.Id.Should().Be(expected);
            diagnostic.Location.SourceTree.Should().BeSameAs(sourceTree);
            if (expectedSpan is not null)
            {
                source.Substring(diagnostic.Location.SourceSpan.Start, diagnostic.Location.SourceSpan.Length)
                    .Should().Be(expectedSpan);
            }
        }
    }
}
