using System.Collections.Generic;
using UnityEngine;

namespace TerraRush
{
    public class TrackInteractiveItem : MonoBehaviour
    {
        public bool isBoostPad;
        public bool isCrystal;
        public float cooldown;

        void Update()
        {
            if (cooldown > 0f)
            {
                cooldown -= Time.deltaTime;
                if (cooldown <= 0f && isCrystal)
                {
                    foreach (Transform c in transform) c.gameObject.SetActive(true);
                }
            }
            if (isCrystal && cooldown <= 0f)
                transform.Rotate(0f, 95f * Time.deltaTime, 0f, Space.World);
        }

        public bool TryConsume()
        {
            if (cooldown > 0f) return false;
            if (isCrystal)
            {
                cooldown = 8f;
                foreach (Transform c in transform) c.gameObject.SetActive(false);
            }
            else
            {
                cooldown = 0.65f;
            }
            return true;
        }
    }

    public static class BiomeWorldGenerator
    {
        public static GameObject BuildBiomeWorld(BiomeSplineTrack track, out List<TrackInteractiveItem> itemsOut, out ParticleSystem weatherEmitter)
        {
            var spec = track.spec;
            var root = new GameObject("BiomeWorld_" + spec.id);
            itemsOut = new List<TrackInteractiveItem>();

            // 1. Mặt đường chính + Vỉa địa hình + Tường hộ lan vô hình mềm trên vách cao
            BuildRoadAndCurbsMesh(root.transform, track);

            // 2. Địa hình đồi núi / thung lũng / lòng hồ bao quanh đường đua
            BuildSculptedTerrainMesh(root.transform, track);

            // 3. Mặt chất lỏng đặc trưng (Hồ băng xanh / Suối rừng mưa / Hồ dung nham sôi / Ốc đảo ngọc bích)
            BuildLiquidSurface(root.transform, track);

            // 4. Cổng Xuất Phát / Đích Viễn Chinh hoành tráng
            BuildStartFinishExpeditionGate(root.transform, track);

            // 5. Các công trình điểm nhấn xuyên qua đường đua (Hầm chống tuyết lở / Cổng Đền Cổ / Vòm Đá Núi Lửa / Cổng Hoàng Môn Obelisk)
            BuildTrackStructures(root.transform, track);

            // 6. Dốc phóng địa hình, Đệm tăng tốc & Cụm Tinh Thể Năng Lượng
            BuildRampsBoostsAndCrystals(root.transform, track, itemsOut);

            // 7. Quần thể cảnh quan 3D độc bản theo đúng từng hệ sinh thái!
            PopulateBiomeLandmarksAndScenery(root.transform, track);

            // 8. Hạt thời tiết khí quyển (Tuyết rơi / Mưa rừng / Tàn lửa dung nham / Bão cát sa mạc)
            weatherEmitter = BuildBiomeWeatherParticles(root.transform, spec);

            return root;
        }

        static void BuildRoadAndCurbsMesh(Transform parent, BiomeSplineTrack track)
        {
            var spec = track.spec;
            int n = track.sampleCount;
            float hw = spec.roadHalfWidth;
            float curbW = 1.65f;

            var verts = new List<Vector3>((n + 1) * 6);
            var norms = new List<Vector3>((n + 1) * 6);
            var uvs = new List<Vector2>((n + 1) * 6);
            var cols = new List<Color>((n + 1) * 6);
            var trisRoad = new List<int>(n * 12);
            var trisCurb = new List<int>(n * 12);

            float vCoord = 0f;
            for (int i = 0; i <= n; i++)
            {
                int w = track.WrapIndex(i);
                Vector3 p = track.positions[w];
                Vector3 r = track.rights[w];
                if (i > 0) vCoord += Vector3.Distance(track.positions[track.WrapIndex(i - 1)], p) * 0.08f;

                SurfaceKind sk = track.surfaceKinds[w];
                Color roadTint = Color.white;
                if (sk == SurfaceKind.GlacierIce) roadTint = new Color(0.62f, 0.92f, 1.00f);
                else if (sk == SurfaceKind.JungleMudWater) roadTint = new Color(0.55f, 0.44f, 0.32f);
                else if (sk == SurfaceKind.MagmaHeatRock) roadTint = new Color(1.00f, 0.45f, 0.18f);
                else if (sk == SurfaceKind.SoftSandDune) roadTint = new Color(1.00f, 0.90f, 0.68f);
                else if (sk == SurfaceKind.StoneTemple) roadTint = new Color(0.75f, 0.82f, 0.72f);

                // 6 đỉnh mặt cắt ngang: Mép ngoài trái -> Mép đường trái -> Tim đường -> Mép đường phải -> Mép ngoài phải
                verts.Add(p - r * (hw + curbW) + Vector3.up * 0.24f);
                verts.Add(p - r * hw + Vector3.up * 0.05f);
                verts.Add(p + Vector3.up * 0.06f);
                verts.Add(p + r * hw + Vector3.up * 0.05f);
                verts.Add(p + r * (hw + curbW) + Vector3.up * 0.24f);

                for (int k = 0; k < 5; k++)
                {
                    norms.Add(Vector3.up);
                    cols.Add(roadTint);
                }
                uvs.Add(new Vector2(0f, vCoord));
                uvs.Add(new Vector2(0.08f, vCoord));
                uvs.Add(new Vector2(0.5f, vCoord));
                uvs.Add(new Vector2(0.92f, vCoord));
                uvs.Add(new Vector2(1f, vCoord));

                if (i < n)
                {
                    int b0 = i * 5;
                    int b1 = (i + 1) * 5;

                    // Lề nghiêng trái & phải (Submesh 1)
                    AddQuadIdx(trisCurb, b0 + 0, b1 + 0, b1 + 1, b0 + 1);
                    AddQuadIdx(trisCurb, b0 + 3, b1 + 3, b1 + 4, b0 + 4);

                    // Lòng đường chính 2 làn (Submesh 0)
                    AddQuadIdx(trisRoad, b0 + 1, b1 + 1, b1 + 2, b0 + 2);
                    AddQuadIdx(trisRoad, b0 + 2, b1 + 2, b1 + 3, b0 + 3);
                }
            }

            var mesh = new Mesh { name = "BiomeRoadMesh" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(cols);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(trisRoad, 0);
            mesh.SetTriangles(trisCurb, 1);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            var roadGo = new GameObject("Road_MainSurface");
            roadGo.transform.SetParent(parent, false);
            roadGo.AddComponent<MeshFilter>().sharedMesh = mesh;

            var roadTex = TerraShaderBank.BiomeRoadTexture(spec.id);
            var roadMat = TerraShaderBank.Solid(spec.roadMainColor, spec.id == BiomeId.ArcticFrost ? 0.72f : 0.32f, 0.08f, roadTex, 1f);
            var curbMat = spec.id == BiomeId.VolcanoCaldera
                ? TerraShaderBank.Emissive(spec.roadEdgeColor, spec.roadEdgeColor, 1.8f)
                : TerraShaderBank.Solid(spec.roadEdgeColor, 0.45f, 0.12f);

            roadGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { roadMat, curbMat };
            roadGo.AddComponent<MeshCollider>().sharedMesh = mesh;

            // Dải cọc tiêu năng lượng dẫn đường dọc các khúc cua gắt & sườn cao
            BuildSafetyBeaconsAndGuardRails(parent, track);
        }

        static void BuildSafetyBeaconsAndGuardRails(Transform parent, BiomeSplineTrack track)
        {
            var spec = track.spec;
            float hw = spec.roadHalfWidth + 1.45f;
            var postMat = TerraShaderBank.Metal(new Color(0.22f, 0.25f, 0.30f), 0.65f);
            var glowMat = TerraShaderBank.Emissive(spec.themeColor, spec.themeColor, 2.6f);
            var railHolder = new GameObject("SafetyBeacons");
            railHolder.transform.SetParent(parent, false);

            for (int i = 0; i < track.sampleCount; i += 10)
            {
                float curv = track.CurvatureAt(i, 10);
                bool highLedge = track.positions[i].y > 5.5f;
                if (curv < 7.5f && !highLedge && (i % 30 != 0)) continue;

                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 pos = track.GetPoint(i, side * hw, 0f);
                    Quaternion rot = Quaternion.LookRotation(track.forwards[i], Vector3.up);
                    var post = DecoBox(railHolder.transform, PrimitiveType.Cube, "BeaconPost", pos + Vector3.up * 0.55f, new Vector3(0.22f, 1.1f, 0.22f), rot, postMat);
                    DecoBox(railHolder.transform, PrimitiveType.Cube, "BeaconLight", pos + Vector3.up * 1.12f, new Vector3(0.26f, 0.22f, 0.26f), rot, glowMat);
                }
            }
        }

