using System.Collections.Generic;
using UnityEngine;

namespace TerraRush
{
    /// <summary>
    /// Giữ tham chiếu các cụm chi tiết 3D trên xe để:
    /// 1) Xoay bánh xe, đánh lái trục trước, nhún thân xe và nghiêng đầu phi công trong khoang lái.
    /// 2) Bật/tắt & phóng to phụ tùng độ xe 3D theo thời gian thực ngay khi nâng cấp từ Lv.1 -> Lv.5!
    /// </summary>
    public class RigVisualHandle : MonoBehaviour
    {
        public RigId rigId;
        public Transform chassisBody;
        public Transform pilotHead;
        public readonly List<Transform> steerPivots = new List<Transform>();
        public readonly List<Transform> spinWheels = new List<Transform>();
        public readonly List<Transform> wheelScaleTargets = new List<Transform>();
        public readonly List<Transform> coilSprings = new List<Transform>();
        public readonly List<Transform> beadlockRings = new List<Transform>();
        public readonly List<Transform> turboFlames = new List<Transform>();
        public Transform skillShieldSphere;

        // Các bậc phụ tùng 3D mở khóa theo cấp độ nâng cấp
        public GameObject[] engineTierVisuals = new GameObject[4];
        public GameObject[] turboTierVisuals = new GameObject[4];
        public GameObject[] armorTierVisuals = new GameObject[4];
        public GameObject[] techTierVisuals = new GameObject[4];

        float popAnimTimer;
        Transform popTarget;

        public void ApplyUpgradeVisuals(int[] levels, UpgradeSlot? highlightPopSlot = null)
        {
            int lvEng = SafeLv(levels, 0);
            int lvSus = SafeLv(levels, 1);
            int lvTrb = SafeLv(levels, 2);
            int lvArm = SafeLv(levels, 3);
            int lvTec = SafeLv(levels, 4);

            for (int i = 0; i < 4; i++)
            {
                if (engineTierVisuals[i] != null) engineTierVisuals[i].SetActive(lvEng >= i + 2);
                if (turboTierVisuals[i] != null) turboTierVisuals[i].SetActive(lvTrb >= i + 2);
                if (armorTierVisuals[i] != null) armorTierVisuals[i].SetActive(lvArm >= i + 2);
                if (techTierVisuals[i] != null) techTierVisuals[i].SetActive(lvTec >= i + 2);
            }

            // Nâng cấp Lốp & Hệ treo: Mở rộng bề ngang lốp, hiện lò xo phuộc vàng & mâm khóa Beadlock phát sáng
            float tireWidthMul = 1f + (lvSus - 1) * 0.09f;
            float tireRadiusMul = 1f + (lvSus - 1) * 0.03f;
            foreach (var w in wheelScaleTargets)
            {
                if (w != null)
                    w.localScale = new Vector3(tireWidthMul, tireRadiusMul, tireRadiusMul);
            }
            foreach (var sp in coilSprings)
                if (sp != null) sp.gameObject.SetActive(lvSus >= 2);
            foreach (var br in beadlockRings)
                if (br != null) br.gameObject.SetActive(lvSus >= 4);

            if (highlightPopSlot.HasValue)
            {
                popAnimTimer = 0.32f;
                popTarget = chassisBody;
            }
        }

        int SafeLv(int[] lvs, int idx) => (lvs != null && idx < lvs.Length) ? Mathf.Clamp(lvs[idx], 1, 5) : 1;

        void Update()
        {
            if (popAnimTimer > 0f && popTarget != null)
            {
                popAnimTimer -= Time.deltaTime;
                float u = 1f - Mathf.Clamp01(popAnimTimer / 0.32f);
                float bump = 1f + Mathf.Sin(u * Mathf.PI) * 0.065f;
                popTarget.localScale = Vector3.one * bump;
                if (popAnimTimer <= 0f) popTarget.localScale = Vector3.one;
            }
        }

        public void AnimateDriving(float wheelDegDelta, float steerAngleDeg, float bodyPitchDeg, float bodyRollDeg, bool flameOn, float flameScale, bool skillActive)
        {
            foreach (var sp in steerPivots)
                if (sp != null) sp.localRotation = Quaternion.Euler(0f, steerAngleDeg, 0f);

            foreach (var sw in spinWheels)
                if (sw != null) sw.Rotate(wheelDegDelta, 0f, 0f, Space.Self);

            if (chassisBody != null)
                chassisBody.localRotation = Quaternion.Lerp(chassisBody.localRotation, Quaternion.Euler(bodyPitchDeg, 0f, bodyRollDeg), Time.deltaTime * 10f);

            if (pilotHead != null)
                pilotHead.localRotation = Quaternion.Lerp(pilotHead.localRotation, Quaternion.Euler(0f, steerAngleDeg * 0.65f, -steerAngleDeg * 0.25f), Time.deltaTime * 8f);

            foreach (var fl in turboFlames)
            {
                if (fl == null) continue;
                fl.gameObject.SetActive(flameOn);
                if (flameOn)
                {
                    float flicker = flameScale * (0.85f + Mathf.PerlinNoise(Time.time * 28f, fl.GetInstanceID()) * 0.35f);
                    fl.localScale = new Vector3(0.22f * flicker, 0.22f * flicker, 0.95f * flicker);
                }
            }

            if (skillShieldSphere != null)
            {
                skillShieldSphere.gameObject.SetActive(skillActive);
                if (skillActive)
                    skillShieldSphere.Rotate(24f * Time.deltaTime, 95f * Time.deltaTime, 0f, Space.Self);
            }
        }
    }

