using HarmonyLib;

namespace TruckPlus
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

            [HarmonyPatch("ReviveRPC")]
            [HarmonyPostfix]
            public static void ReviveRPC(PlayerAvatar __instance)
            {
                if (__instance == null) return;
                Truck.ReviveProtect(__instance);
            }

            [HarmonyPatch(typeof(PlayerAvatar), "CrouchRestUpgrade")]
            [HarmonyPostfix]
            public static void CrouchRestUpgrade(PlayerAvatar __instance)
            {
                if (!__instance.upgradeCrouchRestActive) return;
                Truck.EnergyTick(__instance);
            }

            [HarmonyPatch("ChatMessageSpeak")]
            [HarmonyPostfix]
            public static void ChatMessageSpeak(PlayerAvatar __instance, string _message)
            {
                if (!ChatScreen.ShelfScreenAvailable) return;
                if (__instance == null) return;
                ChatScreen.Add(__instance, _message);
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
                Truck.ReviveToTruck(__instance);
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
                if (!ChatScreen.ShelfScreenAvailable) return;
                ChatScreen.Greet();
            }
        }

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
}
