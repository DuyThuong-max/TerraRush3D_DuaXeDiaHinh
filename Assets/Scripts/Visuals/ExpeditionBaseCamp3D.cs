using System;
using UnityEngine;

namespace TerraRush
{
    public enum HubStation
    {
        Overview = 0,
        FleetWalkaround = 1,
        CrewLounge = 2,
        TuningWorkshop = 3,
        BiomeHoloTable = 4
    }

    public class HangarClickableTarget : MonoBehaviour
    {
        public bool isPilot;
        public int index;
    }

    public class ExpeditionBaseCamp3D : MonoBehaviour
    {
        public HubStation ActiveStation { get; private set; } = HubStation.Overview;
        public UpgradeSlot FocusedUpgradeSlot { get; private set; } = UpgradeSlot.Engine;
        public int WalkaroundPreset { get; private set; } = 0; // 0=3/4 Trước, 1=Đầu Xe, 2=Khoang Lái, 3=Đuôi Turbo, 4=Lốp & Gầm

        public Action<RigId> OnRigClickedIn3D;
        public Action<PilotId> OnPilotClickedIn3D;

        GameObject campRoot;
        Transform liftPlatformRing;
        Transform robotArmL, robotArmR;
        Transform holoTurntable;
        RigVisualHandle centerRigHandle;
        GameObject standingCommanderGo;
        readonly PilotIdleAnimator[] loungePilots = new PilotIdleAnimator[4];
        readonly GameObject[] biomeDioramas = new GameObject[4];
        readonly GameObject[] parkedFleet = new GameObject[5];

        RigId builtCenterRig = (RigId)(-1);
        PilotId builtCenterPilot = (PilotId)(-1);
        int builtCenterLivery = -1;

        // Điều khiển Camera mượt & xoay 360 độ chuột phải
        Vector3 camFocusCurrent = new Vector3(0f, 1.1f, 0f);
        Vector3 camFocusTarget = new Vector3(0f, 1.1f, 0f);
        float orbitYaw = 212f;
        float orbitYawTarget = 212f;
        float orbitPitch = 15f;
        float orbitPitchTarget = 15f;
        float orbitDist = 6.8f;
        float orbitDistTarget = 6.8f;

        static readonly Vector3 CrewCenter = new Vector3(-12.5f, 0f, -1.5f);
        static readonly Vector3 HoloCenter = new Vector3(12.5f, 0f, -1.5f);