    public static class RigAssembler3D
    {
        public static RigVisualHandle AssembleRig(RigId rigId, PilotId pilotId, LiveryPreset livery, int[] upgradeLevels, bool withSpotlights)
        {
            var root = new GameObject("Rig_" + rigId);
            root.layer = 2;
            var handle = root.AddComponent<RigVisualHandle>();
            handle.rigId = rigId;

            var chassis = new GameObject("ChassisBody").transform;
            chassis.SetParent(root.transform, false);
            handle.chassisBody = chassis;

            var matHull = TerraShaderBank.CarPaint(livery.hull);
            var matTrim = TerraShaderBank.CarPaint(livery.trim);
            var matMetal = TerraShaderBank.Metal(new Color(0.22f, 0.25f, 0.29f), 0.72f);
            var matChrome = TerraShaderBank.Metal(new Color(0.82f, 0.86f, 0.92f), 0.88f);
            var matGlass = TerraShaderBank.Translucent(new Color(0.10f, 0.20f, 0.30f, 0.62f), 0.92f);
            var matGlow = TerraShaderBank.Emissive(livery.glow, livery.glow, 2.8f);
            var matHeadlight = TerraShaderBank.Emissive(Color.white, new Color(1f, 0.96f, 0.84f), 3.2f);
            var matTail = TerraShaderBank.Emissive(new Color(1f, 0.15f, 0.12f), new Color(1f, 0.16f, 0.08f), 2.8f);

            // Bóng đổ mềm dưới gầm xe
            var shadowDisc = Prim(root.transform, PrimitiveType.Cylinder, "UnderShadow", new Vector3(0f, 0.03f, 0f), new Vector3(2.35f, 0.01f, 4.75f),
                TerraShaderBank.Translucent(new Color(0f, 0f, 0f, 0.46f), 0.1f));
            shadowDisc.transform.localRotation = Quaternion.identity;

            Vector3 seatPos = new Vector3(0f, 0.72f, 0.05f);

            switch (rigId)
            {
                case RigId.ArcticCrawler6x6:
                    seatPos = BuildArctic6x6(root.transform, chassis, handle, matHull, matTrim, matMetal, matGlass, matGlow);
                    break;
                case RigId.TrophyRaider:
                    seatPos = BuildBajaTrophyRaider(root.transform, chassis, handle, matHull, matTrim, matMetal, matGlass, matGlow);
                    break;
                case RigId.MagmaInterceptor:
                    seatPos = BuildMagmaInterceptor(root.transform, chassis, handle, matHull, matTrim, matMetal, matGlass, matGlow);
                    break;
                case RigId.DuneKamaz:
                    seatPos = BuildDakarRaidTruck(root.transform, chassis, handle, matHull, matTrim, matMetal, matGlass, matGlow);
                    break;
                default:
                    seatPos = BuildAeroSkimmer(root.transform, chassis, handle, matHull, matTrim, matMetal, matGlass, matGlow);
                    break;
            }

            // Đặt phi công 3D ngồi trực tiếp trong khoang lái!
            var seatAnchor = new GameObject("CockpitSeat").transform;
            seatAnchor.SetParent(chassis, false);
            seatAnchor.localPosition = seatPos;
            handle.pilotHead = PilotModelBuilder.BuildCockpitPilot(seatAnchor, pilotId);

            // Cụm đèn pha trước & đèn hậu phát sáng
            Prim(chassis, PrimitiveType.Cube, "HeadLampL", new Vector3(-0.68f, 0.76f, 2.22f), new Vector3(0.32f, 0.12f, 0.08f), matHeadlight);
            Prim(chassis, PrimitiveType.Cube, "HeadLampR", new Vector3(0.68f, 0.76f, 2.22f), new Vector3(0.32f, 0.12f, 0.08f), matHeadlight);
            Prim(chassis, PrimitiveType.Cube, "TailBarL", new Vector3(-0.66f, 0.80f, -2.22f), new Vector3(0.36f, 0.10f, 0.08f), matTail);
            Prim(chassis, PrimitiveType.Cube, "TailBarR", new Vector3(0.66f, 0.80f, -2.22f), new Vector3(0.36f, 0.10f, 0.08f), matTail);

            if (withSpotlights)
            {
                foreach (float sx in new[] { -0.62f, 0.62f })
                {
                    var lg = new GameObject("SpotBeam");
                    lg.transform.SetParent(chassis, false);
                    lg.transform.localPosition = new Vector3(sx, 0.82f, 2.26f);
                    lg.transform.localRotation = Quaternion.Euler(7f, 0f, 0f);
                    var light = lg.AddComponent<Light>();
                    light.type = LightType.Spot;
                    light.range = 46f;
                    light.spotAngle = 58f;
                    light.intensity = 5.5f;
                    light.color = new Color(1f, 0.96f, 0.88f);
                    light.shadows = LightShadows.None;
                }
            }

            // Lắp đặt toàn bộ 5 nhóm phụ tùng nâng cấp 3D (Lv.2 -> Lv.5)
            BuildModularUpgradeParts(chassis, handle, matTrim, matMetal, matChrome, matGlow);

            // Vòng khiên năng lượng khi bật Kỹ năng Nhân vật [Q]
            var pilotInfo = TerraCatalog.Pilots[(int)pilotId];
            var shieldMat = TerraShaderBank.Translucent(new Color(pilotInfo.visorGlow.r, pilotInfo.visorGlow.g, pilotInfo.visorGlow.b, 0.24f), 0.95f);
            var shieldGo = Prim(chassis, PrimitiveType.Sphere, "SkillEnergyField", new Vector3(0f, 0.95f, 0f), new Vector3(2.85f, 1.95f, 5.25f), shieldMat);
            shieldGo.SetActive(false);
            handle.skillShieldSphere = shieldGo.transform;

            handle.ApplyUpgradeVisuals(upgradeLevels);
            return handle;
        }

