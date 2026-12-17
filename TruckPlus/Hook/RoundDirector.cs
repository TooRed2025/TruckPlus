using HarmonyLib;

namespace TruckPlus.Hook
{
    [HarmonyPatch(typeof(RoundDirector))]
    public static class RoundDirectorHook
    {
        [HarmonyPatch("ExtractionCompleted")]
        [HarmonyPostfix]
        public static void ExtractionCompleted()
        {
            Truck.OnPointCompleted();
        }
    }
}