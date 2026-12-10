using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Data;

namespace LetThemEat.UI
{
    /// <summary>
    /// Procedural cartoon 64x64 icon painter for Unity IMGUI / UI without external PNG dependencies.
    /// Includes the cheeky Silver Spraypaint Can with the Brown Paper Bag behind it!
    /// </summary>
    public static class IconGenerator
    {
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        public static Texture2D GetItemIcon(ItemId id)
        {
            string key = "item_" + id;
            if (Cache.TryGetValue(key, out var tex)) return tex;

            tex = CreateCanvas(64, 64, new Color(0.11f, 0.14f, 0.22f, 1f));
            if (id == ItemId.SilverSpraypaint)
            {
                DrawSilverSpraypaintWithPaperBag(tex);
            }
            else if (id == ItemId.CarBattery)
            {
                FillRectOutline(tex, 10, 14, 44, 30, new Color(0.18f, 0.22f, 0.30f), Color.black);
                FillRectOutline(tex, 14, 44, 10, 8, new Color(0.95f, 0.25f, 0.25f), Color.black);
                FillRectOutline(tex, 40, 44, 10, 8, new Color(0.25f, 0.65f, 1.00f), Color.black);
                FillRect(tex, 26, 22, 12, 14, new Color(1.00f, 0.86f, 0.18f));
            }
            else if (id == ItemId.DuctTape)
            {
                FillCircleOutline(tex, 32, 32, 22, new Color(0.76f, 0.80f, 0.86f), Color.black);
                FillCircleOutline(tex, 32, 32, 10, new Color(0.16f, 0.18f, 0.24f), Color.black);
            }
            else if (id == ItemId.BouncySneakers)
            {
                FillRectOutline(tex, 10, 14, 44, 10, Color.white, Color.black);
                FillRectOutline(tex, 12, 24, 36, 18, new Color(0.24f, 0.74f, 1.0f), Color.black);
                FillRectOutline(tex, 12, 36, 18, 12, new Color(0.98f, 0.32f, 0.42f), Color.black);
            }
            else if (id == ItemId.DoubleStackMag)
            {
                FillRectOutline(tex, 14, 12, 14, 40, new Color(0.32f, 0.36f, 0.44f), Color.black);
                FillRectOutline(tex, 36, 12, 14, 40, new Color(0.32f, 0.36f, 0.44f), Color.black);
                FillRectOutline(tex, 11, 26, 42, 12, new Color(0.80f, 0.84f, 0.88f), Color.black); // duct tape!
            }
            else if (id == ItemId.CrackedBinoculars)
            {
                FillCircleOutline(tex, 21, 32, 14, new Color(0.26f, 0.30f, 0.38f), Color.black);
                FillCircleOutline(tex, 43, 32, 14, new Color(0.26f, 0.30f, 0.38f), Color.black);
                FillCircle(tex, 21, 32, 8, new Color(0.28f, 0.88f, 1.0f));
                FillCircle(tex, 43, 32, 8, new Color(0.28f, 0.88f, 1.0f));
            }
            else if (id == ItemId.RustyCrowbar)
            {
                FillRectOutline(tex, 26, 10, 10, 42, new Color(0.90f, 0.24f, 0.20f), Color.black);
                FillRectOutline(tex, 16, 44, 24, 9, new Color(0.90f, 0.24f, 0.20f), Color.black);
            }
            else if (id == ItemId.LighterFluid)
            {
                FillRectOutline(tex, 18, 10, 28, 36, new Color(1.00f, 0.82f, 0.16f), Color.black);
                FillRectOutline(tex, 26, 46, 12, 10, new Color(0.95f, 0.26f, 0.18f), Color.black);
                FillCircle(tex, 32, 28, 8, new Color(1.00f, 0.38f, 0.10f));
            }
            else
            {
                FillCircleOutline(tex, 32, 32, 20, new Color(1.00f, 0.78f, 0.22f), Color.black);
            }

            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Draws the cartoon Silver Spraypaint Can with a crinkled Brown Paper Bag tucked right behind it!
        /// </summary>
        private static void DrawSilverSpraypaintWithPaperBag(Texture2D tex)
        {
            Color outline = new Color(0.08f, 0.08f, 0.12f);
            Color bagBody = new Color(0.76f, 0.56f, 0.34f);
            Color bagFold = new Color(0.60f, 0.42f, 0.24f);
            Color canSilver = new Color(0.84f, 0.88f, 0.94f);
            Color canHi = new Color(0.98f, 0.99f, 1.00f);
            Color canShade = new Color(0.58f, 0.64f, 0.72f);

            // 1. Crinkled Brown Paper Bag behind the can (offset slightly left & taller with jagged paper rim!)
            FillRectOutline(tex, 8, 8, 34, 44, bagBody, outline);
            // Jagged top fold edge of the brown paper bag
            for (int i = 0; i < 4; i++)
            {
                FillRectOutline(tex, 9 + i * 8, 49, 7, 6, bagBody, outline);
            }
            // Bag crease shadow
            FillRect(tex, 14, 12, 4, 34, bagFold);
            FillRect(tex, 24, 10, 3, 30, bagFold);

            // 2. Cartoon Silver Spraypaint Can in foreground (right-center)
            FillRectOutline(tex, 26, 8, 26, 35, canSilver, outline);
            FillRect(tex, 29, 10, 5, 31, canHi);      // glossy metallic highlight
            FillRect(tex, 44, 10, 6, 31, canShade);   // metallic shade
            // Dome shoulder & spray cap
            FillRectOutline(tex, 30, 43, 18, 6, canSilver, outline);
            FillRectOutline(tex, 35, 49, 8, 7, Color.white, outline);
            FillRect(tex, 38, 52, 3, 3, outline);     // spray nozzle dot
            // Cheeky silver mist puff shooting out!
            FillCircle(tex, 52, 54, 4, new Color(0.90f, 0.94f, 1.00f));
            FillCircle(tex, 57, 57, 3, new Color(0.84f, 0.90f, 0.98f));
            // Bold stripe label on the can
            FillRect(tex, 28, 21, 22, 10, new Color(0.20f, 0.24f, 0.34f));
            FillRect(tex, 32, 24, 14, 4, new Color(0.92f, 0.96f, 1.00f));
        }

        private static Texture2D CreateCanvas(int w, int h, Color bg)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var cols = new Color[w * h];
            for (int i = 0; i < cols.Length; i++) cols[i] = bg;
            tex.SetPixels(cols);
            return tex;
        }

        private static void FillRect(Texture2D t, int x, int y, int w, int h, Color c)
        {
            for (int py = Mathf.Max(0, y); py < Mathf.Min(t.height, y + h); py++)
                for (int px = Mathf.Max(0, x); px < Mathf.Min(t.width, x + w); px++)
                    t.SetPixel(px, py, c);
        }

        private static void FillRectOutline(Texture2D t, int x, int y, int w, int h, Color fill, Color outline)
        {
            FillRect(t, x - 2, y - 2, w + 4, h + 4, outline);
            FillRect(t, x, y, w, h, fill);
        }

        private static void FillCircle(Texture2D t, int cx, int cy, int r, Color c)
        {
            for (int py = cy - r; py <= cy + r; py++)
                for (int px = cx - r; px <= cx + r; px++)
                    if (px >= 0 && px < t.width && py >= 0 && py < t.height && (px - cx) * (px - cx) + (py - cy) * (py - cy) <= r * r)
                        t.SetPixel(px, py, c);
        }

        private static void FillCircleOutline(Texture2D t, int cx, int cy, int r, Color fill, Color outline)
        {
            FillCircle(t, cx, cy, r + 2, outline);
            FillCircle(t, cx, cy, r, fill);
        }
    }
}
