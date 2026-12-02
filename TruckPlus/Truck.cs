using BepInEx.Configuration;
using Photon.Pun;
using System.Collections.Generic;
using UnityEngine;

namespace RepoPlus
{
    public static class Truck
    {
        public static ConfigEntry<float> CostMultiplier { get; private set; }

        public static ConfigEntry<bool> EnableKillCharge;
        public static ConfigEntry<int> PointsPerKill;
        public static ConfigEntry<float> Diff1Mul;
        public static ConfigEntry<float> Diff2Mul;
        public static ConfigEntry<float> Diff3Mul;

        //卡车复活
        public static ConfigEntry<int> TruckReviveLimit { get; private set; }
        public static ConfigEntry<bool> InstantRevive { get; private set; }
        public static ConfigEntry<float> InstantReviveInterval { get; private set; }
        public static ConfigEntry<int> TruckReviveHealth { get; private set; }
        public static ConfigEntry<bool> AutoReviveAllPlayers { get; private set; }

        //卡车持续回血
        public static ConfigEntry<bool> EnableTruckHeal;
        public static ConfigEntry<int> TruckHealAmount;
        public static ConfigEntry<int> TruckHealInterval;

        //复活次数
        public static int TruckReviveCredits;

        public static bool allPlayersDead;

        //团队传送机会
        public static bool TeamWipeUsed;

        //头部检测间隔
        private static readonly Dictionary<PlayerDeathHead, float> headLastCheck = [];
        private static readonly Dictionary<PlayerAvatar, float> healTimers = [];

        internal static void Init(ConfigFile config)
        {
            var sec = "Truck";
            CostMultiplier = config.Bind(sec, "ChargeCostMultiplier", 0.9f,new ConfigDescription("Charging station power cost multiplier", new AcceptableValueRange<float>(0.1f, 1f)));
            EnableKillCharge = config.Bind(sec, "EnableKillCharge", true, "Recharge the charging station by killing enemies");
            PointsPerKill = config.Bind(sec, "PointsPerKill", 30,new ConfigDescription("Charge points per kill", new AcceptableValueRange<int>(0, 50)));
            Diff1Mul = config.Bind(sec, "KillChargeDifficulty1", 0.1f, new ConfigDescription("Difficulty 1 multiplier", new AcceptableValueRange<float>(0f, 1f)));
            Diff2Mul = config.Bind(sec, "KillChargeDifficulty2", 0.2f, new ConfigDescription("Difficulty 2 multiplier", new AcceptableValueRange<float>(0f, 1f)));
            Diff3Mul = config.Bind(sec, "KillChargeDifficulty3", 0.3f, new ConfigDescription("Difficulty 3 multiplier", new AcceptableValueRange<float>(0f, 1f)));

            AutoReviveAllPlayers = config.Bind<bool>(sec, "AutoReviveAllPlayers", false, "Auto revive all players when the whole team dies during a level");
            TruckReviveLimit = config.Bind(sec, "TruckReviveLimit", 10, new ConfigDescription("Max truck revives per level", new AcceptableValueRange<int>(0, 99)));
            InstantRevive = config.Bind(sec, "InstantRevive", true, "Instantly revive when a death head reaches the extraction point");
            InstantReviveInterval = config.Bind(sec, "InstantReviveInterval", 1f, new ConfigDescription("Revive check interval (seconds)", new AcceptableValueRange<float>(0.1f, 5f)));
            TruckReviveHealth = config.Bind(sec, "TruckReviveHealth", 19,new ConfigDescription("Health after a truck revive", new AcceptableValueRange<int>(0, 49)));
            TruckReviveCredits = TruckReviveLimit.Value;

            EnableTruckHeal = config.Bind(sec, "EnableTruckHeal", true, "Continuously heal while inside the truck");
            TruckHealAmount = config.Bind(sec, "TruckHealAmount", 1, new ConfigDescription("Health restored per tick", new AcceptableValueRange<int>(1, 5)));
            TruckHealInterval = config.Bind(sec, "TruckHealInterval", 5, new ConfigDescription("Heal interval (seconds)", new AcceptableValueRange<int>(1, 10)));

            Main.Log.LogInfo("TruckPlus loaded");
        }

        //充电桩充电消耗倍率
        internal static void BatteryChargeCost(ChargingStation station)
        {
            if (station == null) return;
            station.batteryChargeCost *= CostMultiplier.Value;
        }

        //击杀回电
        internal static void OnEnemyDeath(EnemyHealth health)
        {
            if (!EnableKillCharge.Value || health == null) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (RunManager.instance == null || RunManager.instance.restarting) return;
            if (!SemiFunc.RunIsLevel()) return;

            var parent = health.enemy?.EnemyParent;
            float mul = 1f;
            if (parent != null)
            {
                mul = parent.difficulty switch
                {
                    EnemyParent.Difficulty.Difficulty1 => Diff1Mul.Value,
                    EnemyParent.Difficulty.Difficulty2 => Diff2Mul.Value,
                    _ => Diff3Mul.Value,
                };
            }
            AddCharge(PointsPerKill.Value * mul);
        }

