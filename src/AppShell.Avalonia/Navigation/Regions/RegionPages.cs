namespace AppShell.Avalonia.Navigation.Regions;

using Contracts;
using Pages;
using Registration;
using Results;

internal sealed class RegionPages
{
    private readonly NavigationRegion _region;
    private readonly Lazy<AppShellViewModelNavigation?> _registered;

    internal RegionPages(NavigationRegion region)
    {
        _region = region;
        _registered = new Lazy<AppShellViewModelNavigation?>(() =>
            AppShellServiceCollectionExtensions.ForRegion(region.Session));
    }

    internal async Task<NavigationResult> OpenAsync<TInput>(ShellPageTarget<TInput> target, TInput input,
        ShellPageOptions? options, PageOperation operation, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!await _region.WaitForHostAsync(token).ConfigureAwait(false))
        {
            return NavigationResult.HostUnavailable;
        }

        if (_registered.Value is { } registered)
        {
            return operation == PageOperation.Push
                ? await registered.PushAsync(target, input, options, token).ConfigureAwait(false)
                : await registered.ReplaceStackAsync(target, input, options, token).ConfigureAwait(false);
        }

        if (target.Factory is not { } factory)
        {
            return _region.Session.Reject(NavigationResult.UnknownPage);
        }

        var request =
            new ShellPageRequest(_ => ValueTask.FromResult(factory(_region, new ShellPageInput<TInput>(input))))
            {
                Options = options,
                RegisteredPageType = target.ViewModelType
            };
        return await PageOpening.OpenAsync(_region.Session, request, token, operation: operation).ConfigureAwait(false);
    }

    internal async Task<ShellPageResult<TResult>> OpenForResultAsync<TInput, TResult>(
        ShellPageTarget<TInput, TResult> target, TInput input, ShellPageOptions? options, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(target);
        if (!await _region.WaitForHostAsync(token).ConfigureAwait(false))
        {
            return new ShellPageResult<TResult>.NotOpened(NavigationResult.HostUnavailable);
        }

        if (_registered.Value is { } registered)
        {
            return await registered.PushForResultAsync(target, input, options, token).ConfigureAwait(false);
        }

        if (target.Factory is not { } factory)
        {
            return new ShellPageResult<TResult>.NotOpened(_region.Session.Reject(NavigationResult.UnknownPage));
        }

        var opened = await _region.Session.Navigator.OpenLocalResultAsync<TInput, TResult>(input,
            context => new ShellPageRequest(_ => ValueTask.FromResult(factory(_region, context)))
            {
                Options = options,
                RegisteredPageType = target.ViewModelType
            }, token).ConfigureAwait(false);
        return await opened.Completion.ConfigureAwait(false);
    }
}
