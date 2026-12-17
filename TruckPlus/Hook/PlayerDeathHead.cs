using HarmonyLib;

namespace TruckPlus.Hook
{
    [HarmonyPatch(typeof(PlayerDeathHead))]
    public static class PlayerDeathHeadTriggerHook
    {
        [HarmonyPatch("Update")]
        [HarmonyPostfix]
        public static void Update(PlayerDeathHead __instance)
        {
            Truck.CheckInstantRevive(__instance);
        }

        [HarmonyPatch("Trigger")]
        [HarmonyPostfix]
        public static void Trigger(PlayerDeathHead __instance)
        {
            Truck.ReviveToTruck(__instance);
        }
    }
}