using HarmonyLib;

namespace TruckPlus.Hook
{
    [HarmonyPatch(typeof(EnemyVision))]
    public static class EnemyVisionHook
    {
        [HarmonyPatch("VisionTrigger")]
        [HarmonyPrefix]
        public static bool VisionTrigger(PlayerAvatar player)
        {
            return !Truck.IsHiddenInTruck(player);
        }
    }
}