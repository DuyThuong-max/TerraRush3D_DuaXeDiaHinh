using System.Collections.Generic;
using UnityEngine;

namespace TerraRush
{
    public class SurfaceZoneDef
    {
        public float sStart;
        public float sEnd;
        public SurfaceKind kind;
        public string warningLabel;
    }

    public class LandmarkSpanDef
    {
        public float sStart;
        public float sEnd;
        public int style; // 0 = Hầm tuyết gỗ / Đền cổ / Cầu đá dung nham / Cổng Pharaoh
    }

    public class BiomeTrackSpec
    {
        public BiomeId id;
        public string title;
        public string subtitle;
        public string hazardBrief;
        public string weatherLabel;
        public string temperatureLabel;
        public Color themeColor;
        public Color secondaryColor;
        public float roadHalfWidth = 8.4f;

        // Ánh sáng & Khí quyển
        public Color skyTop;
        public Color skyHorizon;
        public Color skyBottom;
        public Color fogColor;
        public float fogStart;
        public float fogEnd;
        public Color sunColor;
        public float sunIntensity;
        public Vector3 sunEuler;
        public Color ambientSky;
        public Color ambientEquator;
        public Color ambientGround;

        // Màu mặt đường & địa hình
        public Color roadMainColor;
        public Color roadEdgeColor;
        public Color terrainLowColor;
        public Color terrainHighColor;
        public Color liquidColor;
        public float liquidLevelY;
        public bool liquidEmissive;

        // Các điểm điều khiển vòng đua khép kín (points[last] -> points[0] -> points[1] thẳng trục +Z tại X=0, Y=0)
        public Vector3[] controlPoints;
        public List<SurfaceZoneDef> surfaceZones = new List<SurfaceZoneDef>();
        public List<LandmarkSpanDef> structures = new List<LandmarkSpanDef>();
        public float[] jumpRamps = new float[0];
        public float[] boostPads = new float[0];
        public float[] crystalClusters = new float[0];
    }

    public static class BiomeBlueprints
    {
        static List<BiomeTrackSpec> all;

        public static List<BiomeTrackSpec> All
        {
            get
            {
                if (all == null) BuildAll();
                return all;
            }
        }

        public static BiomeTrackSpec Get(BiomeId id) => All[Mathf.Clamp((int)id, 0, All.Count - 1)];

