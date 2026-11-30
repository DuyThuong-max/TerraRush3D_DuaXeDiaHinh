#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TerraRush.Editor
{
    public static class TerraBuildPipeline
    {
        const string ScenePath = "Assets/Scenes/TerraExpedition.unity";
        const string IconPath = "Assets/Resources/TR/app_icon.png";

        [MenuItem("TerraRush/1. Chuẩn Bị Scene & Biểu Tượng")]
        public static void SetupProjectScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            Directory.CreateDirectory("Assets/Resources/TR");
            Directory.CreateDirectory("Assets/Resources/TR/MatTemplates");

            CreateShaderRetentionMaterials();
            GenerateAppIconPng();
            AssetDatabase.Refresh();

            var importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.25f;
            cam.farClipPlane = 1600f;
            camGo.AddComponent<AudioListener>();

            var sunGo = new GameObject("Directional Light");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "TerraExpedition Studio";
            PlayerSettings.productName = "TerraRush Vien Chinh 3D";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;

            var iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (iconTex != null)
            {
                PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { iconTex }, IconKind.Any);
                PlayerSettings.SetIcons(NamedBuildTarget.Standalone, new[] { iconTex }, IconKind.Any);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[TerraRush] Đã chuẩn bị xong Scene & PlayerSettings!");
        }

        [MenuItem("TerraRush/2. Kiểm Thử Tự Động Toàn Diện (Smoke Test)")]
        public static void RunAutomatedVerification()
        {
            SetupProjectScene();

            // 1. Kiểm thử 5 mẫu xe + 4 phi công + Hệ thống nâng cấp 5 nhánh Lv.1 -> Lv.5
            for (int r = 0; r < TerraCatalog.Rigs.Length; r++)
            {
                RigId rigId = (RigId)r;
                PilotId pilotId = (PilotId)(r % TerraCatalog.Pilots.Length);
                var baseStats = TerraCatalog.ComputeStats(rigId, pilotId, new[] { 1, 1, 1, 1, 1 }, BiomeId.ArcticFrost);
                var maxStats = TerraCatalog.ComputeStats(rigId, pilotId, new[] { 5, 5, 5, 5, 5 }, BiomeId.ArcticFrost);

                if (maxStats.topSpeed <= baseStats.topSpeed || maxStats.powerRating <= baseStats.powerRating)
                    throw new Exception($"Rig {rigId} upgrade stats did not increase!");

                var vis = RigAssembler3D.AssembleRig(rigId, pilotId, TerraCatalog.Liveries[r], new[] { 1, 1, 1, 1, 1 }, true);
                if (vis.spinWheels.Count < 4)
                    throw new Exception($"Rig {rigId} missing wheel assemblies!");
                vis.ApplyUpgradeVisuals(new[] { 5, 5, 5, 5, 5 }, UpgradeSlot.Engine);
                UnityEngine.Object.DestroyImmediate(vis.gameObject);
            }

            for (int p = 0; p < TerraCatalog.Pilots.Length; p++)
            {
                var pilotGo = PilotModelBuilder.BuildStandingPilot((PilotId)p, true);
                if (pilotGo.GetComponent<Collider>() == null)
                    throw new Exception($"Pilot {p} missing 3D interactive collider!");
                UnityEngine.Object.DestroyImmediate(pilotGo);
            }

            // 2. Kiểm thử cả 4 Bản đồ địa hình (Tuyết Lạnh, Rừng Mưa Nhiệt Đới, Xung Quanh Miệng Núi Lửa, Sa Mạc)
            bool prevAutoSync = Physics.simulationMode != SimulationMode.Script;
            var prevMode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;

            try
            {
                for (int b = 0; b < 4; b++)
                {
                    var spec = BiomeBlueprints.All[b];
                    var spline = new BiomeSplineTrack(spec, 48);
                    if (spline.sampleCount < 400 || spline.totalLength < 600f)
                        throw new Exception($"Biome {spec.id} spline invalid: N={spline.sampleCount}, len={spline.totalLength}");

                    var world = BiomeWorldGenerator.BuildBiomeWorld(spline, out var items, out var weather);
                    if (items.Count < 8 || weather == null)
                        throw new Exception($"Biome {spec.id} missing interactive items or weather particles!");

                    var playerGo = new GameObject("VerifyPlayer_" + spec.id);
                    playerGo.transform.SetParent(world.transform, false);
                    var phys = playerGo.AddComponent<ExpeditionRigPhysics>();
                    phys.Initialize("TESTER", true, (RigId)(b % 5), (PilotId)b, TerraCatalog.Liveries[b], new[] { 3, 3, 3, 3, 3 }, spline, 1f);
                    phys.SnapToSplineIndex(spline.WrapIndex(spline.sampleCount - 6), 0f);
                    Physics.SyncTransforms();

                    phys.inputThrottle = 1f;
                    phys.inputTurbo = true;
                    for (int step = 0; step < 30; step++)
                    {
                        phys.SimulatePhysicsStep(0.02f, true);
                        Physics.Simulate(0.02f);
                    }

                    if (!phys.Grounded && phys.transform.position.y < -5f)
                        throw new Exception($"Biome {spec.id} player fell below start road!");
                    if (phys.SpeedKmh < 8f)
                        throw new Exception($"Biome {spec.id} player failed to accelerate on start grid (Speed={phys.SpeedKmh:F1} km/h)!");
                    if (!phys.TryActivatePilotSkill())
                        throw new Exception($"Pilot {b} failed to trigger active skill!");

                    Debug.Log($"[TerraRush Verify] Map {b + 1}/4 '{spec.title}' OK | TrackLen={spline.totalLength:F0}m | Items={items.Count} | TestSpeed={phys.SpeedKmh:F1} km/h");
                    UnityEngine.Object.DestroyImmediate(world);
                }
            }
            finally
            {
                Physics.simulationMode = prevMode;
            }

            Debug.Log("[TerraRush Verify] TẤT CẢ 5 XE, 4 PHI CÔNG, 5 NHÁNH ĐỘ XE & 4 BẢN ĐỒ ĐẠT CHUẨN 100%!");
        }

        [MenuItem("TerraRush/3. Kiểm Thử & Đóng Gói TerraRush3D.exe")]
        public static void RunFullVerifyAndBuild()
        {
            try
            {
                RunAutomatedVerification();

                string projRoot = Directory.GetParent(Application.dataPath).FullName;
                string buildDir = Path.Combine(projRoot, "Build");
                Directory.CreateDirectory(buildDir);
                string exePath = Path.Combine(buildDir, "TerraRush3D.exe");

                var opts = new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = exePath,
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None
                };

                BuildReport rep = BuildPipeline.BuildPlayer(opts);
                Debug.Log($"[TerraRush Build] Result={rep.summary.result} | Output={exePath} | Size={rep.summary.totalSize / (1024 * 1024)} MB");
                if (rep.summary.result != BuildResult.Succeeded)
                    EditorApplication.Exit(1);

                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError("[TerraRush Build FAILED] " + ex);
                EditorApplication.Exit(1);
            }
        }

        static void CreateShaderRetentionMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Shader part = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Shader sky = Shader.Find("Skybox/Procedural");

            if (lit != null)
            {
                var mOp = new Material(lit);
                SaveOrReplaceAsset(mOp, "Assets/Resources/TR/MatTemplates/TplLitOpaque.mat");

                var mEm = new Material(lit);
                mEm.EnableKeyword("_EMISSION");
                if (mEm.HasProperty("_EmissionColor")) mEm.SetColor("_EmissionColor", Color.cyan * 2f);
                SaveOrReplaceAsset(mEm, "Assets/Resources/TR/MatTemplates/TplLitEmissive.mat");

                var mTr = new Material(lit);
                if (mTr.HasProperty("_Surface"))
                {
                    mTr.SetFloat("_Surface", 1f);
                    mTr.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mTr.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mTr.SetInt("_ZWrite", 0);
                    mTr.renderQueue = 3000;
                    mTr.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                SaveOrReplaceAsset(mTr, "Assets/Resources/TR/MatTemplates/TplLitTransparent.mat");
            }

            if (part != null)
            {
                var pAlpha = new Material(part);
                if (pAlpha.HasProperty("_Surface"))
                {
                    pAlpha.SetFloat("_Surface", 1f);
                    pAlpha.SetFloat("_Blend", 0f);
                    pAlpha.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                SaveOrReplaceAsset(pAlpha, "Assets/Resources/TR/MatTemplates/TplParticleAlpha.mat");

                var pAdd = new Material(part);
                if (pAdd.HasProperty("_Surface"))
                {
                    pAdd.SetFloat("_Surface", 1f);
                    pAdd.SetFloat("_Blend", 2f);
                    pAdd.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                SaveOrReplaceAsset(pAdd, "Assets/Resources/TR/MatTemplates/TplParticleAdd.mat");
            }

            if (sky != null)
            {
                var mSky = new Material(sky);
                SaveOrReplaceAsset(mSky, "Assets/Resources/TR/MatTemplates/TplSkyProcedural.mat");
            }
        }

        static void SaveOrReplaceAsset(UnityEngine.Object obj, string path)
        {
            if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(path) != null)
                AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(obj, path);
        }

        static void GenerateAppIconPng()
        {
            int sz = 256;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            Vector2 c = new Vector2(sz * 0.5f, sz * 0.5f);

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x - c.x) / (sz * 0.5f);
                    float ny = (y - c.y) / (sz * 0.5f);
                    float dist = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    if (dist > 0.94f) { tex.SetPixel(x, y, Color.clear); continue; }

                    // 4 góc tượng trưng 4 hệ sinh thái: Tuyết Xanh, Rừng Ngọc, Dung Nham Đỏ, Cát Vàng
                    Color quadCol;
                    if (nx < 0f && ny >= 0f) quadCol = new Color(0.14f, 0.72f, 0.98f);
                    else if (nx >= 0f && ny >= 0f) quadCol = new Color(0.16f, 0.82f, 0.44f);
                    else if (nx < 0f && ny < 0f) quadCol = new Color(0.98f, 0.34f, 0.08f);
                    else quadCol = new Color(0.96f, 0.72f, 0.18f);

                    Color bg = Color.Lerp(new Color(0.05f, 0.09f, 0.16f), quadCol, 0.48f);
                    float ring = Mathf.Abs(Vector2.Distance(new Vector2(nx, ny), Vector2.zero) - 0.68f);
                    if (ring < 0.055f) bg = Color.white;

                    // Chữ T công nghệ ở tâm biểu tượng
                    bool letterT = (ny > 0.18f && ny < 0.36f && Mathf.Abs(nx) < 0.38f) ||
                                   (ny > -0.40f && ny <= 0.20f && Mathf.Abs(nx) < 0.11f);
                    if (letterT) bg = new Color(1f, 0.88f, 0.28f);

                    tex.SetPixel(x, y, bg);
                }
            }
            tex.Apply();
            File.WriteAllBytes(IconPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
#endif
