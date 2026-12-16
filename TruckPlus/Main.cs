using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

namespace TruckPlus
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("TooRed.TruckShelfScreen", BepInDependency.DependencyFlags.HardDependency)]
    public class Main : BaseUnityPlugin
    {
        private const string PluginGuid = "TooRed.TruckPlus";
        private const string PluginName = "TruckPlus";
        private const string PluginVersion = "1.0.5";
        internal static ManualLogSource Log { get; private set; }
        public static ConfigEntry<string> DeBug { get; private set; }

        private static Harmony Harmony;

        private void Awake()
        {
            Log = Logger;
            Harmony = new Harmony(PluginGuid);

            DeBug = Config.Bind("General", "DebugMode", "Off", new ConfigDescription("Debug mode", new AcceptableValueList<string>("Off", "Debug", "All")));
            Truck.Init(Config);
            ChatScreen.Init(Config);
            Harmony.PatchAll();
        }

        public static void BugLog(string message)
        {
            if (DeBug.Value == "Off") return;
            if (DeBug.Value == "Debug") { Log.LogDebug($"{message}"); return; }
            Log.LogInfo($"{message}");
        }
    }
}