        public void EnsureBuilt()
        {
            if (campRoot != null) return;
            campRoot = new GameObject("ExpeditionBaseCamp3D_Root");
            campRoot.transform.SetParent(transform, false);

            var matFloor = TerraShaderBank.Solid(new Color(0.09f, 0.11f, 0.15f), 0.68f, 0.35f);
            var matSteel = TerraShaderBank.Metal(new Color(0.18f, 0.21f, 0.27f), 0.72f);
            var matOrange = TerraShaderBank.Solid(new Color(0.96f, 0.52f, 0.12f), 0.65f, 0.25f);
            var matCyanGlow = TerraShaderBank.Emissive(new Color(0.15f, 0.85f, 1f), new Color(0.18f, 0.88f, 1f), 2.8f);
            var matAmberGlow = TerraShaderBank.Emissive(new Color(1f, 0.64f, 0.14f), new Color(1f, 0.62f, 0.12f), 2.5f);

            // Sàn Hangar rộng lớn + Đường kẻ dẫn hướng kỹ thuật
            Deco(campRoot.transform, PrimitiveType.Cube, "HangarFloor", new Vector3(0f, -0.15f, 2f), new Vector3(56f, 0.3f, 44f), matFloor);
            Deco(campRoot.transform, PrimitiveType.Cube, "GuideLineL", new Vector3(-3.6f, 0.005f, 2f), new Vector3(0.12f, 0.01f, 24f), matOrange);
            Deco(campRoot.transform, PrimitiveType.Cube, "GuideLineR", new Vector3(3.6f, 0.005f, 2f), new Vector3(0.12f, 0.01f, 24f), matOrange);

            // 1. BỆ NÂNG THUỶ LỰC TRUNG TÂM & 2 CÁNH TAY ROBOT ĐỘ XE
            Deco(campRoot.transform, PrimitiveType.Cylinder, "HydraulicBase", new Vector3(0f, 0.06f, 0f), new Vector3(6.4f, 0.06f, 6.4f), matSteel);
            var ring = Deco(campRoot.transform, PrimitiveType.Cylinder, "LiftGlowRing", new Vector3(0f, 0.09f, 0f), new Vector3(6.65f, 0.025f, 6.65f), matCyanGlow);
            Deco(campRoot.transform, PrimitiveType.Cylinder, "LiftTopDeck", new Vector3(0f, 0.12f, 0f), new Vector3(6.15f, 0.04f, 6.15f), matFloor);
            liftPlatformRing = ring.transform;

            robotArmL = BuildRoboticArm(campRoot.transform, new Vector3(-3.65f, 0f, 0.6f), 1f, matOrange, matSteel, matAmberGlow);
            robotArmR = BuildRoboticArm(campRoot.transform, new Vector3(3.65f, 0f, -0.6f), -1f, matOrange, matSteel, matCyanGlow);

            // Dàn cổng vòm thép Gantry phía sau
            for (int i = -2; i <= 2; i++)
            {
                float gx = i * 5.8f;
                Deco(campRoot.transform, PrimitiveType.Cube, "PillarBack", new Vector3(gx, 4.2f, 14.8f), new Vector3(0.55f, 8.4f, 0.55f), matSteel);
                Deco(campRoot.transform, PrimitiveType.Cube, "PillarStrip", new Vector3(gx, 4.2f, 14.48f), new Vector3(0.12f, 6.8f, 0.06f), matCyanGlow);
            }
            Deco(campRoot.transform, PrimitiveType.Cube, "TopBeam", new Vector3(0f, 8.1f, 14.8f), new Vector3(26f, 0.65f, 0.75f), matSteel);

            // 2. KHU ĐỖ ĐỘI XE HÌNH VÒNG CUNG PHÍA SAU (CÓ THỂ CLICK TRỰC TIẾP 3D ĐỂ ĐỔI XE!)
            RebuildParkedFleet();

            // 3. PHÒNG HỌP PHI HÀNH ĐOÀN BÊN TRÁI (4 PHI CÔNG 3D ĐỨNG QUANH BÀN CHIẾN THUẬT)
            Deco(campRoot.transform, PrimitiveType.Cylinder, "CrewDeck", CrewCenter + new Vector3(0f, 0.05f, 0f), new Vector3(7.6f, 0.05f, 7.6f), matSteel);
            Deco(campRoot.transform, PrimitiveType.Cylinder, "BriefingTable", CrewCenter + new Vector3(0f, 0.45f, 0.3f), new Vector3(1.8f, 0.38f, 1.8f), matFloor);
            Deco(campRoot.transform, PrimitiveType.Cylinder, "BriefingGlow", CrewCenter + new Vector3(0f, 0.85f, 0.3f), new Vector3(1.65f, 0.03f, 1.65f), matCyanGlow);

            for (int p = 0; p < 4; p++)
            {
                float ang = Mathf.Lerp(-68f, 68f, p / 3f) * Mathf.Deg2Rad;
                Vector3 pos = CrewCenter + new Vector3(Mathf.Sin(ang) * 2.45f, 0.10f, -Mathf.Cos(ang) * 2.15f + 0.6f);
                var pGo = PilotModelBuilder.BuildStandingPilot((PilotId)p, interactiveCollider: true);
                pGo.layer = 0; // Default layer để Raycast chuột chọn trực tiếp!
                pGo.transform.SetParent(campRoot.transform, false);
                pGo.transform.localPosition = pos;
                pGo.transform.localRotation = Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f);
                var clickTag = pGo.AddComponent<HangarClickableTarget>();
                clickTag.isPilot = true;
                clickTag.index = p;
                loungePilots[p] = pGo.GetComponent<PilotIdleAnimator>();
            }

            // 4. BÀN SA BÀN HOLOGRAM 4 BẢN ĐỒ BÊN PHẢI
            Deco(campRoot.transform, PrimitiveType.Cylinder, "HoloPedestal", HoloCenter + new Vector3(0f, 0.42f, 0f), new Vector3(4.2f, 0.42f, 4.2f), matSteel);
            Deco(campRoot.transform, PrimitiveType.Cylinder, "HoloRim", HoloCenter + new Vector3(0f, 0.86f, 0f), new Vector3(4.35f, 0.03f, 4.35f), matCyanGlow);

