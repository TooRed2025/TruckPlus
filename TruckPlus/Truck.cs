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

        public static ConfigEntry<bool> EnableKillCharge { get; private set; }
        public static ConfigEntry<int> PointsPerKill { get; private set; }
        public static ConfigEntry<float> Diff1Mul { get; private set; }
        public static ConfigEntry<float> Diff2Mul { get; private set; }
        public static ConfigEntry<float> Diff3Mul { get; private set; }

        //卡车复活
        public static ConfigEntry<int> TruckReviveExtra { get; private set; }
        public static ConfigEntry<bool> InstantRevive { get; private set; }
        public static ConfigEntry<int> TruckReviveHealth { get; private set; }
        public static ConfigEntry<bool> AutoReviveAllPlayers { get; private set; }

        //卡车持续回血
        public static ConfigEntry<bool> EnableTruckHeal { get; private set; }
        public static ConfigEntry<int> TruckHealAmount { get; private set; }

        //全撤离点完成后在卡车里隐形
        public static ConfigEntry<bool> HideInTruckAfterExtraction { get; private set; }

        //车内体力恢复速度
        public static ConfigEntry<int> TruckEnergyRate { get; private set; }

        //全员归队奖励
        public static ConfigEntry<int> TeamRewardPerPlayer { get; private set; }

        //复活保护时长
        public static ConfigEntry<int> ReviveProtectSeconds { get; private set; }

        //每个提取点完成时在卡车内生成的补给数量
        public static ConfigEntry<int> PacksPerPoint { get; private set; }

        //本关是否已发放
        private static bool teamRewardGiven;

        //复活次数
        public static int TruckReviveCredits;

        public static bool allPlayersDead;

        //团队传送机会
        public static bool TeamWipeUsed;

        //提取点完成后生成的补给权重表
        private static readonly (string asset, int weight)[] SupplyTiers =
        [
            ("Item Health Pack Small", 80),
            ("Item Health Pack Medium", 15),
            ("Item Health Pack Large", 4),
            ("Item ReviveItem", 1),
        ];

        internal static void Init(ConfigFile config)
        {
            var charge = "Charging Station";
            var revive = "Revive";
            var truck = "Truck";

            //充电桩
            CostMultiplier = config.Bind(charge, "ChargeCostMultiplier", 0.9f,new ConfigDescription("Charging station power cost multiplier", new AcceptableValueRange<float>(0.1f, 1f)));
            EnableKillCharge = config.Bind(charge, "EnableKillCharge", true, "Recharge the charging station by killing enemies");
            PointsPerKill = config.Bind(charge, "PointsPerKill", 30,new ConfigDescription("Charge points per kill", new AcceptableValueRange<int>(0, 50)));
            Diff1Mul = config.Bind(charge, "KillChargeDifficulty1", 0.1f, new ConfigDescription("Difficulty 1 multiplier", new AcceptableValueRange<float>(0f, 1f)));
            Diff2Mul = config.Bind(charge, "KillChargeDifficulty2", 0.2f, new ConfigDescription("Difficulty 2 multiplier", new AcceptableValueRange<float>(0f, 1f)));
            Diff3Mul = config.Bind(charge, "KillChargeDifficulty3", 0.3f, new ConfigDescription("Difficulty 3 multiplier", new AcceptableValueRange<float>(0f, 1f)));
            TruckEnergyRate = config.Bind(charge, "TruckEnergyRate", 1, new ConfigDescription("The additional energy points recovered per second inside the truck", new AcceptableValueRange<int>(0, 20)));

            //复活
            AutoReviveAllPlayers = config.Bind<bool>(revive, "AutoReviveAllPlayers", true, "Auto revive all players when the whole team dies during a level");
            TruckReviveExtra = config.Bind(revive, "TruckReviveExtra", 4, new ConfigDescription("Extra truck revives per level", new AcceptableValueRange<int>(0, 20)));
            InstantRevive = config.Bind(revive, "InstantRevive", true, "Instantly revive when a death head reaches the extraction point");
            TruckReviveHealth = config.Bind(revive, "TruckReviveHealth", 19,new ConfigDescription("Health after a truck revive", new AcceptableValueRange<int>(0, 49)));
            ReviveProtectSeconds = config.Bind(revive, "ReviveProtectSeconds", 3, new ConfigDescription("Invincibility and no-aggro time after a revive (0 = off)", new AcceptableValueRange<int>(0, 10)));

            //卡车
            EnableTruckHeal = config.Bind(truck, "EnableTruckHeal", true, "Continuously heal while inside the truck");
            TruckHealAmount = config.Bind(truck, "TruckHealAmount", 1, new ConfigDescription("Health restored per tick", new AcceptableValueRange<int>(1, 10)));
            HideInTruckAfterExtraction = config.Bind(truck, "HideInTruckAfterExtraction", true, "enemies stop noticing players inside the truck after all extraction points are completed");
            TeamRewardPerPlayer = config.Bind(truck, "TeamRewardPerPlayer", 1, new ConfigDescription("Reward per player for team completion", new AcceptableValueRange<int>(0, 10)));
            PacksPerPoint = config.Bind(truck, "PacksPerPoint", 0, new ConfigDescription("Medical supplies spawned in the truck per completed extraction point (0 = off)", new AcceptableValueRange<int>(0, 5)));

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

        //当前房间人数
        private static int PlayerCount()
        {
            if (SemiFunc.IsMultiplayer())
            {
                int n = PhotonNetwork.PlayerList.Length;
                if (n > 0) return n;
            }
            return 1;
        }

        //关卡开始时重置卡车复活次数、团灭标记和复活检测计时
        internal static void ResetTruckRevive()
        {
            teamRewardGiven = false;
            allPlayersDead = false;
            if (!SemiFunc.RunIsLevel()) return;

            TruckReviveCredits = TruckReviveExtra.Value + PlayerCount();
            TeamWipeUsed = false;

            Main.BugLog($"Truck revive credits reset to: {TruckReviveCredits}");
        }

        //死人头在卡车里时立即复活
        internal static void CheckInstantRevive(PlayerDeathHead head)
        {
            if (!InstantRevive.Value) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;

            if (!SemiFunc.PerSecond(1f, head)) return;

            if (!head.roomVolumeCheck.inTruck) return;
            if (TruckReviveCredits <= 0) return;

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
            if (!SemiFunc.RunIsLevel()) return;
            if (!SemiFunc.PerSecond(0.2f, avatar)) return;
            if (avatar.isDisabled || avatar.deadSet) return;
            if (!avatar.RoomVolumeCheck.inTruck) return;

            var ph = avatar.playerHealth;
            if (ph.health <= 0 || ph.health >= ph.maxHealth) return;
            ph.HealOther(Mathf.Min(TruckHealAmount.Value, ph.maxHealth - ph.health), false);
        }

        //传送所有玩家到卡车
        internal static void ReviveToTruck(PlayerDeathHead head)
        {
            if (!AutoReviveAllPlayers.Value || !InstantRevive.Value) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (!SemiFunc.RunIsLevel()) return;
            if (!allPlayersDead) return;
            if (TeamWipeUsed) return;
            //最后死亡的玩家在卡车里，先让他自己消耗复活次数
            if (head.playerAvatar != null && head.playerAvatar.RoomVolumeCheck.inTruck && TruckReviveCredits > 0) return;

            Transform truckTransform = TruckSafetySpawnPoint.instance?.transform;
            if (truckTransform == null) return;

            //团灭时按人数补充卡车复活次数
            TruckReviveCredits += PlayerCount();
            Main.BugLog($"Team wipe: truck revive credits +{PlayerCount()}，current: {TruckReviveCredits}");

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

        //全员存活且都在卡车里才按人数发钱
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

        //某个提取点完成时，在卡车内生成补给
        internal static void OnPointCompleted()
        {
            if (PacksPerPoint.Value <= 0) return;
            if (!SemiFunc.IsMasterClientOrSingleplayer()) return;
            if (!SemiFunc.RunIsLevel()) return;

            for (int i = 0; i < PacksPerPoint.Value; i++)
            {
                if (!TryPickWeighted(SupplyTiers, out string asset)) continue;

                var item = GetItem(asset);
                if (item == null)
                {
                    Main.BugLog($"Item not found: {asset}");
                    continue;
                }

                Vector3 pos = TruckSafetySpawnPoint.instance.transform.position + Vector3.up * 0.8f
                    + new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));

                SpawnItem(item, pos, Quaternion.identity);

                Main.BugLog($"Extraction point completed, truck supply: {asset}");
            }
        }

        //复活后给本地玩家一段无敌/不被索敌时间
        internal static void ReviveProtect(PlayerAvatar avatar)
        {
            int seconds = ReviveProtectSeconds.Value;
            if (seconds <= 1) return;
            if (!avatar.isLocal) return;

            avatar.playerHealth.InvincibleSet(seconds);
            avatar.OverrideDisableEnemyInvestigate(seconds);

            Main.BugLog($"Revive protection: {seconds}s");
        }

        //按资产名取物品
        private static Item GetItem(string assetName)
        {
            if (string.IsNullOrEmpty(assetName)) return null;
            StatsManager.instance.itemDictionary.TryGetValue(assetName, out var item);
            return item;
        }

        //生成物品
        private static void SpawnItem(Item item, Vector3 position, Quaternion rotation)
        {
            if (GameManager.Multiplayer())
                PhotonNetwork.InstantiateRoomObject(item.prefab.ResourcePath, position, rotation, 0);
            else
                Object.Instantiate(item.prefab.Prefab, position, rotation);
        }

        //按权重取一个
        private static bool TryPickWeighted((string asset, int weight)[] table, out string result)
        {
            result = null;

            int total = 0;
            foreach (var (_, weight) in table) total += Mathf.Max(0, weight);
            if (total <= 0) return false;

            int r = Random.Range(0, total);
            foreach (var (asset, weight) in table)
            {
                int w = Mathf.Max(0, weight);
                if (r < w) { result = asset; return true; }
                r -= w;
            }
            return false;
        }
    }
}
