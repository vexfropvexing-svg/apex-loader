using BepInEx.Logging;
using BepInEx.Preloader.Core.Patching;

namespace ApexMods;

/// <summary>Opens the loading window and repeats what BepInEx really logs while it starts.</summary>
[PatcherPluginInfo("apexmods.boot", "Apex Boot", "2.0.0")]
public class Boot : BasePatcher
{
    public override void Initialize()
    {
        if (!Splash.Begin()) return;
        Splash.Joke("Feeding the pigeon");
        Logger.Listeners.Add(new Echo());
    }

    class Echo : ILogListener
    {
        public LogLevel LogLevelFilter => LogLevel.Info | LogLevel.Message | LogLevel.Warning | LogLevel.Error;

        public void LogEvent(object sender, LogEventArgs e)
        {
            // The plugin writes its own steps, so only the loader itself is repeated here.
            if (!Splash.Open || e.Source.SourceName == "Apex Mods") return;
            var text = e.Data?.ToString() ?? "";
            int end = text.IndexOf('\n');
            if (end >= 0) text = text.Substring(0, end);
            text = text.Trim();
            if (text.Length > 84) text = text.Substring(0, 84);
            if (text.Length > 0) Splash.Step(text);
        }

        public void Dispose() { }
    }
}
