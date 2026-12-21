namespace AppShell.Avalonia.Navigation.Session;

using DeepLinks;
using Microsoft.Extensions.DependencyInjection;
using Pages;
using Registration;
using global::AppShell.Avalonia.Overlays.Modals;

/// <summary>Registrations owned by one stack. Application providers are borrowed, never disposed here.</summary>
internal sealed class SessionConfiguration
{
    private readonly NavigationContext _owner;
    private readonly Lock _configurationLock;
    private ShellDeepLinks? _links;
    private bool _linksConfigured;
    private FormPresentations? _forms;
    private State.RestorationCatalog? _restoration;

    internal SessionConfiguration(NavigationContext owner, Lock configurationLock)
    {
        _owner = owner;
        _configurationLock = configurationLock;
    }

    internal IServiceProvider? RegistrationServices { get; set; }

    /// <summary>Provides registered pages when <see cref="PageScopeFactory"/> is absent.</summary>
    internal IServiceProvider? PageServices { get; set; }

    /// <summary>Creates a DI scope owned by each registered page opened through this session.</summary>
    internal IServiceScopeFactory? PageScopeFactory { get; set; }

    internal State.RestorationCatalog Restoration => LazyInitializer.EnsureInitialized(ref _restoration);

    internal void RegisterRestorable(State.IReplayTarget target, Func<object?, ShellPageKey>? keySelector)
    {
        lock (_configurationLock)
        {
            ObjectDisposedException.ThrowIf(_owner.IsDisposed, typeof(AppShellSession));
            Restoration.Register(target, keySelector);
        }
    }

    internal ModalPresentation DefaultModalPresentation
    {
        get;
        set
        {
            ModalRequest.Validate(value);
            field = value;
        }
    } = ModalPresentation.Dialog;

    internal FormPresentations Forms => LazyInitializer.EnsureInitialized(ref _forms);

    internal ShellDeepLinks GetLinks()
    {
        lock (_configurationLock)
        {
            var existing = _links;
            var links = _links ??= new ShellDeepLinks(_owner.Navigation);
            if (_owner.IsDisposed)
            {
                links.Close();
                return links;
            }

            if (_linksConfigured || (!_owner.Navigation.IsWindow && _owner.Region is null))
            {
                return links;
            }

            // A configuration callback can close the session before the router is returned.
            _linksConfigured = true;
            try
            {
                if (existing is null)
                {
                    AppShellServiceCollectionExtensions.ConfigureLinks(_owner, links);
                }
                else
                {
                    links.ExtendBeforeAttachment(_owner);
                }
            }
            catch
            {
                _linksConfigured = false;
                if (existing is null)
                {
                    links.Close();
                    _links = null;
                }

                throw;
            }

            return links;
        }
    }

    internal void OnRegionAttached()
    {
        lock (_configurationLock)
        {
            if (_links is not null && !_linksConfigured)
            {
                GetLinks();
            }
        }
    }

    internal void ChangeWindow(SessionConfiguration previous, SessionConfiguration current)
    {
        if (previous.RegistrationServices == current.RegistrationServices &&
            previous.PageScopeFactory == current.PageScopeFactory &&
            previous.PageServices == current.PageServices)
        {
            return;
        }

        lock (_configurationLock)
        {
            _links = null;
            _linksConfigured = false;
        }
    }

    internal void Close()
    {
        lock (_configurationLock)
        {
            RegistrationServices = null;
            PageServices = null;
            PageScopeFactory = null;
            _restoration = null;
            _links?.Close();
        }
    }
}