            holoTurntable = new GameObject("HoloBiomeTurntable").transform;
            holoTurntable.SetParent(campRoot.transform, false);
            holoTurntable.localPosition = HoloCenter + new Vector3(0f, 0.90f, 0f);
            BuildFourMiniDioramas(holoTurntable);

            // Hệ thống đèn Spotlight chiếu sáng Hangar sang trọng
            AddSpotLight(campRoot.transform, new Vector3(0f, 8.2f, -1.5f), new Vector3(78f, 0f, 0f), new Color(0.92f, 0.97f, 1f), 8.5f, 22f, 68f);
            AddSpotLight(campRoot.transform, CrewCenter + new Vector3(0f, 6.8f, -2.5f), new Vector3(62f, 0f, 0f), new Color(0.75f, 0.94f, 1f), 6.8f, 18f, 65f);
            AddSpotLight(campRoot.transform, HoloCenter + new Vector3(0f, 6.8f, -2.5f), new Vector3(62f, 0f, 0f), new Color(1f, 0.85f, 0.65f), 6.8f, 18f, 65f);

            RefreshDisplayedSelection(false);
            SetStation(HubStation.Overview);
        }

        public void SetVisible(bool visible)
        {
            EnsureBuilt();
            if (campRoot != null) campRoot.SetActive(visible);
            if (visible)
            {
                SetupHangarAtmosphere();
                RefreshDisplayedSelection(false);
            }
        }

