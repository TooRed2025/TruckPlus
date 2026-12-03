using BepInEx.Configuration;
using Photon.Pun;
using System.Collections.Generic;
using UnityEngine;
using static HurtCollider;

namespace TruckPlus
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
        public static ConfigEntry<int> TruckReviveHealth { get; private set; }
        public static ConfigEntry<bool> AutoReviveAllPlayers { get; private set; }

        //卡车持续回血
        public static ConfigEntry<bool> EnableTruckHeal;
        public static ConfigEntry<int> TruckHealAmount;
        public static ConfigEntry<int> TruckHealInterval;

        //全撤离点完成后在卡车里隐形
        public static ConfigEntry<bool> HideInTruckAfterExtraction;

        //车内体力恢复速度（0=关闭）
        public static ConfigEntry<int> TruckEnergyRate;

        //全员归队奖励（0=关闭）
        public static ConfigEntry<int> TeamRewardPerPlayer;

        //本关是否已发放
        private static bool teamRewardGiven;

        //复活次数
        public static int TruckReviveCredits;

        public static bool allPlayersDead;

        //团队传送机会
        public static bool TeamWipeUsed;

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

            AutoReviveAllPlayers = config.Bind<bool>(sec, "AutoReviveAllPlayers", true, "Auto revive all players when the whole team dies during a level");
            TruckReviveLimit = config.Bind(sec, "TruckReviveLimit", 10, new ConfigDescription("Max truck revives per level", new AcceptableValueRange<int>(0, 99)));
            InstantRevive = config.Bind(sec, "InstantRevive", true, "Instantly revive when a death head reaches the extraction point");
            TruckReviveHealth = config.Bind(sec, "TruckReviveHealth", 19,new ConfigDescription("Health after a truck revive", new AcceptableValueRange<int>(0, 49)));
            TruckReviveCredits = TruckReviveLimit.Value;

            EnableTruckHeal = config.Bind(sec, "EnableTruckHeal", true, "Continuously heal while inside the truck");
            TruckHealAmount = config.Bind(sec, "TruckHealAmount", 1, new ConfigDescription("Health restored per tick", new AcceptableValueRange<int>(1, 5)));
            TruckHealInterval = config.Bind(sec, "TruckHealInterval", 5, new ConfigDescription("Heal interval (seconds)", new AcceptableValueRange<int>(1, 10)));

            HideInTruckAfterExtraction = config.Bind(sec, "HideInTruckAfterExtraction", true, "enemies stop noticing players inside the truck after all extraction points are completed");
            TruckEnergyRate = config.Bind(sec, "TruckEnergyRate", 1, new ConfigDescription("The additional energy points recovered per second inside the truck", new AcceptableValueRange<int>(0, 20)));
            TeamRewardPerPlayer = config.Bind(sec, "TeamRewardPerPlayer", 1, new ConfigDescription("Reward per player for team completion", new AcceptableValueRange<int>(0, 10)));

            Main.Log.LogInfo("TruckPlus loaded");
        }

        //充电桩充电消耗倍率
        internal static void BatteryChargeCost(ChargingStation station)
        {
            station.batteryChargeCost *= CostMultiplier.Value;
        }

        //击杀回电
        internal static void OnEnemyDeath(EnemyHealth health)
        {
            if (!EnableKillCharge.Value) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (RunManager.instance.restarting) return;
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

            station.chargeFloat = Mathf.Clamp01(station.chargeFloat + batteryPoints * 0.001f);
            station.chargeTotal = Mathf.Clamp(Mathf.RoundToInt(station.chargeFloat * 100f), 0, 100);
            StatsManager.instance.runStats["chargingStationChargeTotal"] = station.chargeTotal;
            Main.BugLog($"Charging station charge increased by {batteryPoints}, current: {station.chargeTotal}");
        }

        //关卡开始时重置卡车复活次数、团灭标记和复活检测计时
        internal static void ResetTruckRevive()
        {
            healTimers.Clear();
            allPlayersDead = false;
            teamRewardGiven = false;
            if (!SemiFunc.RunIsLevel()) return;
            TruckReviveCredits = TruckReviveLimit.Value;
            TeamWipeUsed = false;
            Main.BugLog($"Truck revive credits reset to: {TruckReviveCredits}");
        }

        //团灭时按人数补充卡车复活次数
        internal static void OnTeamWipe(int playerCount)
        {
            if (!SemiFunc.RunIsLevel()) return;
            if (!AutoReviveAllPlayers.Value) return;
            if (TeamWipeUsed) return;
            TruckReviveCredits += playerCount;
            Main.BugLog($"Team wipe: truck revive credits +{playerCount}, current: {TruckReviveCredits}");
        }

        //死人头在卡车里时立即复活
        internal static void CheckInstantRevive(PlayerDeathHead head)
        {
            if (!InstantRevive.Value) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;

            if (!SemiFunc.PerSecond(1f, head)) return;

            if (!head.roomVolumeCheck.inTruck) return;

            if (TruckReviveCredits <= 0)
            {
                Main.BugLog($"Out of truck revive credits");
                return;
            }
            head.playerAvatar.Revive(true);
            head.playerAvatar.playerHealth.HealOther(TruckReviveHealth.Value, true);
            TruckReviveCredits--;
            allPlayersDead = false;
            Main.BugLog($"Truck revive, credits left: {TruckReviveCredits}");
        }

        //卡车内持续回血
        internal static void HealTick(PlayerAvatar avatar)
        {
            if (!EnableTruckHeal.Value) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (avatar.isDisabled || avatar.deadSet) return;
            if (!SemiFunc.RunIsLevel()) return;

            if (!avatar.RoomVolumeCheck.inTruck)
            {
                healTimers[avatar] = 0f;
                return;
            }

            var ph = avatar.playerHealth;
            if (ph.health <= 0 || ph.health >= ph.maxHealth) return;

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
            if (!AutoReviveAllPlayers.Value && !InstantRevive.Value) return;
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
                if (!item.deadSet) continue;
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

        //全撤离点完成后，卡车内的玩家对敌人隐形
        internal static bool IsHiddenInTruck(PlayerAvatar avatar)
        {
            if (!HideInTruckAfterExtraction.Value) return false;
            if (!avatar.RoomVolumeCheck.inTruck) return false;
            return RoundDirector.instance.allExtractionPointsCompleted;
        }

        //车内蹲下额外恢复体力
        internal static void EnergyTick(PlayerAvatar avatar)
        {
            if (TruckEnergyRate.Value <= 0f) return;
            if (!avatar.RoomVolumeCheck.inTruck) return;

            var pc = PlayerController.instance;
            if (pc.EnergyCurrent >= pc.EnergyStart) return;

            float mul = avatar.isMoving ? 0.5f : 1f;
            pc.EnergyCurrent = Mathf.Min(pc.EnergyCurrent + TruckEnergyRate.Value * mul * Time.deltaTime, pc.EnergyStart);
        }

        //结算前调用：全员存活且都在卡车里才按人数发钱（每关一次）
        internal static void TeamReturnReward()
        {
            if (!SemiFunc.RunIsLevel()) return;
            if (TeamRewardPerPlayer.Value <= 0 || teamRewardGiven) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (!RoundDirector.instance.allExtractionPointsCompleted) return;

            var players = GameDirector.instance.PlayerList;

            int valid = 0;
            int dead = 0;
            int outside = 0;
            foreach (var p in players)
            {
                if (GameManager.Multiplayer() && (p.photonView == null || p.photonView.Owner == null)) continue;
                valid++;
                if (p.deadSet) { dead++; continue; }
                if (!p.RoomVolumeCheck.inTruck) outside++;
            }

            if (dead > 0 || outside > 0)
            {
                Main.BugLog($"Team reward skipped: {dead} dead, {outside} not inside the truck");
                return;
            }

            teamRewardGiven = true;

            int reward = valid * TeamRewardPerPlayer.Value;
            int cur = SemiFunc.StatGetRunCurrency();
            SemiFunc.StatSetRunCurrency(cur + reward);

            Main.BugLog($"Team reward: {valid} players x {TeamRewardPerPlayer.Value} = {reward}, balance {cur} -> {cur + reward}");
        }
    }
}
