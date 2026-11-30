using System.Collections.Generic;
using UnityEngine;

namespace TerraRush
{
    public class BiomeSplineTrack
    {
        public readonly BiomeTrackSpec spec;
        public readonly int sampleCount;
        public readonly Vector3[] positions;
        public readonly Vector3[] forwards;
        public readonly Vector3[] rights;
        public readonly float[] cumulativeDist;
        public readonly float[] splineParam;
        public readonly SurfaceKind[] surfaceKinds;
        public readonly string[] surfaceWarnings;
        public readonly float totalLength;
        public Bounds trackBounds;

        public BiomeSplineTrack(BiomeTrackSpec spec, int samplesPerSegment = 48)
        {
            this.spec = spec;
            int segCount = spec.controlPoints.Length;
            sampleCount = segCount * samplesPerSegment;
            positions = new Vector3[sampleCount];
            forwards = new Vector3[sampleCount];
            rights = new Vector3[sampleCount];
            cumulativeDist = new float[sampleCount];
            splineParam = new float[sampleCount];
            surfaceKinds = new SurfaceKind[sampleCount];
            surfaceWarnings = new string[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float s = (i / (float)sampleCount) * segCount;
                splineParam[i] = s;
                positions[i] = EvalCatmullRomClosed(spec.controlPoints, s);
            }

            // Làm mượt nhẹ cao độ Y để xe lên xuống đồi cát / miệng núi lửa siêu êm
            float[] smoothY = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float sum = 0f;
                for (int k = -3; k <= 3; k++)
                    sum += positions[WrapIndex(i + k)].y;
                smoothY[i] = sum / 7f;
            }
            // Giữ vùng vạch xuất phát phẳng mượt tuyệt đối
            for (int i = 0; i < sampleCount; i++)
            {
                float distToStart = Mathf.Min(i, sampleCount - i) / (float)samplesPerSegment;
                float flatBlend = Mathf.Clamp01((distToStart - 0.35f) / 0.65f);
                positions[i].y = smoothY[i] * flatBlend;
            }

            trackBounds = new Bounds(positions[0], Vector3.one * 20f);
            float acc = 0f;
            for (int i = 0; i < sampleCount; i++)
            {
                Vector3 prev = positions[WrapIndex(i - 1)];
                Vector3 next = positions[WrapIndex(i + 1)];
                Vector3 fwd = (next - prev);
                if (fwd.sqrMagnitude < 0.0001f) fwd = Vector3.forward;
                fwd.Normalize();
                forwards[i] = fwd;

                Vector3 r = Vector3.Cross(Vector3.up, fwd);
                if (r.sqrMagnitude < 0.0001f) r = Vector3.right;
                rights[i] = r.normalized;

                if (i > 0) acc += Vector3.Distance(positions[i - 1], positions[i]);
                cumulativeDist[i] = acc;
                trackBounds.Encapsulate(positions[i]);

                // Gán loại mặt đường đặc trưng cho từng đoạn
                float sVal = splineParam[i];
                surfaceKinds[i] = SurfaceKind.StandardTrail;
                surfaceWarnings[i] = "";
                foreach (var z in spec.surfaceZones)
                {
                    if (sVal >= z.sStart && sVal <= z.sEnd)
                    {
                        surfaceKinds[i] = z.kind;
                        surfaceWarnings[i] = z.warningLabel;
                        break;
                    }
                }
            }
            totalLength = acc + Vector3.Distance(positions[sampleCount - 1], positions[0]);
        }

        public int WrapIndex(int idx)
        {
            int m = idx % sampleCount;
            return m < 0 ? m + sampleCount : m;
        }

        public int ParamToIndex(float s)
        {
            int segs = spec.controlPoints.Length;
            float norm = (s % segs) / segs;
            if (norm < 0f) norm += 1f;
            return WrapIndex(Mathf.RoundToInt(norm * sampleCount));
        }

        public Vector3 GetPoint(int idx, float lateralOffset = 0f, float upOffset = 0f)
        {
            int w = WrapIndex(idx);
            return positions[w] + rights[w] * lateralOffset + Vector3.up * upOffset;
        }

        public int FindClosestIndex(Vector3 worldPos, int hintIndex = -1)
        {
            int best = 0;
            float bestSq = float.MaxValue;
            if (hintIndex >= 0)
            {
                for (int d = -36; d <= 36; d++)
                {
                    int idx = WrapIndex(hintIndex + d);
                    float sq = (positions[idx] - worldPos).sqrMagnitude;
                    if (sq < bestSq) { bestSq = sq; best = idx; }
                }
                if (bestSq < 900f) return best;
            }

            for (int i = 0; i < sampleCount; i++)
            {
                float sq = (positions[i] - worldPos).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = i; }
            }
            return best;
        }

        public int SignedIndexDelta(int fromIdx, int toIdx)
        {
            int d = WrapIndex(toIdx) - WrapIndex(fromIdx);
            if (d > sampleCount / 2) d -= sampleCount;
            if (d < -sampleCount / 2) d += sampleCount;
            return d;
        }

        public float CurvatureAt(int idx, int lookAhead = 8)
        {
            Vector3 f0 = forwards[WrapIndex(idx)];
            Vector3 f1 = forwards[WrapIndex(idx + lookAhead)];
            f0.y = 0f; f1.y = 0f;
            return Vector3.Angle(f0.normalized, f1.normalized);
        }

        static Vector3 EvalCatmullRomClosed(Vector3[] pts, float s)
        {
            int n = pts.Length;
            int i1 = Mathf.FloorToInt(s) % n;
            if (i1 < 0) i1 += n;
            float t = s - Mathf.Floor(s);

            int i0 = (i1 - 1 + n) % n;
            int i2 = (i1 + 1) % n;
            int i3 = (i1 + 2) % n;

            Vector3 p0 = pts[i0], p1 = pts[i1], p2 = pts[i2], p3 = pts[i3];
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }
    }
}