        void SetupHangarAtmosphere()
        {
            RenderSettings.skybox = TerraShaderBank.ProceduralSky(
                new Color(0.04f, 0.08f, 0.16f),
                new Color(0.10f, 0.22f, 0.38f),
                new Color(0.05f, 0.07f, 0.10f));
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.06f, 0.10f, 0.17f);
            RenderSettings.fogStartDistance = 24f;
            RenderSettings.fogEndDistance = 78f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.48f, 0.66f);
            RenderSettings.ambientEquatorColor = new Color(0.28f, 0.34f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.16f, 0.22f);
        }

        public void SetStation(HubStation station)
        {
            ActiveStation = station;
            ApplyStationCameraTargets();
        }

        public void SetWalkaroundPreset(int preset)
        {
            WalkaroundPreset = Mathf.Clamp(preset, 0, 4);
            if (ActiveStation == HubStation.FleetWalkaround)
                ApplyStationCameraTargets();
        }

        public void FocusUpgradeModule(UpgradeSlot slot)
        {
            FocusedUpgradeSlot = slot;
            if (ActiveStation == HubStation.TuningWorkshop)
                ApplyStationCameraTargets();
        }

        void ApplyStationCameraTargets()
        {
            switch (ActiveStation)
            {
                case HubStation.Overview:
                    camFocusTarget = new Vector3(-0.3f, 1.15f, 0.2f);
                    orbitYawTarget = 208f;
                    orbitPitchTarget = 14f;
                    orbitDistTarget = 6.9f;
                    break;

                case HubStation.FleetWalkaround:
                    if (WalkaroundPreset == 0) { camFocusTarget = new Vector3(0f, 1.0f, 0f); orbitYawTarget = 216f; orbitPitchTarget = 15f; orbitDistTarget = 6.2f; }
                    else if (WalkaroundPreset == 1) { camFocusTarget = new Vector3(0f, 0.85f, 1.45f); orbitYawTarget = 180f; orbitPitchTarget = 10f; orbitDistTarget = 4.3f; }
                    else if (WalkaroundPreset == 2) { camFocusTarget = new Vector3(0f, 1.18f, 0.25f); orbitYawTarget = 232f; orbitPitchTarget = 20f; orbitDistTarget = 3.8f; }
                    else if (WalkaroundPreset == 3) { camFocusTarget = new Vector3(0f, 0.90f, -1.55f); orbitYawTarget = 22f; orbitPitchTarget = 14f; orbitDistTarget = 4.5f; }
                    else { camFocusTarget = new Vector3(-0.85f, 0.55f, 0.3f); orbitYawTarget = 258f; orbitPitchTarget = 8f; orbitDistTarget = 4.2f; }
                    break;

                case HubStation.CrewLounge:
                    int pIdx = (int)ExpeditionProfile.CurrentPilot;
                    float ang = Mathf.Lerp(-68f, 68f, pIdx / 3f) * Mathf.Deg2Rad;
                    Vector3 pPos = CrewCenter + new Vector3(Mathf.Sin(ang) * 2.45f, 1.12f, -Mathf.Cos(ang) * 2.15f + 0.6f);
                    camFocusTarget = Vector3.Lerp(CrewCenter + new Vector3(0f, 1.1f, 0f), pPos, 0.65f);
                    orbitYawTarget = 180f - ang * Mathf.Rad2Deg * 0.45f;
                    orbitPitchTarget = 11f;
                    orbitDistTarget = 4.6f;
                    break;

                case HubStation.TuningWorkshop:
                    // Zoom cận cảnh đúng bộ phận 3D đang độ trên xe!
                    switch (FocusedUpgradeSlot)
                    {
                        case UpgradeSlot.Engine:
                            camFocusTarget = new Vector3(0f, 1.05f, 1.25f);
                            orbitYawTarget = 204f; orbitPitchTarget = 22f; orbitDistTarget = 4.3f;
                            break;
                        case UpgradeSlot.SuspensionTires:
                            camFocusTarget = new Vector3(-0.90f, 0.56f, 0.45f);
                            orbitYawTarget = 252f; orbitPitchTarget = 10f; orbitDistTarget = 4.1f;
                            break;
                        case UpgradeSlot.TwinTurbo:
                            camFocusTarget = new Vector3(0f, 0.85f, -1.55f);
                            orbitYawTarget = 28f; orbitPitchTarget = 16f; orbitDistTarget = 4.4f;
                            break;
                        case UpgradeSlot.ExoArmor:
                            camFocusTarget = new Vector3(0f, 0.72f, 1.55f);
                            orbitYawTarget = 162f; orbitPitchTarget = 12f; orbitDistTarget = 4.5f;
                            break;
                        default:
                            camFocusTarget = new Vector3(0f, 1.38f, -0.35f);
                            orbitYawTarget = 142f; orbitPitchTarget = 24f; orbitDistTarget = 4.8f;
                            break;
                    }
                    break;

                case HubStation.BiomeHoloTable:
                    camFocusTarget = HoloCenter + new Vector3(0f, 1.35f, 0f);
                    orbitYawTarget = 195f;
                    orbitPitchTarget = 24f;
                    orbitDistTarget = 5.4f;
                    break;
            }
        }

        public void RefreshDisplayedSelection(bool upgradedJustNow, UpgradeSlot? slotJustUpgraded = null)
        {
            EnsureBuilt();
            RigId curRig = ExpeditionProfile.CurrentRig;
            PilotId curPilot = ExpeditionProfile.CurrentPilot;
            int curLivIdx = ExpeditionProfile.Data.rigSaves[(int)curRig].liveryIndex;
            int[] levels = ExpeditionProfile.GetLevels(curRig);

            bool needRebuildCenter = centerRigHandle == null || builtCenterRig != curRig || builtCenterPilot != curPilot || builtCenterLivery != curLivIdx;
            if (needRebuildCenter)
            {
                if (centerRigHandle != null) Destroy(centerRigHandle.gameObject);
                if (standingCommanderGo != null) Destroy(standingCommanderGo);

                centerRigHandle = RigAssembler3D.AssembleRig(curRig, curPilot, ExpeditionProfile.GetLivery(curRig), levels, false);
                centerRigHandle.transform.SetParent(campRoot.transform, false);
                centerRigHandle.transform.localPosition = new Vector3(0f, 0.14f, 0f);
                centerRigHandle.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);

                // Phi công đứng cạnh cửa xe trên bệ thuỷ lực trong chế độ Tổng Quan
                standingCommanderGo = PilotModelBuilder.BuildStandingPilot(curPilot, interactiveCollider: false);
                standingCommanderGo.transform.SetParent(campRoot.transform, false);
                standingCommanderGo.transform.localPosition = new Vector3(-2.05f, 0.14f, 0.65f);
                standingCommanderGo.transform.localRotation = Quaternion.Euler(0f, 155f, 0f);
                var idle = standingCommanderGo.GetComponent<PilotIdleAnimator>();
                if (idle != null) idle.isSelectedInLounge = true;

                builtCenterRig = curRig;
                builtCenterPilot = curPilot;
                builtCenterLivery = curLivIdx;
                RebuildParkedFleet();
            }
            else if (centerRigHandle != null)
            {
                centerRigHandle.ApplyUpgradeVisuals(levels, upgradedJustNow ? slotJustUpgraded : null);
            }

            // Đồng bộ hào quang nhân vật đang chọn ở Phòng Họp
            for (int i = 0; i < loungePilots.Length; i++)
            {
                if (loungePilots[i] != null)
                    loungePilots[i].isSelectedInLounge = (i == (int)curPilot);
            }

            // Đồng bộ Sa bàn Hologram 3D theo Bản đồ đang chọn
            int bIdx = (int)ExpeditionProfile.CurrentBiome;
            for (int i = 0; i < biomeDioramas.Length; i++)
            {
                if (biomeDioramas[i] != null)
                    biomeDioramas[i].SetActive(i == bIdx);
            }

            ApplyStationCameraTargets();
        }

        void RebuildParkedFleet()
        {
            for (int i = 0; i < parkedFleet.Length; i++)
                if (parkedFleet[i] != null) Destroy(parkedFleet[i]);

            for (int i = 0; i < 5; i++)
            {
                float ang = Mathf.Lerp(-42f, 42f, i / 4f) * Mathf.Deg2Rad;
                Vector3 bayPos = new Vector3(Mathf.Sin(ang) * 11.2f, 0.02f, 8.2f + Mathf.Cos(ang) * 2.4f);
                var rigId = (RigId)i;
                var rigVis = RigAssembler3D.AssembleRig(rigId, ExpeditionProfile.CurrentPilot, ExpeditionProfile.GetLivery(rigId), ExpeditionProfile.GetLevels(rigId), false);
                rigVis.gameObject.layer = 0;
                rigVis.transform.SetParent(campRoot.transform, false);
                rigVis.transform.localPosition = bayPos;
                rigVis.transform.localRotation = Quaternion.Euler(0f, 180f - ang * Mathf.Rad2Deg, 0f);
                rigVis.transform.localScale = Vector3.one * (rigId == ExpeditionProfile.CurrentRig ? 0.88f : 0.82f);

                var box = rigVis.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.9f, 0f);
                box.size = new Vector3(2.4f, 1.8f, 4.8f);
                var tag = rigVis.gameObject.AddComponent<HangarClickableTarget>();
                tag.isPilot = false;
                tag.index = i;
                parkedFleet[i] = rigVis.gameObject;
            }
        }

        void Update()
        {
            if (campRoot == null || !campRoot.activeSelf) return;

            var cam = Camera.main;
            if (cam == null) return;

            if (standingCommanderGo != null)
                standingCommanderGo.SetActive(ActiveStation == HubStation.Overview);

            // Chuyển động bệ nâng, sa bàn Hologram và tay máy Robot
            if (liftPlatformRing != null)
                liftPlatformRing.Rotate(0f, 18f * Time.deltaTime, 0f, Space.Self);
            if (holoTurntable != null)
                holoTurntable.Rotate(0f, 28f * Time.deltaTime, 0f, Space.Self);

            bool tuningMode = (ActiveStation == HubStation.TuningWorkshop);
            if (robotArmL != null)
                robotArmL.localRotation = Quaternion.Lerp(robotArmL.localRotation, Quaternion.Euler(0f, tuningMode ? 28f + Mathf.Sin(Time.time * 2.4f) * 12f : -25f, 0f), Time.deltaTime * 4f);
            if (robotArmR != null)
                robotArmR.localRotation = Quaternion.Lerp(robotArmR.localRotation, Quaternion.Euler(0f, tuningMode ? -28f + Mathf.Cos(Time.time * 2.4f) * 12f : 25f, 0f), Time.deltaTime * 4f);

            // Cho phép giữ chuột phải kéo xoay 360 độ & lăn chuột phóng to/thu nhỏ ở MỌI trạm!
            Vector2 drag = TerraInput.MouseDragDelta(out bool dragging, out float scroll);
            if (dragging)
            {
                orbitYawTarget += drag.x * 0.32f;
                orbitPitchTarget = Mathf.Clamp(orbitPitchTarget - drag.y * 0.22f, 5f, 48f);
            }
            if (Mathf.Abs(scroll) > 0.001f)
            {
                orbitDistTarget = Mathf.Clamp(orbitDistTarget - scroll * 1.4f, 3.1f, 10.5f);
            }

            // Click chuột trái trực tiếp lên Phi công 3D hoặc Xe đỗ 3D trong Hangar!
            if (TerraInput.LeftClickDown(out Vector2 clickPos))
            {
                bool overUi = UnityEngine.EventSystems.EventSystem.current != null &&
                              UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
                if (!overUi)
                {
                    Ray ray = cam.ScreenPointToRay(clickPos);
                    if (Physics.Raycast(ray, out RaycastHit hit, 45f))
                    {
                        var tag = hit.collider.GetComponentInParent<HangarClickableTarget>();
                        if (tag != null)
                        {
                            TerraSoundSynth.Click();
                            if (tag.isPilot) OnPilotClickedIn3D?.Invoke((PilotId)tag.index);
                            else OnRigClickedIn3D?.Invoke((RigId)tag.index);
                        }
                    }
                }
            }

            camFocusCurrent = Vector3.Lerp(camFocusCurrent, camFocusTarget, Time.deltaTime * 6.5f);
            orbitYaw = Mathf.LerpAngle(orbitYaw, orbitYawTarget, Time.deltaTime * 6.5f);
            orbitPitch = Mathf.Lerp(orbitPitch, orbitPitchTarget, Time.deltaTime * 6.5f);
            orbitDist = Mathf.Lerp(orbitDist, orbitDistTarget, Time.deltaTime * 6.5f);

            Quaternion rot = Quaternion.Euler(orbitPitch, orbitYaw, 0f);
            cam.transform.position = camFocusCurrent + rot * new Vector3(0f, 0f, -orbitDist);
            cam.transform.LookAt(camFocusCurrent);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, ActiveStation == HubStation.TuningWorkshop ? 48f : 54f, Time.deltaTime * 6f);
        }

        static Transform BuildRoboticArm(Transform parent, Vector3 basePos, float dir, Material orange, Material steel, Material glow)
        {
            var pivot = new GameObject("RobotTuningArm").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = basePos;

            Deco(pivot, PrimitiveType.Cylinder, "Pedestal", new Vector3(0f, 0.35f, 0f), new Vector3(0.55f, 0.35f, 0.55f), steel);
            var boom = Deco(pivot, PrimitiveType.Cube, "LowerArm", new Vector3(dir * 0.35f, 1.25f, 0f), new Vector3(0.20f, 1.45f, 0.20f), orange);
            boom.transform.localRotation = Quaternion.Euler(0f, 0f, -dir * 24f);
            var upper = Deco(pivot, PrimitiveType.Cube, "UpperArm", new Vector3(dir * 1.05f, 1.92f, 0f), new Vector3(1.10f, 0.16f, 0.16f), steel);
            upper.transform.localRotation = Quaternion.Euler(0f, 0f, -dir * 8f);
            Deco(pivot, PrimitiveType.Sphere, "LaserScannerTip", new Vector3(dir * 1.58f, 1.82f, 0f), new Vector3(0.22f, 0.22f, 0.22f), glow);
            return pivot;
        }

        void BuildFourMiniDioramas(Transform parent)
        {
            // 0: Tuyết Lạnh — Đỉnh núi băng pha lê xanh
            var dSnow = new GameObject("Diorama_Snow"); dSnow.transform.SetParent(parent, false);
            var iceMat = TerraShaderBank.Emissive(new Color(0.55f, 0.88f, 1f), new Color(0.20f, 0.78f, 1f), 1.8f);
            var snowMat = TerraShaderBank.Solid(new Color(0.92f, 0.96f, 1f), 0.4f);
            Deco(dSnow.transform, PrimitiveType.Cylinder, "IceLakeDisc", Vector3.zero, new Vector3(3.4f, 0.05f, 3.4f), iceMat);
            Deco(dSnow.transform, PrimitiveType.Cube, "GlacierPeak1", new Vector3(-0.5f, 0.75f, 0.2f), new Vector3(0.85f, 1.5f, 0.85f), snowMat).transform.localRotation = Quaternion.Euler(12f, 35f, 8f);
            Deco(dSnow.transform, PrimitiveType.Cube, "CrystalSpire", new Vector3(0.55f, 0.62f, -0.3f), new Vector3(0.45f, 1.25f, 0.45f), iceMat).transform.localRotation = Quaternion.Euler(-10f, 20f, 14f);
            biomeDioramas[0] = dSnow;

            // 1: Rừng Mưa Nhiệt Đới — Kim tự tháp đền cổ & tán rừng xanh
            var dJungle = new GameObject("Diorama_Jungle"); dJungle.transform.SetParent(parent, false);
            var mossMat = TerraShaderBank.Solid(new Color(0.24f, 0.56f, 0.26f), 0.35f);
            var stoneMat = TerraShaderBank.Solid(new Color(0.46f, 0.48f, 0.40f), 0.3f);
            var jadeGlow = TerraShaderBank.Emissive(new Color(0.22f, 1f, 0.55f), new Color(0.22f, 1f, 0.55f), 2.5f);
            Deco(dJungle.transform, PrimitiveType.Cylinder, "JungleBase", Vector3.zero, new Vector3(3.4f, 0.05f, 3.4f), mossMat);
            Deco(dJungle.transform, PrimitiveType.Cube, "TempleStep1", new Vector3(0f, 0.22f, 0f), new Vector3(1.6f, 0.32f, 1.6f), stoneMat);
            Deco(dJungle.transform, PrimitiveType.Cube, "TempleStep2", new Vector3(0f, 0.52f, 0f), new Vector3(1.1f, 0.30f, 1.1f), stoneMat);
            Deco(dJungle.transform, PrimitiveType.Cube, "TempleShrine", new Vector3(0f, 0.82f, 0f), new Vector3(0.62f, 0.32f, 0.62f), jadeGlow);
            biomeDioramas[1] = dJungle;

            // 2: Miệng Núi Lửa — Núi lửa phun dung nham rực cháy ở tâm
            var dVolcano = new GameObject("Diorama_Volcano"); dVolcano.transform.SetParent(parent, false);
            var basaltMat = TerraShaderBank.Solid(new Color(0.16f, 0.14f, 0.15f), 0.25f);
            var lavaGlow = TerraShaderBank.Emissive(new Color(1f, 0.32f, 0.04f), new Color(1f, 0.36f, 0.05f), 3.4f);
            Deco(dVolcano.transform, PrimitiveType.Cylinder, "BasaltRim", Vector3.zero, new Vector3(3.4f, 0.05f, 3.4f), basaltMat);
            Deco(dVolcano.transform, PrimitiveType.Cylinder, "CraterOuter", new Vector3(0f, 0.48f, 0f), new Vector3(2.2f, 0.48f, 2.2f), basaltMat);
            Deco(dVolcano.transform, PrimitiveType.Cylinder, "MoltenCaldera", new Vector3(0f, 0.97f, 0f), new Vector3(1.35f, 0.04f, 1.35f), lavaGlow);
            Deco(dVolcano.transform, PrimitiveType.Sphere, "LavaPlume", new Vector3(0f, 1.28f, 0f), new Vector3(0.45f, 0.65f, 0.45f), lavaGlow);
            biomeDioramas[2] = dVolcano;

            // 3: Sa Mạc — Đồi cát vàng, cột đá Obelisk & ốc đảo xanh
            var dDesert = new GameObject("Diorama_Desert"); dDesert.transform.SetParent(parent, false);
            var sandMat = TerraShaderBank.Solid(new Color(0.92f, 0.74f, 0.38f), 0.3f);
            var oasisMat = TerraShaderBank.Emissive(new Color(0.12f, 0.82f, 0.80f), new Color(0.12f, 0.82f, 0.80f), 1.6f);
            Deco(dDesert.transform, PrimitiveType.Cylinder, "SandDisc", Vector3.zero, new Vector3(3.4f, 0.05f, 3.4f), sandMat);
            Deco(dDesert.transform, PrimitiveType.Sphere, "DuneWave", new Vector3(-0.55f, 0.22f, 0.25f), new Vector3(1.6f, 0.55f, 1.2f), sandMat);
            Deco(dDesert.transform, PrimitiveType.Cube, "ObeliskL", new Vector3(0.55f, 0.68f, 0.45f), new Vector3(0.28f, 1.35f, 0.28f), sandMat);
            Deco(dDesert.transform, PrimitiveType.Cube, "ObeliskR", new Vector3(0.55f, 0.68f, -0.45f), new Vector3(0.28f, 1.35f, 0.28f), sandMat);
            Deco(dDesert.transform, PrimitiveType.Cylinder, "OasisPool", new Vector3(-0.15f, 0.07f, -0.65f), new Vector3(0.95f, 0.02f, 0.95f), oasisMat);
            biomeDioramas[3] = dDesert;
        }

        static GameObject Deco(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = 2;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Destroy(col);
                else DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        static void AddSpotLight(Transform parent, Vector3 pos, Vector3 euler, Color color, float intensity, float range, float angle)
        {
            var go = new GameObject("HangarSpot");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = angle;
            l.shadows = LightShadows.None;
        }
    }
}
