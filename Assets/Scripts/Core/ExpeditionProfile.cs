using System;
using System.IO;
using UnityEngine;

namespace TerraRush
{
    [Serializable]
    public class RigSaveEntry
    {
        public int[] levels = { 1, 1, 1, 1, 1 };
        public int liveryIndex = 0;
    }

    [Serializable]
    public class BiomeRecordEntry
    {
        public float bestRaceTime = 0f;
        public float bestLapTime = 0f;
        public int bestRank = 0;
        public int timesCompleted = 0;
    }

    [Serializable]
    public class ExpeditionSaveData
    {
        public string commanderName = "CHỈ HUY VIỄN CHINH";
        public int coins = 3800; // Ngân sách khởi điểm để người chơi trải nghiệm độ xe ngay lập tức
        public int crystals = 12;
        public int selectedRig = 0;
        public int selectedPilot = 0;
        public int selectedBiome = 0;
        public int aiDifficulty = 1; // 0 = Thám Hiểm, 1 = Chuyên Nghiệp, 2 = Sinh Tồn Cực Hạn
        public int lapCount = 2;
        public int cameraMode = 0;
        public float musicVolume = 0.75f;
        public float sfxVolume = 0.85f;
        public RigSaveEntry[] rigSaves;
        public BiomeRecordEntry[] biomeRecords;
    }

    public static class ExpeditionProfile
    {
        static ExpeditionSaveData data;
        static string SavePath => Path.Combine(Application.persistentDataPath, "terrarush_expedition_v1.json");

        public static ExpeditionSaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static RigId CurrentRig
        {
            get => (RigId)Mathf.Clamp(Data.selectedRig, 0, TerraCatalog.Rigs.Length - 1);
            set { Data.selectedRig = (int)value; Save(); }
        }

        public static PilotId CurrentPilot
        {
            get => (PilotId)Mathf.Clamp(Data.selectedPilot, 0, TerraCatalog.Pilots.Length - 1);
            set { Data.selectedPilot = (int)value; Save(); }
        }

        public static BiomeId CurrentBiome
        {
            get => (BiomeId)Mathf.Clamp(Data.selectedBiome, 0, 3);
            set { Data.selectedBiome = (int)value; Save(); }
        }

        public static void Load()
        {
            try
            {
                if (File.Exists(SavePath))
                {
                    string json = File.ReadAllText(SavePath);
                    data = JsonUtility.FromJson<ExpeditionSaveData>(json);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[TerraRush] Load profile warning: " + e.Message);
            }

            if (data == null) data = new ExpeditionSaveData();
            EnsureIntegrity();
        }

        static void EnsureIntegrity()
        {
            int rigCount = TerraCatalog.Rigs.Length;
            if (data.rigSaves == null || data.rigSaves.Length != rigCount)
            {
                var old = data.rigSaves;
                data.rigSaves = new RigSaveEntry[rigCount];
                for (int i = 0; i < rigCount; i++)
                {
                    data.rigSaves[i] = (old != null && i < old.Length && old[i] != null)
                        ? old[i]
                        : new RigSaveEntry { liveryIndex = TerraCatalog.Rigs[i].defaultLivery };
                }
            }

            for (int i = 0; i < rigCount; i++)
            {
                if (data.rigSaves[i] == null)
                    data.rigSaves[i] = new RigSaveEntry { liveryIndex = TerraCatalog.Rigs[i].defaultLivery };
                if (data.rigSaves[i].levels == null || data.rigSaves[i].levels.Length != 5)
                    data.rigSaves[i].levels = new[] { 1, 1, 1, 1, 1 };
                for (int s = 0; s < 5; s++)
                    data.rigSaves[i].levels[s] = Mathf.Clamp(data.rigSaves[i].levels[s], 1, TerraCatalog.MaxUpgradeLevel);
                data.rigSaves[i].liveryIndex = Mathf.Clamp(data.rigSaves[i].liveryIndex, 0, TerraCatalog.Liveries.Length - 1);
            }

            if (data.biomeRecords == null || data.biomeRecords.Length != 4)
            {
                data.biomeRecords = new BiomeRecordEntry[4];
                for (int i = 0; i < 4; i++) data.biomeRecords[i] = new BiomeRecordEntry();
            }
            for (int i = 0; i < 4; i++)
                if (data.biomeRecords[i] == null) data.biomeRecords[i] = new BiomeRecordEntry();

            data.lapCount = Mathf.Clamp(data.lapCount, 1, 4);
            data.aiDifficulty = Mathf.Clamp(data.aiDifficulty, 0, 2);
        }

        public static void Save()
        {
            if (data == null) return;
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[TerraRush] Save profile warning: " + e.Message);
            }
        }

