using HarmonyLib;

namespace TruckPlus.Hook
{
    [HarmonyPatch(typeof(LevelGenerator))]
    public static class LevelGeneratorHook
    {
        [HarmonyPatch("GenerateDone")]
        [HarmonyPrefix]
        public static void GenerateDone()
        {
            Truck.ResetTruckRevive();
        }

        [HarmonyPatch("GenerateDone")]
        [HarmonyPostfix]
        public static void GenerateDonePostfix()
        {
            ChatScreen.Greet();
        }
    }
}