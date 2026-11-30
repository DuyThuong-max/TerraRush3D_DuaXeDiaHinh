using System;
using UnityEngine;

namespace TerraRush
{
    public enum BiomeId
    {
        ArcticFrost = 0,
        RainforestJungle = 1,
        VolcanoCaldera = 2,
        ScorchingDesert = 3
    }

    public enum RigId
    {
        ArcticCrawler6x6 = 0,
        TrophyRaider = 1,
        MagmaInterceptor = 2,
        DuneKamaz = 3,
        AeroSkimmer = 4
    }

    public enum PilotId
    {
        LinhBang = 0,
        SonRung = 1,
        KhaiLua = 2,
        MyCat = 3
    }

    public enum UpgradeSlot
    {
        Engine = 0,
        SuspensionTires = 1,
        TwinTurbo = 2,
        ExoArmor = 3,
        TerraTech = 4
    }

    public enum SurfaceKind
    {
        StandardTrail = 0,
        GlacierIce = 1,
        JungleMudWater = 2,
        MagmaHeatRock = 3,
        SoftSandDune = 4,
        StoneTemple = 5
    }

    [Serializable]
    public class RigBlueprint
    {
        public RigId id;
        public string codeName;
        public string displayName;
        public string classBadge;
        public string description;
        public BiomeId favoredBiome;
        // Thông số gốc (m/s, m/s^2, hệ số bám, kháng môi trường, nạp turbo)
        public float baseTopSpeed;
        public float baseAccel;
        public float baseHandling;
        public float baseHazardResist;
        public float baseTurboCharge;
        // Điểm hiển thị biểu đồ Radar 5 cạnh (0..1)
        public float[] radarBase;
        public int defaultLivery;
    }

    [Serializable]
    public class PilotDossier
    {
        public PilotId id;
        public string callSign;
        public string fullName;
        public string roleTitle;
        public string homeland;
        public BiomeId homeBiome;
        public Color suitPrimary;
        public Color suitAccent;
        public Color visorGlow;
        public string passiveTitle;
        public string passiveDesc;
        public string activeTitle;
        public string activeDesc;
        public float activeDuration;
        public float activeCooldown;
        public string[] raceCallouts;
    }

    [Serializable]
    public class UpgradeModuleInfo
    {
        public UpgradeSlot slot;
        public string title;
        public string shortLabel;
        public string statSummary;
        public string visualModSummary;
        public Color badgeColor;
        public string[] tierNames;
        public int[] tierCosts; // Chi phí nâng từ Lv1->2, Lv2->3, Lv3->4, Lv4->5
    }

    [Serializable]
    public struct LiveryPreset
    {
        public string name;
        public Color hull;
        public Color trim;
        public Color glow;

        public LiveryPreset(string name, Color hull, Color trim, Color glow)
        {
            this.name = name;
            this.hull = hull;
            this.trim = trim;
            this.glow = glow;
        }
    }

    public static class TerraCatalog
    {
        public const int MaxUpgradeLevel = 5; // Lv.1 (Gốc) -> Lv.5 (Tối Thượng)