        // 1. CHIẾN XA BẮC CỰC 6 BÁNH (ARCTIC CRAWLER 6X6)
        static Vector3 BuildArctic6x6(Transform root, Transform chassis, RigVisualHandle h,
            Material hull, Material trim, Material metal, Material glass, Material glow)
        {
            Prim(chassis, PrimitiveType.Cube, "MainFrame", new Vector3(0f, 0.62f, 0f), new Vector3(1.94f, 0.44f, 4.55f), hull);
            Prim(chassis, PrimitiveType.Cube, "FrontHood", new Vector3(0f, 0.88f, 1.42f), new Vector3(1.82f, 0.32f, 1.55f), hull);
            Prim(chassis, PrimitiveType.Cube, "ArcticCab", new Vector3(0f, 1.18f, 0.10f), new Vector3(1.76f, 0.56f, 1.55f), hull);
            // Kính chắn gió mở khoang nửa trên để nhìn rõ phi công
            var wind = Prim(chassis, PrimitiveType.Cube, "Windshield", new Vector3(0f, 1.24f, 0.86f), new Vector3(1.66f, 0.42f, 0.08f), glass);
            wind.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            // Thùng hậu cần Bắc Cực + 2 ống thở đứng
            Prim(chassis, PrimitiveType.Cube, "RearCargoBed", new Vector3(0f, 0.96f, -1.42f), new Vector3(1.88f, 0.36f, 1.52f), trim);
            Prim(chassis, PrimitiveType.Cylinder, "SnorkelL", new Vector3(-0.92f, 1.28f, 0.72f), new Vector3(0.09f, 0.48f, 0.09f), metal);
            Prim(chassis, PrimitiveType.Cylinder, "SnorkelR", new Vector3(0.92f, 1.28f, 0.72f), new Vector3(0.09f, 0.48f, 0.09f), metal);
            Prim(chassis, PrimitiveType.Cube, "SideGlowL", new Vector3(-0.99f, 0.64f, 0f), new Vector3(0.04f, 0.08f, 3.6f), glow);
            Prim(chassis, PrimitiveType.Cube, "SideGlowR", new Vector3(0.99f, 0.64f, 0f), new Vector3(0.04f, 0.08f, 3.6f), glow);

            // 6 Bánh xe địa hình cỡ lớn! (2 bánh lái trước, 4 bánh chủ động sau)
            AddWheelAssembly(root, h, new Vector3(-1.04f, 0.46f, 1.52f), 0.46f, 0.36f, true, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(1.04f, 0.46f, 1.52f), 0.46f, 0.36f, true, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(-1.04f, 0.46f, -0.32f), 0.46f, 0.36f, false, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(1.04f, 0.46f, -0.32f), 0.46f, 0.36f, false, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(-1.04f, 0.46f, -1.52f), 0.46f, 0.36f, false, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(1.04f, 0.46f, -1.52f), 0.46f, 0.36f, false, trim, metal, glow);
            return new Vector3(0f, 0.86f, 0.14f);
        }

