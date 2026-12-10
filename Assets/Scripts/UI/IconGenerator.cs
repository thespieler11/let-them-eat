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
            else if (id == ItemId.EnergySlushie)
            {
                FillRectOutline(tex, 18, 10, 28, 34, new Color(0.18f, 0.94f, 0.78f), Color.black);
                FillCircleOutline(tex, 32, 44, 14, new Color(0.55f, 1.00f, 0.90f), Color.black);
                FillRectOutline(tex, 36, 46, 5, 14, new Color(1.00f, 0.32f, 0.62f), Color.black);
            }
            else if (id == ItemId.ChromeInfernoInhaler)
            {
                // Fiery orange halo behind a glowing chrome spray can + flame nozzle!
                FillCircle(tex, 32, 34, 24, new Color(0.98f, 0.36f, 0.08f));
                FillCircle(tex, 32, 36, 17, new Color(1.00f, 0.76f, 0.14f));
                FillRectOutline(tex, 18, 8, 22, 34, new Color(0.86f, 0.90f, 0.96f), Color.black);
                FillRect(tex, 21, 10, 5, 30, Color.white);
                FillRectOutline(tex, 24, 42, 10, 8, new Color(1.00f, 0.84f, 0.18f), Color.black);
                // Roaring flame plume shooting right
                FillCircle(tex, 44, 48, 8, new Color(1.00f, 0.44f, 0.08f));
                FillCircle(tex, 50, 52, 6, new Color(1.00f, 0.88f, 0.22f));
            }
            else if (id == ItemId.OverchargedTaserRig)
            {
                // Car battery duct-taped with arcing cyan lightning!
                FillRectOutline(tex, 10, 12, 44, 30, new Color(0.16f, 0.20f, 0.28f), Color.black);
                FillRectOutline(tex, 8, 22, 48, 10, new Color(0.76f, 0.80f, 0.86f), Color.black);
                FillRectOutline(tex, 14, 42, 10, 8, new Color(0.96f, 0.24f, 0.24f), Color.black);
                FillRectOutline(tex, 40, 42, 10, 8, new Color(0.22f, 0.82f, 1.00f), Color.black);
                // Electric lightning bolts
                FillRect(tex, 28, 30, 8, 22, new Color(0.32f, 0.96f, 1.00f));
                FillRect(tex, 22, 38, 14, 6, new Color(0.85f, 1.00f, 1.00f));
                FillRect(tex, 30, 16, 8, 16, new Color(1.00f, 0.92f, 0.26f));
            }
            else if (id == ItemId.TurboHeelys)
            {
                // Neon sneaker with glowing wheel + turbo flame jet!
                FillRectOutline(tex, 10, 18, 44, 10, Color.white, Color.black);
                FillRectOutline(tex, 12, 28, 36, 18, new Color(0.18f, 0.92f, 0.78f), Color.black);
                FillRectOutline(tex, 12, 40, 18, 12, new Color(1.00f, 0.30f, 0.56f), Color.black);
                // Heel roller wheel + turbo flames
                FillCircleOutline(tex, 20, 12, 7, new Color(1.00f, 0.82f, 0.16f), Color.black);
                FillCircle(tex, 20, 12, 3, Color.black);
                FillRect(tex, 4, 24, 9, 5, new Color(1.00f, 0.52f, 0.12f));
                FillRect(tex, 2, 31, 11, 5, new Color(1.00f, 0.86f, 0.20f));
            }
            else if (id == ItemId.DuctTapeAimbotScope)
            {
                // Twin taped mags + glowing optic scope + laser crosshair!
                FillRectOutline(tex, 12, 8, 12, 26, new Color(0.30f, 0.34f, 0.42f), Color.black);
                FillRectOutline(tex, 40, 8, 12, 26, new Color(0.30f, 0.34f, 0.42f), Color.black);
                FillRectOutline(tex, 10, 18, 44, 9, new Color(0.78f, 0.82f, 0.88f), Color.black);
                FillCircleOutline(tex, 32, 42, 16, new Color(0.22f, 0.26f, 0.34f), Color.black);
                FillCircle(tex, 32, 42, 11, new Color(0.98f, 0.28f, 0.44f));
                FillRect(tex, 31, 31, 2, 22, new Color(1.00f, 0.96f, 0.88f));
                FillRect(tex, 21, 41, 22, 2, new Color(1.00f, 0.96f, 0.88f));
            }
            else if (id == ItemId.GunsTrikimbo)
            {
                DrawGunsTrikimboMw2Box(tex);
            }
            else if (id == ItemId.BrassKnuckles)
            {
                DrawBrassKnuckles(tex);
            }
            else if (id == ItemId.GunsGoro)
            {
                DrawGunsGoro(tex);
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
        /// Crudely drawn parody of the Call of Duty: Modern Warfare 2 Xbox 360 game box!
        /// Bright lime-green Xbox 360 top banner, wonky white plastic case, dusty tan cover,
        /// crude blocky soldier silhouette, and hand-scrawled "360" & "MW2" pixel text.
        /// </summary>
        private static void DrawGunsTrikimboMw2Box(Texture2D tex)
        {
            Color ink = new Color(0.08f, 0.09f, 0.11f);
            Color caseWhite = new Color(0.94f, 0.96f, 0.95f);
            Color xboxGreen = new Color(0.52f, 0.86f, 0.14f);
            Color xboxDarkGreen = new Color(0.30f, 0.60f, 0.08f);
            Color dustyTan = new Color(0.76f, 0.67f, 0.45f);
            Color tanSmoke = new Color(0.86f, 0.79f, 0.58f);
            Color soldierInk = new Color(0.18f, 0.17f, 0.15f);

            // Wonky white plastic Xbox 360 game box silhouette
            FillRectOutline(tex, 10, 5, 44, 54, caseWhite, ink);
            // Slightly wonky inner case lip
            FillRect(tex, 12, 7, 40, 50, dustyTan);

            // Bright Xbox 360 lime-green top banner (y = 48..57)
            FillRect(tex, 12, 48, 40, 9, xboxGreen);
            FillRect(tex, 12, 47, 40, 2, xboxDarkGreen);
            // Little white Xbox sphere logo on top-left
            FillCircleOutline(tex, 17, 52, 3, Color.white, xboxDarkGreen);
            FillRect(tex, 16, 51, 3, 2, xboxGreen);

            // Hand-scrawled "360" in the green top banner (right side, y=50..55)
            // '3'
            FillRect(tex, 25, 54, 4, 1, Color.white); FillRect(tex, 25, 52, 4, 1, Color.white);
            FillRect(tex, 25, 50, 4, 1, Color.white); FillRect(tex, 28, 50, 1, 5, Color.white);
            // '6'
            FillRect(tex, 31, 50, 1, 5, Color.white); FillRect(tex, 31, 54, 4, 1, Color.white);
            FillRect(tex, 31, 52, 4, 1, Color.white); FillRect(tex, 31, 50, 4, 1, Color.white);
            FillRect(tex, 34, 50, 1, 3, Color.white);
            // '0'
            FillRect(tex, 37, 50, 1, 5, Color.white); FillRect(tex, 40, 50, 1, 5, Color.white);
            FillRect(tex, 37, 54, 4, 1, Color.white); FillRect(tex, 37, 50, 4, 1, Color.white);

            // Dusty desert smoke patches on cover
            FillCircle(tex, 20, 34, 8, tanSmoke);
            FillCircle(tex, 42, 30, 9, tanSmoke);

            // Crude blocky soldier silhouette striding forward (w/ comical 3rd gut gun!)
            FillRect(tex, 29, 36, 6, 6, soldierInk);   // helmeted head
            FillRect(tex, 27, 23, 10, 13, soldierInk); // torso
            FillRect(tex, 27, 14, 4, 9, soldierInk);   // left leg
            FillRect(tex, 33, 14, 4, 9, soldierInk);   // right leg
            FillRect(tex, 19, 30, 8, 3, soldierInk);   // left gun arm
            FillRect(tex, 37, 30, 9, 3, soldierInk);   // right gun arm
            FillRect(tex, 31, 25, 11, 3, ink);         // cheeky 3rd gut gun!
            FillRect(tex, 42, 26, 3, 2, new Color(1.00f, 0.72f, 0.14f)); // tiny muzzle spark

            // Hand-scrawled chunky "MW2" lettering across bottom of cover (y = 8..16)
            // 'M' (x=15..23)
            FillRect(tex, 15, 9, 2, 7, ink); FillRect(tex, 21, 9, 2, 7, ink);
            FillRect(tex, 17, 13, 2, 2, ink); FillRect(tex, 19, 12, 2, 2, ink);
            // 'W' (x=25..33)
            FillRect(tex, 25, 9, 2, 7, ink); FillRect(tex, 31, 9, 2, 7, ink);
            FillRect(tex, 27, 10, 2, 2, ink); FillRect(tex, 29, 11, 2, 2, ink);
            // '2' (x=36..44, green-white parody glow!)
            FillRect(tex, 36, 15, 7, 2, xboxGreen);
            FillRect(tex, 41, 12, 2, 4, xboxGreen);
            FillRect(tex, 36, 12, 7, 2, xboxGreen);
            FillRect(tex, 36, 9, 2, 4, xboxGreen);
            FillRect(tex, 36, 9, 7, 2, xboxGreen);
        }

        /// <summary>
        /// Draws cartoon golden Brass Knuckles with 4 finger rings and palm grip bar.
        /// </summary>
        private static void DrawBrassKnuckles(Texture2D tex)
        {
            Color ink = new Color(0.08f, 0.08f, 0.11f);
            Color gold = new Color(0.95f, 0.76f, 0.20f);
            Color goldHi = new Color(1.00f, 0.93f, 0.56f);
            Color bgHole = new Color(0.11f, 0.14f, 0.22f);

            // Curved palm grip bar at bottom
            FillRectOutline(tex, 14, 12, 36, 10, gold, ink);
            FillRectOutline(tex, 10, 20, 44, 12, gold, ink);

            // 4 golden knuckle rings across the top
            int[] xs = { 14, 26, 38, 50 };
            for (int i = 0; i < 4; i++)
            {
                FillCircleOutline(tex, xs[i], 38, 8, gold, ink);
            }
            for (int i = 0; i < 4; i++)
            {
                FillCircleOutline(tex, xs[i], 38, 4, bgHole, ink);
                FillRect(tex, xs[i] - 2, 43, 4, 2, goldHi);
            }
            // Shine on palm bar
            FillRect(tex, 18, 17, 26, 2, goldHi);
        }

        /// <summary>
        /// Draws a cheeky 4-armed Goro-style torso brandishing 4 smoking guns!
        /// </summary>
        private static void DrawGunsGoro(Texture2D tex)
        {
            Color ink = new Color(0.08f, 0.08f, 0.11f);
            Color skin = new Color(0.88f, 0.70f, 0.46f);
            Color beltRed = new Color(0.92f, 0.20f, 0.22f);
            Color gold = new Color(1.00f, 0.80f, 0.18f);
            Color gunSteel = new Color(0.24f, 0.27f, 0.34f);
            Color spark = new Color(1.00f, 0.62f, 0.12f);
            Color smoke = new Color(0.85f, 0.88f, 0.92f);

            // Muscular torso + head + champion sash
            FillRectOutline(tex, 23, 12, 18, 30, skin, ink);
            FillRectOutline(tex, 26, 44, 12, 11, skin, ink);
            FillRect(tex, 29, 55, 6, 4, ink); // topknot pony
            FillRect(tex, 28, 48, 3, 2, ink); FillRect(tex, 33, 48, 3, 2, ink); // fierce eyes
            FillRectOutline(tex, 23, 14, 18, 6, beltRed, ink);
            FillRect(tex, 29, 15, 6, 4, gold);

            // 4 Arms (Upper L/R + Lower L/R)
            FillRectOutline(tex, 10, 34, 13, 7, skin, ink); // Upper Left
            FillRectOutline(tex, 41, 34, 13, 7, skin, ink); // Upper Right
            FillRectOutline(tex, 10, 20, 13, 7, skin, ink); // Lower Left
            FillRectOutline(tex, 41, 20, 13, 7, skin, ink); // Lower Right

            // 4 Guns + Muzzle Sparks & Smoke Puffs!
            int[] gunY = { 36, 22 };
            for (int r = 0; r < 2; r++)
            {
                int y = gunY[r];
                // Left guns pointing left
                FillRectOutline(tex, 5, y, 9, 5, gunSteel, ink);
                FillCircle(tex, 4, y + 3, 3, spark);
                FillCircle(tex, 6, y + 8, 2, smoke);
                // Right guns pointing right
                FillRectOutline(tex, 50, y, 9, 5, gunSteel, ink);
                FillCircle(tex, 60, y + 3, 3, spark);
                FillCircle(tex, 58, y + 8, 2, smoke);
            }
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
