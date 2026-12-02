using HarmonyLib;

namespace RepoPlus
{
    public class Hook
    {
        [HarmonyPatch(typeof(PlayerAvatar))]
        public static class PlayerAvatarHook
        {
            [HarmonyPatch("Update")]
            [HarmonyPostfix]
            public static void Update(PlayerAvatar __instance)
            {
                if (__instance == null) return;
                Truck.HealTick(__instance);
            }

            [HarmonyPatch("PlayerDeathRPC")]
            [HarmonyPostfix]
            public static void PlayerDeathRPC(PlayerAvatar __instance)
            {
                if (__instance == null) return;
                Truck.AllPlayersDeathSet();
            }
        }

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
                Truck.ReviveToTruck();
            }
        }

        [HarmonyPatch(typeof(EnemyHealth))]
        public static class EnemyHealthAwakeHook
        {
            [HarmonyPatch("DeathRPC")]
            [HarmonyPostfix]
            public static void DeathRPC(EnemyHealth __instance)
            {
                Truck.OnEnemyDeath(__instance);
            }
        }

        [HarmonyPatch(typeof(LevelGenerator))]
        public static class LevelGeneratorHook
        {
            [HarmonyPatch("StartRoomGeneration")]
            [HarmonyPrefix]
            public static void StartRoomGeneration()
            {
                Truck.ResetTruckRevive();
            }
        }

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
}
