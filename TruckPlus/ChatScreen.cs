using BepInEx.Bootstrap;
using BepInEx.Configuration;
using System.Collections.Generic;
using TruckShelfScreen;

namespace TruckPlus
{
    public static class ChatScreen
    {
        private const int Page = 0;
        private const int MaxLines = 8;
        private const int MaxBodyChars = 40;
        private const string Header = "★ChatBox:\n";
        private const string Promo = "<color=#FFD700>This line is added by TruckPlus: press the rightmost button, it shows the chat log.</color>";

        private static readonly List<string> Lines = [];

        private static ConfigEntry<bool> EnableChatBox;
        internal static bool ShelfScreenAvailable;

        internal static void Init(ConfigFile config)
        {
            EnableChatBox = config.Bind("Chat Box", "EnableChatBox", true, "Show player chat on the truck screen");
            ShelfScreenAvailable = Chainloader.PluginInfos.ContainsKey("TooRed.TruckShelfScreen");
            if (!ShelfScreenAvailable) Main.Log.LogInfo("TruckShelfScreen not found, Chat Box disabled");
        }

        internal static void Add(PlayerAvatar player, string message)
        {
            if (!EnableChatBox.Value) return;
            if (string.IsNullOrWhiteSpace(message)) return;

            string name = string.IsNullOrEmpty(player.playerName) ? "Player" : player.playerName;

            if (message.Length > MaxBodyChars) message = message[..MaxBodyChars] + "…";

            string line = $"→<color=#A9E7A9>{name}</color>: {message.Trim()}";

            Lines.Add(line);
            if (Lines.Count > MaxLines) Lines.RemoveAt(0);

            ShelfScreenBridge.SetPageText(Page, Header + string.Join("\n", Lines));
        }

        internal static void Greet()
        {
            if (!EnableChatBox.Value) return;

            string text = ShelfScreenBridge.GetPageText(-1);
            if (string.IsNullOrEmpty(text)) return;
            if (text.Contains(Promo)) return;

            ShelfScreenBridge.SetPageText(-1, text + "\n\n" + Promo);
            ShelfScreenBridge.SetPageText(Page, Header);
        }

        //隔离
        private static class ShelfScreenBridge
        {
            internal static void SetPageText(int page, string text)
                => Api.SetPageText(page, text);

            internal static string GetPageText(int page)
                => Api.GetPageText(page);
        }
    }
}