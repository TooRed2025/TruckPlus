using System.Collections.Generic;
using TruckShelfScreen;

namespace TruckPlus
{
    public static class ChatScreen
    {
        private const int Page = 0;
        private const int MaxLines = 8;
        private const int MaxChars = 80;
        private const string NameColor = "#A9E7A9";

        private static readonly List<string> Lines = [];

        internal static void Add(PlayerAvatar player, string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;

            string name = string.IsNullOrEmpty(player.playerName) ? "Player" : player.playerName;
            string line = $"→<color={NameColor}>{name}</color>: {message.Trim()}";
            
            if (line.Length > MaxChars) line = line[..MaxChars] + "…";

            Lines.Add(line);
            if (Lines.Count > MaxLines) Lines.RemoveAt(0);

            ScreenUI.SetPageText(Page, string.Join("\n", Lines));
        }
    }
}