        // 2. NỌC ĐỘC BAJA (JUNGLE OPEN ROLL-CAGE TROPHY BUGGY)
        static Vector3 BuildBajaTrophyRaider(Transform root, Transform chassis, RigVisualHandle h,
            Material hull, Material trim, Material metal, Material glass, Material glow)
        {
            Prim(chassis, PrimitiveType.Cube, "BuggyTub", new Vector3(0f, 0.56f, 0.05f), new Vector3(1.62f, 0.34f, 4.10f), hull);
            var nose = Prim(chassis, PrimitiveType.Cube, "BuggyNose", new Vector3(0f, 0.74f, 1.48f), new Vector3(1.36f, 0.24f, 1.40f), hull);
            nose.transform.localRotation = Quaternion.Euler(9f, 0f, 0f);

            // Khung lồng ống thép lộ thiên sơn màu Trim nổi bật (nhìn xuyên thẳng thấy phi công ngồi lái!)
            foreach (float sx in new[] { -0.72f, 0.72f })
            {
                var aPillar = Prim(chassis, PrimitiveType.Cylinder, "APillar", new Vector3(sx, 1.08f, 0.65f), new Vector3(0.07f, 0.48f, 0.07f), trim);
                aPillar.transform.localRotation = Quaternion.Euler(-34f, 0f, 0f);
                var bPillar = Prim(chassis, PrimitiveType.Cylinder, "BPillar", new Vector3(sx, 1.14f, -0.42f), new Vector3(0.07f, 0.44f, 0.07f), trim);
                var rearBar = Prim(chassis, PrimitiveType.Cylinder, "RearBrace", new Vector3(sx, 1.02f, -1.25f), new Vector3(0.07f, 0.56f, 0.07f), trim);
                rearBar.transform.localRotation = Quaternion.Euler(42f, 0f, 0f);
                Prim(chassis, PrimitiveType.Cylinder, "RoofRail", new Vector3(sx, 1.46f, 0.08f), new Vector3(0.065f, 0.52f, 0.065f), trim).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }
            Prim(chassis, PrimitiveType.Cube, "SunVisorRoof", new Vector3(0f, 1.49f, 0.12f), new Vector3(1.42f, 0.05f, 0.92f), hull);

            // Bánh xe dự phòng gắn nghiêng hầm hố sau đuôi
            var spare = Prim(chassis, PrimitiveType.Cylinder, "SpareWheelRear", new Vector3(0f, 0.96f, -1.68f), new Vector3(0.84f, 0.18f, 0.84f), TerraShaderBank.Rubber());
            spare.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
            Prim(spare.transform, PrimitiveType.Cylinder, "SpareHub", Vector3.zero, new Vector3(0.55f, 1.06f, 0.55f), trim);

            AddWheelAssembly(root, h, new Vector3(-1.08f, 0.48f, 1.45f), 0.48f, 0.38f, true, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(1.08f, 0.48f, 1.45f), 0.48f, 0.38f, true, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(-1.12f, 0.50f, -1.38f), 0.50f, 0.42f, false, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(1.12f, 0.50f, -1.38f), 0.50f, 0.42f, false, trim, metal, glow);
            return new Vector3(0f, 0.68f, 0.08f);
        }

        // 3. HỎA LONG X-9 (MAGMA ARMORED INTERCEPTOR)
        static Vector3 BuildMagmaInterceptor(Transform root, Transform chassis, RigVisualHandle h,
            Material hull, Material trim, Material metal, Material glass, Material glow)
        {
            Prim(chassis, PrimitiveType.Cube, "StealthHull", new Vector3(0f, 0.54f, 0f), new Vector3(2.02f, 0.36f, 4.52f), hull);
            var wedge = Prim(chassis, PrimitiveType.Cube, "MagmaWedge", new Vector3(0f, 0.68f, 1.46f), new Vector3(1.88f, 0.26f, 1.62f), hull);
            wedge.transform.localRotation = Quaternion.Euler(11f, 0f, 0f);
            Prim(chassis, PrimitiveType.Cube, "SidePodL", new Vector3(-0.96f, 0.68f, -0.15f), new Vector3(0.32f, 0.34f, 2.85f), trim);
            Prim(chassis, PrimitiveType.Cube, "SidePodR", new Vector3(0.96f, 0.68f, -0.15f), new Vector3(0.32f, 0.34f, 2.85f), trim);
            Prim(chassis, PrimitiveType.Cube, "CoreVentGlowL", new Vector3(-1.13f, 0.68f, -0.15f), new Vector3(0.04f, 0.14f, 2.10f), glow);
            Prim(chassis, PrimitiveType.Cube, "CoreVentGlowR", new Vector3(1.13f, 0.68f, -0.15f), new Vector3(0.04f, 0.14f, 2.10f), glow);
            Prim(chassis, PrimitiveType.Cube, "CanopyFrame", new Vector3(0f, 1.02f, -0.05f), new Vector3(1.36f, 0.42f, 1.68f), glass);
            var fin = Prim(chassis, PrimitiveType.Cube, "DorsalThermalFin", new Vector3(0f, 1.18f, -1.35f), new Vector3(0.08f, 0.44f, 1.25f), trim);
            fin.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);

            AddWheelAssembly(root, h, new Vector3(-1.05f, 0.44f, 1.44f), 0.44f, 0.38f, true, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(1.05f, 0.44f, 1.44f), 0.44f, 0.38f, true, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(-1.08f, 0.47f, -1.42f), 0.47f, 0.44f, false, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(1.08f, 0.47f, -1.42f), 0.47f, 0.44f, false, trim, metal, glow);
            return new Vector3(0f, 0.66f, 0.04f);
        }