        //更新电量
        private static void AddCharge(float batteryPoints)
        {
            if (batteryPoints <= 0f) return;

            var station = ChargingStation.instance;
            if (station == null) return;

            station.chargeFloat = Mathf.Clamp01(station.chargeFloat + batteryPoints * 0.001f);
            station.chargeTotal = Mathf.Clamp(Mathf.RoundToInt(station.chargeFloat * 100f), 0, 100);
            StatsManager.instance.runStats["chargingStationChargeTotal"] = station.chargeTotal;
            Main.BugLog($"Charging station charge increased by {batteryPoints}, current: {station.chargeTotal}");
        }

        //关卡开始时重置卡车复活次数、团灭标记和复活检测计时
        internal static void ResetTruckRevive()
        {
            headLastCheck.Clear();
            healTimers.Clear();
            if (!SemiFunc.RunIsLevel()) return;
            TruckReviveCredits = TruckReviveLimit.Value;
            TeamWipeUsed = false;
            Main.BugLog($"Truck revive credits reset to: {TruckReviveCredits}");
        }

        //团灭时按人数补充卡车复活次数
        internal static void OnTeamWipe(int playerCount)
        {
            if (!SemiFunc.RunIsLevel()) return;
            if (TeamWipeUsed) return;
            TruckReviveCredits += playerCount;
            Main.BugLog($"Team wipe: truck revive credits +{playerCount}, current: {TruckReviveCredits}");
        }

        //死人头在卡车里时立即复活
        internal static void CheckInstantRevive(PlayerDeathHead head)
        {
            if (!InstantRevive.Value) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;

            if (headLastCheck.TryGetValue(head, out float last) && Time.time - last < InstantReviveInterval.Value)
                return;
            headLastCheck[head] = Time.time;

            bool inTruck = head.roomVolumeCheck.inTruck;

            if (!inTruck) return;

            if (TruckReviveCredits <= 0)
            {
                Main.BugLog($"Out of truck revive credits");
                return;
            }
            head.playerAvatar.Revive(true);
            head.playerAvatar.playerHealth.HealOther(TruckReviveHealth.Value, true);
            TruckReviveCredits--;
            if (TruckReviveCredits == 0)
                Main.BugLog("Revive credits exhausted");
            Main.BugLog($"Truck revive, credits left: {TruckReviveCredits}");
        }

        //卡车内持续回血
        internal static void HealTick(PlayerAvatar avatar)
        {
            if (!EnableTruckHeal.Value || avatar == null) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (avatar.isDisabled || avatar.deadSet) return;
            if (LevelGenerator.Instance == null || !LevelGenerator.Instance.Generated) return;

            if (avatar.RoomVolumeCheck == null || !avatar.RoomVolumeCheck.inTruck)
            {
                healTimers[avatar] = 0f;
                return;
            }

            var ph = avatar.playerHealth;
            if (ph == null || ph.health <= 0 || ph.health >= ph.maxHealth) return;

            healTimers.TryGetValue(avatar, out float t);
            t += Time.deltaTime;
            healTimers[avatar] = t;
            if (t < TruckHealInterval.Value) return;
            healTimers[avatar] = 0f;

            ph.HealOther(Mathf.Min(TruckHealAmount.Value, ph.maxHealth - ph.health), false);
        }

        //传送所有玩家到卡车
        internal static void ReviveToTruck()
        {
            if (!AutoReviveAllPlayers.Value) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (!SemiFunc.RunIsLevel()) return;
            if (!allPlayersDead) return;
            if (TeamWipeUsed) return;

            Transform truckTransform = TruckSafetySpawnPoint.instance?.transform;
            if (truckTransform == null) return;

            TeamWipeUsed = true;
            Main.BugLog($"Whole team dead, teleporting all death heads to the truck for auto revive");

            foreach (PlayerAvatar item in SemiFunc.PlayerGetList())
            {
                if (!item.deadSet || item.playerDeathHead == null || item.playerDeathHead.physGrabObject == null) continue;
                item.playerDeathHead.triggeredTimer = 0f;
                item.playerDeathHead.physGrabObject.Teleport(truckTransform.position, Quaternion.identity);
            }
        }

        //所有玩家死亡标记
        internal static void AllPlayersDeathSet()
        {
            if (!SemiFunc.IsMultiplayer()) return;
            if (!PhotonNetwork.IsMasterClient) return;

            List<PlayerAvatar> list = SemiFunc.PlayerGetList();
            bool flag = true;
            foreach (PlayerAvatar item in list)
            {
                if (!item.deadSet)
                {
                    flag = false;
                    break;
                }
            }
            if (!flag) return;

            allPlayersDead = true;
            Main.BugLog($"All players are dead");

            //团灭时按人数补充卡车复活次数
            OnTeamWipe(list.Count);
        }
    }
}
