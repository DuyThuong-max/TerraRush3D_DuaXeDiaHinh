using UnityEngine;
using UnityEngine.UI;

namespace TerraRush
{
    /// <summary>
    /// Biểu đồ Radar Ngũ Giác Hologram 5 trục (Tốc Độ, Gia Tốc, Bám Đường, Kháng Địa Hình, Nạp Turbo)
    /// tự động co giãn mượt mà khi người chơi đổi xe hoặc bấm nâng cấp phụ tùng!
    /// </summary>
    public class RadarPolygonGraphic : MaskableGraphic
    {
        readonly float[] currentVals = { 0.7f, 0.7f, 0.7f, 0.7f, 0.7f };
        readonly float[] targetVals = { 0.7f, 0.7f, 0.7f, 0.7f, 0.7f };
        public Color fillColor = new Color(0.18f, 0.86f, 1.00f, 0.36f);
        public Color outlineColor = new Color(0.28f, 0.94f, 1.00f, 0.95f);
        public Color webColor = new Color(0.45f, 0.65f, 0.85f, 0.22f);

        public void SetValues(float[] fiveAxes)
        {
            if (fiveAxes == null || fiveAxes.Length < 5) return;
            for (int i = 0; i < 5; i++)
                targetVals[i] = Mathf.Clamp(fiveAxes[i], 0.15f, 1.0f);
            SetVerticesDirty();
        }

        void Update()
        {
            bool changed = false;
            for (int i = 0; i < 5; i++)
            {
                if (Mathf.Abs(currentVals[i] - targetVals[i]) > 0.002f)
                {
                    currentVals[i] = Mathf.Lerp(currentVals[i], targetVals[i], Time.unscaledDeltaTime * 9f);
                    changed = true;
                }
            }
            if (changed) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            Vector2 center = r.center;
            float radius = Mathf.Min(r.width, r.height) * 0.44f;

            // 1. Vẽ 3 vòng lưới ngũ giác đồng tâm + 5 tia trục
            float[] rings = { 0.35f, 0.68f, 1.0f };
            foreach (float rg in rings)
            {
                for (int i = 0; i < 5; i++)
                {
                    Vector2 p0 = AxisPoint(center, radius * rg, i);
                    Vector2 p1 = AxisPoint(center, radius * rg, (i + 1) % 5);
                    AddLine(vh, p0, p1, 1.4f, webColor);
                }
            }
            for (int i = 0; i < 5; i++)
                AddLine(vh, center, AxisPoint(center, radius, i), 1.2f, webColor);

            // 2. Vẽ miền đa giác thông số xe đã độ
            int baseVert = vh.currentVertCount;
            vh.AddVert(center, fillColor, Vector2.zero);
            for (int i = 0; i < 5; i++)
                vh.AddVert(AxisPoint(center, radius * currentVals[i], i), fillColor, Vector2.zero);

            for (int i = 0; i < 5; i++)
                vh.AddTriangle(baseVert, baseVert + 1 + i, baseVert + 1 + ((i + 1) % 5));

            // 3. Viền phát sáng đa giác
            for (int i = 0; i < 5; i++)
            {
                Vector2 p0 = AxisPoint(center, radius * currentVals[i], i);
                Vector2 p1 = AxisPoint(center, radius * currentVals[(i + 1) % 5], (i + 1) % 5);
                AddLine(vh, p0, p1, 2.6f, outlineColor);
            }
        }

        static Vector2 AxisPoint(Vector2 center, float dist, int idx)
        {
            float ang = (90f - idx * 72f) * Mathf.Deg2Rad;
            return center + new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist);
        }

        static void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color col)
        {
            Vector2 dir = (b - a);
            if (dir.sqrMagnitude < 0.001f) return;
            dir.Normalize();
            Vector2 n = new Vector2(-dir.y, dir.x) * (thickness * 0.5f);
            int idx = vh.currentVertCount;
            vh.AddVert(a - n, col, Vector2.zero);
            vh.AddVert(a + n, col, Vector2.zero);
            vh.AddVert(b + n, col, Vector2.zero);
            vh.AddVert(b - n, col, Vector2.zero);
            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx, idx + 2, idx + 3);
        }
    }
}
