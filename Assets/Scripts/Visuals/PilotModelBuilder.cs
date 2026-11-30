using UnityEngine;

namespace TerraRush
{
    public class PilotIdleAnimator : MonoBehaviour
    {
        public PilotId pilotId;
        public Transform torso;
        public Transform head;
        public Transform leftArm;
        public Transform rightArm;
        public Transform auraRing;
        public bool isSelectedInLounge;
        float seedOffset;
        Vector3 baseTorsoPos;

        void Start()
        {
            seedOffset = (int)pilotId * 1.7f;
            if (torso != null) baseTorsoPos = torso.localPosition;
        }

        void Update()
        {
            float t = Time.time * 2.2f + seedOffset;
            if (torso != null)
            {
                float bob = Mathf.Sin(t) * 0.022f;
                torso.localPosition = baseTorsoPos + new Vector3(0f, bob, 0f);
                torso.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.55f) * (isSelectedInLounge ? 8f : 4f), 0f);
            }
            if (head != null)
            {
                head.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.8f) * 3.5f, Mathf.Cos(t * 0.6f) * 9f, 0f);
            }
            if (leftArm != null)
                leftArm.localRotation = Quaternion.Euler(isSelectedInLounge ? -18f + Mathf.Sin(t) * 6f : 8f, 0f, 12f);
            if (rightArm != null)
                rightArm.localRotation = Quaternion.Euler(isSelectedInLounge ? -28f + Mathf.Cos(t) * 8f : -6f, 0f, -12f);
            if (auraRing != null)
            {
                auraRing.gameObject.SetActive(isSelectedInLounge);
                if (isSelectedInLounge)
                    auraRing.Rotate(0f, 75f * Time.deltaTime, 0f, Space.Self);
            }
        }
    }

    public static class PilotModelBuilder
    {
        public static GameObject BuildStandingPilot(PilotId id, bool interactiveCollider = true)
        {
            var info = TerraCatalog.Pilots[(int)id];
            var root = new GameObject("Pilot3D_" + info.callSign);

            var matPrimary = TerraShaderBank.Solid(info.suitPrimary, 0.52f, 0.18f);
            var matAccent = TerraShaderBank.Solid(info.suitAccent, 0.68f, 0.35f);
            var matDark = TerraShaderBank.Solid(new Color(0.12f, 0.14f, 0.18f), 0.4f, 0.25f);
            var matSkin = TerraShaderBank.Solid(new Color(0.94f, 0.78f, 0.66f), 0.35f, 0.02f);
            var matVisor = TerraShaderBank.Emissive(info.visorGlow, info.visorGlow, 2.5f);

            // Đế vòng hào quang chọn nhân vật dưới chân
            var ringGo = Part(root.transform, PrimitiveType.Cylinder, "SelectAura", new Vector3(0f, 0.02f, 0f), new Vector3(1.18f, 0.018f, 1.18f), matVisor);
            Part(ringGo.transform, PrimitiveType.Cylinder, "InnerPlate", new Vector3(0f, 0.4f, 0f), new Vector3(0.84f, 0.6f, 0.84f), matDark);

            // Hai chân & ủng bảo hộ viễn chinh
            Part(root.transform, PrimitiveType.Capsule, "LegL", new Vector3(-0.15f, 0.44f, 0f), new Vector3(0.17f, 0.36f, 0.17f), matPrimary);
            Part(root.transform, PrimitiveType.Capsule, "LegR", new Vector3(0.15f, 0.44f, 0f), new Vector3(0.17f, 0.36f, 0.17f), matPrimary);
            Part(root.transform, PrimitiveType.Cube, "BootL", new Vector3(-0.15f, 0.10f, 0.05f), new Vector3(0.19f, 0.18f, 0.29f), matDark);
            Part(root.transform, PrimitiveType.Cube, "BootR", new Vector3(0.15f, 0.10f, 0.05f), new Vector3(0.19f, 0.18f, 0.29f), matDark);
            Part(root.transform, PrimitiveType.Cube, "KneeL", new Vector3(-0.15f, 0.45f, 0.08f), new Vector3(0.14f, 0.12f, 0.06f), matAccent);
            Part(root.transform, PrimitiveType.Cube, "KneeR", new Vector3(0.15f, 0.45f, 0.08f), new Vector3(0.14f, 0.12f, 0.06f), matAccent);

            // Khung thân trên
            var torsoPivot = new GameObject("TorsoPivot").transform;
            torsoPivot.SetParent(root.transform, false);
            torsoPivot.localPosition = new Vector3(0f, 1.02f, 0f);

            Part(torsoPivot, PrimitiveType.Cube, "ChestArmor", Vector3.zero, new Vector3(0.46f, 0.52f, 0.28f), matPrimary);
            Part(torsoPivot, PrimitiveType.Cube, "ChestCorePlate", new Vector3(0f, 0.06f, 0.145f), new Vector3(0.32f, 0.26f, 0.04f), matAccent);
            Part(torsoPivot, PrimitiveType.Sphere, "CoreBadge", new Vector3(0f, 0.08f, 0.17f), new Vector3(0.11f, 0.11f, 0.05f), matVisor);
            Part(torsoPivot, PrimitiveType.Cube, "Belt", new Vector3(0f, -0.23f, 0f), new Vector3(0.48f, 0.09f, 0.30f), matDark);

            // Hai cánh tay có khớp vai
            var armL = new GameObject("ArmL").transform;
            armL.SetParent(torsoPivot, false);
            armL.localPosition = new Vector3(-0.30f, 0.18f, 0f);
            Part(armL, PrimitiveType.Sphere, "ShoulderPadL", Vector3.zero, new Vector3(0.20f, 0.18f, 0.20f), matAccent);
            Part(armL, PrimitiveType.Capsule, "ForearmL", new Vector3(-0.03f, -0.24f, 0.03f), new Vector3(0.14f, 0.24f, 0.14f), matPrimary);
            Part(armL, PrimitiveType.Sphere, "GloveL", new Vector3(-0.04f, -0.46f, 0.05f), new Vector3(0.14f, 0.14f, 0.15f), matDark);

            var armR = new GameObject("ArmR").transform;
            armR.SetParent(torsoPivot, false);
            armR.localPosition = new Vector3(0.30f, 0.18f, 0f);
            Part(armR, PrimitiveType.Sphere, "ShoulderPadR", Vector3.zero, new Vector3(0.20f, 0.18f, 0.20f), matAccent);
            Part(armR, PrimitiveType.Capsule, "ForearmR", new Vector3(0.03f, -0.24f, 0.03f), new Vector3(0.14f, 0.24f, 0.14f), matPrimary);
            Part(armR, PrimitiveType.Sphere, "GloveR", new Vector3(0.04f, -0.46f, 0.05f), new Vector3(0.14f, 0.14f, 0.15f), matDark);

            // Đầu & Mũ / Kính chuyên biệt từng nhân vật
            var headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(torsoPivot, false);
            headPivot.localPosition = new Vector3(0f, 0.42f, 0f);
            BuildPilotHeadAndGear(headPivot, torsoPivot, id, matPrimary, matAccent, matDark, matSkin, matVisor);

            var anim = root.AddComponent<PilotIdleAnimator>();
            anim.pilotId = id;
            anim.torso = torsoPivot;
            anim.head = headPivot;
            anim.leftArm = armL;
            anim.rightArm = armR;
            anim.auraRing = ringGo.transform;

            if (interactiveCollider)
            {
                var col = root.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 0.95f, 0f);
                col.radius = 0.42f;
                col.height = 1.95f;
            }

            return root;
        }

        public static Transform BuildCockpitPilot(Transform seatParent, PilotId id)
        {
            var info = TerraCatalog.Pilots[(int)id];
            var root = new GameObject("CockpitPilot_" + info.callSign).transform;
            root.SetParent(seatParent, false);
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;

            var matPrimary = TerraShaderBank.Solid(info.suitPrimary, 0.52f, 0.18f);
            var matAccent = TerraShaderBank.Solid(info.suitAccent, 0.68f, 0.35f);
            var matDark = TerraShaderBank.Solid(new Color(0.12f, 0.14f, 0.18f), 0.4f, 0.25f);
            var matSkin = TerraShaderBank.Solid(new Color(0.94f, 0.78f, 0.66f), 0.35f, 0.02f);
            var matVisor = TerraShaderBank.Emissive(info.visorGlow, info.visorGlow, 2.4f);

            // Thân ngồi lái & hai tay vươn nắm vô-lăng
            Part(root, PrimitiveType.Cube, "Torso", new Vector3(0f, 0.22f, -0.04f), new Vector3(0.38f, 0.42f, 0.24f), matPrimary);
            Part(root, PrimitiveType.Sphere, "ShoulderL", new Vector3(-0.22f, 0.36f, -0.02f), new Vector3(0.15f, 0.15f, 0.15f), matAccent);
            Part(root, PrimitiveType.Sphere, "ShoulderR", new Vector3(0.22f, 0.36f, -0.02f), new Vector3(0.15f, 0.15f, 0.15f), matAccent);

            var armL = Part(root, PrimitiveType.Capsule, "ArmDriveL", new Vector3(-0.18f, 0.31f, 0.18f), new Vector3(0.10f, 0.20f, 0.10f), matPrimary);
            armL.transform.localRotation = Quaternion.Euler(76f, 12f, 0f);
            var armR = Part(root, PrimitiveType.Capsule, "ArmDriveR", new Vector3(0.18f, 0.31f, 0.18f), new Vector3(0.10f, 0.20f, 0.10f), matPrimary);
            armR.transform.localRotation = Quaternion.Euler(76f, -12f, 0f);

            // Vô-lăng thể thao trước mặt phi công
            var wheelRing = Part(root, PrimitiveType.Cylinder, "SteeringWheel", new Vector3(0f, 0.28f, 0.34f), new Vector3(0.28f, 0.022f, 0.28f), matDark);
            wheelRing.transform.localRotation = Quaternion.Euler(68f, 0f, 0f);

            var headPivot = new GameObject("PilotHead").transform;
            headPivot.SetParent(root, false);
            headPivot.localPosition = new Vector3(0f, 0.56f, -0.02f);
            BuildPilotHeadAndGear(headPivot, root, id, matPrimary, matAccent, matDark, matSkin, matVisor);

            return headPivot;
        }

        static void BuildPilotHeadAndGear(Transform headPivot, Transform torsoPivot, PilotId id,
            Material matPrimary, Material matAccent, Material matDark, Material matSkin, Material matVisor)
        {
            Part(headPivot, PrimitiveType.Sphere, "HeadBase", Vector3.zero, new Vector3(0.30f, 0.32f, 0.30f), id == PilotId.KhaiLua ? matDark : matSkin);
            Part(headPivot, PrimitiveType.Cube, "VisorGoggles", new Vector3(0f, 0.03f, 0.135f), new Vector3(0.25f, 0.09f, 0.08f), matVisor);

            switch (id)
            {
                case PilotId.LinhBang:
                    // Mũ trùm lông Bắc Cực & Bình Cryo đôi sau lưng
                    Part(headPivot, PrimitiveType.Sphere, "FurHood", new Vector3(0f, 0.03f, -0.03f), new Vector3(0.37f, 0.37f, 0.35f), matPrimary);
                    Part(headPivot, PrimitiveType.Cylinder, "HoodRim", new Vector3(0f, 0.03f, 0.09f), new Vector3(0.35f, 0.04f, 0.35f), matAccent).transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Part(torsoPivot, PrimitiveType.Cylinder, "CryoTankL", new Vector3(-0.11f, 0.05f, -0.19f), new Vector3(0.11f, 0.22f, 0.11f), matAccent);
                    Part(torsoPivot, PrimitiveType.Cylinder, "CryoTankR", new Vector3(0.11f, 0.05f, -0.19f), new Vector3(0.11f, 0.22f, 0.11f), matAccent);
                    break;

                case PilotId.SonRung:
                    // Mũ vành thám hiểm rừng sâu & Ba-lô sinh tồn
                    Part(headPivot, PrimitiveType.Cylinder, "SafariBrim", new Vector3(0f, 0.12f, 0f), new Vector3(0.46f, 0.022f, 0.46f), matAccent);
                    Part(headPivot, PrimitiveType.Sphere, "SafariCrown", new Vector3(0f, 0.17f, 0f), new Vector3(0.29f, 0.16f, 0.31f), matPrimary);
                    Part(torsoPivot, PrimitiveType.Cube, "JunglePack", new Vector3(0f, 0.04f, -0.19f), new Vector3(0.30f, 0.34f, 0.14f), matDark);
                    var machete = Part(torsoPivot, PrimitiveType.Cube, "BladeSheath", new Vector3(0.16f, 0.14f, -0.26f), new Vector3(0.05f, 0.44f, 0.03f), matAccent);
                    machete.transform.localRotation = Quaternion.Euler(0f, 0f, -26f);
                    break;

                case PilotId.KhaiLua:
                    // Mũ giáp sừng Hỏa Long & Lõi phản ứng Plasma sau lưng
                    Part(headPivot, PrimitiveType.Sphere, "MagmaHelm", new Vector3(0f, 0.02f, 0f), new Vector3(0.34f, 0.35f, 0.34f), matDark);
                    var crestL = Part(headPivot, PrimitiveType.Cube, "HornL", new Vector3(-0.14f, 0.18f, -0.02f), new Vector3(0.05f, 0.18f, 0.12f), matAccent);
                    crestL.transform.localRotation = Quaternion.Euler(-18f, 0f, 22f);
                    var crestR = Part(headPivot, PrimitiveType.Cube, "HornR", new Vector3(0.14f, 0.18f, -0.02f), new Vector3(0.05f, 0.18f, 0.12f), matAccent);
                    crestR.transform.localRotation = Quaternion.Euler(-18f, 0f, -22f);
                    Part(torsoPivot, PrimitiveType.Cube, "ReactorPack", new Vector3(0f, 0.05f, -0.19f), new Vector3(0.28f, 0.30f, 0.13f), matDark);
                    Part(torsoPivot, PrimitiveType.Sphere, "PlasmaOrb", new Vector3(0f, 0.06f, -0.26f), new Vector3(0.16f, 0.16f, 0.08f), matVisor);
                    break;

                case PilotId.MyCat:
                    // Khăn choàng du mục Sa Mạc & La bàn mặt trời
                    Part(headPivot, PrimitiveType.Sphere, "NomadWrap", new Vector3(0f, 0.05f, -0.02f), new Vector3(0.35f, 0.33f, 0.34f), matPrimary);
                    Part(headPivot, PrimitiveType.Cylinder, "TurbanBand", new Vector3(0f, 0.11f, 0f), new Vector3(0.35f, 0.035f, 0.35f), matAccent);
                    var cape = Part(torsoPivot, PrimitiveType.Cube, "DesertScarfCape", new Vector3(0f, -0.02f, -0.17f), new Vector3(0.42f, 0.46f, 0.04f), matAccent);
                    cape.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
                    break;
            }
        }

        static GameObject Part(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.layer = 2; // Ignore Raycast mặc định cho các mảnh con
            var col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