        public static readonly RigBlueprint[] Rigs =
        {
            new RigBlueprint
            {
                id = RigId.ArcticCrawler6x6,
                codeName = "KR-6X6",
                displayName = "BÃO TUYẾT 6X6",
                classBadge = "CHIẾN XA BẮC CỰC • 6 BÁNH",
                description = "Chiến xa thám hiểm 6 bánh chủ động với lốp đinh phá băng, giàn đèn nóc xuyên bão tuyết và 2 ống thở đứng.",
                favoredBiome = BiomeId.ArcticFrost,
                baseTopSpeed = 46.5f,
                baseAccel = 19.2f,
                baseHandling = 8.4f,
                baseHazardResist = 0.88f,
                baseTurboCharge = 1.05f,
                radarBase = new[] { 0.68f, 0.72f, 0.86f, 0.92f, 0.66f },
                defaultLivery = 0
            },
            new RigBlueprint
            {
                id = RigId.TrophyRaider,
                codeName = "BJ-VIPER",
                displayName = "NỌC ĐỘC BAJA",
                classBadge = "KHUNG LỒNG ĐỊA HÌNH • RỪNG SÂU",
                description = "Buggy khung ống thép lộ thiên siêu nhẹ, giảm xóc lò xo hành trình dài, lốp dự phòng gắn đuôi nghiêng cực linh hoạt.",
                favoredBiome = BiomeId.RainforestJungle,
                baseTopSpeed = 48.0f,
                baseAccel = 21.4f,
                baseHandling = 9.1f,
                baseHazardResist = 0.72f,
                baseTurboCharge = 1.24f,
                radarBase = new[] { 0.76f, 0.88f, 0.94f, 0.68f, 0.84f },
                defaultLivery = 1
            },
            new RigBlueprint
            {
                id = RigId.MagmaInterceptor,
                codeName = "VL-X9",
                displayName = "HỎA LONG X-9",
                classBadge = "THIẾT GIÁP ĐỊA NHIỆT • NÚI LỬA",
                description = "Siêu xe thám hiểm miệng núi lửa bọc giáp gốm chịu nhiệt, khe tản plasma rực đỏ và lưỡi cày phá đá bazan.",
                favoredBiome = BiomeId.VolcanoCaldera,
                baseTopSpeed = 51.2f,
                baseAccel = 20.4f,
                baseHandling = 7.9f,
                baseHazardResist = 0.94f,
                baseTurboCharge = 1.18f,
                radarBase = new[] { 0.95f, 0.82f, 0.74f, 0.94f, 0.78f },
                defaultLivery = 2
            },
            new RigBlueprint
            {
                id = RigId.DuneKamaz,
                codeName = "DK-T800",
                displayName = "CƠN LỐC SA MẠC",
                classBadge = "XE TẢI VIỄN CHINH • DAKAR RAID",
                description = "Quái vật tải đua Dakar đầu bằng với hốc hút gió nóc khổng lồ, 4 bánh béo lướt đồi cát và sức càn lướt vô địch.",
                favoredBiome = BiomeId.ScorchingDesert,
                baseTopSpeed = 48.8f,
                baseAccel = 18.6f,
                baseHandling = 7.7f,
                baseHazardResist = 0.95f,
                baseTurboCharge = 1.10f,
                radarBase = new[] { 0.80f, 0.68f, 0.72f, 0.96f, 0.72f },
                defaultLivery = 3
            },
            new RigBlueprint
            {
                id = RigId.AeroSkimmer,
                codeName = "PX-AERO",
                displayName = "PHƯỢNG HOÀNG TỪ",
                classBadge = "CHIẾN CƠ ĐỆM TỪ • THỬ NGHIỆM",
                description = "Mẫu xe lai 4 cụm pod tuabin phản lực kết hợp bánh từ tính, gia tốc bứt phá cực đại và nạp Turbo siêu tốc trên không.",
                favoredBiome = BiomeId.ArcticFrost,
                baseTopSpeed = 50.6f,
                baseAccel = 22.2f,
                baseHandling = 8.7f,
                baseHazardResist = 0.66f,
                baseTurboCharge = 1.35f,
                radarBase = new[] { 0.92f, 0.95f, 0.86f, 0.58f, 0.96f },
                defaultLivery = 4
            }
        };

