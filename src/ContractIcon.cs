using UnityEngine;

namespace TaxmanContracts
{
    /// <summary>
    /// The small signed form that marks the Intact Delivery valuable, under the crosshair and on the sheet.
    /// Drawn once in white, so that each place gives it its own colour.
    /// </summary>
    internal static class ContractIcon
    {
        private const int Size = 96, Samples = 3;

        private static Texture2D _page, _cut;

        /// <summary>The whole page, for the shadow and the dark lines.</summary>
        public static Texture2D Page => _page != null ? _page : _page = Make(false);

        /// <summary>The page with its folded corner and its check mark cut out.</summary>
        public static Texture2D Cut => _cut != null ? _cut : _cut = Make(true);

        private static Texture2D Make(bool cut)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            var px = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int inside = 0;
                    for (int i = 0; i < Samples * Samples; i++)
                    {
                        // The shape is described on a 24 x 24 grid, y down.
                        float u = (x + (i % Samples + 0.5f) / Samples) * 24f / Size;
                        float v = 24f - (y + (i / Samples + 0.5f) / Samples) * 24f / Size;
                        if (Filled(new Vector2(u, v), cut)) inside++;
                    }
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)(255 * inside / (Samples * Samples)));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        private static bool Filled(Vector2 p, bool cut)
        {
            // A page with its top right corner folded.
            if (p.x < 4f || p.x > 20f || p.y < 1f || p.y > 23f || p.x - p.y > 14f) return false;
            if (!cut) return true;
            return !Near(p, 15f, 1f, 15f, 6f, 0.8f) && !Near(p, 15f, 6f, 20f, 6f, 0.8f)
                && !Near(p, 8f, 14.5f, 11f, 17.5f, 1.3f) && !Near(p, 11f, 17.5f, 16.5f, 11f, 1.3f);
        }

        private static bool Near(Vector2 p, float ax, float ay, float bx, float by, float distance)
        {
            var a = new Vector2(ax, ay);
            var line = new Vector2(bx, by) - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, line) / line.sqrMagnitude);
            return (p - a - line * t).sqrMagnitude < distance * distance;
        }
    }
}