        static void BuildSculptedTerrainMesh(Transform parent, BiomeSplineTrack track)
        {
            var spec = track.spec;
            Bounds b = track.trackBounds;
            float pad = 210f;
            float minX = b.min.x - pad, maxX = b.max.x + pad;
            float minZ = b.min.z - pad, maxZ = b.max.z + pad;

            int gx = 84, gz = 84;
            var verts = new Vector3[(gx + 1) * (gz + 1)];
            var uvs = new Vector2[(gx + 1) * (gz + 1)];
            var tris = new int[gx * gz * 6];

            // Miệng núi lửa trung tâm ở Map 3 nằm đúng giữa vòng đua tại (195, Z=5)
            Vector2 calderaCenter = new Vector2(195f, 5f);

            for (int z = 0; z <= gz; z++)
            {
                float wz = Mathf.Lerp(minZ, maxZ, z / (float)gz);
                for (int x = 0; x <= gx; x++)
                {
                    float wx = Mathf.Lerp(minX, maxX, x / (float)gx);
                    Vector3 flat = new Vector3(wx, 0f, wz);

                    // Tìm khoảng cách gần nhất tới tâm đường đua để hạ nền đất ôm sát gầm đường (không đâm xuyên lên mặt đường!)
                    float minSq = float.MaxValue;
                    float roadY = 0f;
                    for (int s = 0; s < track.sampleCount; s += 4)
                    {
                        float dx = track.positions[s].x - wx;
                        float dz = track.positions[s].z - wz;
                        float sq = dx * dx + dz * dz;
                        if (sq < minSq)
                        {
                            minSq = sq;
                            roadY = track.positions[s].y;
                        }
                    }

                    float distToRoad = Mathf.Sqrt(minSq);
                    float clearWidth = spec.roadHalfWidth + 4.5f;
                    float blendOut = Mathf.Clamp01((distToRoad - clearWidth) / 34f);
                    blendOut = blendOut * blendOut * (3f - 2f * blendOut);

                    float n1 = Mathf.PerlinNoise(wx * 0.012f + (int)spec.id * 31f, wz * 0.012f + 19f);
                    float n2 = Mathf.PerlinNoise(wx * 0.032f + 7f, wz * 0.032f + 43f);
                    float wildH = -1.5f;

                    switch (spec.id)
                    {
                        case BiomeId.ArcticFrost:
                            wildH = (n1 * 32f + n2 * 9f) - 8f;
                            // Lòng hồ băng trũng ở phía Đông
                            if (wx > 280f && wz < 80f && wz > -200f) wildH = -4.2f;
                            break;

                        case BiomeId.RainforestJungle:
                            wildH = (n1 * 22f + n2 * 7f) - 6.5f;
                            break;

                        case BiomeId.VolcanoCaldera:
                            float dCaldera = Vector2.Distance(new Vector2(wx, wz), calderaCenter);
                            if (dCaldera < 145f)
                            {
                                // Miệng núi lửa khổng lồ: Thành miệng nhô cao ở r~115m rồi sụt sâu xuống hồ dung nham sôi ở tâm!
                                float rimBell = Mathf.Exp(-Mathf.Pow((dCaldera - 112f) / 32f, 2f)) * 28f;
                                float pitDrop = dCaldera < 92f ? -12f : 0f;
                                wildH = rimBell + pitDrop + n2 * 4f;
                            }
                            else
                            {
                                wildH = (n1 * 30f + n2 * 8f) - 9f;
                            }
                            break;

                        case BiomeId.ScorchingDesert:
                            // Đồi cát lượn sóng gió sa mạc mượt mà
                            float duneWave = Mathf.Sin(wx * 0.025f + wz * 0.018f) * 9.5f + n1 * 18f - 6f;
                            // Ốc đảo xanh trũng nước ở góc Đông Nam
                            if (Vector2.Distance(new Vector2(wx, wz), new Vector2(315f, -125f)) < 68f)
                                duneWave = -4.5f;
                            wildH = duneWave;
                            break;
                    }

                    float finalY = Mathf.Lerp(roadY - 0.55f, wildH, blendOut);
                    // Tuyệt đối không để địa hình trồi lên mặt đường ở khu vực sát mép đường
                    if (distToRoad < clearWidth + 3f)
                        finalY = Mathf.Min(finalY, roadY - 0.38f);

                    int idx = z * (gx + 1) + x;
                    verts[idx] = new Vector3(wx, finalY, wz);
                    uvs[idx] = new Vector2(x / 8f, z / 8f);
                }
            }

            int ti = 0;
            for (int z = 0; z < gz; z++)
            {
                for (int x = 0; x < gx; x++)
                {
                    int i0 = z * (gx + 1) + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + (gx + 1);
                    int i3 = i2 + 1;
                    tris[ti++] = i0; tris[ti++] = i2; tris[ti++] = i1;
                    tris[ti++] = i1; tris[ti++] = i2; tris[ti++] = i3;
                }
            }

            var tMesh = new Mesh { name = "BiomeTerrainMesh" };
            tMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            tMesh.vertices = verts;
            tMesh.uv = uvs;
            tMesh.triangles = tris;
            tMesh.RecalculateNormals();
            tMesh.RecalculateBounds();

            var terGo = new GameObject("BiomeTerrain");
            terGo.transform.SetParent(parent, false);
            terGo.AddComponent<MeshFilter>().sharedMesh = tMesh;
            terGo.AddComponent<MeshRenderer>().sharedMaterial = TerraShaderBank.Solid(
                Color.Lerp(spec.terrainLowColor, spec.terrainHighColor, 0.45f),
                spec.id == BiomeId.ArcticFrost ? 0.52f : 0.18f, 0.04f);
            terGo.AddComponent<MeshCollider>().sharedMesh = tMesh;
        }