        public static readonly PilotDossier[] Pilots =
        {
            new PilotDossier
            {
                id = PilotId.LinhBang,
                callSign = "FROST-01",
                fullName = "LINH BĂNG",
                roleTitle = "Chuyên Gia Địa Cực",
                homeland = "Trạm Nghiên Cứu Bắc Cực",
                homeBiome = BiomeId.ArcticFrost,
                suitPrimary = new Color(0.86f, 0.94f, 1.00f),
                suitAccent = new Color(0.12f, 0.66f, 0.96f),
                visorGlow = new Color(0.25f, 0.92f, 1.00f),
                passiveTitle = "Lốp Đinh Hàn Băng",
                passiveDesc = "+30% độ bám trên mặt băng trơn & hoàn toàn không bị trượt xoáy ở Vùng Tuyết Lạnh.",
                activeTitle = "KHIÊN HÀN BĂNG [Q]",
                activeDesc = "Hạ nhiệt động cơ về 0%, tăng +45% lực bám ôm cua gắt và tăng tốc lướt băng trong 4.5 giây.",
                activeDuration = 4.5f,
                activeCooldown = 14f,
                raceCallouts = new[]
                {
                    "Nhiệt độ âm sâu — giữ chắc tay lái nhé!",
                    "Khiên Hàn Băng kích hoạt! Ôm trọn khúc cua!",
                    "Đường băng trơn cũng không cản nổi chúng ta!"
                }
            },
            new PilotDossier
            {
                id = PilotId.SonRung,
                callSign = "VINE-02",
                fullName = "SƠN RỪNG",
                roleTitle = "Thợ Săn Nhiệt Đới",
                homeland = "Thung Lũng Rừng Mưa Cổ",
                homeBiome = BiomeId.RainforestJungle,
                suitPrimary = new Color(0.18f, 0.42f, 0.24f),
                suitAccent = new Color(0.92f, 0.68f, 0.16f),
                visorGlow = new Color(0.28f, 1.00f, 0.52f),
                passiveTitle = "Bản Năng Rừng Thẳm",
                passiveDesc = "Lội suối & bùn lầy ở Rừng Mưa Nhiệt Đới không bị giảm tốc; nạp thêm +25% Turbo khi Drift.",
                activeTitle = "XUNG LỰC XUYÊN RỪNG [Q]",
                activeDesc = "Phóng móc từ trường kéo vọt xe về trước tức thì và nạp đầy thêm +42% bình Turbo!",
                activeDuration = 3.2f,
                activeCooldown = 12.5f,
                raceCallouts = new[]
                {
                    "Suối sâu phía trước — cứ đạp hết ga!",
                    "Xung lực phóng kích hoạt! Vượt mặt đối thủ!",
                    "Rừng rậm là sân nhà của tôi rồi!"
                }
            },
            new PilotDossier
            {
                id = PilotId.KhaiLua,
                callSign = "MAGMA-03",
                fullName = "KHẢI HỎA LONG",
                roleTitle = "Kỹ Sư Địa Nhiệt",
                homeland = "Trạm Khoan Vành Đai Lửa",
                homeBiome = BiomeId.VolcanoCaldera,
                suitPrimary = new Color(0.16f, 0.14f, 0.17f),
                suitAccent = new Color(1.00f, 0.34f, 0.08f),
                visorGlow = new Color(1.00f, 0.52f, 0.10f),
                passiveTitle = "Giáp Gốm Dung Nham",
                passiveDesc = "Kháng 80% nhiệt lượng khe nứt dung nham quanh Miệng Núi Lửa & tăng +22% lực đẩy đốt Turbo.",
                activeTitle = "BÙNG NỔ DUNG NHAM [Q]",
                activeDesc = "Quá tải lò phản ứng phun lửa siêu thanh: +30% tốc độ tối đa & càn lướt mọi va chạm trong 4.2 giây!",
                activeDuration = 4.2f,
                activeCooldown = 15f,
                raceCallouts = new[]
                {
                    "Miệng núi lửa đang sôi — đẩy công suất tối đa!",
                    "Bùng Nổ Dung Nham! Không ai cản nổi!",
                    "Càng nóng động cơ càng bốc!"
                }
            },
            new PilotDossier
            {
                id = PilotId.MyCat,
                callSign = "DUNE-04",
                fullName = "MỸ CÁT",
                roleTitle = "Hoa Tiêu Bão Cát",
                homeland = "Ốc Đảo Hoàng Môn",
                homeBiome = BiomeId.ScorchingDesert,
                suitPrimary = new Color(0.84f, 0.68f, 0.42f),
                suitAccent = new Color(0.12f, 0.78f, 0.76f),
                visorGlow = new Color(1.00f, 0.84f, 0.24f),
                passiveTitle = "Đôi Cánh Sa Mạc",
                passiveDesc = "+14% tốc độ lướt đồi cát Sa Mạc & mỗi pha bay qua đỉnh đồi nạp gấp đôi bình Turbo + thưởng Xu.",
                activeTitle = "XOÁY LỐC ẢO ẢNH [Q]",
                activeDesc = "Tạo luồng khí xoáy giảm sức cản gió, vọt gia tốc cực nhanh và tự cân bằng xe khi tiếp đất trong 4.5 giây!",
                activeDuration = 4.5f,
                activeCooldown = 13f,
                raceCallouts = new[]
                {
                    "Đỉnh đồi cát phía trước — chuẩn bị bay xa!",
                    "Xoáy Lốc Ảo Ảnh! Lướt như gió sa mạc!",
                    "Bão cát chỉ làm chúng ta nhanh hơn thôi!"
                }
            }
        };

