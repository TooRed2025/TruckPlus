using HarmonyLib;

namespace TruckPlus.Hook
{
    [HarmonyPatch(typeof(TruckScreenText))]
    public static class TruckScreenTextHook
    {
        [HarmonyPatch("GotoNextLevel")]
        [HarmonyPrefix]
        public static void GotoNextLevel()
        {
            Truck.TeamReturnReward();
        }
    }
}