using HarmonyLib;

namespace TruckPlus.Hook
{
    [HarmonyPatch(typeof(EnemyHealth))]
    public static class EnemyHealthHook
    {
        [HarmonyPatch("DeathRPC")]
        [HarmonyPostfix]
        public static void DeathRPC(EnemyHealth __instance)
        {
            Truck.OnEnemyDeath(__instance);
        }
    }
}