        public static readonly UpgradeModuleInfo[] UpgradeModules =
        {
            new UpgradeModuleInfo
            {
                slot = UpgradeSlot.Engine,
                title = "LÕI ĐỘNG CƠ & SIÊU NẠP",
                shortLabel = "ĐỘNG CƠ",
                statSummary = "+Tốc độ tối đa & +Sức kéo leo dốc",
                visualModSummary = "Độ hốc hút gió Supercharger nắp capo & lõi phản ứng phát sáng",
                badgeColor = new Color(1.00f, 0.44f, 0.18f),
                tierNames = new[] { "Động Cơ Nguyên Bản", "Cổ Hút Khí Kép", "Siêu Nạp Cơ Khí", "Buồng Đốt Titan", "Lõi Phản Ứng Plasma" },
                tierCosts = new[] { 260, 480, 780, 1180 }
            },
            new UpgradeModuleInfo
            {
                slot = UpgradeSlot.SuspensionTires,
                title = "HỆ TREO & LỐP ĐỊA HÌNH",
                shortLabel = "LỐP & TREO",
                statSummary = "+Độ bám băng/bùn/cát & +Ổn định tiếp đất",
                visualModSummary = "Mở rộng bản lốp gai đại chiến, mâm khóa Beadlock & lò xo phuộc vàng",
                badgeColor = new Color(0.22f, 0.86f, 0.52f),
                tierNames = new[] { "Lốp Tiêu Chuẩn", "Gai Bùn Chuyên Dụng", "Phuộc Dầu Hành Trình Dài", "Mâm Beadlock Phá Băng", "Hệ Treo Từ Trường Chủ Động" },
                tierCosts = new[] { 240, 450, 740, 1120 }
            },
            new UpgradeModuleInfo
            {
                slot = UpgradeSlot.TwinTurbo,
                title = "PHẢN LỰC TURBO KÉP",
                shortLabel = "TURBO JET",
                statSummary = "+Lực đẩy Nitro, +Dung tích bình & +Tốc độ nạp",
                visualModSummary = "Lắp cặp bình khí nén N2O & họng tên lửa đẩy kép phía đuôi xe",
                badgeColor = new Color(0.18f, 0.78f, 1.00f),
                tierNames = new[] { "Ống Xả Đơn", "Bình Nén Khí N2O", "Ống Xả Kép Titan", "Buồng Đốt Phản Lực Kép", "Động Cơ Đẩy Siêu Thanh" },
                tierCosts = new[] { 250, 460, 760, 1150 }
            },
            new UpgradeModuleInfo
            {
                slot = UpgradeSlot.ExoArmor,
                title = "GIÁP KHUNG GẦM & CẢN PHÁ",
                shortLabel = "GIÁP GẦM",
                statSummary = "+Kháng nhiệt núi lửa/băng giá & +Chống văng khi va chạm",
                visualModSummary = "Gắn cản ủi thép phía trước, ốp sườn chống đá văng & khung lồng bảo vệ",
                badgeColor = new Color(0.96f, 0.76f, 0.18f),
                tierNames = new[] { "Khung Cơ Bản", "Cản Thép Phá Đá", "Ốp Gầm Chống Nhiệt", "Khung Lồng Cường Lực", "Giáp Tổ Ong Hấp Thụ Xung" },
                tierCosts = new[] { 220, 420, 700, 1080 }
            },
            new UpgradeModuleInfo
            {
                slot = UpgradeSlot.TerraTech,
                title = "KHÍ ĐỘNG & RADAR ĐỊA HÌNH",
                shortLabel = "CÔNG NGHỆ",
                statSummary = "+Ôm cua tốc độ cao & +Giảm hồi chiêu Kỹ năng Nhân vật",
                visualModSummary = "Trang bị dàn đèn LED thám hiểm, ăng-ten vệ tinh & cánh gió đuôi Raid",
                badgeColor = new Color(0.76f, 0.42f, 1.00f),
                tierNames = new[] { "Cảm Biến Cơ Bản", "Giàn Đèn LED Xuyên Sương", "Cánh Gió Đuôi Địa Hình", "Radar Quét Địa Chất", "Trạm Điều Khiển AI Lượng Tử" },
                tierCosts = new[] { 240, 440, 720, 1100 }
            }
        };