        static void BuildLiquidSurface(Transform parent, BiomeSplineTrack track)
        {
            var spec = track.spec;
            Bounds b = track.trackBounds;
            var liqGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            liqGo.name = "BiomeLiquidPlane";
            liqGo.layer = 2;
            Object.DestroyImmediate(liqGo.GetComponent<Collider>());
            liqGo.transform.SetParent(parent, false);
            liqGo.transform.position = new Vector3(b.center.x, spec.liquidLevelY, b.center.z);
            liqGo.transform.localScale = new Vector3(b.size.x + 420f, 0.2f, b.size.z + 420f);

            Material mat = spec.liquidEmissive
                ? TerraShaderBank.Emissive(spec.liquidColor, new Color(1f, 0.36f, 0.04f), 2.8f)
                : TerraShaderBank.Translucent(spec.liquidColor, 0.92f);
            liqGo.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // Nếu là Map Miệng Núi Lửa, đặt thêm Hồ Dung Nham Sôi rực sáng ngay bên trong lòng Miệng Núi Lửa trung tâm!
            if (spec.id == BiomeId.VolcanoCaldera)
            {
                var craterLava = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                craterLava.name = "CentralCalderaLavaLake";
                craterLava.layer = 2;
                Object.DestroyImmediate(craterLava.GetComponent<Collider>());
                craterLava.transform.SetParent(parent, false);
                craterLava.transform.position = new Vector3(195f, 3.5f, 5f);
                craterLava.transform.localScale = new Vector3(156f, 0.4f, 156f);
                craterLava.GetComponent<MeshRenderer>().sharedMaterial =
                    TerraShaderBank.Emissive(new Color(1f, 0.35f, 0.04f), new Color(1f, 0.42f, 0.06f), 3.6f);
            }
        }

        static void BuildStartFinishExpeditionGate(Transform parent, BiomeSplineTrack track)
        {
            var spec = track.spec;
            Vector3 p0 = track.positions[0];
            Quaternion rot = Quaternion.LookRotation(track.forwards[0], Vector3.up);
            float hw = spec.roadHalfWidth + 1.8f;

            var gateRoot = new GameObject("ExpeditionStartGate");
            gateRoot.transform.SetParent(parent, false);
            gateRoot.transform.position = p0;
            gateRoot.transform.rotation = rot;

            var steel = TerraShaderBank.Metal(new Color(0.16f, 0.19f, 0.24f), 0.72f);
            var accent = TerraShaderBank.Solid(spec.themeColor, 0.65f, 0.25f);
            var glow = TerraShaderBank.Emissive(spec.themeColor, spec.themeColor, 3.0f);
            var whiteStripe = TerraShaderBank.Solid(new Color(0.95f, 0.97f, 1f), 0.5f);

            // Vạch kẻ caro Xuất Phát sát mặt đường
            for (int c = -5; c <= 5; c++)
            {
                DecoBox(gateRoot.transform, PrimitiveType.Cube, "CheckTile", new Vector3(c * 1.45f, 0.075f, 0f),
                    new Vector3(1.1f, 0.02f, 1.8f), Quaternion.identity, (c % 2 == 0) ? whiteStripe : steel);
            }

            // Hai trụ tháp nghiêng kiểu Cổng Viễn Chinh Khoa Học
            foreach (float sx in new[] { -1f, 1f })
            {
                DecoBox(gateRoot.transform, PrimitiveType.Cube, "GateTower", new Vector3(sx * hw, 4.5f, 0f),
                    new Vector3(1.35f, 9.0f, 1.55f), Quaternion.Euler(0f, 0f, -sx * 5f), steel);
                DecoBox(gateRoot.transform, PrimitiveType.Cube, "TowerGlow", new Vector3(sx * (hw - 0.55f), 4.5f, 0f),
                    new Vector3(0.22f, 7.6f, 0.35f), Quaternion.Euler(0f, 0f, -sx * 5f), glow);
            }
            DecoBox(gateRoot.transform, PrimitiveType.Cube, "OverheadBridge", new Vector3(0f, 8.6f, 0f),
                new Vector3(hw * 2f + 2.2f, 1.35f, 1.65f), Quaternion.identity, steel);
            DecoBox(gateRoot.transform, PrimitiveType.Cube, "BannerGlowBar", new Vector3(0f, 8.6f, -0.88f),
                new Vector3(hw * 1.75f, 0.55f, 0.12f), Quaternion.identity, glow);
            DecoBox(gateRoot.transform, PrimitiveType.Cube, "BannerTopTrim", new Vector3(0f, 9.42f, 0f),
                new Vector3(hw * 1.5f, 0.35f, 1.8f), Quaternion.identity, accent);
        }

