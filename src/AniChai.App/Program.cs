using AniChai.Core;

namespace AniChai.App;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, "AniChai.SingleInstance", out bool first);
        if (!first) return;
        ApplicationConfiguration.Initialize();
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AniChai", "settings.json");
        var store = new SettingsStore(path);
        var controller = new Controller(store.Load(), new SendInputNudger(), () => DateTime.Now);
        Application.Run(new HeartForm(controller, store));
    }
}