        static void BuildAll()
        {
            all = new List<BiomeTrackSpec>();

            // =========================================================================
            // MAP 1: VÙNG TUYẾT LẠNH — ĐỈNH BĂNG VĨNH CỬU (ARCTIC FROST)
            // =========================================================================
            all.Add(new BiomeTrackSpec
            {
                id = BiomeId.ArcticFrost,
                title = "VÙNG TUYẾT LẠNH",
                subtitle = "ĐỈNH BĂNG VĨNH CỬU • HỒ BĂNG TRƠN & HẦM TUYẾT LỞ",
                hazardBrief = "Mặt hồ băng xanh trơn trượt giảm độ bám lốp, dốc phóng tinh thể băng & bão tuyết cực bắc.",
                weatherLabel = "Bão Tuyết & Cực Quang",
                temperatureLabel = "-28°C",
                themeColor = new Color(0.24f, 0.84f, 1.00f),
                secondaryColor = new Color(0.75f, 0.94f, 1.00f),
                roadHalfWidth = 8.8f,

                skyTop = new Color(0.05f, 0.16f, 0.34f),
                skyHorizon = new Color(0.46f, 0.78f, 0.96f),
                skyBottom = new Color(0.72f, 0.86f, 0.96f),
                fogColor = new Color(0.68f, 0.85f, 0.97f),
                fogStart = 160f,
                fogEnd = 920f,
                sunColor = new Color(0.88f, 0.95f, 1.00f),
                sunIntensity = 1.38f,
                sunEuler = new Vector3(34f, -42f, 0f),
                ambientSky = new Color(0.54f, 0.74f, 0.95f),
                ambientEquator = new Color(0.46f, 0.60f, 0.76f),
                ambientGround = new Color(0.32f, 0.40f, 0.52f),

                roadMainColor = new Color(0.78f, 0.86f, 0.94f),
                roadEdgeColor = new Color(0.22f, 0.68f, 0.92f),
                terrainLowColor = new Color(0.84f, 0.91f, 0.98f),
                terrainHighColor = new Color(0.95f, 0.98f, 1.00f),
                liquidColor = new Color(0.24f, 0.72f, 0.96f, 0.88f),
                liquidLevelY = -3.2f,
                liquidEmissive = false,

                controlPoints = new[]
                {
                    new Vector3(0f, 0f, -85f),
                    new Vector3(0f, 0f, 90f),
                    new Vector3(68f, 5f, 185f),
                    new Vector3(165f, 14f, 240f),
                    new Vector3(280f, 16f, 210f),
                    new Vector3(365f, 9f, 115f),
                    new Vector3(395f, -1.2f, -10f),   // Khu vực Hồ Băng Vĩnh Cửu rộng phẳng trơn
                    new Vector3(350f, -1.2f, -145f),
                    new Vector3(245f, 4f, -235f),
                    new Vector3(135f, 11f, -205f),
                    new Vector3(55f, 4f, -265f),
                    new Vector3(0f, 0f, -180f)
                },
                surfaceZones =
                {
                    new SurfaceZoneDef { sStart = 5.4f, sEnd = 7.6f, kind = SurfaceKind.GlacierIce, warningLabel = "MẶT HỒ BĂNG TRƠN — GIỮ LÁI!" },
                    new SurfaceZoneDef { sStart = 9.0f, sEnd = 10.2f, kind = SurfaceKind.GlacierIce, warningLabel = "ĐÈO BĂNG TUYẾT!" }
                },
                structures =
                {
                    new LandmarkSpanDef { sStart = 2.6f, sEnd = 3.7f, style = 0 } // Mái vòm gỗ chống tuyết lở Bắc Cực
                },
                jumpRamps = new[] { 1.35f, 8.15f },
                boostPads = new[] { 0.65f, 4.2f, 6.5f, 10.6f },
                crystalClusters = new[] { 1.0f, 3.1f, 5.9f, 7.2f, 9.5f }
            });

            // =========================================================================
            // MAP 2: RỪNG MƯA NHIỆT ĐỚI — THÁNH ĐỊA AMAZON (RAINFOREST JUNGLE)
            // =========================================================================
            all.Add(new BiomeTrackSpec
            {
                id = BiomeId.RainforestJungle,
                title = "RỪNG MƯA NHIỆT ĐỚI",
                subtitle = "THÁNH ĐỊA CỔ ĐẠI • SUỐI NGẦM & ĐỀN ĐÁ RÊU PHONG",
                hazardBrief = "Mưa rừng nhiệt đới tầm tã, khúc lội suối bùn bắn tung tóe & hành lang đền đá cổ đại uốn lượn.",
                weatherLabel = "Mưa Nhiệt Đới & Sương Rừng",
                temperatureLabel = "31°C • Độ ẩm 96%",
                themeColor = new Color(0.22f, 0.92f, 0.48f),
                secondaryColor = new Color(0.98f, 0.76f, 0.22f),
                roadHalfWidth = 8.5f,

                skyTop = new Color(0.08f, 0.28f, 0.24f),
                skyHorizon = new Color(0.42f, 0.68f, 0.52f),
                skyBottom = new Color(0.14f, 0.26f, 0.16f),
                fogColor = new Color(0.34f, 0.56f, 0.44f),
                fogStart = 135f,
                fogEnd = 780f,
                sunColor = new Color(1.00f, 0.94f, 0.72f),
                sunIntensity = 1.28f,
                sunEuler = new Vector3(46f, -55f, 0f),
                ambientSky = new Color(0.36f, 0.58f, 0.42f),
                ambientEquator = new Color(0.32f, 0.46f, 0.30f),
                ambientGround = new Color(0.16f, 0.24f, 0.14f),

                roadMainColor = new Color(0.38f, 0.26f, 0.17f),
                roadEdgeColor = new Color(0.24f, 0.54f, 0.22f),
                terrainLowColor = new Color(0.14f, 0.38f, 0.16f),
                terrainHighColor = new Color(0.24f, 0.52f, 0.20f),
                liquidColor = new Color(0.12f, 0.52f, 0.46f, 0.85f),
                liquidLevelY = -0.35f,
                liquidEmissive = false,

                controlPoints = new[]
                {
                    new Vector3(0f, 0f, -85f),
                    new Vector3(0f, 0f, 90f),
                    new Vector3(-72f, 2f, 175f),
                    new Vector3(-185f, -0.7f, 215f),  // Khúc lội suối cạn số 1
                    new Vector3(-295f, 6f, 145f),
                    new Vector3(-355f, 14f, 25f),     // Đền đá bậc thang cổ đại trên đồi rừng
                    new Vector3(-320f, 14f, -110f),
                    new Vector3(-215f, -0.7f, -185f), // Khúc lội đầm lầy/suối số 2
                    new Vector3(-125f, 5f, -265f),
                    new Vector3(-42f, 2f, -255f),
                    new Vector3(0f, 0f, -180f)
                },
                surfaceZones =
                {
                    new SurfaceZoneDef { sStart = 2.6f, sEnd = 3.6f, kind = SurfaceKind.JungleMudWater, warningLabel = "KHÚC LỘI SUỐI RỪNG — NƯỚC CẢN!" },
                    new SurfaceZoneDef { sStart = 4.6f, sEnd = 6.3f, kind = SurfaceKind.StoneTemple, warningLabel = "THÁNH ĐỊA ĐỀN CỔ!" },
                    new SurfaceZoneDef { sStart = 6.7f, sEnd = 7.6f, kind = SurfaceKind.JungleMudWater, warningLabel = "ĐẦM LẦY NHIỆT ĐỚI!" }
                },
                structures =
                {
                    new LandmarkSpanDef { sStart = 4.8f, sEnd = 6.1f, style = 1 } // Cổng đền đá cổ đại & đuốc ngọc lục bảo
                },
                jumpRamps = new[] { 1.45f, 8.2f },
                boostPads = new[] { 0.65f, 4.0f, 5.5f, 9.1f },
                crystalClusters = new[] { 1.1f, 3.1f, 5.2f, 7.1f, 8.7f }
            });

            // =========================================================================
            // MAP 3: XUNG QUANH MIỆNG NÚI LỬA — VÀNH ĐAI DUNG NHAM (VOLCANO CALDERA)
            // Đường đua uốn lượn bao trọn quanh một Miệng Núi Lửa khổng lồ sôi sục ở tâm!
            // =========================================================================
            all.Add(new BiomeTrackSpec
            {
                id = BiomeId.VolcanoCaldera,
                title = "XUNG QUANH MIỆNG NÚI LỬA",
                subtitle = "VÀNH ĐAI DUNG NHAM • ĐƯỜNG ĐÈO BAO QUANH HỐ LỬA SÔI",
                hazardBrief = "Cung đường đá bazan uốn quanh miệng núi lửa đang phun trào! Tránh quá nhiệt trên khe nứt dung nham.",
                weatherLabel = "Tro Núi Lửa & Tia Lửa Đỏ",
                temperatureLabel = "68°C • Cảnh Báo Nhiệt",
                themeColor = new Color(1.00f, 0.36f, 0.10f),
                secondaryColor = new Color(1.00f, 0.74f, 0.16f),
                roadHalfWidth = 8.6f,

                skyTop = new Color(0.14f, 0.04f, 0.04f),
                skyHorizon = new Color(0.76f, 0.22f, 0.06f),
                skyBottom = new Color(0.32f, 0.07f, 0.03f),
                fogColor = new Color(0.38f, 0.12f, 0.06f),
                fogStart = 150f,
                fogEnd = 860f,
                sunColor = new Color(1.00f, 0.62f, 0.32f),
                sunIntensity = 1.35f,
                sunEuler = new Vector3(28f, -125f, 0f),
                ambientSky = new Color(0.56f, 0.22f, 0.12f),
                ambientEquator = new Color(0.48f, 0.18f, 0.08f),
                ambientGround = new Color(0.28f, 0.08f, 0.04f),

                roadMainColor = new Color(0.17f, 0.16f, 0.18f),
                roadEdgeColor = new Color(0.98f, 0.32f, 0.06f),
                terrainLowColor = new Color(0.14f, 0.11f, 0.12f),
                terrainHighColor = new Color(0.26f, 0.16f, 0.14f),
                liquidColor = new Color(1.00f, 0.30f, 0.04f, 1.00f),
                liquidLevelY = -4.5f,
                liquidEmissive = true,

                // Vòng tròn xoắn uốn lượn bao quanh Miệng Núi Lửa Trung Tâm tại (X = 195, Z = 10)
                controlPoints = new[]
                {
                    new Vector3(0f, 0f, -85f),
                    new Vector3(0f, 0f, 95f),
                    new Vector3(65f, 10f, 195f),
                    new Vector3(185f, 18f, 235f),     // Viền Bắc Miệng Núi Lửa trên cao nhìn thẳng xuống hồ dung nham
                    new Vector3(315f, 22f, 190f),
                    new Vector3(390f, 15f, 75f),      // Viền Đông Miệng Núi Lửa
                    new Vector3(385f, 8f, -65f),
                    new Vector3(305f, 12f, -185f),    // Viền Nam Miệng Núi Lửa + Cầu đá bắc qua sông dung nham
                    new Vector3(175f, 7f, -235f),
                    new Vector3(65f, 3f, -245f),
                    new Vector3(0f, 0f, -180f)
                },
                surfaceZones =
                {
                    new SurfaceZoneDef { sStart = 3.1f, sEnd = 4.5f, kind = SurfaceKind.MagmaHeatRock, warningLabel = "KHE NỨT DUNG NHAM — CẢNH BÁO NHIỆT!" },
                    new SurfaceZoneDef { sStart = 6.8f, sEnd = 8.1f, kind = SurfaceKind.MagmaHeatRock, warningLabel = "CẦU ĐÁ BAZAN TRÊN SÔNG LỬA!" }
                },
                structures =
                {
                    new LandmarkSpanDef { sStart = 6.9f, sEnd = 8.0f, style = 2 } // Vòm xương rồng đá hắc diện thạch qua sông dung nham
                },
                jumpRamps = new[] { 2.2f, 5.4f, 8.6f },
                boostPads = new[] { 0.65f, 3.8f, 6.2f, 9.2f },
                crystalClusters = new[] { 1.2f, 3.5f, 5.0f, 7.4f, 9.0f }
            });

            // =========================================================================
            // MAP 4: SA MẠC — HOÀNG MÔN BÃO CÁT (SCORCHING DESERT)
            // =========================================================================
            all.Add(new BiomeTrackSpec
            {
                id = BiomeId.ScorchingDesert,
                title = "SA MẠC BÃO CÁT",
                subtitle = "HOÀNG MÔN CÁT CHÁY • ĐỒI CÁT LƯỢN SÓNG & ỐC ĐẢO XANH",
                hazardBrief = "Chuỗi đồi cát lượn sóng liên hoàn giúp xe bay xa nạp Turbo, hẻm núi đá đỏ & ốc đảo ngọc bích.",
                weatherLabel = "Gió Lốc Sa Mạc & Nắng Cháy",
                temperatureLabel = "47°C • Gió Cát Mạnh",
                themeColor = new Color(1.00f, 0.74f, 0.18f),
                secondaryColor = new Color(0.16f, 0.88f, 0.82f),
                roadHalfWidth = 9.0f,

                skyTop = new Color(0.16f, 0.46f, 0.82f),
                skyHorizon = new Color(0.96f, 0.78f, 0.48f),
                skyBottom = new Color(0.84f, 0.62f, 0.34f),
                fogColor = new Color(0.92f, 0.76f, 0.50f),
                fogStart = 180f,
                fogEnd = 980f,
                sunColor = new Color(1.00f, 0.90f, 0.68f),
                sunIntensity = 1.52f,
                sunEuler = new Vector3(42f, -35f, 0f),
                ambientSky = new Color(0.82f, 0.70f, 0.50f),
                ambientEquator = new Color(0.72f, 0.56f, 0.36f),
                ambientGround = new Color(0.46f, 0.34f, 0.20f),

                roadMainColor = new Color(0.78f, 0.58f, 0.32f),
                roadEdgeColor = new Color(0.92f, 0.42f, 0.16f),
                terrainLowColor = new Color(0.88f, 0.70f, 0.40f),
                terrainHighColor = new Color(0.95f, 0.80f, 0.50f),
                liquidColor = new Color(0.10f, 0.76f, 0.78f, 0.88f),
                liquidLevelY = -2.2f,
                liquidEmissive = false,

                controlPoints = new[]
                {
                    new Vector3(0f, 0f, -85f),
                    new Vector3(0f, 0f, 95f),
                    new Vector3(78f, 7f, 185f),       // Sóng đồi cát thứ 1
                    new Vector3(175f, 1f, 255f),
                    new Vector3(285f, 11f, 225f),     // Sóng đồi cát thứ 2
                    new Vector3(375f, 3f, 125f),
                    new Vector3(415f, 12f, -5f),      // Hẻm núi đá đỏ & Cổng Cột Đá Hoàng Môn
                    new Vector3(345f, -0.5f, -135f),  // Khu vực Ốc Đảo Ngọc Bích rợp bóng cọ
                    new Vector3(225f, 5f, -225f),
                    new Vector3(105f, 8f, -255f),     // Đồi cát phóng về đích
                    new Vector3(0f, 0f, -180f)
                },
                surfaceZones =
                {
                    new SurfaceZoneDef { sStart = 1.8f, sEnd = 4.6f, kind = SurfaceKind.SoftSandDune, warningLabel = "ĐỒI CÁT LƯỢN SÓNG — BAY ĐỂ NẠP TURBO!" },
                    new SurfaceZoneDef { sStart = 8.4f, sEnd = 9.8f, kind = SurfaceKind.SoftSandDune, warningLabel = "CỒN CÁT GIÓ XOÁY!" }
                },
                structures =
                {
                    new LandmarkSpanDef { sStart = 5.5f, sEnd = 6.6f, style = 3 } // Đại Hoàng Môn Cột Đá Obelisk Sa Mạc
                },
                jumpRamps = new[] { 2.0f, 4.05f, 9.05f },
                boostPads = new[] { 0.65f, 3.1f, 6.1f, 7.6f, 9.6f },
                crystalClusters = new[] { 1.15f, 2.5f, 4.5f, 6.0f, 7.4f, 9.2f }
            });
        }
    }
}