        static void BuildTrackStructures(Transform parent, BiomeSplineTrack track)
        {
            var spec = track.spec;
            float hw = spec.roadHalfWidth + 2.2f;
            var holder = new GameObject("BiomeLandmarkArches");
            holder.transform.SetParent(parent, false);

            foreach (var st in spec.structures)
            {
                int iStart = track.ParamToIndex(st.sStart);
                int iEnd = track.ParamToIndex(st.sEnd);
                int steps = Mathf.Max(4, track.SignedIndexDelta(iStart, iEnd));

                for (int k = 0; k <= steps; k += 5)
                {
                    int idx = track.WrapIndex(iStart + k);
                    Vector3 p = track.positions[idx];
                    Quaternion rot = Quaternion.LookRotation(track.forwards[idx], Vector3.up);

                    if (st.style == 0)
                    {
                        // Hầm Mái Vòm Gỗ Chống Tuyết Lở Bắc Cực
                        var wood = TerraShaderBank.Solid(new Color(0.42f, 0.26f, 0.14f), 0.3f);
                        var snowRoof = TerraShaderBank.Solid(new Color(0.94f, 0.97f, 1f), 0.45f);
                        var beacon = TerraShaderBank.Emissive(new Color(1f, 0.68f, 0.18f), new Color(1f, 0.68f, 0.18f), 2.4f);
                        DecoBox(holder.transform, PrimitiveType.Cube, "TimberColL", p - track.rights[idx] * hw + Vector3.up * 3.4f, new Vector3(0.85f, 6.8f, 0.95f), rot, wood);
                        DecoBox(holder.transform, PrimitiveType.Cube, "TimberColR", p + track.rights[idx] * hw + Vector3.up * 3.4f, new Vector3(0.85f, 6.8f, 0.95f), rot, wood);
                        DecoBox(holder.transform, PrimitiveType.Cube, "ShedBeam", p + Vector3.up * 6.9f, new Vector3(hw * 2f + 2f, 0.75f, 3.6f), rot, wood);
                        DecoBox(holder.transform, PrimitiveType.Cube, "SnowCap", p + Vector3.up * 7.45f, new Vector3(hw * 2f + 2.4f, 0.45f, 3.8f), rot, snowRoof);
                        DecoBox(holder.transform, PrimitiveType.Sphere, "WarmLamp", p + Vector3.up * 6.35f, new Vector3(0.45f, 0.35f, 0.45f), rot, beacon);
                    }
                    else if (st.style == 1)
                    {
                        // Hành Lang Cổng Đền Đá Rêu Phong Rừng Mưa & Đuốc Ngọc Lục Bảo
                        var templeStone = TerraShaderBank.Solid(new Color(0.44f, 0.48f, 0.38f), 0.25f);
                        var jadeFire = TerraShaderBank.Emissive(new Color(0.22f, 1f, 0.55f), new Color(0.22f, 1f, 0.55f), 3.2f);
                        DecoBox(holder.transform, PrimitiveType.Cube, "TemplePillarL", p - track.rights[idx] * hw + Vector3.up * 3.8f, new Vector3(1.5f, 7.6f, 1.5f), rot, templeStone);
                        DecoBox(holder.transform, PrimitiveType.Cube, "TemplePillarR", p + track.rights[idx] * hw + Vector3.up * 3.8f, new Vector3(1.5f, 7.6f, 1.5f), rot, templeStone);
                        if (k % 10 == 0)
                            DecoBox(holder.transform, PrimitiveType.Cube, "TempleLintel", p + Vector3.up * 7.8f, new Vector3(hw * 2f + 3f, 1.2f, 1.8f), rot, templeStone);
                        DecoBox(holder.transform, PrimitiveType.Sphere, "JadeTorchL", p - track.rights[idx] * (hw - 0.3f) + Vector3.up * 5.2f, new Vector3(0.65f, 0.85f, 0.65f), rot, jadeFire);
                        DecoBox(holder.transform, PrimitiveType.Sphere, "JadeTorchR", p + track.rights[idx] * (hw - 0.3f) + Vector3.up * 5.2f, new Vector3(0.65f, 0.85f, 0.65f), rot, jadeFire);
                    }
                    else if (st.style == 2)
                    {
                        // Vòm Xương Sườn Hắc Diện Thạch Qua Sông Dung Nham
                        var obsidian = TerraShaderBank.Solid(new Color(0.12f, 0.10f, 0.13f), 0.68f, 0.3f);
                        var magmaVein = TerraShaderBank.Emissive(new Color(1f, 0.30f, 0.04f), new Color(1f, 0.34f, 0.05f), 3.2f);
                        DecoBox(holder.transform, PrimitiveType.Cube, "ObsidianRibL", p - track.rights[idx] * hw + Vector3.up * 3.6f, new Vector3(1.1f, 7.6f, 1.1f), rot * Quaternion.Euler(0f, 0f, -16f), obsidian);
                        DecoBox(holder.transform, PrimitiveType.Cube, "ObsidianRibR", p + track.rights[idx] * hw + Vector3.up * 3.6f, new Vector3(1.1f, 7.6f, 1.1f), rot * Quaternion.Euler(0f, 0f, 16f), obsidian);
                        DecoBox(holder.transform, PrimitiveType.Sphere, "LavaOrbL", p - track.rights[idx] * (hw - 0.8f) + Vector3.up * 6.8f, new Vector3(0.7f, 0.7f, 0.7f), rot, magmaVein);
                        DecoBox(holder.transform, PrimitiveType.Sphere, "LavaOrbR", p + track.rights[idx] * (hw - 0.8f) + Vector3.up * 6.8f, new Vector3(0.7f, 0.7f, 0.7f), rot, magmaVein);
                    }
                    else
                    {
                        // Đại Hoàng Môn Cột Đá Obelisk Sa Mạc
                        var sandstone = TerraShaderBank.Solid(new Color(0.88f, 0.70f, 0.42f), 0.28f);
                        var goldMat = TerraShaderBank.Emissive(new Color(1f, 0.82f, 0.22f), new Color(1f, 0.78f, 0.18f), 2.2f);
                        DecoBox(holder.transform, PrimitiveType.Cube, "ObeliskL", p - track.rights[idx] * (hw + 0.6f) + Vector3.up * 4.8f, new Vector3(1.65f, 9.6f, 1.65f), rot, sandstone);
                        DecoBox(holder.transform, PrimitiveType.Cube, "ObeliskR", p + track.rights[idx] * (hw + 0.6f) + Vector3.up * 4.8f, new Vector3(1.65f, 9.6f, 1.65f), rot, sandstone);
                        DecoBox(holder.transform, PrimitiveType.Sphere, "SunCrestL", p - track.rights[idx] * (hw + 0.6f) + Vector3.up * 9.9f, new Vector3(1.1f, 1.1f, 1.1f), rot, goldMat);
                        DecoBox(holder.transform, PrimitiveType.Sphere, "SunCrestR", p + track.rights[idx] * (hw + 0.6f) + Vector3.up * 9.9f, new Vector3(1.1f, 1.1f, 1.1f), rot, goldMat);
                    }
                }
            }
        }

