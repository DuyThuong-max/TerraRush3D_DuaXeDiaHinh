using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace TerraRush
{
    public class TerraLinkUI : MonoBehaviour
    {
        ExpeditionRaceDirector director;
        Canvas rootCanvas;

        // Các cụm màn hình chính
        GameObject hubRoot;
        GameObject hudRoot;
        GameObject pauseModal;
        GameObject debriefModal;

        // Thanh điều hướng trên cùng Căn cứ 3D
        readonly Image[] stationTabBgs = new Image[5];
        readonly Text[] stationTabLabels = new Text[5];
        Text walletCoinsTxt, walletCrystalsTxt;
        Text feedbackToastTxt;
        float feedbackTimer;

        // 5 Panel Trạm Căn Cứ (thiết kế gọn hai bên & đáy để không che khuất Hangar 3D ở giữa!)
        GameObject panelOverview, panelFleet, panelCrew, panelWorkshop, panelBiomes;

        // Trạm 1: Tổng Quan Chỉ Huy
        Text ovRigNameTxt, ovPilotNameTxt, ovBiomeNameTxt, ovPowerTxt, ovSynergyTxt, ovDiffTxt, ovLapsTxt, ovAudioTxt;
        InputField commanderInput;

        // Trạm 2: Đội Xe 3D & Biểu Đồ Radar Ngũ Giác
        readonly Image[] rigDockCardBgs = new Image[5];
        readonly Image[] presetAngleBgs = new Image[5];
        readonly Image[] liveryRingBgs = new Image[10];
        Text fleetRigTitle, fleetRigClass, fleetRigDesc, fleetPowerBadge, fleetFavBiomeTxt;
        RadarPolygonGraphic fleetRadar;

        // Trạm 3: Phi Hành Đoàn 3D
        readonly Image[] pilotCardBgs = new Image[4];
        Text crewNameTxt, crewRoleTxt, crewHomeTxt, crewPassiveTitle, crewPassiveDesc, crewActiveTitle, crewActiveDesc;

        // Trạm 4: Xưởng Độ Xe 3D (5 Nhánh Nâng Cấp Trực Quan)
        readonly Image[] modSlotBgs = new Image[5];
        readonly Text[] modSlotLvTxts = new Text[5];
        readonly Image[][] modSlotPips = new Image[5][];
        Text wkRigTitleTxt, wkPowerTxt, wkModTitleTxt, wkModTierTxt, wkModStatTxt, wkModVisualTxt, wkUpgradeBtnTxt;
        Button wkUpgradeBtn;
        RadarPolygonGraphic wkRadar;

        // Trạm 5: 4 Bản Đồ Viễn Chinh Cực Hạn
        readonly Image[] biomeCardBgs = new Image[4];
        Text bmTitleTxt, bmSubTxt, bmHazardTxt, bmWeatherTxt, bmRecordTxt, bmSynergyHintTxt, bmDiffBtnTxt, bmLapBtnTxt;

        // HUD Buồng Lái Đua Xe (TerraLink Cockpit OS)
        RectTransform progressTrackBar;
        readonly List<RectTransform> progressDots = new List<RectTransform>();
        readonly List<Image> progressDotImgs = new List<Image>();
        Text hudLapTxt, hudTimeTxt, hudRankBigTxt, hudPilotCallTxt, hudRadioLineTxt, hudMidCoinsTxt;
        GameObject hudSurfaceWarnBox, hudCenterBannerBox;
        Text hudSurfaceWarnTxt, hudCenterBannerTxt, hudCountdownBigTxt;

        Text hudSpeedDigits, hudTurboPctTxt, hudSkillStateTxt, hudHeatStateTxt;
        Image hudSpeedArcFill, hudTurboBarFill, hudSkillBarFill, hudHeatBarFill;

        RawImage minimapRawImg;
        RectTransform minimapOverlayRt;
        readonly List<RectTransform> minimapPins = new List<RectTransform>();
        BiomeId builtMinimapBiome = (BiomeId)(-99);
        Vector2 minimapWorldMin, minimapWorldSize;

        // Hộp thoại Tổng Kết & Trao Thưởng Xu
        Text dbRankTitleTxt, dbBiomeSubTxt, dbTimeValTxt, dbBestLapValTxt, dbCoinsBreakTxt, dbTotalEarnedTxt;

        static readonly Color ColBgDeep = new Color(0.04f, 0.07f, 0.12f, 0.88f);
        static readonly Color ColCard = new Color(0.08f, 0.13f, 0.21f, 0.90f);
        static readonly Color ColCyan = new Color(0.18f, 0.86f, 1.00f, 1f);
        static readonly Color ColAmber = new Color(1.00f, 0.68f, 0.16f, 1f);
        static readonly Color ColEmerald = new Color(0.22f, 0.92f, 0.54f, 1f);
        static readonly Color ColMuted = new Color(0.66f, 0.76f, 0.88f, 1f);

        void Awake()
        {
            director = GetComponent<ExpeditionRaceDirector>();
            EnsureEventSystem();
            BuildMasterCanvas();
        }

        void Start()
        {
            if (director != null && director.BaseCamp != null)
            {
                director.BaseCamp.OnRigClickedIn3D += rig =>
                {
                    ExpeditionProfile.CurrentRig = rig;
                    SwitchStation(HubStation.FleetWalkaround);
                    ShowHubFeedback($"Đã triệu hồi chiến xa [{TerraCatalog.Rigs[(int)rig].displayName}] lên bệ nâng!");
                };
                director.BaseCamp.OnPilotClickedIn3D += pilot =>
                {
                    ExpeditionProfile.CurrentPilot = pilot;
                    SwitchStation(HubStation.CrewLounge);
                    ShowHubFeedback($"Đã chọn phi công [{TerraCatalog.Pilots[(int)pilot].fullName}]!");
                };
            }
            SwitchStation(HubStation.Overview);
        }

        void EnsureEventSystem()
        {
            var es = FindFirstObjectByType<EventSystem>();
            if (es == null)
            {
                var go = new GameObject("EventSystem");
                es = go.AddComponent<EventSystem>();
            }
#if ENABLE_INPUT_SYSTEM
            if (es.GetComponent<InputSystemUIInputModule>() == null)
                es.gameObject.AddComponent<InputSystemUIInputModule>();
#else
            if (es.GetComponent<StandaloneInputModule>() == null)
                es.gameObject.AddComponent<StandaloneInputModule>();
#endif
        }

        void BuildMasterCanvas()
        {
            var cGo = new GameObject("TerraLinkUI_Canvas");
            cGo.transform.SetParent(transform, false);
            rootCanvas = cGo.AddComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 40;

            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            BuildHubInterface(cGo.transform);
            BuildRaceCockpitHud(cGo.transform);
            BuildPauseDialog(cGo.transform);
            BuildDebriefDialog(cGo.transform);
        }

        // ========================================================================================
        // 1. GIAO DIỆN TRUNG TÂM CHỈ HUY CĂN CỨ 3D (5 TRẠM TƯƠNG TÁC TRỰC QUAN)
        // ========================================================================================
        void BuildHubInterface(Transform parent)
        {
            hubRoot = Panel("HubRoot", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear, false);

            // Thanh điều hướng nổi phía trên
            var topBar = TechPanel("TopNavRibbon", hubRoot.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -86f), new Vector2(-24f, -14f), ColBgDeep);

            // Logo Thương Hiệu Mới bên trái
            var brandBadge = TechPanel("BrandTag", topBar.transform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                new Vector2(12f, 8f), new Vector2(335f, -8f), new Color(0.10f, 0.24f, 0.38f, 0.95f));
            Label(brandBadge.transform, "TERRARUSH 3D", 23, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.38f), new Vector2(1f, 0.96f), new Vector2(16f, 0f), new Vector2(-10f, 0f), true);
            Label(brandBadge.transform, "VIỄN CHINH ĐỊA HÌNH CỰC HẠN", 12, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.04f), new Vector2(1f, 0.44f), new Vector2(16f, 0f), new Vector2(-10f, 0f), false);

            // 5 Nút chuyển Trạm 3D ở giữa
            string[] tabNames = { "TRẠM CHỈ HUY", "CHỌN XE 3D", "NHÂN VẬT", "NÂNG CẤP XE", "4 BẢN ĐỒ" };
            var tabRow = Panel("StationTabs", topBar.transform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(352f, 10f), new Vector2(-345f, -10f), Color.clear, false);
            var hlg = tabRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true; hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true; hlg.childForceExpandHeight = true;

            for (int i = 0; i < 5; i++)
            {
                int captured = i;
                var btn = TechButton(tabRow.transform, tabNames[i], 15, ColCard, Color.white, () =>
                {
                    TerraSoundSynth.Click();
                    SwitchStation((HubStation)captured);
                });
                stationTabBgs[i] = btn.GetComponent<Image>();
                stationTabLabels[i] = btn.GetComponentInChildren<Text>();
            }

            // Ví Xu Viễn Chinh & Tinh Thể góc phải trên
            var walletBox = TechPanel("WalletPod", topBar.transform, new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-332f, 8f), new Vector2(-12f, -8f), new Color(0.09f, 0.16f, 0.26f, 0.95f));
            walletCoinsTxt = Label(walletBox.transform, "3,800 XU", 19, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(0.62f, 1f), new Vector2(16f, 0f), Vector2.zero, true);
            walletCrystalsTxt = Label(walletBox.transform, "12 TINH THỂ", 15, ColCyan, TextAnchor.MiddleRight,
                new Vector2(0.58f, 0f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-16f, 0f), true);

            // Dòng thông báo phản hồi nhanh dưới thanh TopBar
            feedbackToastTxt = Label(hubRoot.transform, "Mẹo: Giữ Chuột Phải kéo xoay 360° quanh xe & nhân vật • Lăn chuột để Thu/Phóng!",
                14, new Color(0.75f, 0.90f, 1f, 0.9f), TextAnchor.MiddleCenter,
                new Vector2(0.2f, 1f), new Vector2(0.8f, 1f), new Vector2(0f, -118f), new Vector2(0f, -90f), false);

            BuildStationOverview(hubRoot.transform);
            BuildStationFleetSelect(hubRoot.transform);
            BuildStationCrewSelect(hubRoot.transform);
            BuildStationTuningWorkshop(hubRoot.transform);
            BuildStationBiomeSelect(hubRoot.transform);
        }

        // ---------------- TRẠM 1: TỔNG QUAN CHỈ HUY ----------------
        void BuildStationOverview(Transform parent)
        {
            panelOverview = Panel("Station_Overview", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear, false);

            // Bảng Hồ Sơ Đội Hình bên trái
            var leftCard = TechPanel("SquadSummaryCard", panelOverview.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(32f, -310f), new Vector2(465f, 290f), ColBgDeep);

            Label(leftCard.transform, "ĐỘI HÌNH VIỄN CHINH HIỆN TẠI", 15, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -42f), new Vector2(-22f, -12f), true);

            Label(leftCard.transform, "DANH HIỆU CHỈ HUY:", 13, ColMuted, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -76f), new Vector2(-22f, -52f), false);

            commanderInput = CreateStyledInput(leftCard.transform, new Vector2(22f, -118f), new Vector2(-22f, -78f), val =>
            {
                if (!string.IsNullOrWhiteSpace(val))
                {
                    ExpeditionProfile.Data.commanderName = val.Trim().ToUpperInvariant();
                    ExpeditionProfile.Save();
                }
            });

            // 3 Thẻ tóm tắt bấm chuyển nhanh
            var rigQuick = TechPanel("QuickRig", leftCard.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -210f), new Vector2(-20f, -132f), ColCard);
            ovRigNameTxt = Label(rigQuick.transform, "", 17, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.35f), new Vector2(0.72f, 0.95f), new Vector2(14f, 0f), Vector2.zero, true);
            ovPowerTxt = Label(rigQuick.transform, "", 13, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.05f), new Vector2(0.72f, 0.42f), new Vector2(14f, 0f), Vector2.zero, false);
            var btnChangeRig = TechButton(rigQuick.transform, "ĐỔI / ĐỘ XE", 13, new Color(0.14f, 0.42f, 0.65f), Color.white,
                () => { TerraSoundSynth.Click(); SwitchStation(HubStation.FleetWalkaround); });
            SetRect(btnChangeRig.transform, new Vector2(1f, 0.15f), new Vector2(1f, 0.85f), new Vector2(-126f, 0f), new Vector2(-10f, 0f));

            var pilotQuick = TechPanel("QuickPilot", leftCard.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -298f), new Vector2(-20f, -220f), ColCard);
            ovPilotNameTxt = Label(pilotQuick.transform, "", 17, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.35f), new Vector2(0.72f, 0.95f), new Vector2(14f, 0f), Vector2.zero, true);
            Label(pilotQuick.transform, "Kỹ năng chủ động [Q] + Nội tại Địa hình", 12, ColEmerald, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.05f), new Vector2(0.72f, 0.42f), new Vector2(14f, 0f), Vector2.zero, false);
            var btnChangePilot = TechButton(pilotQuick.transform, "ĐỔI PHI CÔNG", 13, new Color(0.16f, 0.48f, 0.36f), Color.white,
                () => { TerraSoundSynth.Click(); SwitchStation(HubStation.CrewLounge); });
            SetRect(btnChangePilot.transform, new Vector2(1f, 0.15f), new Vector2(1f, 0.85f), new Vector2(-126f, 0f), new Vector2(-10f, 0f));

            var mapQuick = TechPanel("QuickBiome", leftCard.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -386f), new Vector2(-20f, -308f), ColCard);
            ovBiomeNameTxt = Label(mapQuick.transform, "", 17, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.35f), new Vector2(0.72f, 0.95f), new Vector2(14f, 0f), Vector2.zero, true);
            ovSynergyTxt = Label(mapQuick.transform, "", 12, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.05f), new Vector2(0.72f, 0.42f), new Vector2(14f, 0f), Vector2.zero, false);
            var btnChangeMap = TechButton(mapQuick.transform, "CHỌN MAP", 13, new Color(0.58f, 0.34f, 0.12f), Color.white,
                () => { TerraSoundSynth.Click(); SwitchStation(HubStation.BiomeHoloTable); });
            SetRect(btnChangeMap.transform, new Vector2(1f, 0.15f), new Vector2(1f, 0.85f), new Vector2(-126f, 0f), new Vector2(-10f, 0f));

            // Dòng nút Độ Khó, Số Vòng, Âm Nhạc & Thoát
            var rowCfg = Panel("RowCfg", leftCard.transform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(20f, 72f), new Vector2(-20f, 126f), Color.clear, false);
            var hCfg = rowCfg.AddComponent<HorizontalLayoutGroup>();
            hCfg.spacing = 8f; hCfg.childControlWidth = true; hCfg.childForceExpandWidth = true;
            hCfg.childControlHeight = true; hCfg.childForceExpandHeight = true;

            var bDiff = TechButton(rowCfg.transform, "ĐỘ KHÓ", 13, ColCard, Color.white, () =>
            {
                TerraSoundSynth.Click();
                ExpeditionProfile.Data.aiDifficulty = (ExpeditionProfile.Data.aiDifficulty + 1) % 3;
                ExpeditionProfile.Save();
                RefreshActiveStationUI();
            });
            ovDiffTxt = bDiff.GetComponentInChildren<Text>();

            var bLaps = TechButton(rowCfg.transform, "SỐ VÒNG", 13, ColCard, Color.white, () =>
            {
                TerraSoundSynth.Click();
                ExpeditionProfile.Data.lapCount = (ExpeditionProfile.Data.lapCount % 4) + 1;
                ExpeditionProfile.Save();
                RefreshActiveStationUI();
            });
            ovLapsTxt = bLaps.GetComponentInChildren<Text>();

            var bAud = TechButton(rowCfg.transform, "NHẠC", 13, ColCard, Color.white, () =>
            {
                ExpeditionProfile.Data.musicVolume = ExpeditionProfile.Data.musicVolume > 0.1f ? 0f : 0.75f;
                ExpeditionProfile.Save();
                TerraSoundSynth.RefreshVolumes();
                TerraSoundSynth.Click();
                RefreshActiveStationUI();
            });
            ovAudioTxt = bAud.GetComponentInChildren<Text>();

            var btnQuit = TechButton(leftCard.transform, "THOÁT TRÒ CHƠI", 14, new Color(0.45f, 0.14f, 0.16f), Color.white, () =>
            {
                ExpeditionProfile.Save();
                Application.Quit();
            });
            SetRect(btnQuit.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 16f), new Vector2(-20f, 58f));

            // Cụm Xuất Kích & Mở Xưởng Độ Xe nhanh góc phải dưới
            var rightLaunch = TechPanel("LaunchPod", panelOverview.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-465f, 34f), new Vector2(-32f, 245f), ColBgDeep);

            Label(rightLaunch.transform, "SẴN SÀNG CHINH PHỤC ĐỊA HÌNH", 14, ColMuted, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.76f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, true);

            var btnGoWorkshop = TechButton(rightLaunch.transform, "XƯỞNG NÂNG CẤP XE 3D", 16, new Color(0.14f, 0.45f, 0.68f), Color.white, () =>
            {
                TerraSoundSynth.Click();
                SwitchStation(HubStation.TuningWorkshop);
            });
            SetRect(btnGoWorkshop.transform, new Vector2(0f, 0.44f), new Vector2(1f, 0.72f), new Vector2(20f, 0f), new Vector2(-20f, 0f));

            var btnStartNow = TechButton(rightLaunch.transform, "XUẤT KÍCH ĐUA NGAY  ▶", 22, ColAmber, new Color(0.05f, 0.07f, 0.10f), () =>
            {
                TerraSoundSynth.Click();
                director.LaunchExpeditionRace(ExpeditionProfile.CurrentBiome);
            });
            SetRect(btnStartNow.transform, new Vector2(0f, 0.08f), new Vector2(1f, 0.39f), new Vector2(20f, 0f), new Vector2(-20f, 0f));
        }

        // ---------------- TRẠM 2: CÁCH CHỌN XE 3D HOÀN TOÀN MỚI (XOAY 360 + RADAR NGŨ GIÁC + BẾN ĐỖ) ----------------
        void BuildStationFleetSelect(Transform parent)
        {
            panelFleet = Panel("Station_Fleet", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear, false);

            // Cột Phải: Thông số Biểu Đồ Radar Ngũ Giác + Đổi Màu Sơn Kép + Góc Camera Soi Chi Tiết
            var rightSpec = TechPanel("FleetRadarPanel", panelFleet.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-470f, -240f), new Vector2(-28f, 345f), ColBgDeep);

            fleetRigClass = Label(rightSpec.transform, "", 12, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -34f), new Vector2(-22f, -12f), true);
            fleetRigTitle = Label(rightSpec.transform, "", 26, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0.72f, 1f), new Vector2(22f, -72f), new Vector2(0f, -34f), true);
            fleetPowerBadge = Label(rightSpec.transform, "", 18, ColAmber, TextAnchor.MiddleRight,
                new Vector2(0.68f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-22f, -36f), true);
            fleetRigDesc = Label(rightSpec.transform, "", 13, ColMuted, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -126f), new Vector2(-22f, -74f), false);
            fleetFavBiomeTxt = Label(rightSpec.transform, "", 13, ColEmerald, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -152f), new Vector2(-22f, -128f), true);

            // Khung Biểu Đồ Radar Ngũ Giác
            var radarContainer = Panel("RadarBox", rightSpec.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-135f, -395f), new Vector2(135f, -160f), Color.clear, false);
            var radarGo = new GameObject("RadarPolygon", typeof(RectTransform), typeof(RadarPolygonGraphic));
            radarGo.transform.SetParent(radarContainer.transform, false);
            SetRect(radarGo.transform, Vector2.zero, Vector2.one, new Vector2(24f, 20f), new Vector2(-24f, -20f));
            fleetRadar = radarGo.GetComponent<RadarPolygonGraphic>();

            Label(radarContainer.transform, "TỐC ĐỘ", 11, ColCyan, TextAnchor.MiddleCenter, new Vector2(0.3f, 0.90f), new Vector2(0.7f, 1.02f), Vector2.zero, Vector2.zero, true);
            Label(radarContainer.transform, "GIA TỐC", 11, ColCyan, TextAnchor.MiddleLeft, new Vector2(0.84f, 0.56f), new Vector2(1.22f, 0.72f), Vector2.zero, Vector2.zero, true);
            Label(radarContainer.transform, "BÁM ĐƯỜNG", 11, ColCyan, TextAnchor.MiddleLeft, new Vector2(0.74f, 0.02f), new Vector2(1.22f, 0.18f), Vector2.zero, Vector2.zero, true);
            Label(radarContainer.transform, "KHÁNG ĐỊA HÌNH", 11, ColCyan, TextAnchor.MiddleRight, new Vector2(-0.26f, 0.02f), new Vector2(0.28f, 0.18f), Vector2.zero, Vector2.zero, true);
            Label(radarContainer.transform, "NẠP TURBO", 11, ColCyan, TextAnchor.MiddleRight, new Vector2(-0.22f, 0.56f), new Vector2(0.18f, 0.72f), Vector2.zero, Vector2.zero, true);

            // Dải 10 Màu Sơn Phối Kép Viễn Chinh
            Label(rightSpec.transform, "PHỐI MÀU THÂN VỎ & KHUNG LỒNG:", 12, ColMuted, TextAnchor.MiddleLeft,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(22f, 134f), new Vector2(-22f, 156f), true);

            var swatchRow = Panel("LiveryRow", rightSpec.transform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(20f, 92f), new Vector2(-20f, 130f), Color.clear, false);
            var swLayout = swatchRow.AddComponent<HorizontalLayoutGroup>();
            swLayout.spacing = 6f; swLayout.childControlWidth = true; swLayout.childForceExpandWidth = true;
            swLayout.childControlHeight = true; swLayout.childForceExpandHeight = true;

            for (int c = 0; c < TerraCatalog.Liveries.Length; c++)
            {
                int ci = c;
                var swGo = new GameObject("Swatch_" + c, typeof(RectTransform), typeof(Image), typeof(Button));
                swGo.transform.SetParent(swatchRow.transform, false);
                var ringImg = swGo.GetComponent<Image>();
                ringImg.sprite = TerraShaderBank.RoundedSprite;
                ringImg.type = Image.Type.Sliced;
                ringImg.color = Color.clear;
                liveryRingBgs[c] = ringImg;

                var inner = Panel("ColorDot", swGo.transform, Vector2.zero, Vector2.one, new Vector2(4f, 4f), new Vector2(-4f, -4f),
                    TerraCatalog.Liveries[c].hull, false);
                inner.GetComponent<Image>().sprite = TerraShaderBank.RoundedSprite;
                inner.GetComponent<Image>().type = Image.Type.Sliced;
                var stripe = Panel("TrimDot", inner.transform, new Vector2(0.55f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero,
                    TerraCatalog.Liveries[c].trim, false);

                swGo.GetComponent<Button>().onClick.AddListener(() =>
                {
                    TerraSoundSynth.Click();
                    ExpeditionProfile.SetLivery(ExpeditionProfile.CurrentRig, ci);
                    director.BaseCamp.RefreshDisplayedSelection(false);
                    RefreshActiveStationUI();
                });
            }

            var btnUpgradeThis = TechButton(rightSpec.transform, "ĐỘ PHỤ TÙNG CHIẾC XE NÀY  ▶", 16, ColAmber, new Color(0.06f, 0.08f, 0.12f), () =>
            {
                TerraSoundSynth.Click();
                SwitchStation(HubStation.TuningWorkshop);
            });
            SetRect(btnUpgradeThis.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 20f), new Vector2(-20f, 74f));

            // Dải 5 Góc Camera Soi Xe 3D bên trái
            var camPresetCol = TechPanel("CamPresets", panelFleet.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(28f, -95f), new Vector2(225f, 235f), ColBgDeep);
            Label(camPresetCol.transform, "GÓC SOI 3D", 13, ColCyan, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, -34f), new Vector2(-8f, -8f), true);

            string[] camLabels = { "TOÀN CẢNH 3/4", "CẬN MŨI & CẢN", "KHOANG PHI CÔNG", "HỌNG PHẢN LỰC", "LỐP & PHUỘC" };
            var camStack = Panel("CamStack", camPresetCol.transform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(12f, 12f), new Vector2(-12f, -38f), Color.clear, false);
            var vCam = camStack.AddComponent<VerticalLayoutGroup>();
            vCam.spacing = 8f; vCam.childControlWidth = true; vCam.childForceExpandWidth = true;
            vCam.childControlHeight = true; vCam.childForceExpandHeight = true;

            for (int k = 0; k < 5; k++)
            {
                int ki = k;
                var b = TechButton(camStack.transform, camLabels[k], 13, ColCard, Color.white, () =>
                {
                    TerraSoundSynth.Click();
                    director.BaseCamp.SetWalkaroundPreset(ki);
                    RefreshActiveStationUI();
                });
                presetAngleBgs[k] = b.GetComponent<Image>();
            }

            // Thanh Bến Đỗ 5 Chiến Xa Phía Dưới Đáy (hoặc click trực tiếp xe đỗ 3D phía sau!)
            var bottomDock = TechPanel("FleetBottomDock", panelFleet.transform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(28f, 22f), new Vector2(-490f, 152f), ColBgDeep);
            var dockLayout = bottomDock.AddComponent<HorizontalLayoutGroup>();
            dockLayout.padding = new RectOffset(12, 12, 12, 12);
            dockLayout.spacing = 10f;
            dockLayout.childControlWidth = true; dockLayout.childForceExpandWidth = true;
            dockLayout.childControlHeight = true; dockLayout.childForceExpandHeight = true;

            for (int r = 0; r < TerraCatalog.Rigs.Length; r++)
            {
                int ri = r;
                var spec = TerraCatalog.Rigs[r];
                var cardBtn = TechButton(bottomDock.transform, "", 14, ColCard, Color.white, () =>
                {
                    TerraSoundSynth.Click();
                    ExpeditionProfile.CurrentRig = (RigId)ri;
                    director.BaseCamp.RefreshDisplayedSelection(false);
                    RefreshActiveStationUI();
                });
                rigDockCardBgs[r] = cardBtn.GetComponent<Image>();
                Label(cardBtn.transform, spec.codeName, 12, ColCyan, TextAnchor.UpperLeft,
                    Vector2.zero, Vector2.one, new Vector2(12f, 8f), new Vector2(-12f, -8f), true);
                Label(cardBtn.transform, spec.displayName, 16, Color.white, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, new Vector2(12f, -4f), new Vector2(-12f, -4f), true);
                Label(cardBtn.transform, TerraCatalog.BiomeTitle(spec.favoredBiome), 11, ColAmber, TextAnchor.LowerLeft,
                    Vector2.zero, Vector2.one, new Vector2(12f, 8f), new Vector2(-12f, -8f), false);
            }
        }

        // ---------------- TRẠM 3: CÁCH CHỌN NHÂN VẬT HOÀN TOÀN MỚI (HỒ SƠ CHIẾN THUẬT + CLICK 3D + KỸ NĂNG [Q]) ----------------
        void BuildStationCrewSelect(Transform parent)
        {
            panelCrew = Panel("Station_Crew", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear, false);

            // Hồ Sơ Chiến Thuật Chi Tiết Nhân Vật bên phải
            var dossierCard = TechPanel("PilotDossierCard", panelCrew.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-500f, -260f), new Vector2(-28f, 330f), ColBgDeep);

            crewRoleTxt = Label(dossierCard.transform, "", 13, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -38f), new Vector2(-24f, -14f), true);
            crewNameTxt = Label(dossierCard.transform, "", 30, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -80f), new Vector2(-24f, -38f), true);
            crewHomeTxt = Label(dossierCard.transform, "", 14, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(24f, -110f), new Vector2(-24f, -82f), false);

            // Khung Nội Tại Chuyên Biệt Địa Hình
            var passiveBox = TechPanel("PassiveBox", dossierCard.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(22f, -255f), new Vector2(-22f, -126f), ColCard);
            Label(passiveBox.transform, "NỘI TẠI CHUYÊN GIA ĐỊA HÌNH", 12, ColEmerald, TextAnchor.UpperLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 10f), new Vector2(-16f, -10f), true);
            crewPassiveTitle = Label(passiveBox.transform, "", 18, Color.white, TextAnchor.UpperLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 10f), new Vector2(-16f, -30f), true);
            crewPassiveDesc = Label(passiveBox.transform, "", 14, ColMuted, TextAnchor.LowerLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 12f), new Vector2(-16f, -56f), false);

            // Khung Kỹ Năng Chủ Động Kích Hoạt Trong Đua [Q]
            var activeBox = TechPanel("ActiveSkillBox", dossierCard.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(22f, -415f), new Vector2(-22f, -270f), new Color(0.11f, 0.19f, 0.30f, 0.96f));
            Label(activeBox.transform, "KỸ NĂNG CHỦ ĐỘNG TRONG TRẬN ĐUA (PHÍM Q / E)", 12, ColCyan, TextAnchor.UpperLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 10f), new Vector2(-16f, -10f), true);
            crewActiveTitle = Label(activeBox.transform, "", 19, ColAmber, TextAnchor.UpperLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 10f), new Vector2(-16f, -32f), true);
            crewActiveDesc = Label(activeBox.transform, "", 14, Color.white, TextAnchor.LowerLeft,
                Vector2.zero, Vector2.one, new Vector2(16f, 12f), new Vector2(-16f, -60f), false);

            var btnConfirmCrew = TechButton(dossierCard.transform, "XÁC NHẬN PHI CÔNG & VÀO XƯỞNG ĐỘ XE  ▶", 15, ColEmerald, new Color(0.04f, 0.10f, 0.06f), () =>
            {
                TerraSoundSynth.Click();
                SwitchStation(HubStation.TuningWorkshop);
            });
            SetRect(btnConfirmCrew.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(22f, 22f), new Vector2(-22f, 78f));

            // Dải 4 Thẻ Nhân Vật phía dưới đáy (hoặc Click thẳng lên mô hình 3D Nhân Vật trong Phòng Họp!)
            var crewStrip = TechPanel("CrewBottomStrip", panelCrew.transform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(28f, 22f), new Vector2(-520f, 148f), ColBgDeep);
            var cLayout = crewStrip.AddComponent<HorizontalLayoutGroup>();
            cLayout.padding = new RectOffset(12, 12, 12, 12);
            cLayout.spacing = 12f;
            cLayout.childControlWidth = true; cLayout.childForceExpandWidth = true;
            cLayout.childControlHeight = true; cLayout.childForceExpandHeight = true;

            for (int p = 0; p < TerraCatalog.Pilots.Length; p++)
            {
                int pi = p;
                var pd = TerraCatalog.Pilots[p];
                var pBtn = TechButton(crewStrip.transform, "", 14, ColCard, Color.white, () =>
                {
                    TerraSoundSynth.Click();
                    ExpeditionProfile.CurrentPilot = (PilotId)pi;
                    director.BaseCamp.RefreshDisplayedSelection(false);
                    RefreshActiveStationUI();
                });
                pilotCardBgs[p] = pBtn.GetComponent<Image>();

                var colorBar = Panel("SuitColor", pBtn.transform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                    new Vector2(0f, 0f), new Vector2(8f, 0f), pd.visorGlow, false);

                Label(pBtn.transform, pd.callSign, 12, pd.visorGlow, TextAnchor.UpperLeft,
                    Vector2.zero, Vector2.one, new Vector2(18f, 8f), new Vector2(-10f, -8f), true);
                Label(pBtn.transform, pd.fullName, 18, Color.white, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, new Vector2(18f, -2f), new Vector2(-10f, -2f), true);
                Label(pBtn.transform, pd.roleTitle, 12, ColMuted, TextAnchor.LowerLeft,
                    Vector2.zero, Vector2.one, new Vector2(18f, 8f), new Vector2(-10f, -8f), false);
            }
        }

        // ---------------- TRẠM 4: XƯỞNG NÂNG CẤP XE 3D TRỰC QUAN (5 NHÁNH ĐỘ PHỤ TÙNG THẬT TRÊN XE!) ----------------
        void BuildStationTuningWorkshop(Transform parent)
        {
            panelWorkshop = Panel("Station_Workshop", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear, false);

            // Cột Trái: 5 Mô-đun Nâng Cấp Cơ Khí (Bấm vào từng mục -> Camera Hangar & Tay Robot zoom cận cảnh đúng bộ phận đó!)
            var leftMods = TechPanel("UpgradeModulesList", panelWorkshop.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(28f, -335f), new Vector2(465f, 345f), ColBgDeep);

            wkRigTitleTxt = Label(leftMods.transform, "", 18, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(0.68f, 1f), new Vector2(20f, -44f), new Vector2(0f, -10f), true);
            wkPowerTxt = Label(leftMods.transform, "", 16, ColAmber, TextAnchor.MiddleRight,
                new Vector2(0.65f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(-20f, -10f), true);

            var slotsStack = Panel("SlotsStack", leftMods.transform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(16f, 72f), new Vector2(-16f, -52f), Color.clear, false);
            var vSlots = slotsStack.AddComponent<VerticalLayoutGroup>();
            vSlots.spacing = 10f;
            vSlots.childControlWidth = true; vSlots.childForceExpandWidth = true;
            vSlots.childControlHeight = true; vSlots.childForceExpandHeight = true;

            for (int s = 0; s < 5; s++)
            {
                int si = s;
                var mod = TerraCatalog.UpgradeModules[s];
                var slotBtn = TechButton(slotsStack.transform, "", 14, ColCard, Color.white, () =>
                {
                    TerraSoundSynth.Click();
                    director.BaseCamp.FocusUpgradeModule((UpgradeSlot)si);
                    RefreshActiveStationUI();
                });
                modSlotBgs[s] = slotBtn.GetComponent<Image>();

                Panel("BadgeBar", slotBtn.transform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                    Vector2.zero, new Vector2(8f, 0f), mod.badgeColor, false);

                Label(slotBtn.transform, mod.title, 15, Color.white, TextAnchor.UpperLeft,
                    Vector2.zero, Vector2.one, new Vector2(18f, 10f), new Vector2(-95f, -10f), true);
                Label(slotBtn.transform, mod.statSummary, 12, ColMuted, TextAnchor.LowerLeft,
                    Vector2.zero, Vector2.one, new Vector2(18f, 10f), new Vector2(-145f, -10f), false);

                modSlotLvTxts[s] = Label(slotBtn.transform, "LV.1 / 5", 14, mod.badgeColor, TextAnchor.UpperRight,
                    Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-14f, -10f), true);

                // 5 Ô mức độ sáng (Lv.1..Lv.5)
                modSlotPips[s] = new Image[5];
                var pipRow = Panel("Pips", slotBtn.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                    new Vector2(-132f, 12f), new Vector2(-14f, 26f), Color.clear, false);
                var pLayout = pipRow.AddComponent<HorizontalLayoutGroup>();
                pLayout.spacing = 4f; pLayout.childControlWidth = true; pLayout.childForceExpandWidth = true;
                pLayout.childControlHeight = true; pLayout.childForceExpandHeight = true;
                for (int p = 0; p < 5; p++)
                {
                    var pip = Panel("Pip_" + p, pipRow.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, ColCard, false);
                    modSlotPips[s][p] = pip.GetComponent<Image>();
                }
            }

            // Nút Tháo Đồ Hoàn 100% Xu để thử nghiệm cấu hình thoải mái
            var btnRespec = TechButton(leftMods.transform, "THÁO PHỤ TÙNG • HOÀN 100% XU", 13, new Color(0.28f, 0.22f, 0.36f), Color.white, () =>
            {
                int back = ExpeditionProfile.RefundAllUpgrades(ExpeditionProfile.CurrentRig);
                TerraSoundSynth.Click();
                director.BaseCamp.RefreshDisplayedSelection(true);
                RefreshActiveStationUI();
                ShowHubFeedback(back > 0 ? $"Đã tháo phụ tùng & hoàn trả +{back:N0} Xu Viễn Chinh!" : "Xe đang ở cấu hình nguyên bản Lv.1.");
            });
            SetRect(btnRespec.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(16f, 16f), new Vector2(-16f, 58f));

            // Cột Phải: Chi Tiết Phụ Tùng 3D Đang Chọn + Radar Tăng Trưởng + Nút Lắp Đặt Nâng Cấp
            var rightInspect = TechPanel("UpgradeInspector", panelWorkshop.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-470f, -335f), new Vector2(-28f, 345f), ColBgDeep);

            wkModTitleTxt = Label(rightInspect.transform, "", 20, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -44f), new Vector2(-22f, -12f), true);
            wkModTierTxt = Label(rightInspect.transform, "", 15, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -74f), new Vector2(-22f, -44f), true);

            var visBox = TechPanel("VisualPreviewDesc", rightInspect.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(20f, -182f), new Vector2(-20f, -84f), ColCard);
            Label(visBox.transform, "THAY ĐỔI NGOẠI HÌNH 3D & HIỆU NĂNG:", 12, ColEmerald, TextAnchor.UpperLeft,
                Vector2.zero, Vector2.one, new Vector2(14f, 8f), new Vector2(-14f, -8f), true);
            wkModVisualTxt = Label(visBox.transform, "", 13, Color.white, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(14f, -6f), new Vector2(-14f, -24f), false);
            wkModStatTxt = Label(visBox.transform, "", 13, ColCyan, TextAnchor.LowerLeft,
                Vector2.zero, Vector2.one, new Vector2(14f, 8f), new Vector2(-14f, -8f), true);

            // Biểu đồ Radar Ngũ Giác trực tiếp trong Xưởng Độ để thấy ngay đa giác phình ra khi nâng cấp!
            var wkRadarBox = Panel("WkRadarBox", rightInspect.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-130f, -425f), new Vector2(130f, -195f), Color.clear, false);
            var wkRadarGo = new GameObject("WkRadarPoly", typeof(RectTransform), typeof(RadarPolygonGraphic));
            wkRadarGo.transform.SetParent(wkRadarBox.transform, false);
            SetRect(wkRadarGo.transform, Vector2.zero, Vector2.one, new Vector2(22f, 18f), new Vector2(-22f, -18f));
            wkRadar = wkRadarGo.GetComponent<RadarPolygonGraphic>();
            Label(wkRadarBox.transform, "TỐC ĐỘ", 11, ColCyan, TextAnchor.MiddleCenter, new Vector2(0.3f, 0.90f), new Vector2(0.7f, 1.02f), Vector2.zero, Vector2.zero, true);
            Label(wkRadarBox.transform, "GIA TỐC", 11, ColCyan, TextAnchor.MiddleLeft, new Vector2(0.84f, 0.56f), new Vector2(1.22f, 0.72f), Vector2.zero, Vector2.zero, true);
            Label(wkRadarBox.transform, "BÁM ĐƯỜNG", 11, ColCyan, TextAnchor.MiddleLeft, new Vector2(0.74f, 0.02f), new Vector2(1.22f, 0.18f), Vector2.zero, Vector2.zero, true);
            Label(wkRadarBox.transform, "KHÁNG ĐỊA HÌNH", 11, ColCyan, TextAnchor.MiddleRight, new Vector2(-0.26f, 0.02f), new Vector2(0.28f, 0.18f), Vector2.zero, Vector2.zero, true);
            Label(wkRadarBox.transform, "NẠP TURBO", 11, ColCyan, TextAnchor.MiddleRight, new Vector2(-0.22f, 0.56f), new Vector2(0.18f, 0.72f), Vector2.zero, Vector2.zero, true);

            // Chuyển đổi nhanh sang xe khác ngay trong Xưởng Độ
            var switchRigRow = Panel("SwitchRigInShop", rightInspect.transform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(20f, 152f), new Vector2(-20f, 196f), Color.clear, false);
            var swRigLayout = switchRigRow.AddComponent<HorizontalLayoutGroup>();
            swRigLayout.spacing = 8f; swRigLayout.childControlWidth = true; swRigLayout.childForceExpandWidth = true;
            swRigLayout.childControlHeight = true; swRigLayout.childForceExpandHeight = true;
            TechButton(switchRigRow.transform, "◀ XE TRƯỚC", 13, ColCard, Color.white, () =>
            {
                TerraSoundSynth.Click();
                int nxt = ((int)ExpeditionProfile.CurrentRig - 1 + TerraCatalog.Rigs.Length) % TerraCatalog.Rigs.Length;
                ExpeditionProfile.CurrentRig = (RigId)nxt;
                director.BaseCamp.RefreshDisplayedSelection(false);
                RefreshActiveStationUI();
            });
            TechButton(switchRigRow.transform, "XE TIẾP THEO ▶", 13, ColCard, Color.white, () =>
            {
                TerraSoundSynth.Click();
                int nxt = ((int)ExpeditionProfile.CurrentRig + 1) % TerraCatalog.Rigs.Length;
                ExpeditionProfile.CurrentRig = (RigId)nxt;
                director.BaseCamp.RefreshDisplayedSelection(false);
                RefreshActiveStationUI();
            });

            // Nút LẮP ĐẶT NÂNG CẤP lớn
            wkUpgradeBtn = TechButton(rightInspect.transform, "LẮP ĐẶT NÂNG CẤP", 18, ColEmerald, new Color(0.04f, 0.10f, 0.06f), () =>
            {
                UpgradeSlot slot = director.BaseCamp.FocusedUpgradeSlot;
                if (ExpeditionProfile.TryUpgradeSlot(ExpeditionProfile.CurrentRig, slot, out string msg))
                {
                    TerraSoundSynth.UpgradeInstalled();
                    director.BaseCamp.RefreshDisplayedSelection(true, slot);
                    RefreshActiveStationUI();
                    ShowHubFeedback(msg);
                }
                else
                {
                    TerraSoundSynth.Click();
                    ShowHubFeedback(msg);
                }
            });
            SetRect(wkUpgradeBtn.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 84f), new Vector2(-20f, 142f));
            wkUpgradeBtnTxt = wkUpgradeBtn.GetComponentInChildren<Text>();

            var btnRaceFromShop = TechButton(rightInspect.transform, "CHỌN BẢN ĐỒ & ĐUA THỬ XE MỚI  ▶", 15, ColAmber, new Color(0.06f, 0.08f, 0.12f), () =>
            {
                TerraSoundSynth.Click();
                SwitchStation(HubStation.BiomeHoloTable);
            });
            SetRect(btnRaceFromShop.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 20f), new Vector2(-20f, 72f));
        }

        // ---------------- TRẠM 5: 4 BẢN ĐỒ VIỄN CHINH CỰC HẠN (TUYẾT LẠNH • RỪNG MƯA • MIỆNG NÚI LỬA • SA MẠC) ----------------
        void BuildStationBiomeSelect(Transform parent)
        {
            panelBiomes = Panel("Station_Biomes", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear, false);

            // Cột Trái: 4 Chiến Dịch Sinh Thái (Đồng bộ trực tiếp với Bàn Sa Bàn 3D Hologram xoay bên phải!)
            var leftMaps = TechPanel("FourBiomesList", panelBiomes.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(28f, -315f), new Vector2(510f, 335f), ColBgDeep);

            Label(leftMaps.transform, "4 CHIẾN DỊCH ĐỊA HÌNH CỰC HẠN", 16, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -44f), new Vector2(-22f, -12f), true);

            var mapStack = Panel("MapCardsStack", leftMaps.transform, new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(18f, 20f), new Vector2(-18f, -52f), Color.clear, false);
            var vMaps = mapStack.AddComponent<VerticalLayoutGroup>();
            vMaps.spacing = 12f;
            vMaps.childControlWidth = true; vMaps.childForceExpandWidth = true;
            vMaps.childControlHeight = true; vMaps.childForceExpandHeight = true;

            for (int m = 0; m < 4; m++)
            {
                int mi = m;
                var bSpec = BiomeBlueprints.All[m];
                var mBtn = TechButton(mapStack.transform, "", 15, ColCard, Color.white, () =>
                {
                    TerraSoundSynth.Click();
                    ExpeditionProfile.CurrentBiome = (BiomeId)mi;
                    director.BaseCamp.RefreshDisplayedSelection(false);
                    RefreshActiveStationUI();
                });
                biomeCardBgs[m] = mBtn.GetComponent<Image>();

                Panel("BiomeStripe", mBtn.transform, new Vector2(0f, 0f), new Vector2(0f, 1f),
                    Vector2.zero, new Vector2(10f, 0f), bSpec.themeColor, false);

                Label(mBtn.transform, $"KHU VỰC 0{m + 1}  •  {bSpec.temperatureLabel}", 12, bSpec.themeColor, TextAnchor.UpperLeft,
                    Vector2.zero, Vector2.one, new Vector2(22f, 10f), new Vector2(-16f, -10f), true);
                Label(mBtn.transform, bSpec.title, 20, Color.white, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, new Vector2(22f, -2f), new Vector2(-16f, -2f), true);
                Label(mBtn.transform, bSpec.weatherLabel, 12, ColMuted, TextAnchor.LowerLeft,
                    Vector2.zero, Vector2.one, new Vector2(22f, 10f), new Vector2(-16f, -10f), false);
            }

            // Bảng Phân Tích Địa Chất & Nút Xuất Kích góc phải dưới
            var rightBrief = TechPanel("BiomeBriefCard", panelBiomes.transform, new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-520f, 28f), new Vector2(-28f, 445f), ColBgDeep);

            bmTitleTxt = Label(rightBrief.transform, "", 24, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -46f), new Vector2(-22f, -12f), true);
            bmSubTxt = Label(rightBrief.transform, "", 12, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -72f), new Vector2(-22f, -48f), true);
            bmHazardTxt = Label(rightBrief.transform, "", 14, Color.white, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -142f), new Vector2(-22f, -78f), false);
            bmWeatherTxt = Label(rightBrief.transform, "", 13, ColMuted, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -172f), new Vector2(-22f, -146f), false);
            bmSynergyHintTxt = Label(rightBrief.transform, "", 13, ColEmerald, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -202f), new Vector2(-22f, -176f), true);
            bmRecordTxt = Label(rightBrief.transform, "", 13, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -232f), new Vector2(-22f, -206f), true);

            // Hàng tùy chỉnh Độ Khó & Số Vòng ngay trước khi đua
            var cfgRow = Panel("RaceParamsRow", rightBrief.transform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(22f, 102f), new Vector2(-22f, 152f), Color.clear, false);
            var cfgH = cfgRow.AddComponent<HorizontalLayoutGroup>();
            cfgH.spacing = 10f; cfgH.childControlWidth = true; cfgH.childForceExpandWidth = true;
            cfgH.childControlHeight = true; cfgH.childForceExpandHeight = true;

            var dBtn = TechButton(cfgRow.transform, "ĐỘ KHÓ", 14, ColCard, Color.white, () =>
            {
                TerraSoundSynth.Click();
                ExpeditionProfile.Data.aiDifficulty = (ExpeditionProfile.Data.aiDifficulty + 1) % 3;
                ExpeditionProfile.Save();
                RefreshActiveStationUI();
            });
            bmDiffBtnTxt = dBtn.GetComponentInChildren<Text>();

            var lBtn = TechButton(cfgRow.transform, "CHẶNG ĐUA", 14, ColCard, Color.white, () =>
            {
                TerraSoundSynth.Click();
                ExpeditionProfile.Data.lapCount = (ExpeditionProfile.Data.lapCount % 4) + 1;
                ExpeditionProfile.Save();
                RefreshActiveStationUI();
            });
            bmLapBtnTxt = lBtn.GetComponentInChildren<Text>();

            var btnLaunchMap = TechButton(rightBrief.transform, "XUẤT KÍCH CHINH PHỤC BẢN ĐỒ NÀY  ▶", 19, ColAmber, new Color(0.05f, 0.07f, 0.10f), () =>
            {
                TerraSoundSynth.Click();
                director.LaunchExpeditionRace(ExpeditionProfile.CurrentBiome);
            });
            SetRect(btnLaunchMap.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(22f, 22f), new Vector2(-22f, 88f));
        }

        // ========================================================================================
        // 2. GIAO DIỆN BUỒNG LÁI ĐUA XE (TERRALINK COCKPIT OS — KHÁC HOÀN TOÀN MỌI GAME CŨ!)
        // ========================================================================================
        void BuildRaceCockpitHud(Transform parent)
        {
            hudRoot = Panel("CockpitHudRoot", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear, false);

            // A. DẢI TIẾN ĐỘ ĐƯỜNG ĐUA TRỰC TIẾP Ở ĐỈNH MÀN HÌNH (TOP-CENTER PROGRESS RIBBON)
            var topRibbon = TechPanel("TopTrackRibbon", hudRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-390f, -86f), new Vector2(390f, -16f), ColBgDeep);

            hudLapTxt = Label(topRibbon.transform, "VÒNG 1 / 2", 16, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.48f), new Vector2(0.45f, 0.96f), new Vector2(20f, 0f), Vector2.zero, true);
            hudTimeTxt = Label(topRibbon.transform, "00:00.00", 17, Color.white, TextAnchor.MiddleRight,
                new Vector2(0.55f, 0.48f), new Vector2(1f, 0.96f), Vector2.zero, new Vector2(-20f, 0f), true);

            var trackLine = Panel("ProgressLine", topRibbon.transform, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(24f, 16f), new Vector2(-24f, 24f), new Color(0.20f, 0.30f, 0.44f, 0.9f), false);
            progressTrackBar = (RectTransform)trackLine.transform;

            for (int i = 0; i < 6; i++)
            {
                var dotGo = Panel("ProgDot_" + i, progressTrackBar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                    new Vector2(-7f, -7f), new Vector2(7f, 7f), Color.white, false);
                dotGo.GetComponent<Image>().sprite = TerraShaderBank.CircleSprite;
                progressDots.Add((RectTransform)dotGo.transform);
                progressDotImgs.Add(dotGo.GetComponent<Image>());
            }

            // Hộp Cảnh Báo Địa Hình Nổi Ngay Dưới Thanh Tiến Độ
            hudSurfaceWarnBox = TechPanel("SurfaceAlertBanner", hudRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-260f, -132f), new Vector2(260f, -94f), new Color(0.42f, 0.14f, 0.06f, 0.92f));
            hudSurfaceWarnTxt = Label(hudSurfaceWarnBox.transform, "", 14, ColAmber, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);

            // B. GÓC TRÁI TRÊN: HẠNG HIỆN TẠI + BỘ ĐÀM TRỰC TIẾP CỦA PHI CÔNG + XU NHẶT ĐƯỢC
            var commsPod = TechPanel("PilotCommsPod", hudRoot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -158f), new Vector2(410f, -16f), ColBgDeep);

            hudRankBigTxt = Label(commsPod.transform, "HẠNG 1 / 6", 26, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.56f), new Vector2(0.62f, 0.96f), new Vector2(18f, 0f), Vector2.zero, true);
            hudMidCoinsTxt = Label(commsPod.transform, "+0 XU", 16, ColEmerald, TextAnchor.MiddleRight,
                new Vector2(0.60f, 0.56f), new Vector2(1f, 0.96f), Vector2.zero, new Vector2(-18f, 0f), true);
            hudPilotCallTxt = Label(commsPod.transform, "", 12, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.34f), new Vector2(1f, 0.56f), new Vector2(18f, 0f), new Vector2(-16f, 0f), true);
            hudRadioLineTxt = Label(commsPod.transform, "", 13, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.04f), new Vector2(1f, 0.36f), new Vector2(18f, 0f), new Vector2(-16f, 0f), false);

            // C. GÓC PHẢI TRÊN: RADAR QUÉT ĐỊA HÌNH BIOME MINIMAP + GỢI Ý PHÍM
            var radarCard = TechPanel("BiomeScannerCard", hudRoot.transform, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-264f, -264f), new Vector2(-24f, -16f), ColBgDeep);

            var mapImgGo = new GameObject("ScannerMinimap", typeof(RectTransform), typeof(RawImage));
            mapImgGo.transform.SetParent(radarCard.transform, false);
            SetRect(mapImgGo.transform, Vector2.zero, Vector2.one, new Vector2(14f, 30f), new Vector2(-14f, -12f));
            minimapRawImg = mapImgGo.GetComponent<RawImage>();

            var pinLayer = Panel("MinimapPins", mapImgGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear, false);
            minimapOverlayRt = (RectTransform)pinLayer.transform;
            for (int i = 0; i < 6; i++)
            {
                var pGo = Panel("Pin_" + i, minimapOverlayRt, new Vector2(0f, 0f), new Vector2(0f, 0f),
                    new Vector2(-5f, -5f), new Vector2(5f, 5f), Color.white, false);
                pGo.GetComponent<Image>().sprite = TerraShaderBank.CircleSprite;
                minimapPins.Add((RectTransform)pGo.transform);
            }
            Label(radarCard.transform, "[C] Góc Cam • [R] Cứu Hộ • [ESC] Dừng", 11, ColMuted, TextAnchor.MiddleCenter,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(6f, 4f), new Vector2(-6f, 26f), false);

            // D. CHÍNH GIỮA ĐÁY: CỤM ĐỒNG HỒ BUỒNG LÁI SỐ (SPEED + TURBO [SHIFT] + KỸ NĂNG [Q] + NHIỆT ĐỘ GIÁP)
            var centerDash = TechPanel("BottomCenterCockpit", hudRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-395f, 18f), new Vector2(395f, 156f), ColBgDeep);

            // Cánh Trái: Thanh Năng Lượng TURBO JET [SHIFT]
            Label(centerDash.transform, "TURBO JET [SHIFT]", 12, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.66f), new Vector2(0.35f, 0.92f), new Vector2(20f, 0f), Vector2.zero, true);
            hudTurboPctTxt = Label(centerDash.transform, "100%", 13, Color.white, TextAnchor.MiddleRight,
                new Vector2(0f, 0.66f), new Vector2(0.35f, 0.92f), Vector2.zero, new Vector2(-12f, 0f), true);
            var trbBg = Panel("TurboBg", centerDash.transform, new Vector2(0f, 0.42f), new Vector2(0.35f, 0.62f),
                new Vector2(20f, 0f), new Vector2(-12f, 0f), new Color(0.08f, 0.16f, 0.26f), false);
            hudTurboBarFill = FillBar(trbBg.transform, ColCyan);

            // Cánh Phải: Ô Kỹ Năng Nhân Vật [Q]
            hudSkillStateTxt = Label(centerDash.transform, "KỸ NĂNG [Q]: SẴN SÀNG", 12, ColAmber, TextAnchor.MiddleLeft,
                new Vector2(0.65f, 0.66f), new Vector2(1f, 0.92f), new Vector2(12f, 0f), new Vector2(-20f, 0f), true);
            var sklBg = Panel("SkillBg", centerDash.transform, new Vector2(0.65f, 0.42f), new Vector2(1f, 0.62f),
                new Vector2(12f, 0f), new Vector2(-20f, 0f), new Color(0.18f, 0.14f, 0.08f), false);
            hudSkillBarFill = FillBar(sklBg.transform, ColAmber);

            // Tâm Đồng Hồ Số KM/H
            hudSpeedDigits = Label(centerDash.transform, "000", 48, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0.36f, 0.34f), new Vector2(0.64f, 0.96f), Vector2.zero, Vector2.zero, true);
            Label(centerDash.transform, "KM/H", 12, ColCyan, TextAnchor.MiddleCenter,
                new Vector2(0.38f, 0.16f), new Vector2(0.62f, 0.38f), Vector2.zero, Vector2.zero, true);

            var spdArcBg = Panel("SpdBarBg", centerDash.transform, new Vector2(0.37f, 0.08f), new Vector2(0.63f, 0.16f),
                Vector2.zero, Vector2.zero, new Color(0.10f, 0.16f, 0.24f), false);
            hudSpeedArcFill = FillBar(spdArcBg.transform, ColEmerald);

            // Thanh Nhiệt Độ Giáp Thân Vỏ dưới đáy trái-phải
            hudHeatStateTxt = Label(centerDash.transform, "NHIỆT ĐỘ GIÁP GẦM: ỔN ĐỊNH", 11, ColMuted, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.06f), new Vector2(0.35f, 0.30f), new Vector2(20f, 0f), Vector2.zero, false);
            var heatBg = Panel("HeatBg", centerDash.transform, new Vector2(0.65f, 0.12f), new Vector2(1f, 0.26f),
                new Vector2(12f, 0f), new Vector2(-20f, 0f), new Color(0.14f, 0.16f, 0.22f), false);
            hudHeatBarFill = FillBar(heatBg.transform, new Color(1f, 0.36f, 0.12f));

            // Đếm ngược & Thông báo Pha Bay / Vòng Cuối ở tâm màn hình
            hudCountdownBigTxt = Label(hudRoot.transform, "", 96, ColAmber, TextAnchor.MiddleCenter,
                new Vector2(0.35f, 0.45f), new Vector2(0.65f, 0.72f), Vector2.zero, Vector2.zero, true);

            hudCenterBannerBox = TechPanel("StyleToastBox", hudRoot.transform, new Vector2(0.5f, 0.76f), new Vector2(0.5f, 0.76f),
                new Vector2(-250f, -24f), new Vector2(250f, 24f), new Color(0.06f, 0.16f, 0.28f, 0.90f));
            hudCenterBannerTxt = Label(hudCenterBannerBox.transform, "", 17, ColCyan, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, true);
        }

        // ========================================================================================
        // 3. HỘP THOẠI TẠM DỪNG & TỔNG KẾT TRAO XU VIỄN CHINH
        // ========================================================================================
        void BuildPauseDialog(Transform parent)
        {
            pauseModal = Panel("PauseModal", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0.02f, 0.06f, 0.76f), true);
            var box = TechPanel("PauseBox", pauseModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-230f, -195f), new Vector2(230f, 195f), ColBgDeep);

            Label(box.transform, "TẠM DỪNG VIỄN CHINH", 24, ColCyan, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.78f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, true);

            var stack = Panel("PauseBtns", box.transform, new Vector2(0f, 0f), new Vector2(1f, 0.75f),
                new Vector2(28f, 24f), new Vector2(-28f, -12f), Color.clear, false);
            var vlg = stack.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 12f; vlg.childControlWidth = true; vlg.childForceExpandWidth = true;
            vlg.childControlHeight = true; vlg.childForceExpandHeight = true;

            TechButton(stack.transform, "TIẾP TỤC CHẶNG ĐUA", 16, ColEmerald, new Color(0.04f, 0.10f, 0.06f), () =>
            {
                TerraSoundSynth.Click();
                director.TogglePause();
            });
            TechButton(stack.transform, "XUẤT PHÁT LẠI TỪ ĐẦU", 16, ColCard, Color.white, () =>
            {
                TerraSoundSynth.Click();
                director.LaunchExpeditionRace(ExpeditionProfile.CurrentBiome);
            });
            TechButton(stack.transform, "VỀ XƯỞNG NÂNG CẤP XE 3D", 16, new Color(0.14f, 0.42f, 0.65f), Color.white, () =>
            {
                TerraSoundSynth.Click();
                director.EnterBaseCampHub();
                SwitchStation(HubStation.TuningWorkshop);
            });
            TechButton(stack.transform, "VỀ TRẠM CHỈ HUY CHÍNH", 16, new Color(0.42f, 0.16f, 0.18f), Color.white, () =>
            {
                TerraSoundSynth.Click();
                director.EnterBaseCampHub();
                SwitchStation(HubStation.Overview);
            });
            pauseModal.SetActive(false);
        }

        void BuildDebriefDialog(Transform parent)
        {
            debriefModal = Panel("DebriefModal", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0.03f, 0.08f, 0.78f), true);
            var card = TechPanel("DebriefCard", debriefModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-340f, -255f), new Vector2(340f, 255f), ColBgDeep);

            dbRankTitleTxt = Label(card.transform, "HOÀN THÀNH VIỄN CHINH — HẠNG 1!", 28, ColAmber, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.82f), new Vector2(1f, 0.96f), Vector2.zero, Vector2.zero, true);
            dbBiomeSubTxt = Label(card.transform, "", 14, ColCyan, TextAnchor.MiddleCenter,
                new Vector2(0f, 0.73f), new Vector2(1f, 0.83f), Vector2.zero, Vector2.zero, true);

            var statBox = TechPanel("StatSummary", card.transform, new Vector2(0f, 0.30f), new Vector2(1f, 0.70f),
                new Vector2(28f, 0f), new Vector2(-28f, 0f), ColCard);

            dbTimeValTxt = Label(statBox.transform, "", 16, Color.white, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.66f), new Vector2(1f, 0.95f), new Vector2(20f, 0f), new Vector2(-20f, 0f), true);
            dbBestLapValTxt = Label(statBox.transform, "", 15, ColMuted, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.38f), new Vector2(1f, 0.66f), new Vector2(20f, 0f), new Vector2(-20f, 0f), false);
            dbCoinsBreakTxt = Label(statBox.transform, "", 14, ColCyan, TextAnchor.MiddleLeft,
                new Vector2(0f, 0.10f), new Vector2(0.62f, 0.38f), new Vector2(20f, 0f), Vector2.zero, false);
            dbTotalEarnedTxt = Label(statBox.transform, "", 22, ColEmerald, TextAnchor.MiddleRight,
                new Vector2(0.58f, 0.08f), new Vector2(1f, 0.45f), Vector2.zero, new Vector2(-20f, 0f), true);

            var btnRow = Panel("DebriefBtns", card.transform, new Vector2(0f, 0f), new Vector2(1f, 0.25f),
                new Vector2(28f, 22f), new Vector2(-28f, -8f), Color.clear, false);
            var hlg = btnRow.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f; hlg.childControlWidth = true; hlg.childForceExpandWidth = true;
            hlg.childControlHeight = true; hlg.childForceExpandHeight = true;

            TechButton(btnRow.transform, "ĐUA LẠI BẢN ĐỒ", 15, ColCard, Color.white, () =>
            {
                TerraSoundSynth.Click();
                director.LaunchExpeditionRace(ExpeditionProfile.CurrentBiome);
            });
            TechButton(btnRow.transform, "VÀO XƯỞNG NÂNG CẤP XE", 15, ColEmerald, new Color(0.04f, 0.10f, 0.06f), () =>
            {
                TerraSoundSynth.Click();
                director.EnterBaseCampHub();
                SwitchStation(HubStation.TuningWorkshop);
            });
            TechButton(btnRow.transform, "CHỌN BẢN ĐỒ KHÁC", 15, ColAmber, new Color(0.06f, 0.08f, 0.12f), () =>
            {
                TerraSoundSynth.Click();
                director.EnterBaseCampHub();
                SwitchStation(HubStation.BiomeHoloTable);
            });

            debriefModal.SetActive(false);
        }

        // ========================================================================================
        // 4. ĐỒNG BỘ DỮ LIỆU GIAO DIỆN THEO THỜI GIAN THỰC
        // ========================================================================================
        public void SwitchStation(HubStation station)
        {
            if (director != null && director.BaseCamp != null)
            {
                director.BaseCamp.SetStation(station);
                director.BaseCamp.RefreshDisplayedSelection(false);
            }
            RefreshActiveStationUI();
        }

        void ShowHubFeedback(string msg)
        {
            if (feedbackToastTxt != null) feedbackToastTxt.text = msg;
            feedbackTimer = 4.5f;
        }

        void RefreshActiveStationUI()
        {
            if (director == null || director.BaseCamp == null) return;
            HubStation st = director.BaseCamp.ActiveStation;

            panelOverview.SetActive(st == HubStation.Overview);
            panelFleet.SetActive(st == HubStation.FleetWalkaround);
            panelCrew.SetActive(st == HubStation.CrewLounge);
            panelWorkshop.SetActive(st == HubStation.TuningWorkshop);
            panelBiomes.SetActive(st == HubStation.BiomeHoloTable);

            for (int i = 0; i < 5; i++)
            {
                bool active = (i == (int)st);
                stationTabBgs[i].color = active ? ColCyan : ColCard;
                stationTabLabels[i].color = active ? new Color(0.04f, 0.08f, 0.14f) : Color.white;
            }

            walletCoinsTxt.text = $"{ExpeditionProfile.Data.coins:N0} XU";
            walletCrystalsTxt.text = $"{ExpeditionProfile.Data.crystals} TINH THỂ";

            RigId rigId = ExpeditionProfile.CurrentRig;
            PilotId pilotId = ExpeditionProfile.CurrentPilot;
            BiomeId biomeId = ExpeditionProfile.CurrentBiome;
            var rigSpec = TerraCatalog.Rigs[(int)rigId];
            var pilotSpec = TerraCatalog.Pilots[(int)pilotId];
            var biomeSpec = BiomeBlueprints.Get(biomeId);
            int[] levels = ExpeditionProfile.GetLevels(rigId);
            var computed = TerraCatalog.ComputeStats(rigId, pilotId, levels, biomeId);

            string[] diffNames = { "THÁM HIỂM", "CHUYÊN NGHIỆP", "SINH TỒN" };
            string diffStr = diffNames[Mathf.Clamp(ExpeditionProfile.Data.aiDifficulty, 0, 2)];

            // Trạm 1: Tổng quan
            if (commanderInput != null && !commanderInput.isFocused)
                commanderInput.text = ExpeditionProfile.Data.commanderName;
            ovRigNameTxt.text = $"XE: {rigSpec.displayName}";
            ovPowerTxt.text = $"Sức mạnh: {computed.powerRating} PT  •  {rigSpec.classBadge}";
            ovPilotNameTxt.text = $"PHI CÔNG: {pilotSpec.fullName}";
            ovBiomeNameTxt.text = biomeSpec.title;
            ovSynergyTxt.text = computed.biomeMatchBonus ? "★ CỘNG HƯỞNG ĐỊA HÌNH TỐI ƯU!" : $"Nhiệt độ: {biomeSpec.temperatureLabel}";
            ovDiffTxt.text = $"ĐỘ KHÓ: {diffStr}";
            ovLapsTxt.text = $"SỐ VÒNG: {ExpeditionProfile.Data.lapCount}";
            ovAudioTxt.text = ExpeditionProfile.Data.musicVolume > 0.1f ? "NHẠC: BẬT" : "NHẠC: TẮT";

            // Trạm 2: Chọn Xe 3D
            fleetRigClass.text = rigSpec.classBadge;
            fleetRigTitle.text = rigSpec.displayName;
            fleetPowerBadge.text = $"{computed.powerRating} PT";
            fleetRigDesc.text = rigSpec.description;
            fleetFavBiomeTxt.text = $"Địa hình sở trường: {TerraCatalog.BiomeTitle(rigSpec.favoredBiome)}";
            fleetRadar.SetValues(computed.radar);

            for (int r = 0; r < 5; r++)
                rigDockCardBgs[r].color = (r == (int)rigId) ? new Color(0.14f, 0.38f, 0.58f, 0.96f) : ColCard;
            for (int k = 0; k < 5; k++)
                presetAngleBgs[k].color = (k == director.BaseCamp.WalkaroundPreset) ? ColCyan : ColCard;
            int curLiv = ExpeditionProfile.Data.rigSaves[(int)rigId].liveryIndex;
            for (int c = 0; c < liveryRingBgs.Length; c++)
                liveryRingBgs[c].color = (c == curLiv) ? Color.white : Color.clear;

            // Trạm 3: Chọn Nhân Vật
            crewRoleTxt.text = $"{pilotSpec.callSign}  •  {pilotSpec.roleTitle.ToUpperInvariant()}";
            crewNameTxt.text = pilotSpec.fullName;
            crewHomeTxt.text = $"Căn cứ xuất thân: {pilotSpec.homeland}  (Sở trường: {TerraCatalog.BiomeTitle(pilotSpec.homeBiome)})";
            crewPassiveTitle.text = pilotSpec.passiveTitle;
            crewPassiveDesc.text = pilotSpec.passiveDesc;
            crewActiveTitle.text = pilotSpec.activeTitle;
            crewActiveDesc.text = $"{pilotSpec.activeDesc} (Hồi chiêu: {pilotSpec.activeCooldown * computed.skillCooldownMul:F1}s)";
            for (int p = 0; p < 4; p++)
                pilotCardBgs[p].color = (p == (int)pilotId) ? new Color(0.14f, 0.38f, 0.52f, 0.96f) : ColCard;

            // Trạm 4: Xưởng Độ Xe 3D
            wkRigTitleTxt.text = $"XƯỞNG ĐỘ: {rigSpec.displayName}";
            wkPowerTxt.text = $"⚡ {computed.powerRating} PT";
            wkRadar.SetValues(computed.radar);

            UpgradeSlot focusSlot = director.BaseCamp.FocusedUpgradeSlot;
            for (int s = 0; s < 5; s++)
            {
                int lv = levels[s];
                var modInfo = TerraCatalog.UpgradeModules[s];
                modSlotBgs[s].color = (s == (int)focusSlot) ? new Color(0.14f, 0.36f, 0.56f, 0.96f) : ColCard;
                modSlotLvTxts[s].text = lv >= 5 ? "TỐI ĐA LV.5" : $"LV.{lv} / 5";
                for (int p = 0; p < 5; p++)
                    modSlotPips[s][p].color = p < lv ? modInfo.badgeColor : new Color(0.18f, 0.24f, 0.34f);
            }

            var selMod = TerraCatalog.UpgradeModules[(int)focusSlot];
            int selLv = levels[(int)focusSlot];
            wkModTitleTxt.text = selMod.title;
            wkModTierTxt.text = $"Đang trang bị: {selMod.tierNames[selLv - 1]} (Cấp {selLv}/5)";
            wkModVisualTxt.text = selMod.visualModSummary;
            wkModStatTxt.text = selMod.statSummary;

            if (selLv >= TerraCatalog.MaxUpgradeLevel)
            {
                wkUpgradeBtnTxt.text = "ĐÃ ĐẠT CẤP ĐỘ TỐI THƯỢNG (LV.5)";
                wkUpgradeBtn.interactable = false;
            }
            else
            {
                int cost = ExpeditionProfile.GetNextUpgradeCost(rigId, focusSlot);
                string nextName = selMod.tierNames[selLv];
                wkUpgradeBtnTxt.text = $"NÂNG LÊN [{nextName.ToUpperInvariant()}]  •  {cost} XU";
                wkUpgradeBtn.interactable = true;
            }

            // Trạm 5: 4 Bản Đồ Viễn Chinh
            for (int m = 0; m < 4; m++)
                biomeCardBgs[m].color = (m == (int)biomeId) ? new Color(0.16f, 0.38f, 0.56f, 0.96f) : ColCard;

            bmTitleTxt.text = biomeSpec.title;
            bmSubTxt.text = biomeSpec.subtitle;
            bmHazardTxt.text = biomeSpec.hazardBrief;
            bmWeatherTxt.text = $"Thời tiết: {biomeSpec.weatherLabel}  •  Nhiệt độ: {biomeSpec.temperatureLabel}";
            bmSynergyHintTxt.text = computed.biomeMatchBonus
                ? $"★ LỢI THẾ SÂN NHÀ: {rigSpec.displayName} / {pilotSpec.fullName} tương thích hoàn hảo!"
                : $"Gợi ý: Độ thêm Giáp Gầm & Lốp Địa Hình để khắc chế địa hình này!";

            var rec = ExpeditionProfile.Data.biomeRecords[(int)biomeId];
            bmRecordTxt.text = rec.bestRaceTime > 0.1f
                ? $"Kỷ lục tốt nhất: {FormatClock(rec.bestRaceTime)}  •  Hạng cao nhất: #{rec.bestRank}"
                : "Kỷ lục: Chưa chinh phục — Hoàn thành để nhận thưởng lớn!";
            bmDiffBtnTxt.text = $"ĐỘ KHÓ: {diffStr}";
            bmLapBtnTxt.text = $"CHẶNG ĐUA: {ExpeditionProfile.Data.lapCount} VÒNG";
        }

        void Update()
        {
            if (director == null) return;

            bool racing = director.InRaceMode;
            if (hubRoot.activeSelf == racing)
            {
                hubRoot.SetActive(!racing);
                if (!racing) RefreshActiveStationUI();
            }
            if (hudRoot.activeSelf != racing)
                hudRoot.SetActive(racing);

            if (!racing)
            {
                pauseModal.SetActive(false);
                debriefModal.SetActive(false);
                if (feedbackTimer > 0f)
                {
                    feedbackTimer -= Time.unscaledDeltaTime;
                    if (feedbackTimer <= 0f && feedbackToastTxt != null)
                        feedbackToastTxt.text = "Mẹo: Giữ Chuột Phải kéo xoay 360° quanh xe & nhân vật • Bấm trực tiếp lên xe/phi công 3D để chọn!";
                }
                return;
            }

            pauseModal.SetActive(director.IsPaused && !director.RaceCompleted);
            if (director.RaceCompleted && !debriefModal.activeSelf)
                PopulateDebriefModal();
            else if (!director.RaceCompleted && debriefModal.activeSelf)
                debriefModal.SetActive(false);

            UpdateCockpitHudLive();
        }

        void UpdateCockpitHudLive()
        {
            var player = director.PlayerRig;
            if (player == null || director.ActiveTrack == null) return;

            int dispLap = Mathf.Clamp(player.completedLaps + 1, 1, director.TargetLaps);
            hudLapTxt.text = $"VÒNG {dispLap} / {director.TargetLaps}  •  {director.ActiveTrack.spec.title}";
            hudTimeTxt.text = FormatClock(director.RaceElapsed);
            hudRankBigTxt.text = $"HẠNG {director.GetPlayerRank()} / {director.Racers.Count}";
            hudMidCoinsTxt.text = $"+{player.bonusCoinsEarned} XU";

            var pInfo = TerraCatalog.Pilots[(int)player.pilotId];
            hudPilotCallTxt.text = $"{pInfo.fullName} ({pInfo.callSign})";
            hudRadioLineTxt.text = director.PilotRadioTimer > 0f ? $"\"{director.PilotRadioLine}\"" : $"Nội tại: {pInfo.passiveTitle}";

            // Dải tiến độ tất cả tay đua trên thanh ngang đỉnh màn hình
            float barW = progressTrackBar.rect.width;
            float maxProg = Mathf.Max(1f, director.TargetLaps);
            for (int i = 0; i < progressDots.Count; i++)
            {
                if (i >= director.Racers.Count) { progressDots[i].gameObject.SetActive(false); continue; }
                progressDots[i].gameObject.SetActive(true);
                var r = director.Racers[i];
                float u = Mathf.Clamp01(r.totalProgress / maxProg);
                progressDots[i].anchoredPosition = new Vector2(u * barW, 0f);
                progressDotImgs[i].color = r.isPlayer ? ColAmber : ColCyan;
                progressDots[i].localScale = r.isPlayer ? Vector3.one * 1.45f : Vector3.one * 0.9f;
            }

            // Cảnh báo mặt địa hình đặc biệt
            bool hasWarn = !string.IsNullOrEmpty(player.SurfaceAlert) || player.Overheated;
            hudSurfaceWarnBox.SetActive(hasWarn);
            if (hasWarn)
                hudSurfaceWarnTxt.text = player.Overheated ? "QUÁ NHIỆT ĐỘNG CƠ DUNG NHAM — ĐANG LÀM MÁT!" : player.SurfaceAlert;

            // Cụm đồng hồ tốc độ & năng lượng ở đáy giữa
            int kmh = Mathf.RoundToInt(player.SpeedKmh);
            hudSpeedDigits.text = kmh.ToString("000");
            hudSpeedDigits.color = player.IsTurboFiring ? ColCyan : (player.IsSkillActive ? ColAmber : Color.white);
            hudSpeedArcFill.fillAmount = Mathf.Clamp01(player.SpeedKmh / 210f);

            float trbRatio = Mathf.Clamp01(player.TurboEnergy / Mathf.Max(1f, player.stats.turboCapacity));
            hudTurboBarFill.fillAmount = trbRatio;
            hudTurboPctTxt.text = $"{Mathf.RoundToInt(trbRatio * 100f)}%";

            float maxCd = pInfo.activeCooldown * player.stats.skillCooldownMul;
            if (player.IsSkillActive)
            {
                hudSkillStateTxt.text = $"ĐANG KÍCH HOẠT ({player.SkillActiveTimer:F1}s)";
                hudSkillBarFill.fillAmount = Mathf.Clamp01(player.SkillActiveTimer / pInfo.activeDuration);
                hudSkillBarFill.color = ColEmerald;
            }
            else if (player.SkillCooldownTimer > 0.05f)
            {
                hudSkillStateTxt.text = $"HỒI CHIÊU [Q]: {player.SkillCooldownTimer:F1}s";
                hudSkillBarFill.fillAmount = 1f - Mathf.Clamp01(player.SkillCooldownTimer / Mathf.Max(1f, maxCd));
                hudSkillBarFill.color = ColMuted;
            }
            else
            {
                hudSkillStateTxt.text = $"{pInfo.activeTitle}: SẴN SÀNG!";
                hudSkillBarFill.fillAmount = 1f;
                hudSkillBarFill.color = ColAmber;
            }

            hudHeatBarFill.fillAmount = Mathf.Clamp01(player.HullHeat / 100f);
            hudHeatStateTxt.text = player.HullHeat > 15f
                ? $"NHIỆT GIÁP GẦM: {Mathf.RoundToInt(player.HullHeat)}%"
                : $"ĐỊA HÌNH: {(player.Grounded ? "BÁM ĐƯỜNG TỐT" : "ĐANG BAY TRÊN KHÔNG!")}";

            // Đếm ngược & Thông báo phong cách
            if (!director.RaceStarted)
            {
                int sec = Mathf.CeilToInt(director.CountdownTimer);
                hudCountdownBigTxt.text = sec > 0 ? sec.ToString() : "XUẤT KÍCH!";
            }
            else hudCountdownBigTxt.text = "";

            hudCenterBannerBox.SetActive(director.ActiveToastTimer > 0f);
            if (director.ActiveToastTimer > 0f)
                hudCenterBannerTxt.text = director.ActiveToast;

            UpdateMinimapScanner();
        }

        void UpdateMinimapScanner()
        {
            var track = director.ActiveTrack;
            if (track == null) return;

            if (builtMinimapBiome != track.spec.id || minimapRawImg.texture == null)
                RebuildMinimapTexture(track);

            Rect rect = minimapOverlayRt.rect;
            for (int i = 0; i < minimapPins.Count; i++)
            {
                if (i >= director.Racers.Count) { minimapPins[i].gameObject.SetActive(false); continue; }
                minimapPins[i].gameObject.SetActive(true);
                var r = director.Racers[i];
                float nx = Mathf.Clamp01((r.transform.position.x - minimapWorldMin.x) / minimapWorldSize.x);
                float nz = Mathf.Clamp01((r.transform.position.z - minimapWorldMin.y) / minimapWorldSize.y);
                minimapPins[i].anchoredPosition = new Vector2(nx * rect.width, nz * rect.height);
                var img = minimapPins[i].GetComponent<Image>();
                img.color = r.isPlayer ? ColAmber : ColCyan;
                minimapPins[i].localScale = r.isPlayer ? Vector3.one * 1.45f : Vector3.one * 0.9f;
            }
        }

        void RebuildMinimapTexture(BiomeSplineTrack track)
        {
            builtMinimapBiome = track.spec.id;
            int sz = 192;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color clear = new Color(0.03f, 0.06f, 0.10f, 0.65f);
            Color[] px = new Color[sz * sz];
            for (int i = 0; i < px.Length; i++) px[i] = clear;

            Bounds b = track.trackBounds;
            float pad = 38f;
            minimapWorldMin = new Vector2(b.min.x - pad, b.min.z - pad);
            float span = Mathf.Max(b.size.x, b.size.z) + pad * 2f;
            minimapWorldSize = new Vector2(span, span);
            minimapWorldMin = new Vector2(b.center.x - span * 0.5f, b.center.z - span * 0.5f);

            Color lineCol = track.spec.themeColor;
            for (int i = 0; i < track.sampleCount; i++)
            {
                Vector3 p = track.positions[i];
                int tx = Mathf.Clamp(Mathf.RoundToInt(((p.x - minimapWorldMin.x) / span) * (sz - 1)), 2, sz - 3);
                int ty = Mathf.Clamp(Mathf.RoundToInt(((p.z - minimapWorldMin.y) / span) * (sz - 1)), 2, sz - 3);
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                        if (dx * dx + dy * dy <= 4)
                            px[(ty + dy) * sz + (tx + dx)] = (i < 8) ? Color.white : lineCol;
            }
            tex.SetPixels(px);
            tex.Apply();
            minimapRawImg.texture = tex;
        }

        void PopulateDebriefModal()
        {
            debriefModal.SetActive(true);
            var sum = director.LastSummary;
            string medal = sum.playerRank == 1 ? "QUÁN QUÂN VIỄN CHINH!" : $"VỀ ĐÍCH HẠNG {sum.playerRank} / {sum.totalRacers}";
            dbRankTitleTxt.text = medal;
            dbBiomeSubTxt.text = $"{director.ActiveTrack.spec.title}  •  {(sum.isNewRecord ? "★ KỶ LỤC THỜI GIAN MỚI!" : "CHẶNG ĐUA HOÀN TẤT")}";
            dbTimeValTxt.text = $"Tổng thời gian hoàn thành: {FormatClock(sum.totalTime)}";
            dbBestLapValTxt.text = $"Vòng chạy nhanh nhất: {FormatClock(sum.bestLap)}";
            dbCoinsBreakTxt.text = $"Thưởng thứ hạng: +{sum.baseRankCoins} Xu  |  Pha bay & Pha lê: +{sum.styleAndCrystalCoins} Xu";
            dbTotalEarnedTxt.text = $"+{sum.totalCoinsAwarded} XU  •  +{sum.crystalsAwarded} TINH THỂ";
        }

        static string FormatClock(float sec)
        {
            if (sec < 0f) sec = 0f;
            int m = Mathf.FloorToInt(sec / 60f);
            float rem = sec - m * 60f;
            return $"{m:00}:{rem:00.00}";
        }

        // =================== CÁC HÀM TIỆN ÍCH DỰNG UI ===================
        static GameObject Panel(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color color, bool raycast)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            SetRect(go.transform, aMin, aMax, oMin, oMax);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return go;
        }

        static GameObject TechPanel(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color color)
        {
            var go = Panel(name, parent, aMin, aMax, oMin, oMax, color, true);
            var img = go.GetComponent<Image>();
            img.sprite = TerraShaderBank.TechCutSprite;
            img.type = Image.Type.Sliced;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0.24f, 0.72f, 0.96f, 0.28f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return go;
        }

        static Text Label(Transform parent, string text, int size, Color color, TextAnchor align, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool displayFont)
        {
            var go = new GameObject("Lbl", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            SetRect(go.transform, aMin, aMax, oMin, oMax);
            var t = go.GetComponent<Text>();
            t.font = displayFont ? TerraShaderBank.DisplayFont : TerraShaderBank.BoldFont;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.75f);
            sh.effectDistance = new Vector2(1.2f, -1.2f);
            return t;
        }

        static Button TechButton(Transform parent, string label, int fontSize, Color bgCol, Color txtCol, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = TerraShaderBank.TechCutSprite;
            img.type = Image.Type.Sliced;
            img.color = bgCol;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);

            if (!string.IsNullOrEmpty(label))
                Label(go.transform, label, fontSize, txtCol, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(8f, 2f), new Vector2(-8f, -2f), true);
            return btn;
        }

        static Image FillBar(Transform parent, Color fillCol)
        {
            var go = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            SetRect(go.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var img = go.GetComponent<Image>();
            img.sprite = TerraShaderBank.RoundedSprite;
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            img.fillAmount = 1f;
            img.color = fillCol;
            img.raycastTarget = false;
            return img;
        }

        static InputField CreateStyledInput(Transform parent, Vector2 oMin, Vector2 oMax, UnityEngine.Events.UnityAction<string> onEndEdit)
        {
            var box = TechPanel("CommanderInput", parent, new Vector2(0f, 1f), new Vector2(1f, 1f), oMin, oMax, new Color(0.05f, 0.10f, 0.18f, 0.96f));
            var txt = Label(box.transform, "", 16, ColAmber, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(14f, 2f), new Vector2(-14f, -2f), true);
            txt.supportRichText = false;
            var inp = box.AddComponent<InputField>();
            inp.textComponent = txt;
            inp.characterLimit = 22;
            inp.text = ExpeditionProfile.Data.commanderName;
            inp.onEndEdit.AddListener(onEndEdit);
            return inp;
        }

        static void SetRect(Transform tr, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var rt = (RectTransform)tr;
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
        }
    }
}