        public static int[] GetLevels(RigId rig) => Data.rigSaves[(int)rig].levels;

        public static int GetSlotLevel(RigId rig, UpgradeSlot slot) => Data.rigSaves[(int)rig].levels[(int)slot];

        public static LiveryPreset GetLivery(RigId rig)
        {
            int idx = Mathf.Clamp(Data.rigSaves[(int)rig].liveryIndex, 0, TerraCatalog.Liveries.Length - 1);
            return TerraCatalog.Liveries[idx];
        }

        public static void SetLivery(RigId rig, int liveryIndex)
        {
            Data.rigSaves[(int)rig].liveryIndex = Mathf.Clamp(liveryIndex, 0, TerraCatalog.Liveries.Length - 1);
            Save();
        }

        public static int GetNextUpgradeCost(RigId rig, UpgradeSlot slot)
        {
            int cur = GetSlotLevel(rig, slot);
            if (cur >= TerraCatalog.MaxUpgradeLevel) return 0;
            return TerraCatalog.UpgradeModules[(int)slot].tierCosts[cur - 1];
        }

        public static bool TryUpgradeSlot(RigId rig, UpgradeSlot slot, out string message)
        {
            int cur = GetSlotLevel(rig, slot);
            if (cur >= TerraCatalog.MaxUpgradeLevel)
            {
                message = "Mô-đun này đã đạt cấp Tối Thượng (Lv.5)!";
                return false;
            }
            int cost = GetNextUpgradeCost(rig, slot);
            if (Data.coins < cost)
            {
                message = $"Cần thêm {cost - Data.coins} Xu Viễn Chinh để nâng cấp!";
                return false;
            }
            Data.coins -= cost;
            Data.rigSaves[(int)rig].levels[(int)slot] = cur + 1;
            Save();
            string tierName = TerraCatalog.UpgradeModules[(int)slot].tierNames[cur];
            message = $"Đã lắp đặt [{tierName}] (Lv.{cur + 1})!";
            return true;
        }

        public static int RefundAllUpgrades(RigId rig)
        {
            int refunded = 0;
            var lvs = Data.rigSaves[(int)rig].levels;
            for (int s = 0; s < 5; s++)
            {
                for (int lv = 1; lv < lvs[s]; lv++)
                    refunded += TerraCatalog.UpgradeModules[s].tierCosts[lv - 1];
                lvs[s] = 1;
            }
            if (refunded > 0)
            {
                Data.coins += refunded;
                Save();
            }
            return refunded;
        }

        public static void AddRewards(int earnedCoins, int earnedCrystals, BiomeId biome, int rank, float totalTime, float bestLap, out bool isNewRecord)
        {
            Data.coins += Mathf.Max(0, earnedCoins);
            Data.crystals += Mathf.Max(0, earnedCrystals);
            var rec = Data.biomeRecords[(int)biome];
            rec.timesCompleted++;
            isNewRecord = false;
            if (totalTime > 1f && (rec.bestRaceTime <= 0.01f || totalTime < rec.bestRaceTime))
            {
                rec.bestRaceTime = totalTime;
                isNewRecord = true;
            }
            if (bestLap > 1f && (rec.bestLapTime <= 0.01f || bestLap < rec.bestLapTime))
            {
                rec.bestLapTime = bestLap;
            }
            if (rec.bestRank == 0 || rank < rec.bestRank)
                rec.bestRank = rank;
            Save();
        }
    }
}
