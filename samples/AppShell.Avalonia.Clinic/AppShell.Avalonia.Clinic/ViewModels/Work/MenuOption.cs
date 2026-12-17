namespace AppShell.Avalonia.Clinic.ViewModels.Work;

public sealed class MenuOption
{
    public MenuOption(Module module)
    {
        Module = module;
    }

    public Module Module { get; }
    public string Text => Module.Text();
    public bool Primary => Module is Module.Desk or Module.People or Module.Inbox;
}