        static void BuildRampsBoostsAndCrystals(Transform parent, BiomeSplineTrack track, List<TrackInteractiveItem> itemsOut)
        {
            var spec = track.spec;
            var folder = new GameObject("TrackInteractiveProps").transform;
            folder.SetParent(parent, false);

            var rampMat = TerraShaderBank.Solid(spec.themeColor, 0.6f, 0.25f);
            var glowMat = TerraShaderBank.Emissive(spec.themeColor, spec.themeColor, 3.2f);
            var crystalMat = TerraShaderBank.Emissive(spec.secondaryColor, spec.secondaryColor, 3.4f);

            // 1. Dốc phóng địa hình êm ái (chiếm 55% bề ngang giữa đường để cả người chơi muốn bay hoặc né sang 2 bên đều mượt!)
            foreach (float rs in spec.jumpRamps)
            {
                int idx = track.ParamToIndex(rs);
                Vector3 pos = track.GetPoint(idx, 0f, 0.04f);
                Quaternion rot = Quaternion.LookRotation(track.forwards[idx], Vector3.up);

                var rampWedge = BuildWedgeRampMesh(6.2f, 9.5f, 1.45f);
                var rGo = new GameObject("RampBody_Kicker");
                rGo.transform.SetParent(folder, false);
                rGo.transform.position = pos;
                rGo.transform.rotation = rot;
                rGo.AddComponent<MeshFilter>().sharedMesh = rampWedge;
                rGo.AddComponent<MeshRenderer>().sharedMaterial = rampMat;
                rGo.AddComponent<MeshCollider>().sharedMesh = rampWedge;

                DecoBox(rGo.transform, PrimitiveType.Cube, "RampLipGlow", new Vector3(0f, 1.44f, 4.65f), new Vector3(6.2f, 0.12f, 0.28f), Quaternion.identity, glowMat);
            }

            // 2. Đệm Tăng Tốc Phản Lực (Boost Pads)
            foreach (float bs in spec.boostPads)
            {
                int idx = track.ParamToIndex(bs);
                Vector3 pos = track.GetPoint(idx, 0f, 0.09f);
                Quaternion rot = Quaternion.LookRotation(track.forwards[idx], Vector3.up);

                var padGo = new GameObject("BoostPad_Zone");
                padGo.transform.SetParent(folder, false);
                padGo.transform.position = pos;
                padGo.transform.rotation = rot;

                DecoBox(padGo.transform, PrimitiveType.Cube, "PadStrip1", new Vector3(0f, 0f, -1.2f), new Vector3(5.6f, 0.06f, 0.75f), Quaternion.identity, glowMat);
                DecoBox(padGo.transform, PrimitiveType.Cube, "PadStrip2", new Vector3(0f, 0f, 0f), new Vector3(5.0f, 0.06f, 0.75f), Quaternion.identity, glowMat);
                DecoBox(padGo.transform, PrimitiveType.Cube, "PadStrip3", new Vector3(0f, 0f, 1.2f), new Vector3(4.4f, 0.06f, 0.75f), Quaternion.identity, glowMat);

                var trig = padGo.AddComponent<BoxCollider>();
                trig.isTrigger = true;
                trig.size = new Vector3(6.2f, 2.5f, 4.2f);
                var item = padGo.AddComponent<TrackInteractiveItem>();
                item.isBoostPad = true;
                itemsOut.Add(item);
            }

            // 3. Cụm Tinh Thể Nguyên Tố (+25 Xu Viễn Chinh + Nạp Turbo & Hồi Kỹ năng!)
            foreach (float cs in spec.crystalClusters)
            {
                int idx = track.ParamToIndex(cs);
                for (int lane = -1; lane <= 1; lane++)
                {
                    Vector3 pos = track.GetPoint(idx + lane * 2, lane * 3.4f, 1.15f);
                    var cGo = new GameObject("CrystalPickup");
                    cGo.transform.SetParent(folder, false);
                    cGo.transform.position = pos;

                    var gem = DecoBox(cGo.transform, PrimitiveType.Cube, "CrystalGem", Vector3.zero, new Vector3(0.68f, 0.98f, 0.68f), Quaternion.Euler(35f, 45f, 35f), crystalMat);
                    var halo = DecoBox(cGo.transform, PrimitiveType.Cylinder, "CrystalRing", Vector3.zero, new Vector3(1.25f, 0.03f, 1.25f), Quaternion.identity, glowMat);

                    var spCol = cGo.AddComponent<SphereCollider>();
                    spCol.isTrigger = true;
                    spCol.radius = 1.65f;
                    var item = cGo.AddComponent<TrackInteractiveItem>();
                    item.isCrystal = true;
                    itemsOut.Add(item);
                }
            }
        }