        public static readonly LiveryPreset[] Liveries =
        {
            new LiveryPreset("Bắc Cực Trắng Xanh", new Color(0.88f, 0.94f, 0.99f), new Color(0.10f, 0.58f, 0.92f), new Color(0.22f, 0.90f, 1.00f)),
            new LiveryPreset("Rừng Xanh Hổ Phách", new Color(0.14f, 0.46f, 0.26f), new Color(0.96f, 0.68f, 0.14f), new Color(0.35f, 1.00f, 0.48f)),
            new LiveryPreset("Hắc Diện Dung Nham", new Color(0.13f, 0.13f, 0.16f), new Color(0.98f, 0.30f, 0.08f), new Color(1.00f, 0.46f, 0.10f)),
            new LiveryPreset("Vàng Cát Hoàng Gia", new Color(0.92f, 0.68f, 0.18f), new Color(0.14f, 0.22f, 0.34f), new Color(1.00f, 0.88f, 0.28f)),
            new LiveryPreset("Tím Tinh Vân Từ Trường", new Color(0.24f, 0.16f, 0.46f), new Color(0.16f, 0.92f, 0.88f), new Color(0.28f, 0.96f, 1.00f)),
            new LiveryPreset("Đỏ Cứu Hộ Địa Cực", new Color(0.86f, 0.14f, 0.16f), new Color(0.94f, 0.95f, 0.97f), new Color(1.00f, 0.62f, 0.20f)),
            new LiveryPreset("Cam Sa Mạc Dakar", new Color(0.96f, 0.42f, 0.10f), new Color(0.14f, 0.16f, 0.20f), new Color(0.24f, 0.92f, 1.00f)),
            new LiveryPreset("Xanh Ngọc Bích Cổ Đại", new Color(0.08f, 0.56f, 0.54f), new Color(0.90f, 0.80f, 0.46f), new Color(0.32f, 1.00f, 0.82f)),
            new LiveryPreset("Bạc Titan Quân Sự", new Color(0.56f, 0.60f, 0.65f), new Color(0.82f, 0.92f, 0.18f), new Color(0.62f, 1.00f, 0.25f)),
            new LiveryPreset("Hồng Ánh Dương Neon", new Color(0.82f, 0.16f, 0.48f), new Color(0.12f, 0.14f, 0.22f), new Color(0.24f, 0.94f, 1.00f))
        };

