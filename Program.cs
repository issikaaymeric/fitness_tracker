namespace FitnessTracker;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var store = new JsonDataStore();
        var authentication = new AuthenticationService(store);
        Application.Run(new LoginForm(authentication));
    }
}
