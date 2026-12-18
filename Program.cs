namespace FitnessTracker;

/// Starts the Windows desktop app and prepares the login window.
internal static class Program
{
    // STAThread is a Windows Forms (desktop UI) requirement for clipboard and window behavior.
    [STAThread]
    /// Has no inputs and starts the app: initializes UI settings, opens the saved-user store, and shows login until the app closes.
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var store = new JsonDataStore();
        var authentication = new AuthenticationService(store);
        Application.Run(new LoginForm(authentication));
    }
}
