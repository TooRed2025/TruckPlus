using HarmonyLib;

namespace TruckPlus.Hook
{
    [HarmonyPatch(typeof(ChargingStation))]
    public static class ChargingStationHook
    {
        [HarmonyPatch("Start")]
        [HarmonyPostfix]
        public static void Start(ChargingStation __instance)
        {
            Truck.BatteryChargeCost(__instance);
        }
    }
}