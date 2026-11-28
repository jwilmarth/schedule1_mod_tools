using System;
using System.Collections.Generic;
using System.IO;
using MelonLoader;

[assembly: MelonInfo(typeof(ModTools.Mod), "Mod Tools", "0.1.0", "jwilmarth")]
[assembly: MelonGame("TVGS", "Schedule I")]

namespace ModTools
{
    /// <summary>
    /// Mod Tools: a phone app ("MOD") with handy tools for testing mods (and, well, cheating).
    /// Tools so far: teleport to any owned property or business.
    /// </summary>
    public class Mod : MelonMod
    {
        public static MelonLogger.Instance Log;

        public override void OnInitializeMelon()
        {
            Log = LoggerInstance;
            Log.Msg($"Build from {File.GetLastWriteTime(typeof(Mod).Assembly.Location):yyyy-MM-dd HH:mm}. Open the MOD app on the phone.");
        }

        public override void OnUpdate()
        {
            Step("Phone app", PhoneIcon.Update);
            Step("Tools window", ToolsWindow.Update);
        }

        public override void OnGUI() => Step("Tools window drawing", ToolsWindow.OnGUI);

        /// <summary>A short log line for notable actions, so the end of the log shows what the mod did last.</summary>
        public static void Trace(string what)
        {
            try { Log.Msg("[trace] " + what); } catch { }
        }

        // Each per-frame step is guarded separately; repeated errors are logged at most once every 10 seconds.
        static readonly Dictionary<string, float> _stepErrorAt = new();
        static void Step(string name, Action action)
        {
            try { action(); }
            catch (Exception e)
            {
                float now = UnityEngine.Time.unscaledTime;
                if (!_stepErrorAt.TryGetValue(name, out var t) || now - t > 10f)
                {
                    _stepErrorAt[name] = now;
                    Log.Error($"{name} failed: {e}");
                }
            }
        }
    }
}
