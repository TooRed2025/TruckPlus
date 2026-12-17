using HarmonyLib;

namespace TruckPlus.Hook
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
}