        static Mesh BuildWedgeRampMesh(float width, float length, float height)
        {
            float hw = width * 0.5f;
            float hl = length * 0.5f;
            Vector3[] v =
            {
                new Vector3(-hw, -0.15f, -hl),
                new Vector3( hw, -0.15f, -hl),
                new Vector3(-hw, height,  hl),
                new Vector3( hw, height,  hl),
                new Vector3(-hw, -0.15f,  hl),
                new Vector3( hw, -0.15f,  hl),
            };
            int[] t =
            {
                0, 2, 1, 1, 2, 3, // Mặt dốc lên mượt
                2, 4, 3, 3, 4, 5, // Mặt sau
                0, 4, 2,          // Hông trái
                1, 3, 5           // Hông phải
            };
            var m = new Mesh { name = "RampWedge" };
            m.vertices = v;
            m.triangles = t;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        // =================== QUẦN THỂ CẢNH QUAN 3D RIÊNG CHO TỪNG BẢN ĐỒ ===================
        static void PopulateBiomeLandmarksAndScenery(Transform parent, BiomeSplineTrack track)
        {
            var spec = track.spec;
            var scenery = new GameObject("BiomeScenery3D").transform;
            scenery.SetParent(parent, false);
            Random.State prevState = Random.state;
            Random.InitState(1000 + (int)spec.id * 777);

            float safeClear = spec.roadHalfWidth + 6.5f;

            // Đặt điểm nhấn trung tâm hoành tráng cho từng bản đồ trước
            if (spec.id == BiomeId.VolcanoCaldera)
            {
                // Núi lửa đang phun trào sừng sững ở tâm vòng đua (195, 0, 5)!
                var basalt = TerraShaderBank.Solid(new Color(0.14f, 0.11f, 0.12f), 0.25f);
                var lava = TerraShaderBank.Emissive(new Color(1f, 0.34f, 0.04f), new Color(1f, 0.38f, 0.06f), 4.0f);
                for (int r = 0; r < 14; r++)
                {
                    float ang = (r / 14f) * Mathf.PI * 2f;
                    Vector3 spirePos = new Vector3(195f + Mathf.Cos(ang) * 92f, 8f, 5f + Mathf.Sin(ang) * 92f);
                    DecoBox(scenery, PrimitiveType.Cube, "CraterRimSpire", spirePos,
                        new Vector3(26f, Random.Range(26f, 44f), 22f), Quaternion.Euler(Random.Range(-14f, 14f), ang * Mathf.Rad2Deg, Random.Range(-10f, 10f)), basalt);
                }
                // Cột dung nham phun cao giữa lòng hố lửa!
                DecoBox(scenery, PrimitiveType.Cylinder, "CentralLavaFountain", new Vector3(195f, 18f, 5f), new Vector3(16f, 22f, 16f), Quaternion.identity, lava);
                DecoBox(scenery, PrimitiveType.Sphere, "LavaCrownBurst", new Vector3(195f, 40f, 5f), new Vector3(32f, 18f, 32f), Quaternion.identity, lava);
            }
            else if (spec.id == BiomeId.RainforestJungle)
            {
                // Kim Tự Tháp Đền Đá Cổ Đại khổng lồ giữa thung lũng rừng mưa (-190, 0, -10)
                var stone = TerraShaderBank.Solid(new Color(0.42f, 0.46f, 0.36f), 0.25f);
                var jade = TerraShaderBank.Emissive(new Color(0.20f, 1f, 0.54f), new Color(0.20f, 1f, 0.54f), 3.0f);
                Vector3 pyr = new Vector3(-195f, -2f, 15f);
                for (int step = 0; step < 5; step++)
                {
                    float w = 68f - step * 11f;
                    DecoBox(scenery, PrimitiveType.Cube, "GreatPyramidStep", pyr + new Vector3(0f, step * 6.5f + 3f, 0f), new Vector3(w, 6.5f, w), Quaternion.identity, stone);
                }
                DecoBox(scenery, PrimitiveType.Sphere, "PyramidBeacon", pyr + new Vector3(0f, 38f, 0f), new Vector3(10f, 10f, 10f), Quaternion.identity, jade);
            }
            else if (spec.id == BiomeId.ArcticFrost)
            {
                // Trạm Nghiên Cứu Địa Cực Mái Vòm & Tinh Thể Băng Đại Ngàn giữa lòng thung lũng (185, 0, -15)
                var domeMat = TerraShaderBank.Solid(new Color(0.92f, 0.96f, 1f), 0.65f);
                var orangeMat = TerraShaderBank.Solid(new Color(0.96f, 0.44f, 0.12f), 0.6f);
                var iceCrystal = TerraShaderBank.Emissive(new Color(0.35f, 0.88f, 1f), new Color(0.22f, 0.82f, 1f), 2.4f);
                Vector3 stPos = new Vector3(195f, -1f, -15f);
                DecoBox(scenery, PrimitiveType.Sphere, "PolarGeoDomeMain", stPos + new Vector3(0f, 6f, 0f), new Vector3(36f, 26f, 36f), Quaternion.identity, domeMat);
                DecoBox(scenery, PrimitiveType.Cylinder, "DomeBand", stPos + new Vector3(0f, 3f, 0f), new Vector3(38f, 2.5f, 38f), Quaternion.identity, orangeMat);
                DecoBox(scenery, PrimitiveType.Cube, "GiantIceMonolith", stPos + new Vector3(45f, 18f, 35f), new Vector3(14f, 42f, 14f), Quaternion.Euler(14f, 25f, -8f), iceCrystal);
            }
            else if (spec.id == BiomeId.ScorchingDesert)
            {
                // Kim Tự Tháp Vàng Sa Mạc & Ốc Đảo Xanh Rợp Bóng Cọ
                var goldStone = TerraShaderBank.Solid(new Color(0.90f, 0.72f, 0.40f), 0.3f);
                var sunCap = TerraShaderBank.Emissive(new Color(1f, 0.84f, 0.22f), new Color(1f, 0.80f, 0.18f), 2.5f);
                Vector3 pCenter = new Vector3(195f, -2f, 15f);
                for (int s = 0; s < 6; s++)
                {
                    float sz = 78f - s * 12f;
                    DecoBox(scenery, PrimitiveType.Cube, "DesertPyramidTier", pCenter + new Vector3(0f, s * 6f + 3f, 0f), new Vector3(sz, 6f, sz), Quaternion.Euler(0f, 22f, 0f), goldStone);
                }
                DecoBox(scenery, PrimitiveType.Cube, "GoldenApex", pCenter + new Vector3(0f, 40f, 0f), new Vector3(11f, 8f, 11f), Quaternion.Euler(0f, 22f, 0f), sunCap);
            }

            // Rải 160 vật thể môi trường dọc hai bên hành lang đường đua (đảm bảo cách xa mặt đường >= safeClear!)
            for (int i = 0; i < track.sampleCount; i += 3)
            {
                float side = (i % 2 == 0) ? 1f : -1f;
                float offset = Random.Range(safeClear + 3f, safeClear + 46f);
                Vector3 candidate = track.GetPoint(i, side * offset, -0.6f);

                // Kiểm tra không đè lên đoạn đường khác
                int nearest = track.FindClosestIndex(candidate);
                Vector2 flatCand = new Vector2(candidate.x, candidate.z);
                Vector2 flatRoad = new Vector2(track.positions[nearest].x, track.positions[nearest].z);
                if (Vector2.Distance(flatCand, flatRoad) < safeClear) continue;

                float scale = Random.Range(0.85f, 1.45f);
                SpawnBiomeProp(scenery, spec.id, candidate, scale, i);
            }

            Random.state = prevState;
        }

        static void SpawnBiomeProp(Transform parent, BiomeId biome, Vector3 pos, float scale, int seed)
        {
            switch (biome)
            {
                case BiomeId.ArcticFrost:
                    if (seed % 5 == 0)
                    {
                        // Cụm tinh thể băng phát sáng xanh
                        var iceMat = TerraShaderBank.Emissive(new Color(0.45f, 0.88f, 1f), new Color(0.20f, 0.78f, 1f), 2.0f);
                        DecoBox(parent, PrimitiveType.Cube, "IceCrystal", pos + Vector3.up * (2.6f * scale),
                            new Vector3(1.6f * scale, 6.2f * scale, 1.6f * scale), Quaternion.Euler(14f, seed * 37f, -12f), iceMat);
                    }
                    else
                    {
                        // Cây thông Bắc Cực phủ tuyết trắng
                        var trunk = TerraShaderBank.Solid(new Color(0.32f, 0.20f, 0.12f), 0.2f);
                        var pine = TerraShaderBank.Solid(new Color(0.14f, 0.36f, 0.28f), 0.25f);
                        var snow = TerraShaderBank.Solid(new Color(0.94f, 0.97f, 1f), 0.45f);
                        DecoBox(parent, PrimitiveType.Cylinder, "SpruceTrunk", pos + Vector3.up * (1.8f * scale), new Vector3(0.6f * scale, 1.8f * scale, 0.6f * scale), Quaternion.identity, trunk);
                        DecoBox(parent, PrimitiveType.Cube, "SpruceCrown1", pos + Vector3.up * (4.2f * scale), new Vector3(3.6f * scale, 2.8f * scale, 3.6f * scale), Quaternion.Euler(0f, 25f, 0f), pine);
                        DecoBox(parent, PrimitiveType.Cube, "SnowTop", pos + Vector3.up * (6.2f * scale), new Vector3(2.4f * scale, 2.0f * scale, 2.4f * scale), Quaternion.Euler(0f, 55f, 0f), snow);
                    }
                    break;

                case BiomeId.RainforestJungle:
                    if (seed % 7 == 0)
                    {
                        // Tượng đá cổ rêu phong trong rừng
                        var stone = TerraShaderBank.Solid(new Color(0.38f, 0.44f, 0.34f), 0.25f);
                        var eyeGlow = TerraShaderBank.Emissive(new Color(0.24f, 1f, 0.56f), new Color(0.24f, 1f, 0.56f), 2.6f);
                        DecoBox(parent, PrimitiveType.Cube, "JungleTotem", pos + Vector3.up * (2.8f * scale), new Vector3(2.2f * scale, 5.6f * scale, 2.2f * scale), Quaternion.Euler(0f, seed * 29f, 0f), stone);
                        DecoBox(parent, PrimitiveType.Sphere, "TotemRune", pos + Vector3.up * (4.2f * scale), new Vector3(0.9f * scale, 0.9f * scale, 0.9f * scale), Quaternion.identity, eyeGlow);
                    }
                    else
                    {
                        // Cây cổ thụ tán rộng nhiều tầng Rừng Mưa Nhiệt Đới
                        var bark = TerraShaderBank.Solid(new Color(0.34f, 0.22f, 0.13f), 0.2f);
                        var canopy1 = TerraShaderBank.Solid(new Color(0.12f, 0.46f, 0.18f), 0.3f);
                        var canopy2 = TerraShaderBank.Solid(new Color(0.20f, 0.60f, 0.24f), 0.32f);
                        DecoBox(parent, PrimitiveType.Cylinder, "RainTreeTrunk", pos + Vector3.up * (3.6f * scale), new Vector3(1.1f * scale, 3.6f * scale, 1.1f * scale), Quaternion.identity, bark);
                        DecoBox(parent, PrimitiveType.Sphere, "CanopyMain", pos + Vector3.up * (7.8f * scale), new Vector3(7.2f * scale, 3.4f * scale, 7.2f * scale), Quaternion.identity, canopy1);
                        DecoBox(parent, PrimitiveType.Sphere, "CanopyUpper", pos + new Vector3(1.2f, 9.6f * scale, 0.8f), new Vector3(5.2f * scale, 2.6f * scale, 5.2f * scale), Quaternion.identity, canopy2);
                    }
                    break;

                case BiomeId.VolcanoCaldera:
                    var obs = TerraShaderBank.Solid(new Color(0.13f, 0.11f, 0.13f), 0.45f, 0.2f);
                    var ember = TerraShaderBank.Emissive(new Color(1f, 0.32f, 0.04f), new Color(1f, 0.36f, 0.04f), 3.0f);
                    DecoBox(parent, PrimitiveType.Cube, "BasaltColumn", pos + Vector3.up * (3.4f * scale),
                        new Vector3(2.2f * scale, 7.5f * scale, 2.2f * scale), Quaternion.Euler(Random.Range(-15f, 15f), seed * 41f, Random.Range(-12f, 12f)), obs);
                    if (seed % 4 == 0)
                    {
                        DecoBox(parent, PrimitiveType.Cylinder, "MagmaGeyserPool", pos + Vector3.up * 0.35f, new Vector3(4.2f * scale, 0.2f, 4.2f * scale), Quaternion.identity, ember);
                    }
                    break;

                case BiomeId.ScorchingDesert:
                    if (seed % 4 == 0)
                    {
                        // Cây cọ Ốc Đảo Sa Mạc
                        var palmBark = TerraShaderBank.Solid(new Color(0.48f, 0.34f, 0.18f), 0.2f);
                        var palmLeaf = TerraShaderBank.Solid(new Color(0.22f, 0.62f, 0.26f), 0.35f);
                        DecoBox(parent, PrimitiveType.Cylinder, "PalmTrunk", pos + Vector3.up * (3.5f * scale), new Vector3(0.65f * scale, 3.5f * scale, 0.65f * scale), Quaternion.Euler(6f, seed * 20f, 0f), palmBark);
                        for (int f = 0; f < 5; f++)
                        {
                            Quaternion fRot = Quaternion.Euler(26f, f * 72f, 0f);
                            DecoBox(parent, PrimitiveType.Cube, "PalmFrond", pos + Vector3.up * (6.9f * scale) + fRot * Vector3.forward * (1.8f * scale),
                                new Vector3(0.85f * scale, 0.18f, 3.4f * scale), fRot, palmLeaf);
                        }
                    }
                    else if (seed % 3 == 0)
                    {
                        // Xương rồng Saguaro Sa Mạc
                        var cactus = TerraShaderBank.Solid(new Color(0.20f, 0.54f, 0.24f), 0.3f);
                        DecoBox(parent, PrimitiveType.Capsule, "CactusMain", pos + Vector3.up * (2.6f * scale), new Vector3(0.95f * scale, 2.6f * scale, 0.95f * scale), Quaternion.identity, cactus);
                        DecoBox(parent, PrimitiveType.Capsule, "CactusArmL", pos + new Vector3(-0.9f * scale, 3.1f * scale, 0f), new Vector3(0.6f * scale, 1.1f * scale, 0.6f * scale), Quaternion.identity, cactus);
                        DecoBox(parent, PrimitiveType.Capsule, "CactusArmR", pos + new Vector3(0.9f * scale, 2.5f * scale, 0f), new Vector3(0.6f * scale, 0.9f * scale, 0.6f * scale), Quaternion.identity, cactus);
                    }
                    else
                    {
                        // Tảng đá sa thạch đỏ Mesa
                        var mesa = TerraShaderBank.Solid(new Color(0.78f, 0.44f, 0.24f), 0.22f);
                        DecoBox(parent, PrimitiveType.Cube, "RedSandstoneMesa", pos + Vector3.up * (2.8f * scale),
                            new Vector3(4.8f * scale, 5.8f * scale, 3.8f * scale), Quaternion.Euler(0f, seed * 31f, 4f), mesa);
                    }
                    break;
            }
        }

        static ParticleSystem BuildBiomeWeatherParticles(Transform parent, BiomeTrackSpec spec)
        {
            var go = new GameObject("BiomeWeatherVFX");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 900;

            var emission = ps.emission;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(72f, 26f, 72f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;

            var rend = go.GetComponent<ParticleSystemRenderer>();

            switch (spec.id)
            {
                case BiomeId.ArcticFrost:
                    main.startLifetime = 4.2f;
                    main.startSpeed = 0f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
                    main.startColor = new Color(0.95f, 0.98f, 1f, 0.85f);
                    emission.rateOverTime = 180f;
                    vel.x = -4.5f; vel.y = -6.8f; vel.z = -2.5f;
                    rend.sharedMaterial = TerraShaderBank.ParticleMat(Color.white, false);
                    break;

                case BiomeId.RainforestJungle:
                    main.startLifetime = 1.4f;
                    main.startSpeed = 0f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.18f);
                    main.startColor = new Color(0.75f, 0.92f, 0.88f, 0.55f);
                    emission.rateOverTime = 320f;
                    vel.x = -2.2f; vel.y = -24f; vel.z = -3.0f;
                    rend.renderMode = ParticleSystemRenderMode.Stretch;
                    rend.lengthScale = 5.5f;
                    rend.sharedMaterial = TerraShaderBank.ParticleMat(new Color(0.8f, 0.95f, 1f, 0.6f), false);
                    break;

                case BiomeId.VolcanoCaldera:
                    main.startLifetime = 4.0f;
                    main.startSpeed = 0f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.38f);
                    main.startColor = new Color(1f, 0.46f, 0.08f, 0.92f);
                    emission.rateOverTime = 140f;
                    vel.x = 3.2f; vel.y = 3.8f; vel.z = 1.8f; // Tàn lửa bay bốc lên trời từ miệng núi lửa!
                    rend.sharedMaterial = TerraShaderBank.ParticleMat(new Color(1f, 0.5f, 0.1f), true);
                    break;

                default:
                    main.startLifetime = 3.2f;
                    main.startSpeed = 0f;
                    main.startSize = new ParticleSystem.MinMaxCurve(0.65f, 1.65f);
                    main.startColor = new Color(0.95f, 0.78f, 0.46f, 0.28f);
                    emission.rateOverTime = 130f;
                    vel.x = 14f; vel.y = -1.2f; vel.z = 5f; // Gió bão cát thổi ngang sa mạc
                    rend.sharedMaterial = TerraShaderBank.ParticleMat(new Color(0.95f, 0.80f, 0.50f, 0.35f), false);
                    break;
            }
            return ps;
        }

        static void AddQuadIdx(List<int> tris, int a, int b, int c, int d)
        {
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(a); tris.Add(c); tris.Add(d);
        }

        static GameObject DecoBox(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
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
            go.transform.localRotation = rot;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }
    }
}