        // 4. CƠN LỐC SA MẠC (DAKAR RALLY RAID CAB-OVER TRUCK)
        static Vector3 BuildDakarRaidTruck(Transform root, Transform chassis, RigVisualHandle h,
            Material hull, Material trim, Material metal, Material glass, Material glow)
        {
            Prim(chassis, PrimitiveType.Cube, "TruckChassis", new Vector3(0f, 0.66f, 0f), new Vector3(2.04f, 0.38f, 4.62f), metal);
            // Cabin đầu bằng kiểu Kamaz Dakar
            Prim(chassis, PrimitiveType.Cube, "CabOverBox", new Vector3(0f, 1.28f, 1.32f), new Vector3(1.96f, 0.92f, 1.52f), hull);
            Prim(chassis, PrimitiveType.Cube, "CabWindshield", new Vector3(0f, 1.42f, 2.09f), new Vector3(1.78f, 0.46f, 0.06f), glass);
            Prim(chassis, PrimitiveType.Cube, "GrilleTrim", new Vector3(0f, 0.96f, 2.10f), new Vector3(1.68f, 0.32f, 0.08f), trim);
            // Thùng vát chéo khí động học Rally Raid phía sau
            var raidBack = Prim(chassis, PrimitiveType.Cube, "RaidCanopy", new Vector3(0f, 1.18f, -0.78f), new Vector3(1.94f, 0.82f, 2.68f), hull);
            raidBack.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
            Prim(chassis, PrimitiveType.Cube, "RaidStripeL", new Vector3(-0.99f, 1.20f, -0.65f), new Vector3(0.05f, 0.28f, 2.40f), trim);
            Prim(chassis, PrimitiveType.Cube, "RaidStripeR", new Vector3(0.99f, 1.20f, -0.65f), new Vector3(0.05f, 0.28f, 2.40f), trim);
            Prim(chassis, PrimitiveType.Cube, "RoofAirScoop", new Vector3(0f, 1.80f, 1.15f), new Vector3(0.96f, 0.18f, 0.75f), trim);

            AddWheelAssembly(root, h, new Vector3(-1.08f, 0.54f, 1.40f), 0.54f, 0.44f, true, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(1.08f, 0.54f, 1.40f), 0.54f, 0.44f, true, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(-1.08f, 0.54f, -1.36f), 0.54f, 0.44f, false, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(1.08f, 0.54f, -1.36f), 0.54f, 0.44f, false, trim, metal, glow);
            return new Vector3(0f, 1.06f, 1.38f);
        }