        public static string BiomeTitle(BiomeId b)
        {
            switch (b)
            {
                case BiomeId.ArcticFrost: return "VÙNG TUYẾT LẠNH";
                case BiomeId.RainforestJungle: return "RỪNG MƯA NHIỆT ĐỚI";
                case BiomeId.VolcanoCaldera: return "XUNG QUANH MIỆNG NÚI LỬA";
                default: return "SA MẠC BÃO CÁT";
            }
        }

        public static ComputedRigStats ComputeStats(RigId rigId, PilotId pilotId, int[] levels, BiomeId activeBiome)
        {
            var rig = Rigs[(int)rigId];
            var pilot = Pilots[(int)pilotId];
            int lvEng = Mathf.Clamp(levels != null && levels.Length > 0 ? levels[0] : 1, 1, MaxUpgradeLevel) - 1;
            int lvSus = Mathf.Clamp(levels != null && levels.Length > 1 ? levels[1] : 1, 1, MaxUpgradeLevel) - 1;
            int lvTrb = Mathf.Clamp(levels != null && levels.Length > 2 ? levels[2] : 1, 1, MaxUpgradeLevel) - 1;
            int lvArm = Mathf.Clamp(levels != null && levels.Length > 3 ? levels[3] : 1, 1, MaxUpgradeLevel) - 1;
            int lvTec = Mathf.Clamp(levels != null && levels.Length > 4 ? levels[4] : 1, 1, MaxUpgradeLevel) - 1;

            var s = new ComputedRigStats
            {
                topSpeed = rig.baseTopSpeed + lvEng * 2.35f + lvTrb * 0.65f,
                accel = rig.baseAccel + lvEng * 1.15f + lvSus * 0.45f,
                grip = rig.baseHandling + lvSus * 0.72f + lvTec * 0.48f,
                hazardResist = Mathf.Clamp01(rig.baseHazardResist + lvArm * 0.06f + lvSus * 0.03f),
                turboPowerMul = 1.30f + lvTrb * 0.075f + (pilotId == PilotId.KhaiLua ? 0.10f : 0f),
                turboCapacity = 100f + lvTrb * 15f,
                turboRechargeMul = rig.baseTurboCharge + lvTrb * 0.14f + lvTec * 0.06f,
                skillCooldownMul = Mathf.Max(0.55f, 1.0f - lvTec * 0.08f),
                collisionStability = 1.0f + lvArm * 0.22f,
                biomeMatchBonus = rig.favoredBiome == activeBiome || pilot.homeBiome == activeBiome
            };

            // Điểm 5 trục Radar (0..1) hiển thị trực quan khi nâng cấp
            s.radar = new float[5];
            s.radar[0] = Mathf.Clamp01(rig.radarBase[0] + lvEng * 0.065f + lvTrb * 0.015f);
            s.radar[1] = Mathf.Clamp01(rig.radarBase[1] + lvEng * 0.045f + lvSus * 0.025f);
            s.radar[2] = Mathf.Clamp01(rig.radarBase[2] + lvSus * 0.055f + lvTec * 0.030f);
            s.radar[3] = Mathf.Clamp01(rig.radarBase[3] + lvArm * 0.065f + lvSus * 0.020f);
            s.radar[4] = Mathf.Clamp01(rig.radarBase[4] + lvTrb * 0.060f + lvTec * 0.030f);

            int totalLv = (lvEng + lvSus + lvTrb + lvArm + lvTec) + 5;
            s.powerRating = Mathf.RoundToInt(520 + rig.baseTopSpeed * 4.5f + (totalLv - 5) * 28f);
            return s;
        }
    }

    public struct ComputedRigStats
    {
        public float topSpeed;
        public float accel;
        public float grip;
        public float hazardResist;
        public float turboPowerMul;
        public float turboCapacity;
        public float turboRechargeMul;
        public float skillCooldownMul;
        public float collisionStability;
        public bool biomeMatchBonus;
        public float[] radar;
        public int powerRating;
    }
}
