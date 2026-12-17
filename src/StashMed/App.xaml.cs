namespace StashMed;

/// <summary>The application.</summary>
public partial class App : Application
{
    private readonly AppShell _shell;

    /// <summary>Creates the app with its shell.</summary>
    public App(AppShell shell)
    {
        InitializeComponent();
        _shell = shell;
    }

    /// <inheritdoc/>
    protected override Window CreateWindow(IActivationState? activationState) => new(_shell);
}