        // 5. PHƯỢNG HOÀNG TỪ TRƯỜNG (QUAD-POD AERO SKIMMER)
        static Vector3 BuildAeroSkimmer(Transform root, Transform chassis, RigVisualHandle h,
            Material hull, Material trim, Material metal, Material glass, Material glow)
        {
            // Thân chính thuôn nhọn như chiến cơ mặt đất + 4 cánh tay đòn vươn ra 4 cụm pod bánh từ trường
            Prim(chassis, PrimitiveType.Cube, "FuselageCore", new Vector3(0f, 0.62f, 0.05f), new Vector3(1.22f, 0.38f, 4.55f), hull);
            var beak = Prim(chassis, PrimitiveType.Cube, "AeroNose", new Vector3(0f, 0.60f, 1.85f), new Vector3(0.92f, 0.24f, 1.20f), trim);
            beak.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            Prim(chassis, PrimitiveType.Cube, "CockpitBubble", new Vector3(0f, 0.94f, 0.12f), new Vector3(1.08f, 0.38f, 1.75f), glass);

            foreach (float sx in new[] { -1f, 1f })
            {
                var frontArm = Prim(chassis, PrimitiveType.Cube, "FrontOutrigger", new Vector3(sx * 0.72f, 0.58f, 1.32f), new Vector3(0.82f, 0.12f, 0.34f), metal);
                frontArm.transform.localRotation = Quaternion.Euler(0f, sx * -16f, 0f);
                var rearArm = Prim(chassis, PrimitiveType.Cube, "RearOutrigger", new Vector3(sx * 0.74f, 0.58f, -1.28f), new Vector3(0.86f, 0.12f, 0.38f), metal);
                rearArm.transform.localRotation = Quaternion.Euler(0f, sx * 16f, 0f);
                Prim(chassis, PrimitiveType.Cylinder, "MagPodGlow", new Vector3(sx * 0.64f, 0.64f, 0f), new Vector3(0.14f, 0.95f, 0.14f), glow).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            AddWheelAssembly(root, h, new Vector3(-1.12f, 0.44f, 1.48f), 0.44f, 0.34f, true, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(1.12f, 0.44f, 1.48f), 0.44f, 0.34f, true, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(-1.14f, 0.46f, -1.42f), 0.46f, 0.38f, false, trim, metal, glow);
            AddWheelAssembly(root, h, new Vector3(1.14f, 0.46f, -1.42f), 0.46f, 0.38f, false, trim, metal, glow);
            return new Vector3(0f, 0.68f, 0.10f);
        }

        static void AddWheelAssembly(Transform root, RigVisualHandle h, Vector3 pos, float radius, float width, bool steerable,
            Material trimMat, Material metalMat, Material glowMat)
        {
            var mount = new GameObject("WheelMount").transform;
            mount.SetParent(root, false);
            mount.localPosition = pos;

            // Phuộc lò xo hành trình dài (mở khóa rõ nét khi nâng cấp Lốp & Treo >= Lv.2)
            float sideDir = Mathf.Sign(pos.x);
            var spring = Prim(mount, PrimitiveType.Cylinder, "CoiloverSpring",
                new Vector3(-sideDir * 0.18f, 0.28f, 0f), new Vector3(0.11f, 0.24f, 0.11f),
                TerraShaderBank.Solid(new Color(0.98f, 0.78f, 0.12f), 0.7f, 0.4f));
            spring.transform.localRotation = Quaternion.Euler(0f, 0f, sideDir * 16f);
            h.coilSprings.Add(spring.transform);

            Transform pivot = mount;
            if (steerable)
            {
                pivot = new GameObject("SteerPivot").transform;
                pivot.SetParent(mount, false);
                h.steerPivots.Add(pivot);
            }

            var scaleNode = new GameObject("WheelScale").transform;
            scaleNode.SetParent(pivot, false);
            h.wheelScaleTargets.Add(scaleNode);

            var spinNode = new GameObject("WheelSpin").transform;
            spinNode.SetParent(scaleNode, false);
            h.spinWheels.Add(spinNode);

            // Lốp cao su gai + Mâm hợp kim + Chấu sao + Vòng khóa Beadlock phát sáng (Lv.4+)
            var tire = Prim(spinNode, PrimitiveType.Cylinder, "TireRubber", Vector3.zero, new Vector3(radius * 2f, width * 0.5f, radius * 2f), TerraShaderBank.Rubber());
            tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var rim = Prim(spinNode, PrimitiveType.Cylinder, "AlloyRim", Vector3.zero, new Vector3(radius * 1.18f, width * 0.53f, radius * 1.18f), metalMat);
            rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var spoke1 = Prim(spinNode, PrimitiveType.Cube, "SpokeA", Vector3.zero, new Vector3(width * 1.08f, radius * 1.05f, 0.08f), trimMat);
            var spoke2 = Prim(spinNode, PrimitiveType.Cube, "SpokeB", Vector3.zero, new Vector3(width * 1.08f, 0.08f, radius * 1.05f), trimMat);

            var beadlock = Prim(spinNode, PrimitiveType.Cylinder, "BeadlockGlow", new Vector3(sideDir * width * 0.48f, 0f, 0f),
                new Vector3(radius * 1.32f, 0.025f, radius * 1.32f), glowMat);
            beadlock.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            h.beadlockRings.Add(beadlock.transform);
        }

        // =================== CÁC CỤM PHỤ TÙNG ĐỘ XE 3D TRỰC QUAN (LV.2 -> LV.5) ===================
        static void BuildModularUpgradeParts(Transform chassis, RigVisualHandle h,
            Material trim, Material metal, Material chrome, Material glow)
        {
            // 1. ĐỘNG CƠ (Nắp capo trước): Lv2 Hốc hút khí -> Lv3 Siêu nạp Supercharger -> Lv4 Ống Intercooler đôi -> Lv5 Lõi phản ứng Plasma
            var eng2 = new GameObject("Mod_Engine_Lv2"); eng2.transform.SetParent(chassis, false);
            Prim(eng2.transform, PrimitiveType.Cube, "HoodScoop", new Vector3(0f, 1.04f, 1.48f), new Vector3(0.62f, 0.16f, 0.68f), trim);
            h.engineTierVisuals[0] = eng2;

            var eng3 = new GameObject("Mod_Engine_Lv3"); eng3.transform.SetParent(chassis, false);
            Prim(eng3.transform, PrimitiveType.Cube, "SuperchargerBlower", new Vector3(0f, 1.16f, 1.44f), new Vector3(0.48f, 0.20f, 0.52f), chrome);
            Prim(eng3.transform, PrimitiveType.Cylinder, "IntakeValveL", new Vector3(-0.14f, 1.24f, 1.72f), new Vector3(0.14f, 0.08f, 0.14f), glow).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(eng3.transform, PrimitiveType.Cylinder, "IntakeValveR", new Vector3(0.14f, 1.24f, 1.72f), new Vector3(0.14f, 0.08f, 0.14f), glow).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            h.engineTierVisuals[1] = eng3;

            var eng4 = new GameObject("Mod_Engine_Lv4"); eng4.transform.SetParent(chassis, false);
            Prim(eng4.transform, PrimitiveType.Cylinder, "ManifoldPipeL", new Vector3(-0.46f, 1.02f, 1.42f), new Vector3(0.09f, 0.45f, 0.09f), chrome).transform.localRotation = Quaternion.Euler(82f, 0f, 0f);
            Prim(eng4.transform, PrimitiveType.Cylinder, "ManifoldPipeR", new Vector3(0.46f, 1.02f, 1.42f), new Vector3(0.09f, 0.45f, 0.09f), chrome).transform.localRotation = Quaternion.Euler(82f, 0f, 0f);
            h.engineTierVisuals[2] = eng4;

            var eng5 = new GameObject("Mod_Engine_Lv5"); eng5.transform.SetParent(chassis, false);
            Prim(eng5.transform, PrimitiveType.Sphere, "PlasmaCoreReactor", new Vector3(0f, 1.28f, 1.32f), new Vector3(0.34f, 0.24f, 0.34f), glow);
            h.engineTierVisuals[3] = eng5;

            // 2. PHẢN LỰC TURBO KÉP (Đuôi xe): Họng lửa mặc định + Lv2 Bình N2O -> Lv3 Ống xả kép -> Lv4 Họng đẩy Jet -> Lv5 Động cơ Siêu thanh 4 nòng
            foreach (float tx in new[] { -0.44f, 0.44f })
            {
                var nozzle = Prim(chassis, PrimitiveType.Cylinder, "BaseExhaust", new Vector3(tx, 0.56f, -2.26f), new Vector3(0.15f, 0.14f, 0.15f), metal);
                nozzle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var flame = Prim(chassis, PrimitiveType.Sphere, "TurboFlame", new Vector3(tx, 0.56f, -2.65f), new Vector3(0.22f, 0.22f, 0.90f),
                    TerraShaderBank.Emissive(new Color(0.20f, 0.85f, 1f), new Color(0.22f, 0.88f, 1f), 4.0f));
                flame.SetActive(false);
                h.turboFlames.Add(flame.transform);
            }

            var trb2 = new GameObject("Mod_Turbo_Lv2"); trb2.transform.SetParent(chassis, false);
            Prim(trb2.transform, PrimitiveType.Cylinder, "NitroBottleL", new Vector3(-0.62f, 1.02f, -1.52f), new Vector3(0.16f, 0.34f, 0.16f), glow).transform.localRotation = Quaternion.Euler(72f, 0f, 0f);
            Prim(trb2.transform, PrimitiveType.Cylinder, "NitroBottleR", new Vector3(0.62f, 1.02f, -1.52f), new Vector3(0.16f, 0.34f, 0.16f), glow).transform.localRotation = Quaternion.Euler(72f, 0f, 0f);
            h.turboTierVisuals[0] = trb2;

            var trb3 = new GameObject("Mod_Turbo_Lv3"); trb3.transform.SetParent(chassis, false);
            Prim(trb3.transform, PrimitiveType.Cylinder, "TwinJetHousingL", new Vector3(-0.44f, 0.62f, -2.28f), new Vector3(0.26f, 0.22f, 0.26f), chrome).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(trb3.transform, PrimitiveType.Cylinder, "TwinJetHousingR", new Vector3(0.44f, 0.62f, -2.28f), new Vector3(0.26f, 0.22f, 0.26f), chrome).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            h.turboTierVisuals[1] = trb3;

            var trb4 = new GameObject("Mod_Turbo_Lv4"); trb4.transform.SetParent(chassis, false);
            Prim(trb4.transform, PrimitiveType.Cylinder, "UpperThrusterL", new Vector3(-0.56f, 0.92f, -2.22f), new Vector3(0.24f, 0.24f, 0.24f), metal).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(trb4.transform, PrimitiveType.Cylinder, "UpperThrusterR", new Vector3(0.56f, 0.92f, -2.22f), new Vector3(0.24f, 0.24f, 0.24f), metal).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            h.turboTierVisuals[2] = trb4;

            var trb5 = new GameObject("Mod_Turbo_Lv5"); trb5.transform.SetParent(chassis, false);
            Prim(trb5.transform, PrimitiveType.Cylinder, "HyperRingL", new Vector3(-0.56f, 0.92f, -2.44f), new Vector3(0.28f, 0.04f, 0.28f), glow).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(trb5.transform, PrimitiveType.Cylinder, "HyperRingR", new Vector3(0.56f, 0.92f, -2.44f), new Vector3(0.28f, 0.04f, 0.28f), glow).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var extraFlameL = Prim(trb5.transform, PrimitiveType.Sphere, "HyperFlameL", new Vector3(-0.56f, 0.92f, -2.85f), new Vector3(0.22f, 0.22f, 0.95f), glow);
            var extraFlameR = Prim(trb5.transform, PrimitiveType.Sphere, "HyperFlameR", new Vector3(0.56f, 0.92f, -2.85f), new Vector3(0.22f, 0.22f, 0.95f), glow);
            extraFlameL.SetActive(false); extraFlameR.SetActive(false);
            h.turboFlames.Add(extraFlameL.transform);
            h.turboFlames.Add(extraFlameR.transform);
            h.turboTierVisuals[3] = trb5;

            // 3. GIÁP KHUNG GẦM & CẢN PHÁ: Lv2 Cản ủi thép trước -> Lv3 Thanh gác đá 2 bên -> Lv4 Lưỡi cày chữ V -> Lv5 Giáp sườn phát sáng
            var arm2 = new GameObject("Mod_Armor_Lv2"); arm2.transform.SetParent(chassis, false);
            Prim(arm2.transform, PrimitiveType.Cube, "BullBarMain", new Vector3(0f, 0.56f, 2.38f), new Vector3(1.88f, 0.14f, 0.14f), metal);
            Prim(arm2.transform, PrimitiveType.Cube, "BullGuardTop", new Vector3(0f, 0.78f, 2.35f), new Vector3(1.32f, 0.10f, 0.10f), trim);
            h.armorTierVisuals[0] = arm2;

            var arm3 = new GameObject("Mod_Armor_Lv3"); arm3.transform.SetParent(chassis, false);
            Prim(arm3.transform, PrimitiveType.Cylinder, "RockSliderL", new Vector3(-1.06f, 0.44f, 0f), new Vector3(0.10f, 1.05f, 0.10f), metal).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(arm3.transform, PrimitiveType.Cylinder, "RockSliderR", new Vector3(1.06f, 0.44f, 0f), new Vector3(0.10f, 1.05f, 0.10f), metal).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            h.armorTierVisuals[1] = arm3;

            var arm4 = new GameObject("Mod_Armor_Lv4"); arm4.transform.SetParent(chassis, false);
            var plowL = Prim(arm4.transform, PrimitiveType.Cube, "RamWedgeL", new Vector3(-0.48f, 0.48f, 2.48f), new Vector3(1.02f, 0.28f, 0.10f), trim);
            plowL.transform.localRotation = Quaternion.Euler(-12f, -18f, 0f);
            var plowR = Prim(arm4.transform, PrimitiveType.Cube, "RamWedgeR", new Vector3(0.48f, 0.48f, 2.48f), new Vector3(1.02f, 0.28f, 0.10f), trim);
            plowR.transform.localRotation = Quaternion.Euler(-12f, 18f, 0f);
            h.armorTierVisuals[2] = arm4;

            var arm5 = new GameObject("Mod_Armor_Lv5"); arm5.transform.SetParent(chassis, false);
            Prim(arm5.transform, PrimitiveType.Cube, "ExoShieldPlateL", new Vector3(-1.05f, 0.82f, 0f), new Vector3(0.08f, 0.24f, 2.15f), glow);
            Prim(arm5.transform, PrimitiveType.Cube, "ExoShieldPlateR", new Vector3(1.05f, 0.82f, 0f), new Vector3(0.08f, 0.24f, 2.15f), glow);
            h.armorTierVisuals[3] = arm5;

            // 4. CÔNG NGHỆ & KHÍ ĐỘNG (Nóc & Đuôi): Lv2 Giàn đèn LED nóc -> Lv3 Cánh gió đuôi Raid -> Lv4 Đĩa Radar vệ tinh -> Lv5 Vây lượng tử phát sáng
            var tec2 = new GameObject("Mod_Tech_Lv2"); tec2.transform.SetParent(chassis, false);
            Prim(tec2.transform, PrimitiveType.Cube, "RoofLightRack", new Vector3(0f, 1.58f, 0.55f), new Vector3(1.38f, 0.10f, 0.14f), metal);
            Prim(tec2.transform, PrimitiveType.Cube, "RoofLedStrip", new Vector3(0f, 1.58f, 0.63f), new Vector3(1.28f, 0.07f, 0.04f), glow);
            h.techTierVisuals[0] = tec2;

            var tec3 = new GameObject("Mod_Tech_Lv3"); tec3.transform.SetParent(chassis, false);
            Prim(tec3.transform, PrimitiveType.Cube, "WingPylonL", new Vector3(-0.62f, 1.22f, -2.02f), new Vector3(0.08f, 0.38f, 0.22f), metal);
            Prim(tec3.transform, PrimitiveType.Cube, "WingPylonR", new Vector3(0.62f, 1.22f, -2.02f), new Vector3(0.08f, 0.38f, 0.22f), metal);
            var wing = Prim(tec3.transform, PrimitiveType.Cube, "RaidAeroWing", new Vector3(0f, 1.42f, -2.06f), new Vector3(1.94f, 0.07f, 0.38f), trim);
            wing.transform.localRotation = Quaternion.Euler(-9f, 0f, 0f);
            h.techTierVisuals[1] = tec3;

            var tec4 = new GameObject("Mod_Tech_Lv4"); tec4.transform.SetParent(chassis, false);
            var dish = Prim(tec4.transform, PrimitiveType.Cylinder, "TerrainScannerDish", new Vector3(-0.48f, 1.68f, -0.15f), new Vector3(0.42f, 0.03f, 0.42f), chrome);
            dish.transform.localRotation = Quaternion.Euler(-20f, 25f, 0f);
            Prim(tec4.transform, PrimitiveType.Cylinder, "AntennaWhip", new Vector3(0.55f, 1.82f, -0.25f), new Vector3(0.03f, 0.38f, 0.03f), glow);
            h.techTierVisuals[2] = tec4;

            var tec5 = new GameObject("Mod_Tech_Lv5"); tec5.transform.SetParent(chassis, false);
            Prim(tec5.transform, PrimitiveType.Cube, "WingTipGlowL", new Vector3(-0.99f, 1.44f, -2.06f), new Vector3(0.05f, 0.26f, 0.46f), glow);
            Prim(tec5.transform, PrimitiveType.Cube, "WingTipGlowR", new Vector3(0.99f, 1.44f, -2.06f), new Vector3(0.05f, 0.26f, 0.46f), glow);
            h.techTierVisuals[3] = tec5;
        }

        static GameObject Prim(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = 2;
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
