using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Data;

namespace LetThemEat.UI
{
    /// <summary>
    /// Procedural cartoon 64x64 icon painter for Unity IMGUI / UI without external PNG dependencies.
    /// Includes all 9 Catalysts (including Silver Spraypaint + Brown Paper Bag & Guns Trikimbo MW2 box),
    /// 6 Utility Items, 4 HackJob Evolved Items, and all 11 Small Stackable Pickups!
    /// </summary>
    public static class IconGenerator
    {
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        // 9 base weapons + 5 evolved weapons + 9 catalysts + 6 utility items + 4 evolved items
        // + 11 small pickups + 8 storefront awning icons + 7 stat tomes + 1 Segway + 4 biome icons = 64
        public const int TotalProceduralIconCount = 64;

        private static readonly Color ComicInk = new Color(0.078f, 0.071f, 0.114f, 1f); // #14121d

        public static Texture2D GetItemIcon(ItemId id)
        {
            string key = "item_" + id;
            if (Cache.TryGetValue(key, out var tex)) return tex;

            bool isEvolved = id == ItemId.HunkySuit || id == ItemId.NanoTech ||
                             id == ItemId.GodsGift || id == ItemId.GunsGoro;
            Color bg = isEvolved
                ? new Color(0.24f, 0.13f, 0.07f, 1f)
                : new Color(0.12f, 0.13f, 0.21f, 1f);
            tex = CreateCanvas(64, 64, bg);
            PaintSubtleCanvasHalftone(tex, isEvolved
                ? new Color(1.00f, 0.72f, 0.20f, 0.14f)
                : new Color(0.82f, 0.88f, 1.00f, 0.07f));
            switch (id)
            {
                case ItemId.SilverSpraypaint:
                    DrawSilverSpraypaintWithPaperBag(tex);
                    break;
                case ItemId.Gunpowder:
                    DrawGunpowder(tex);
                    break;
                case ItemId.ExtraFinger:
                    DrawExtraFinger(tex);
                    break;
                case ItemId.RedHat:
                    DrawRedHat(tex);
                    break;
                case ItemId.Bong:
                    DrawBong(tex);
                    break;
                case ItemId.BlackwaterContract:
                    DrawBlackwaterContract(tex);
                    break;
                case ItemId.Vacuum:
                    DrawVacuum(tex);
                    break;
                case ItemId.BedBugs:
                    DrawBedBugs(tex);
                    break;
                case ItemId.GunsTrikimbo:
                    DrawGunsTrikimboMw2Box(tex);
                    break;
                case ItemId.EnergySlushie:
                    DrawEnergySlushie(tex);
                    break;
                case ItemId.CouponBook:
                    DrawCouponBook(tex);
                    break;
                case ItemId.BerryBlastSmoothie:
                    DrawBerrySmoothie(tex);
                    break;
                case ItemId.NitroCartWheels:
                    DrawNitroCartWheels(tex);
                    break;
                case ItemId.GoldenBuffet:
                    DrawGoldenBuffet(tex);
                    break;
                case ItemId.VipMallPass:
                    DrawVipMallPass(tex);
                    break;
                case ItemId.HunkySuit:
                    DrawHunkySuit(tex);
                    break;
                case ItemId.NanoTech:
                    DrawNanoTech(tex);
                    break;
                case ItemId.GodsGift:
                    DrawGodsGift(tex);
                    break;
                case ItemId.GunsGoro:
                    DrawGunsGoro(tex);
                    break;
                default:
                    FillCircleOutline(tex, 32, 32, 20, new Color(1.00f, 0.78f, 0.22f), ComicInk);
                    break;
            }

            ApplyComicIconFrame(tex, ComicInk, isEvolved
                ? new Color(1.00f, 0.80f, 0.24f, 0.75f)
                : new Color(1.00f, 1.00f, 1.00f, 0.24f));
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        public static Texture2D GetPickupIcon(PickupId id)
        {
            string key = "pickup_" + id;
            if (Cache.TryGetValue(key, out var tex)) return tex;

            tex = CreateCanvas(64, 64, new Color(0.11f, 0.13f, 0.21f, 1f));
            PaintSubtleCanvasHalftone(tex, new Color(0.84f, 0.90f, 1.00f, 0.08f));
            Color ink = ComicInk;

            switch (id)
            {
                case PickupId.SnackCrumbs:
                    FillRectOutline(tex, 18, 22, 26, 20, new Color(0.95f, 0.72f, 0.24f), ink);
                    FillRect(tex, 22, 36, 16, 10, new Color(0.98f, 0.80f, 0.34f));
                    FillCircleOutline(tex, 16, 14, 5, new Color(0.88f, 0.62f, 0.20f), ink);
                    FillCircleOutline(tex, 46, 16, 6, new Color(0.92f, 0.68f, 0.22f), ink);
                    FillCircleOutline(tex, 44, 44, 4, new Color(0.96f, 0.76f, 0.30f), ink);
                    break;

                case PickupId.SneakerLace:
                    FillCircleOutline(tex, 26, 32, 16, new Color(0.28f, 0.86f, 1.00f), ink);
                    FillCircle(tex, 26, 32, 10, new Color(0.11f, 0.13f, 0.21f));
                    FillRectOutline(tex, 34, 16, 18, 7, new Color(0.28f, 0.86f, 1.00f), ink);
                    FillRectOutline(tex, 46, 16, 8, 7, Color.white, ink);
                    FillRectOutline(tex, 32, 42, 18, 7, new Color(0.28f, 0.86f, 1.00f), ink);
                    FillRectOutline(tex, 44, 42, 8, 7, Color.white, ink);
                    break;

                case PickupId.LuckyPenny:
                    FillCircleOutline(tex, 32, 32, 21, new Color(0.86f, 0.52f, 0.24f), ink);
                    FillCircleOutline(tex, 32, 32, 15, new Color(0.94f, 0.64f, 0.34f), new Color(0.58f, 0.32f, 0.14f));
                    FillRect(tex, 26, 36, 5, 8, new Color(1.00f, 0.88f, 0.64f));
                    break;

                case PickupId.RubberBand:
                    FillCircleOutline(tex, 32, 32, 20, new Color(0.94f, 0.80f, 0.42f), ink);
                    FillCircleOutline(tex, 32, 32, 12, new Color(0.11f, 0.13f, 0.21f), ink);
                    break;

                case PickupId.MallMapScrap:
                    FillRectOutline(tex, 10, 12, 44, 40, new Color(0.92f, 0.90f, 0.78f), ink);
                    FillRect(tex, 14, 16, 16, 14, new Color(0.42f, 0.82f, 0.54f));
                    FillRect(tex, 34, 30, 16, 16, new Color(0.42f, 0.72f, 0.92f));
                    FillRect(tex, 10, 29, 44, 4, new Color(0.70f, 0.66f, 0.56f));
                    FillCircle(tex, 28, 32, 5, new Color(0.96f, 0.20f, 0.22f));
                    break;

                case PickupId.BandAidBox:
                    FillRectOutline(tex, 12, 10, 40, 44, new Color(0.96f, 0.95f, 0.92f), ink);
                    FillRect(tex, 12, 40, 40, 14, new Color(0.92f, 0.26f, 0.28f));
                    FillRect(tex, 28, 18, 8, 18, new Color(0.92f, 0.26f, 0.28f));
                    FillRect(tex, 23, 23, 18, 8, new Color(0.92f, 0.26f, 0.28f));
                    break;

                case PickupId.ShinyButton:
                    FillCircleOutline(tex, 32, 32, 20, new Color(0.98f, 0.86f, 0.26f), ink);
                    FillCircle(tex, 26, 26, 3, ink);
                    FillCircle(tex, 38, 26, 3, ink);
                    FillCircle(tex, 26, 38, 3, ink);
                    FillCircle(tex, 38, 38, 3, ink);
                    FillRect(tex, 20, 44, 8, 3, Color.white);
                    break;

                case PickupId.GumWad:
                    FillCircleOutline(tex, 32, 30, 16, new Color(1.00f, 0.46f, 0.74f), ink);
                    FillCircleOutline(tex, 20, 24, 10, new Color(1.00f, 0.46f, 0.74f), ink);
                    FillCircleOutline(tex, 44, 34, 10, new Color(1.00f, 0.46f, 0.74f), ink);
                    FillCircle(tex, 26, 38, 5, new Color(1.00f, 0.78f, 0.88f));
                    break;

                case PickupId.TinyOrbitingFork:
                    FillRectOutline(tex, 29, 8, 6, 32, new Color(0.84f, 0.88f, 0.94f), ink);
                    FillRectOutline(tex, 20, 36, 24, 6, new Color(0.84f, 0.88f, 0.94f), ink);
                    FillRectOutline(tex, 20, 40, 5, 16, new Color(0.92f, 0.96f, 1.00f), ink);
                    FillRectOutline(tex, 29, 40, 6, 16, new Color(0.92f, 0.96f, 1.00f), ink);
                    FillRectOutline(tex, 39, 40, 5, 16, new Color(0.92f, 0.96f, 1.00f), ink);
                    break;

                case PickupId.PartyPopper:
                    FillRectOutline(tex, 14, 10, 18, 22, new Color(0.98f, 0.30f, 0.66f), ink);
                    FillRect(tex, 16, 16, 14, 5, new Color(1.00f, 0.86f, 0.22f));
                    FillCircleOutline(tex, 38, 40, 5, new Color(0.28f, 0.92f, 1.00f), ink);
                    FillCircleOutline(tex, 48, 48, 5, new Color(1.00f, 0.86f, 0.22f), ink);
                    FillCircleOutline(tex, 48, 30, 4, new Color(0.42f, 0.96f, 0.48f), ink);
                    FillCircleOutline(tex, 32, 50, 4, new Color(1.00f, 0.38f, 0.56f), ink);
                    break;

                case PickupId.MiniMouseTrap:
                    FillRectOutline(tex, 10, 14, 44, 28, new Color(0.82f, 0.60f, 0.30f), ink);
                    FillRectOutline(tex, 18, 24, 28, 12, new Color(0.74f, 0.78f, 0.84f), ink);
                    FillRectOutline(tex, 38, 22, 12, 12, new Color(1.00f, 0.84f, 0.18f), ink); // tiny cheese
                    break;
            }

            ApplyComicIconFrame(tex, ink, new Color(1f, 1f, 1f, 0.24f));
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        private static void DrawGunpowder(Texture2D tex)
        {
            Color ink = new Color(0.06f, 0.07f, 0.10f);
            // Black powder pouch / mini keg + red danger stripe + lit yellow fuse spark
            FillCircleOutline(tex, 32, 26, 19, new Color(0.24f, 0.26f, 0.32f), ink);
            FillRect(tex, 16, 22, 32, 8, new Color(0.84f, 0.20f, 0.18f));
            FillRectOutline(tex, 24, 42, 16, 8, new Color(0.42f, 0.36f, 0.26f), ink);
            // Curving fuse + bright spark
            FillRect(tex, 31, 49, 4, 8, new Color(0.76f, 0.66f, 0.44f));
            FillCircle(tex, 38, 55, 6, new Color(1.00f, 0.56f, 0.10f));
            FillCircle(tex, 38, 55, 3, new Color(1.00f, 0.96f, 0.50f));
            // Powder dots
            FillRect(tex, 26, 24, 4, 4, Color.white);
            FillRect(tex, 34, 24, 4, 4, Color.white);
        }

        private static void DrawExtraFinger(Texture2D tex)
        {
            Color ink = new Color(0.08f, 0.08f, 0.12f);
            Color skin = new Color(0.98f, 0.78f, 0.64f);
            Color skinHi = new Color(1.00f, 0.88f, 0.78f);
            Color nail = new Color(1.00f, 0.94f, 0.90f);
            // Silly cartoon spare finger with tidy band-aid cuff at the base (cheeky, not gory!)
            FillRectOutline(tex, 24, 14, 16, 38, skin, ink);
            FillCircleOutline(tex, 32, 50, 8, skin, ink);
            FillRect(tex, 26, 18, 4, 30, skinHi);
            // Fingernail
            FillRectOutline(tex, 27, 46, 10, 8, nail, ink);
            // Cute cartoon knuckle creases
            FillRect(tex, 26, 34, 12, 2, new Color(0.78f, 0.56f, 0.44f));
            FillRect(tex, 26, 26, 12, 2, new Color(0.78f, 0.56f, 0.44f));
            // Little yellow star-print band-aid cuff at base
            FillRectOutline(tex, 22, 8, 20, 10, new Color(0.96f, 0.86f, 0.56f), ink);
            FillRect(tex, 29, 11, 6, 4, new Color(0.94f, 0.34f, 0.36f));
            // Silly cartoon sparkle
            FillRect(tex, 46, 48, 8, 2, new Color(1.00f, 0.94f, 0.36f));
            FillRect(tex, 49, 45, 2, 8, new Color(1.00f, 0.94f, 0.36f));
        }

        private static void DrawBong(Texture2D tex)
        {
            Color ink = new Color(0.06f, 0.07f, 0.10f);
            Color glass = new Color(0.56f, 0.92f, 0.98f);
            Color water = new Color(0.28f, 0.88f, 0.56f);
            // Beaker base + green liquid + tall neck + side bowl stem + cartoon bubbles!
            FillCircleOutline(tex, 28, 20, 14, glass, ink);
            FillCircle(tex, 28, 17, 11, water);
            FillRectOutline(tex, 23, 28, 10, 26, glass, ink);
            FillRectOutline(tex, 20, 52, 16, 5, new Color(0.32f, 0.82f, 0.96f), ink); // mouthpiece rim
            // Angled downstem & bowl on right
            FillRectOutline(tex, 38, 22, 12, 5, glass, ink);
            FillRectOutline(tex, 46, 26, 8, 7, new Color(0.24f, 0.78f, 0.36f), ink);
            // Silly cartoon bubbles floating above mouthpiece
            FillCircle(tex, 36, 58, 3, new Color(0.86f, 0.98f, 1.00f));
            FillCircle(tex, 44, 54, 4, new Color(0.86f, 0.98f, 1.00f));
        }

        private static void DrawBlackwaterContract(Texture2D tex)
        {
            Color ink = new Color(0.08f, 0.08f, 0.11f);
            // Crisp off-white contract sheet + text lines + pen + bold "BW" red stamp!
            FillRectOutline(tex, 12, 8, 38, 48, new Color(0.96f, 0.94f, 0.86f), ink);
            // Fake text lines
            FillRect(tex, 17, 46, 28, 3, ink);
            FillRect(tex, 17, 39, 24, 2, new Color(0.38f, 0.40f, 0.46f));
            FillRect(tex, 17, 34, 28, 2, new Color(0.38f, 0.40f, 0.46f));
            // Red "BW" stamp block
            FillRectOutline(tex, 18, 14, 22, 14, new Color(0.86f, 0.16f, 0.18f), ink);
            // Tiny white "BW" pixels
            FillRect(tex, 21, 16, 2, 10, Color.white);
            FillRect(tex, 23, 24, 4, 2, Color.white);
            FillRect(tex, 23, 20, 4, 2, Color.white);
            FillRect(tex, 23, 16, 4, 2, Color.white);
            FillRect(tex, 26, 17, 2, 8, Color.white);
            FillRect(tex, 30, 16, 2, 10, Color.white);
            FillRect(tex, 36, 16, 2, 10, Color.white);
            FillRect(tex, 32, 17, 4, 3, Color.white);
            // Pen leaning on right edge
            FillRectOutline(tex, 46, 18, 6, 30, new Color(0.18f, 0.24f, 0.36f), ink);
            FillRect(tex, 47, 14, 4, 5, new Color(1.00f, 0.82f, 0.22f));
        }

        private static void DrawVacuum(Texture2D tex)
        {
            Color ink = new Color(0.07f, 0.08f, 0.11f);
            // Retro red upright vacuum cleaner!
            FillRectOutline(tex, 14, 8, 34, 10, new Color(0.24f, 0.28f, 0.34f), ink); // floor nozzle
            FillRectOutline(tex, 24, 18, 18, 28, new Color(0.90f, 0.22f, 0.22f), ink); // dust bag
            FillRect(tex, 28, 22, 10, 18, new Color(0.98f, 0.46f, 0.42f));
            FillRectOutline(tex, 31, 44, 5, 14, new Color(0.78f, 0.82f, 0.88f), ink); // handle shaft
            FillRectOutline(tex, 25, 54, 16, 5, new Color(0.18f, 0.20f, 0.26f), ink); // top grip
            // Cyan suction air streaks
            FillRect(tex, 6, 12, 6, 2, new Color(0.30f, 0.90f, 1.00f));
            FillRect(tex, 8, 18, 6, 2, new Color(0.30f, 0.90f, 1.00f));
        }

        private static void DrawBedBugs(Texture2D tex)
        {
            Color ink = new Color(0.06f, 0.07f, 0.10f);
            // Clear specimen jar with metal lid + cute-creepy cartoon red-brown bugs!
            FillRectOutline(tex, 16, 10, 32, 38, new Color(0.72f, 0.90f, 0.94f), ink);
            FillRectOutline(tex, 18, 48, 28, 8, new Color(0.76f, 0.78f, 0.82f), ink); // lid
            // 3 little cartoon bugs inside
            Color bugCol = new Color(0.68f, 0.22f, 0.16f);
            FillCircleOutline(tex, 26, 22, 5, bugCol, ink);
            FillCircleOutline(tex, 39, 34, 5, bugCol, ink);
            FillCircleOutline(tex, 27, 38, 4, new Color(0.56f, 0.18f, 0.14f), ink);
            // Little eyes on biggest bug
            FillRect(tex, 37, 35, 2, 2, Color.white);
            FillRect(tex, 40, 35, 2, 2, Color.white);
        }

        private static void DrawEnergySlushie(Texture2D tex)
        {
            FillRectOutline(tex, 18, 10, 28, 34, new Color(0.18f, 0.94f, 0.78f), Color.black);
            FillCircleOutline(tex, 32, 44, 14, new Color(0.55f, 1.00f, 0.90f), Color.black);
            FillRectOutline(tex, 36, 46, 5, 14, new Color(1.00f, 0.32f, 0.62f), Color.black);
        }

        private static void DrawCouponBook(Texture2D tex)
        {
            Color ink = new Color(0.07f, 0.08f, 0.10f);
            FillRectOutline(tex, 10, 14, 44, 34, new Color(0.98f, 0.82f, 0.24f), ink);
            FillRect(tex, 14, 28, 36, 4, new Color(0.92f, 0.24f, 0.24f));
            FillCircle(tex, 22, 38, 4, ink);
            FillCircle(tex, 42, 20, 4, ink);
            FillRect(tex, 24, 18, 16, 4, ink);
        }

        private static void DrawBerrySmoothie(Texture2D tex)
        {
            Color ink = new Color(0.07f, 0.08f, 0.10f);
            FillRectOutline(tex, 18, 10, 28, 34, new Color(0.86f, 0.18f, 0.48f), ink);
            FillCircleOutline(tex, 32, 44, 13, new Color(0.98f, 0.90f, 0.94f), ink);
            FillRectOutline(tex, 36, 46, 5, 14, new Color(0.32f, 0.94f, 0.56f), ink);
        }

        private static void DrawNitroCartWheels(Texture2D tex)
        {
            Color ink = new Color(0.07f, 0.08f, 0.10f);
            FillCircleOutline(tex, 36, 26, 16, new Color(0.24f, 0.92f, 1.00f), ink);
            FillCircleOutline(tex, 36, 26, 7, new Color(0.20f, 0.24f, 0.32f), ink);
            FillRect(tex, 6, 22, 16, 6, new Color(1.00f, 0.52f, 0.12f));
            FillRect(tex, 4, 30, 14, 5, new Color(1.00f, 0.86f, 0.22f));
        }

        private static void DrawGoldenBuffet(Texture2D tex)
        {
            Color ink = new Color(0.07f, 0.08f, 0.10f);
            FillCircleOutline(tex, 32, 26, 18, new Color(1.00f, 0.84f, 0.16f), ink);
            FillRect(tex, 10, 8, 44, 18, new Color(0.11f, 0.14f, 0.22f));
            FillRectOutline(tex, 10, 20, 44, 8, new Color(0.92f, 0.72f, 0.14f), ink);
            FillCircleOutline(tex, 32, 46, 5, new Color(1.00f, 0.94f, 0.48f), ink);
        }

        private static void DrawVipMallPass(Texture2D tex)
        {
            Color ink = new Color(0.07f, 0.08f, 0.10f);
            FillRect(tex, 28, 44, 8, 16, new Color(0.92f, 0.20f, 0.28f)); // lanyard
            FillRectOutline(tex, 14, 10, 36, 36, new Color(1.00f, 0.76f, 0.20f), ink);
            FillRect(tex, 18, 32, 28, 8, new Color(0.14f, 0.16f, 0.24f));
            FillCircle(tex, 32, 21, 7, Color.white);
        }

        private static void DrawHunkySuit(Texture2D tex)
        {
            Color ink = new Color(0.06f, 0.08f, 0.10f);
            Color armor = new Color(0.24f, 0.78f, 0.46f);
            Color armorHi = new Color(0.46f, 0.96f, 0.64f);
            // Buff muscular armored torso + shoulder pads + glowing regen cross!
            FillRectOutline(tex, 16, 12, 32, 38, armor, ink);
            FillCircleOutline(tex, 14, 42, 9, armorHi, ink); // buff left shoulder
            FillCircleOutline(tex, 50, 42, 9, armorHi, ink); // buff right shoulder
            // Regen green/white plus emblem on chest
            FillRect(tex, 29, 22, 6, 18, Color.white);
            FillRect(tex, 23, 28, 18, 6, Color.white);
            // Gold belt buckle
            FillRectOutline(tex, 18, 12, 28, 6, new Color(1.00f, 0.84f, 0.22f), ink);
        }

        private static void DrawNanoTech(Texture2D tex)
        {
            Color ink = new Color(0.06f, 0.08f, 0.11f);
            Color cyan = new Color(0.20f, 0.90f, 1.00f);
            Color thorn = new Color(1.00f, 0.86f, 0.24f);
            // Glowing hexagonal energy shield + outward thorns!
            FillCircleOutline(tex, 32, 32, 18, cyan, ink);
            FillCircleOutline(tex, 32, 32, 11, new Color(0.68f, 0.98f, 1.00f), new Color(0.10f, 0.48f, 0.68f));
            // 4 spiky thorns jutting outward
            FillRectOutline(tex, 29, 50, 6, 10, thorn, ink);
            FillRectOutline(tex, 29, 4, 6, 10, thorn, ink);
            FillRectOutline(tex, 4, 29, 10, 6, thorn, ink);
            FillRectOutline(tex, 50, 29, 10, 6, thorn, ink);
        }

        private static void DrawRedHat(Texture2D tex)
        {
            Color ink = new Color(0.06f, 0.06f, 0.09f);
            Color red = new Color(0.94f, 0.16f, 0.18f);
            Color darkRed = new Color(0.66f, 0.10f, 0.12f);
            Color hiRed = new Color(1.00f, 0.42f, 0.42f);
            // Iconic cartoon bright red hat/cap
            FillRectOutline(tex, 8, 18, 48, 10, red, ink);        // wide brim
            FillRectOutline(tex, 16, 28, 32, 22, red, ink);      // crown
            FillRect(tex, 16, 28, 32, 5, ink);                   // dark hatband
            FillRect(tex, 20, 42, 10, 4, hiRed);                 // glossy highlight
            FillRect(tex, 24, 36, 18, 3, darkRed);               // crown crease
        }

        /// <summary>
        /// Draws GOD'S GIFT: silly cartoon diaper baby with a floating golden halo & tiny pistol!
        /// </summary>
        private static void DrawGodsGift(Texture2D tex)
        {
            Color ink = new Color(0.07f, 0.08f, 0.11f);
            Color skin = new Color(1.00f, 0.84f, 0.72f);
            Color cheek = new Color(1.00f, 0.62f, 0.66f);
            Color diaper = new Color(0.97f, 0.98f, 1.00f);
            Color haloGold = new Color(1.00f, 0.88f, 0.22f);
            Color gunSteel = new Color(0.22f, 0.25f, 0.32f);

            // Floating golden halo above baby's head
            FillRectOutline(tex, 18, 52, 24, 6, haloGold, ink);
            FillRect(tex, 22, 54, 16, 2, new Color(1.00f, 0.97f, 0.72f));

            // Cute cartoon white diaper body at bottom
            FillRectOutline(tex, 18, 8, 24, 16, diaper, ink);
            FillRect(tex, 20, 18, 20, 3, new Color(0.60f, 0.84f, 1.00f)); // diaper waistband

            // Chubby cartoon baby head
            FillCircleOutline(tex, 30, 35, 13, skin, ink);
            // Tiny baby hair curl
            FillCircle(tex, 30, 47, 3, new Color(0.76f, 0.56f, 0.26f));
            // Big cute cartoon eyes & rosy cheeks
            FillCircle(tex, 25, 37, 2, ink);
            FillCircle(tex, 35, 37, 2, ink);
            FillCircle(tex, 22, 33, 2, cheek);
            FillCircle(tex, 38, 33, 2, cheek);
            // Cute little pacifier / grin
            FillCircleOutline(tex, 30, 30, 3, new Color(0.36f, 0.86f, 1.00f), ink);

            // Tiny pistol held out on the right side!
            FillRectOutline(tex, 42, 22, 14, 6, gunSteel, ink);
            FillRectOutline(tex, 42, 16, 5, 7, gunSteel, ink);
            FillCircle(tex, 58, 25, 3, new Color(1.00f, 0.76f, 0.16f)); // tiny muzzle spark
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

            FillRectOutline(tex, 10, 5, 44, 54, caseWhite, ink);
            FillRect(tex, 12, 7, 40, 50, dustyTan);

            FillRect(tex, 12, 48, 40, 9, xboxGreen);
            FillRect(tex, 12, 47, 40, 2, xboxDarkGreen);
            FillCircleOutline(tex, 17, 52, 3, Color.white, xboxDarkGreen);
            FillRect(tex, 16, 51, 3, 2, xboxGreen);

            // "360"
            FillRect(tex, 25, 54, 4, 1, Color.white); FillRect(tex, 25, 52, 4, 1, Color.white);
            FillRect(tex, 25, 50, 4, 1, Color.white); FillRect(tex, 28, 50, 1, 5, Color.white);
            FillRect(tex, 31, 50, 1, 5, Color.white); FillRect(tex, 31, 54, 4, 1, Color.white);
            FillRect(tex, 31, 52, 4, 1, Color.white); FillRect(tex, 31, 50, 4, 1, Color.white);
            FillRect(tex, 34, 50, 1, 3, Color.white);
            FillRect(tex, 37, 50, 1, 5, Color.white); FillRect(tex, 40, 50, 1, 5, Color.white);
            FillRect(tex, 37, 54, 4, 1, Color.white); FillRect(tex, 37, 50, 4, 1, Color.white);

            FillCircle(tex, 20, 34, 8, tanSmoke);
            FillCircle(tex, 42, 30, 9, tanSmoke);

            FillRect(tex, 29, 36, 6, 6, soldierInk);
            FillRect(tex, 27, 23, 10, 13, soldierInk);
            FillRect(tex, 27, 14, 4, 9, soldierInk);
            FillRect(tex, 33, 14, 4, 9, soldierInk);
            FillRect(tex, 19, 30, 8, 3, soldierInk);
            FillRect(tex, 37, 30, 9, 3, soldierInk);
            FillRect(tex, 31, 25, 11, 3, ink);
            FillRect(tex, 42, 26, 3, 2, new Color(1.00f, 0.72f, 0.14f));

            // "MW2"
            FillRect(tex, 15, 9, 2, 7, ink); FillRect(tex, 21, 9, 2, 7, ink);
            FillRect(tex, 17, 13, 2, 2, ink); FillRect(tex, 19, 12, 2, 2, ink);
            FillRect(tex, 25, 9, 2, 7, ink); FillRect(tex, 31, 9, 2, 7, ink);
            FillRect(tex, 27, 10, 2, 2, ink); FillRect(tex, 29, 11, 2, 2, ink);
            FillRect(tex, 36, 15, 7, 2, xboxGreen);
            FillRect(tex, 41, 12, 2, 4, xboxGreen);
            FillRect(tex, 36, 12, 7, 2, xboxGreen);
            FillRect(tex, 36, 9, 2, 4, xboxGreen);
            FillRect(tex, 36, 9, 7, 2, xboxGreen);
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

            FillRectOutline(tex, 23, 12, 18, 30, skin, ink);
            FillRectOutline(tex, 26, 44, 12, 11, skin, ink);
            FillRect(tex, 29, 55, 6, 4, ink);
            FillRect(tex, 28, 48, 3, 2, ink); FillRect(tex, 33, 48, 3, 2, ink);
            FillRectOutline(tex, 23, 14, 18, 6, beltRed, ink);
            FillRect(tex, 29, 15, 6, 4, gold);

            FillRectOutline(tex, 10, 34, 13, 7, skin, ink);
            FillRectOutline(tex, 41, 34, 13, 7, skin, ink);
            FillRectOutline(tex, 10, 20, 13, 7, skin, ink);
            FillRectOutline(tex, 41, 20, 13, 7, skin, ink);

            int[] gunY = { 36, 22 };
            for (int r = 0; r < 2; r++)
            {
                int y = gunY[r];
                FillRectOutline(tex, 5, y, 9, 5, gunSteel, ink);
                FillCircle(tex, 4, y + 3, 3, spark);
                FillCircle(tex, 6, y + 8, 2, smoke);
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

            FillRectOutline(tex, 8, 8, 34, 44, bagBody, outline);
            for (int i = 0; i < 4; i++)
            {
                FillRectOutline(tex, 9 + i * 8, 49, 7, 6, bagBody, outline);
            }
            FillRect(tex, 14, 12, 4, 34, bagFold);
            FillRect(tex, 24, 10, 3, 30, bagFold);

            FillRectOutline(tex, 26, 8, 26, 35, canSilver, outline);
            FillRect(tex, 29, 10, 5, 31, canHi);
            FillRect(tex, 44, 10, 6, 31, canShade);
            FillRectOutline(tex, 30, 43, 18, 6, canSilver, outline);
            FillRectOutline(tex, 35, 49, 8, 7, Color.white, outline);
            FillRect(tex, 38, 52, 3, 3, outline);
            FillCircle(tex, 52, 54, 4, new Color(0.90f, 0.94f, 1.00f));
            FillCircle(tex, 57, 57, 3, new Color(0.84f, 0.90f, 0.98f));
            FillRect(tex, 28, 21, 22, 10, new Color(0.20f, 0.24f, 0.34f));
            FillRect(tex, 32, 24, 14, 4, new Color(0.92f, 0.96f, 1.00f));
        }

        /// <summary>
        /// Draws a crisp 64x64 cartoon Mall Cop Segway PT icon with flashing amber beacon & battery glyph.
        /// </summary>
        public static Texture2D GetSegwayIcon()
        {
            const string key = "vehicle_segway";
            if (Cache.TryGetValue(key, out var tex)) return tex;

            tex = CreateCanvas(64, 64, new Color(0.09f, 0.13f, 0.22f, 1f));
            Color ink = new Color(0.05f, 0.06f, 0.09f);
            Color bodyWhite = new Color(0.95f, 0.97f, 1.00f);
            Color navy = new Color(0.11f, 0.21f, 0.44f);
            Color tire = new Color(0.16f, 0.18f, 0.22f);
            Color rim = new Color(0.82f, 0.86f, 0.92f);
            Color amber = new Color(1.00f, 0.72f, 0.10f);
            Color batGreen = new Color(0.24f, 0.94f, 0.46f);

            // Chunky left & right wheels with hubcaps
            FillRectOutline(tex, 8, 9, 12, 24, tire, ink);
            FillRect(tex, 11, 15, 6, 12, rim);
            FillRectOutline(tex, 44, 9, 12, 24, tire, ink);
            FillRect(tex, 47, 15, 6, 12, rim);

            // White platform deck with navy trim
            FillRectOutline(tex, 18, 12, 28, 13, bodyWhite, ink);
            FillRect(tex, 19, 13, 26, 4, navy);

            // Center handlebar column & front security shield
            FillRectOutline(tex, 29, 25, 6, 22, bodyWhite, ink);
            FillRectOutline(tex, 22, 27, 20, 12, navy, ink);
            FillRect(tex, 24, 31, 16, 4, amber);

            // Black T-handlebar
            FillRectOutline(tex, 16, 46, 32, 5, tire, ink);

            // Yellow-orange flashing beacon on top
            FillCircleOutline(tex, 32, 55, 5, amber, ink);

            // Small battery charge badge in top-right corner
            FillRectOutline(tex, 48, 46, 11, 13, new Color(0.14f, 0.17f, 0.24f), ink);
            FillRect(tex, 51, 59, 5, 2, rim);
            FillRect(tex, 50, 48, 7, 3, batGreen);
            FillRect(tex, 50, 52, 7, 3, batGreen);
            FillRect(tex, 50, 56, 7, 2, batGreen);

            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Draws a chunky cartoon 64x64 weapon icon with thick #14121d ink outlines for HUD slots,
        /// character select cards, and draft cards. All 9 base weapons + 5 evolved Weapon HackJobs!
        /// </summary>
        public static Texture2D GetWeaponIcon(WeaponId id, bool isHackJob = false)
        {
            string key = "weapon_" + id + (isHackJob ? "_hj" : "");
            if (Cache.TryGetValue(key, out var tex)) return tex;

            Color bg = isHackJob
                ? new Color(0.28f, 0.12f, 0.05f, 1f)
                : new Color(0.14f, 0.12f, 0.20f, 1f);
            tex = CreateCanvas(64, 64, bg);
            PaintSubtleCanvasHalftone(tex, isHackJob
                ? new Color(1.00f, 0.72f, 0.18f, 0.16f)
                : new Color(0.84f, 0.90f, 1.00f, 0.07f));

            Color ink = ComicInk;
            Color steel = new Color(0.56f, 0.62f, 0.72f);
            Color steelDark = new Color(0.28f, 0.32f, 0.40f);
            Color steelHi = new Color(0.86f, 0.90f, 0.96f);
            Color wood = new Color(0.76f, 0.44f, 0.20f);
            Color gold = new Color(1.00f, 0.81f, 0.20f);
            Color red = new Color(1.00f, 0.28f, 0.34f);
            Color orange = new Color(1.00f, 0.50f, 0.14f);
            Color cyan = new Color(0.15f, 0.80f, 0.97f);
            Color green = new Color(0.30f, 0.82f, 0.22f);

            switch (id)
            {
                case WeaponId.Shotgun:
                    // Stock + receiver + long barrel + pump grip + brass shell port
                    FillRectOutline(tex, 6, 20, 15, 12, isHackJob ? new Color(0.52f, 0.16f, 0.14f) : wood, ink);
                    FillRect(tex, 8, 28, 11, 2, isHackJob ? red : new Color(0.92f, 0.64f, 0.34f));
                    FillRectOutline(tex, 19, 25, 14, 11, isHackJob ? new Color(0.36f, 0.22f, 0.18f) : steelDark, ink);
                    FillRect(tex, 23, 29, 6, 3, gold);
                    FillRectOutline(tex, 31, 30, 23, 6, isHackJob ? orange : steel, ink);
                    FillRect(tex, 33, 34, 19, 2, isHackJob ? gold : steelHi);
                    FillRectOutline(tex, 31, 23, 14, 6, isHackJob ? red : wood, ink);
                    if (isHackJob)
                    {
                        // Dragon's Breath: glowing heat vents + roaring 3-tone comic fire blast!
                        FillRect(tex, 35, 31, 3, 2, Color.white);
                        FillRect(tex, 41, 31, 3, 2, Color.white);
                        FillCircleOutline(tex, 54, 33, 9, red, ink);
                        FillCircle(tex, 54, 33, 6, orange);
                        FillCircle(tex, 55, 34, 4, gold);
                        FillCircle(tex, 56, 35, 2, Color.white);
                        FillCircleOutline(tex, 47, 44, 4, orange, ink);
                    }
                    break;

                case WeaponId.Pistol:
                    // Chunky sidearm slide + grip + trigger guard + iron sight
                    FillRectOutline(tex, 15, 11, 11, 20, steelDark, ink);
                    FillRect(tex, 17, 14, 3, 12, steel);
                    FillRectOutline(tex, 14, 29, isHackJob ? 36 : 34, 12, isHackJob ? gold : steel, ink);
                    FillRect(tex, 16, 38, isHackJob ? 30 : 28, 3, isHackJob ? Color.white : steelHi);
                    FillRect(tex, 43, 41, 4, 3, isHackJob ? red : gold);
                    FillRectOutline(tex, 26, 21, 8, 8, steelDark, ink);
                    FillRect(tex, 28, 23, 4, 4, bg);
                    if (isHackJob)
                    {
                        // Pistol +PP: red laser sight + explosive comic muzzle burst!
                        FillRectOutline(tex, 32, 23, 14, 4, red, ink);
                        FillCircleOutline(tex, 53, 35, 9, orange, ink);
                        FillCircle(tex, 53, 35, 6, gold);
                        FillCircle(tex, 54, 36, 3, Color.white);
                        FillRect(tex, 47, 46, 10, 3, gold);
                        FillRect(tex, 51, 42, 3, 10, gold);
                    }
                    break;

                case WeaponId.BrassKnuckles:
                    // 4 chunky gold finger rings + beveled palm bar + glint
                    FillRectOutline(tex, 10, 16, 44, 10, gold, ink);
                    for (int i = 0; i < 4; i++)
                    {
                        int cx = 15 + i * 11;
                        FillCircleOutline(tex, cx, 35, 7, gold, ink);
                        FillCircle(tex, cx, 35, 3, bg);
                        FillRect(tex, cx - 2, 40, 4, 2, Color.white);
                    }
                    FillRect(tex, 14, 22, 36, 3, new Color(1f, 0.96f, 0.64f));
                    break;

                case WeaponId.Sniper:
                    // Long precision barrel + stock + big glowing scope + muzzle brake
                    FillRectOutline(tex, 5, 22, 14, 10, wood, ink);
                    FillRectOutline(tex, 17, 26, 14, 9, steelDark, ink);
                    FillRectOutline(tex, 29, 30, 29, 5, steel, ink);
                    FillRect(tex, 31, 33, 24, 2, steelHi);
                    FillRectOutline(tex, 54, 29, 5, 7, steelDark, ink);
                    if (isHackJob)
                    {
                        // Double Barrel Barrette: twin golden high-caliber barrel + twin muzzle brakes + glint!
                        FillRectOutline(tex, 29, 21, 29, 5, gold, ink);
                        FillRect(tex, 31, 24, 24, 2, Color.white);
                        FillRectOutline(tex, 54, 20, 5, 7, orange, ink);
                        FillCircle(tex, 58, 28, 3, gold);
                    }
                    FillRectOutline(tex, 19, 39, 19, 8, steelDark, ink);
                    FillRect(tex, 21, 42, 15, 3, isHackJob ? gold : cyan);
                    FillRect(tex, 33, 43, 3, 2, Color.white);
                    break;

                case WeaponId.AR:
                    // Full-auto rifle + curved mag + carry handle + front sight post
                    FillRectOutline(tex, 6, 24, 12, 11, steelDark, ink);
                    FillRectOutline(tex, 16, 26, 22, 11, steel, ink);
                    FillRectOutline(tex, 36, 29, 21, 6, steelDark, ink);
                    FillRectOutline(tex, 50, 35, 4, 5, steel, ink);
                    FillRectOutline(tex, 20, 38, 14, 6, steelDark, ink);
                    FillRectOutline(tex, 26, 12, 8, 14, gold, ink);
                    FillRect(tex, 28, 15, 2, 9, new Color(1f, 0.95f, 0.62f));
                    FillRect(tex, 18, 34, 18, 2, steelHi);
                    break;

                case WeaponId.SMG:
                    // Compact boxy bullet hose + long stick mag + charging handle
                    FillRectOutline(tex, 14, 28, 28, 14, steelDark, ink);
                    FillRect(tex, 16, 39, 24, 2, steelHi);
                    FillRectOutline(tex, 24, 42, 6, 4, steel, ink);
                    FillRectOutline(tex, 42, 32, 13, 6, steel, ink);
                    FillRectOutline(tex, 16, 14, 9, 14, steelDark, ink);
                    FillRectOutline(tex, 31, 10, 7, 18, gold, ink);
                    FillRect(tex, 33, 12, 2, 14, new Color(1f, 0.95f, 0.62f));
                    break;

                case WeaponId.GrenadeLauncher:
                    // Stock + chunky revolving drum + stubby wide barrel + HackJob shuriken & gold star!
                    FillRectOutline(tex, 6, 22, 12, 11, wood, ink);
                    FillCircleOutline(tex, 28, 30, 12, isHackJob ? new Color(0.24f, 0.28f, 0.40f) : steelDark, ink);
                    FillCircle(tex, 25, 34, 3, isHackJob ? gold : green);
                    FillCircle(tex, 32, 34, 3, gold);
                    FillCircle(tex, 28, 26, 3, red);
                    FillRectOutline(tex, 38, 26, 17, 11, isHackJob ? gold : steel, ink);
                    FillRect(tex, 40, 34, 13, 2, isHackJob ? Color.white : steelHi);
                    if (isHackJob)
                    {
                        // Metal of Honor: gleaming 4-blade ninja shuriken + gold honor star!
                        FillRectOutline(tex, 43, 45, 16, 4, steelHi, ink);
                        FillRectOutline(tex, 49, 39, 4, 16, steelHi, ink);
                        FillCircleOutline(tex, 51, 47, 4, gold, ink);
                        FillCircle(tex, 51, 47, 2, Color.white);
                    }
                    break;

                case WeaponId.FlameThrower:
                    // Fuel tank + nozzle + comic flame (or swirling cyan vortex for Horde Hoover)
                    FillRectOutline(tex, 9, 14, 16, 24, isHackJob ? cyan : red, ink);
                    FillRect(tex, 12, 28, 10, 4, gold);
                    FillRect(tex, 11, 18, 3, 8, Color.white);
                    FillRectOutline(tex, 23, 28, 18, 8, steelDark, ink);
                    if (isHackJob)
                    {
                        // Horde Hoover: wide vacuum funnel + swirling cyan suction vortex!
                        FillRectOutline(tex, 38, 24, 6, 16, steel, ink);
                        FillCircleOutline(tex, 50, 32, 10, cyan, ink);
                        FillCircleOutline(tex, 50, 32, 6, new Color(0.76f, 0.98f, 1.00f), new Color(0.10f, 0.45f, 0.68f));
                        FillCircle(tex, 50, 32, 3, Color.white);
                        FillRect(tex, 44, 46, 12, 2, cyan);
                        FillRect(tex, 46, 16, 10, 2, cyan);
                    }
                    else
                    {
                        FillCircleOutline(tex, 50, 33, 10, orange, ink);
                        FillCircle(tex, 52, 34, 6, gold);
                        FillCircle(tex, 50, 33, 3, Color.white);
                    }
                    break;

                case WeaponId.ChastityBelt:
                    // Riveted steel band + bold gold padlock + keyhole highlight
                    FillRectOutline(tex, 8, 26, 48, 12, steel, ink);
                    FillRect(tex, 10, 35, 44, 2, steelHi);
                    FillRect(tex, 12, 30, 4, 4, steelHi);
                    FillRect(tex, 48, 30, 4, 4, steelHi);
                    FillCircleOutline(tex, 32, 40, 8, gold, ink);
                    FillCircle(tex, 32, 40, 4, bg);
                    FillRectOutline(tex, 22, 18, 20, 18, gold, ink);
                    FillRect(tex, 24, 33, 16, 2, Color.white);
                    FillCircle(tex, 32, 28, 3, ink);
                    FillRect(tex, 31, 22, 2, 6, ink);
                    break;

                default:
                    FillCircleOutline(tex, 32, 32, 18, gold, ink);
                    break;
            }

            ApplyComicIconFrame(tex, ink, isHackJob
                ? new Color(1.00f, 0.81f, 0.22f, 0.80f)
                : new Color(1.00f, 1.00f, 1.00f, 0.24f));
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Draws a chunky cartoon spellbook/manual icon for Stat Tome draft cards.
        /// </summary>
        public static Texture2D GetTomeIcon(StatTomeId id)
        {
            string key = "tome_" + id;
            if (Cache.TryGetValue(key, out var tex)) return tex;

            Color ink = ComicInk;
            Color cover;
            switch (id)
            {
                case StatTomeId.LeadTome:          cover = new Color(1.00f, 0.28f, 0.34f); break;
                case StatTomeId.TriggerFingerTome: cover = new Color(1.00f, 0.58f, 0.14f); break;
                case StatTomeId.QuantityTome:      cover = new Color(1.00f, 0.81f, 0.20f); break;
                case StatTomeId.CardioTome:        cover = new Color(0.15f, 0.80f, 0.97f); break;
                case StatTomeId.ThiccTome:         cover = new Color(0.30f, 0.82f, 0.22f); break;
                case StatTomeId.MagnetTome:        cover = new Color(0.68f, 0.44f, 0.98f); break;
                default:                           cover = new Color(1.00f, 0.42f, 0.70f); break;
            }

            tex = CreateCanvas(64, 64, new Color(0.14f, 0.12f, 0.20f, 1f));
            PaintSubtleCanvasHalftone(tex, new Color(1f, 1f, 1f, 0.08f));
            FillRectOutline(tex, 12, 8, 40, 48, cover, ink);
            FillRect(tex, 14, 10, 7, 44, new Color(cover.r * 0.65f, cover.g * 0.65f, cover.b * 0.65f));
            FillRectOutline(tex, 44, 12, 6, 40, new Color(1.00f, 0.96f, 0.86f), ink);
            FillCircleOutline(tex, 31, 32, 9, new Color(1.00f, 0.86f, 0.22f), ink);
            ApplyComicIconFrame(tex, ink, new Color(1f, 1f, 1f, 0.24f));
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        // =====================================================================
        // WAVE C (SPEC 028): COMIC-ARCADE PROCEDURAL TEXTURES & STOREFRONT ART
        // =====================================================================

        /// <summary>
        /// Seamless tileable 32x32 comic Ben-Day halftone dot tile (white dots on transparent alpha
        /// so GUI.color can tint it into ink, gold, crimson, or cyan comic dot patterns!).
        /// </summary>
        public static Texture2D GetHalftoneTexture()
        {
            const string key = "ui_halftone_32";
            if (Cache.TryGetValue(key, out var tex)) return tex;

            const int sz = 32;
            tex = CreateCanvas(sz, sz, new Color(1f, 1f, 1f, 0f));
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            // Classic staggered 45-degree Ben-Day dot grid (period 8px)
            for (int gy = 0; gy < 4; gy++)
            {
                for (int gx = 0; gx < 4; gx++)
                {
                    int cx = gx * 8 + ((gy & 1) == 0 ? 2 : 6);
                    int cy = gy * 8 + 4;
                    DrawSoftHalftoneDot(tex, cx, cy, 2.05f);
                }
            }

            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Seamless tileable 64x64 warm corkboard pattern texture for the Evidence Board Codex backdrop.
        /// </summary>
        public static Texture2D GetCorkboardTexture()
        {
            const string key = "ui_corkboard_64";
            if (Cache.TryGetValue(key, out var tex)) return tex;

            const int sz = 64;
            tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };

            Color baseCork = new Color(0.776f, 0.592f, 0.369f, 1f);  // #c6975e
            Color darkCork = new Color(0.580f, 0.404f, 0.220f, 1f);
            Color lightCork = new Color(0.878f, 0.722f, 0.494f, 1f);

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float n1 = Hash2D(x, y, 17);
                    float n2 = Hash2D(x >> 1, y >> 1, 53);
                    float n3 = Hash2D(x >> 2, y >> 2, 101);
                    Color c = Color.Lerp(baseCork, lightCork, n3 * 0.35f);
                    if (n1 < 0.14f) c = Color.Lerp(c, darkCork, 0.60f);
                    else if (n1 > 0.88f) c = Color.Lerp(c, lightCork, 0.48f);
                    else c = Color.Lerp(c, darkCork, n2 * 0.22f);
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Crisp 32x32 red comic pushpin sprite with thick #14121d ink outline, glossy highlight, and pin needle.
        /// </summary>
        public static Texture2D GetPushpinTexture()
        {
            const string key = "ui_pushpin_32";
            if (Cache.TryGetValue(key, out var tex)) return tex;

            tex = CreateCanvas(32, 32, new Color(0f, 0f, 0f, 0f));
            tex.filterMode = FilterMode.Bilinear;

            Color ink = ComicInk;
            Color red = new Color(0.98f, 0.22f, 0.28f, 1f);
            Color redDark = new Color(0.70f, 0.10f, 0.16f, 1f);
            Color silver = new Color(0.82f, 0.86f, 0.92f, 1f);

            // Soft drop shadow beneath pin
            FillCircle(tex, 18, 13, 9, new Color(0.078f, 0.071f, 0.114f, 0.45f));
            // Metallic pin needle sticking down-left into corkboard
            FillLine(tex, 14, 14, 8, 5, 2, ink);
            FillLine(tex, 14, 14, 9, 6, 1, silver);
            // Outer base flange
            FillCircleOutline(tex, 16, 17, 9, redDark, ink);
            // Raised top cap
            FillCircleOutline(tex, 17, 20, 7, red, ink);
            // Glossy cartoon crescent highlight
            FillCircle(tex, 15, 22, 2, Color.white);
            FillRect(tex, 14, 24, 2, 1, Color.white);

            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Crisp 32x32 diagonal warm masking-tape corner accent strip with ink outline.
        /// </summary>
        public static Texture2D GetCornerTapeTexture()
        {
            const string key = "ui_corner_tape_32";
            if (Cache.TryGetValue(key, out var tex)) return tex;

            tex = CreateCanvas(32, 32, new Color(0f, 0f, 0f, 0f));
            tex.filterMode = FilterMode.Bilinear;

            Color tapeFill = new Color(0.976f, 0.914f, 0.722f, 0.88f);
            Color tapeRim = new Color(0.078f, 0.071f, 0.114f, 0.82f);
            Color tapeHi = new Color(1.000f, 0.980f, 0.900f, 0.92f);

            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    // Diagonal strip along x + y = 26..38
                    int d = x + y;
                    int span = Mathf.Abs(x - y);
                    if (d >= 23 && d <= 39 && span <= 22)
                    {
                        bool edge = (d <= 25 || d >= 37 || span >= 20);
                        Color c = edge ? tapeRim : ((d == 26 || d == 27) ? tapeHi : tapeFill);
                        tex.SetPixel(x, y, c);
                    }
                }
            }

            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Dramatic 48x48 comic skull + 3-point golden crown emblem for the Boss HP bar.
        /// </summary>
        public static Texture2D GetBossSkullCrownTexture()
        {
            const string key = "ui_boss_skull_crown_48";
            if (Cache.TryGetValue(key, out var tex)) return tex;

            tex = CreateCanvas(48, 48, new Color(0f, 0f, 0f, 0f));
            tex.filterMode = FilterMode.Bilinear;

            Color ink = ComicInk;
            Color bone = new Color(0.98f, 0.96f, 0.88f, 1f);
            Color boneShade = new Color(0.84f, 0.80f, 0.72f, 1f);
            Color gold = new Color(1.00f, 0.81f, 0.20f, 1f);
            Color red = new Color(1.00f, 0.22f, 0.28f, 1f);

            // Skull cranium + jaw
            FillRectOutline(tex, 15, 7, 18, 10, bone, ink);
            FillCircleOutline(tex, 24, 22, 13, bone, ink);
            FillRect(tex, 15, 13, 18, 3, boneShade);
            // Teeth lines
            FillRect(tex, 19, 7, 2, 7, ink);
            FillRect(tex, 23, 7, 2, 7, ink);
            FillRect(tex, 27, 7, 2, 7, ink);
            // Menacing eye sockets + glowing red pupils
            FillCircle(tex, 18, 22, 4, ink);
            FillCircle(tex, 30, 22, 4, ink);
            FillCircle(tex, 18, 22, 2, red);
            FillCircle(tex, 30, 22, 2, red);
            // Nose cavity
            FillRect(tex, 23, 16, 2, 4, ink);
            // Golden 3-point crown perched on cranium
            FillRectOutline(tex, 12, 33, 24, 6, gold, ink);
            FillRectOutline(tex, 12, 38, 5, 7, gold, ink);
            FillRectOutline(tex, 21, 38, 6, 8, gold, ink);
            FillRectOutline(tex, 31, 38, 5, 7, gold, ink);
            FillRect(tex, 14, 35, 20, 2, Color.white);
            FillCircle(tex, 24, 36, 2, red);

            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Crisp 32x32 5-pointed deluxe comic star icon for Storefront Rental 5-pip meters.
        /// </summary>
        public static Texture2D GetStarIconTexture(bool filled)
        {
            string key = filled ? "ui_star_filled_32" : "ui_star_empty_32";
            if (Cache.TryGetValue(key, out var tex)) return tex;

            tex = CreateCanvas(32, 32, new Color(0f, 0f, 0f, 0f));
            tex.filterMode = FilterMode.Bilinear;

            Color ink = ComicInk;
            Color fill = filled ? new Color(1.00f, 0.81f, 0.20f, 1f) : new Color(0.24f, 0.22f, 0.34f, 1f);
            Color hi = filled ? new Color(1.00f, 0.97f, 0.72f, 1f) : new Color(0.34f, 0.32f, 0.46f, 1f);

            FillPolygonStar(tex, 16f, 16f, 14.5f, 6.8f, ink);
            FillPolygonStar(tex, 16f, 16f, 11.8f, 5.2f, fill);
            if (filled)
            {
                FillCircle(tex, 14, 20, 2, hi);
                FillRect(tex, 15, 22, 2, 3, Color.white);
            }

            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Draws crisp thick-ink 64x64 procedural comic shop awning icons for all 8 Storefront Rentals!
        /// Every shop features a classic striped mall awning canopy + bold cel-shaded emblem.
        /// </summary>
        public static Texture2D GetStorefrontIcon(StorefrontId id)
        {
            string key = "storefront_" + id;
            if (Cache.TryGetValue(key, out var tex)) return tex;

            Color ink = ComicInk;
            Color cream = new Color(1.00f, 0.965f, 0.863f, 1f);
            Color glass = new Color(0.84f, 0.94f, 0.98f, 1f);
            Color gold = new Color(1.00f, 0.81f, 0.20f, 1f);
            Color red = new Color(0.98f, 0.26f, 0.32f, 1f);
            Color cyan = new Color(0.15f, 0.80f, 0.97f, 1f);
            Color green = new Color(0.28f, 0.82f, 0.34f, 1f);
            Color magenta = new Color(0.92f, 0.28f, 0.76f, 1f);
            Color navy = new Color(0.18f, 0.32f, 0.64f, 1f);

            Color awningColor;
            switch (id)
            {
                case StorefrontId.ShoeShop:     awningColor = cyan; break;
                case StorefrontId.VitaminShop:  awningColor = green; break;
                case StorefrontId.MallGym:      awningColor = red; break;
                case StorefrontId.Pharmacy:     awningColor = new Color(0.16f, 0.78f, 0.56f, 1f); break;
                case StorefrontId.Arcade:       awningColor = magenta; break;
                case StorefrontId.PawnShop:     awningColor = gold; break;
                case StorefrontId.MallOffice:   awningColor = new Color(0.28f, 0.56f, 0.96f, 1f); break;
                default:                        awningColor = navy; break;
            }

            tex = CreateCanvas(64, 64, new Color(0.14f, 0.13f, 0.21f, 1f));
            // Shopfront cream body + glass window
            FillRectOutline(tex, 8, 6, 48, 38, cream, ink);
            FillRectOutline(tex, 13, 10, 38, 28, glass, ink);
            // Diagonal window sheen
            FillLine(tex, 16, 33, 24, 36, 2, Color.white);

            // Striped comic shop awning canopy across top (y = 42..58)
            FillRectOutline(tex, 5, 42, 54, 16, awningColor, ink);
            for (int s = 0; s < 5; s++)
            {
                int sx = 7 + s * 10;
                Color stripe = (s % 2 == 0) ? awningColor : cream;
                FillRect(tex, sx, 43, 10, 14, stripe);
                // Scalloped awning flap along bottom edge
                FillCircleOutline(tex, sx + 5, 42, 5, stripe, ink);
            }
            // Crisp top awning highlight
            FillRect(tex, 7, 55, 50, 2, new Color(1f, 1f, 1f, 0.45f));

            // Distinctive shop emblem inside the storefront window
            switch (id)
            {
                case StorefrontId.ShoeShop:
                    // Chunky red sneaker + speed wing
                    FillRectOutline(tex, 16, 13, 30, 7, Color.white, ink); // sole
                    FillRectOutline(tex, 17, 20, 24, 11, red, ink);        // upper
                    FillRect(tex, 25, 28, 10, 3, Color.white);             // laces
                    FillRectOutline(tex, 15, 29, 10, 5, gold, ink);        // speed wing
                    break;

                case StorefrontId.VitaminShop:
                    // Vitamin bottle + bright green/yellow heart cross
                    FillRectOutline(tex, 22, 11, 20, 22, new Color(1.00f, 0.62f, 0.16f), ink);
                    FillRectOutline(tex, 25, 33, 14, 5, Color.white, ink);
                    FillRect(tex, 30, 15, 4, 14, Color.white);
                    FillRect(tex, 25, 20, 14, 4, Color.white);
                    break;

                case StorefrontId.MallGym:
                    // Chunky iron dumbbell
                    FillRectOutline(tex, 20, 21, 24, 6, new Color(0.74f, 0.78f, 0.86f), ink);
                    FillRectOutline(tex, 14, 14, 8, 20, new Color(0.24f, 0.27f, 0.34f), ink);
                    FillRectOutline(tex, 42, 14, 8, 20, new Color(0.24f, 0.27f, 0.34f), ink);
                    FillRect(tex, 16, 28, 3, 4, Color.white);
                    FillRect(tex, 44, 28, 3, 4, Color.white);
                    break;

                case StorefrontId.Pharmacy:
                    // Crisp med cross inside cream badge
                    FillRectOutline(tex, 28, 12, 8, 24, red, ink);
                    FillRectOutline(tex, 20, 20, 24, 8, red, ink);
                    FillRect(tex, 29, 13, 6, 22, red);
                    FillRect(tex, 21, 21, 22, 6, red);
                    FillRect(tex, 29, 31, 3, 3, Color.white);
                    break;

                case StorefrontId.Arcade:
                    // Retro arcade joystick + bright yellow action button
                    FillRectOutline(tex, 16, 12, 32, 10, new Color(0.22f, 0.20f, 0.32f), ink);
                    FillRectOutline(tex, 24, 22, 4, 10, new Color(0.84f, 0.88f, 0.94f), ink);
                    FillCircleOutline(tex, 26, 33, 6, red, ink);
                    FillCircle(tex, 24, 35, 2, Color.white);
                    FillCircleOutline(tex, 40, 24, 4, gold, ink);
                    break;

                case StorefrontId.PawnShop:
                    // Classic 3-ball pawn sign + sparkling cyan gem
                    FillCircleOutline(tex, 24, 27, 6, gold, ink);
                    FillCircleOutline(tex, 40, 27, 6, gold, ink);
                    FillCircleOutline(tex, 32, 17, 6, gold, ink);
                    FillCircle(tex, 22, 29, 2, Color.white);
                    FillCircle(tex, 38, 29, 2, Color.white);
                    FillCircle(tex, 30, 19, 2, Color.white);
                    break;

                case StorefrontId.MallOffice:
                    // Brass office clipboard + golden manager key
                    FillRectOutline(tex, 18, 12, 22, 24, new Color(0.82f, 0.62f, 0.34f), ink);
                    FillRect(tex, 21, 15, 16, 18, Color.white);
                    FillRect(tex, 24, 27, 10, 2, ink);
                    FillRect(tex, 24, 22, 10, 2, ink);
                    FillCircleOutline(tex, 44, 28, 5, gold, ink);
                    FillRectOutline(tex, 43, 14, 3, 10, gold, ink);
                    break;

                case StorefrontId.SecurityDesk:
                    // Shining gold mall-cop badge shield + star
                    FillRectOutline(tex, 20, 14, 24, 22, gold, ink);
                    FillCircleOutline(tex, 32, 14, 10, gold, ink);
                    FillPolygonStar(tex, 32f, 24f, 8.5f, 4.0f, navy);
                    FillRect(tex, 23, 32, 18, 2, Color.white);
                    break;
            }

            ApplyComicIconFrame(tex, ink, new Color(1f, 1f, 1f, 0.32f));
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        /// <summary>
        /// Crisp 64x64 comic biome emblem for Stage Transition Comic Title Cards (Stages 1-4).
        /// </summary>
        public static Texture2D GetBiomeIcon(MallBiomeType biome)
        {
            string key = "biome_" + biome;
            if (Cache.TryGetValue(key, out var tex)) return tex;

            Color ink = ComicInk;
            Color gold = new Color(1.00f, 0.81f, 0.20f, 1f);
            Color cyan = new Color(0.15f, 0.80f, 0.97f, 1f);
            Color red = new Color(1.00f, 0.28f, 0.34f, 1f);
            Color green = new Color(0.30f, 0.82f, 0.22f, 1f);

            switch (biome)
            {
                case MallBiomeType.BlackFriday:
                    tex = CreateCanvas(64, 64, new Color(0.11f, 0.08f, 0.22f, 1f));
                    PaintSubtleCanvasHalftone(tex, new Color(1.00f, 0.28f, 0.56f, 0.16f));
                    // Crescent moon + bright red SALE price tag burst
                    FillCircleOutline(tex, 20, 44, 10, gold, ink);
                    FillCircle(tex, 24, 46, 8, new Color(0.11f, 0.08f, 0.22f, 1f));
                    FillRectOutline(tex, 22, 12, 32, 22, red, ink);
                    FillCircleOutline(tex, 27, 23, 3, Color.white, ink);
                    FillRect(tex, 33, 25, 16, 4, gold);
                    FillRect(tex, 33, 17, 12, 4, Color.white);
                    break;

                case MallBiomeType.FloodedMall:
                    tex = CreateCanvas(64, 64, new Color(0.08f, 0.18f, 0.24f, 1f));
                    PaintSubtleCanvasHalftone(tex, new Color(0.18f, 0.88f, 0.96f, 0.16f));
                    // Yellow wet-floor hazard triangle + comic ocean waves
                    FillRectOutline(tex, 18, 28, 28, 24, gold, ink);
                    FillRect(tex, 30, 38, 4, 10, ink);
                    FillRect(tex, 30, 32, 4, 4, ink);
                    for (int i = 0; i < 4; i++)
                    {
                        FillCircleOutline(tex, 12 + i * 14, 16, 10, cyan, ink);
                    }
                    FillRect(tex, 4, 4, 56, 12, new Color(0.10f, 0.56f, 0.78f, 1f));
                    break;

                case MallBiomeType.BackroomsWing:
                    tex = CreateCanvas(64, 64, new Color(0.24f, 0.22f, 0.10f, 1f));
                    PaintSubtleCanvasHalftone(tex, new Color(1.00f, 0.88f, 0.24f, 0.18f));
                    // Humming fluorescent ceiling panel + black/yellow hazard door stripe
                    FillRectOutline(tex, 10, 40, 44, 14, new Color(1.00f, 0.98f, 0.76f), ink);
                    FillRect(tex, 14, 44, 36, 6, Color.white);
                    FillRectOutline(tex, 10, 12, 44, 20, gold, ink);
                    for (int s = 0; s < 4; s++)
                    {
                        FillLine(tex, 14 + s * 11, 14, 20 + s * 11, 30, 4, ink);
                    }
                    break;

                default: // ClassicMall
                    tex = CreateCanvas(64, 64, new Color(0.18f, 0.44f, 0.72f, 1f));
                    PaintSubtleCanvasHalftone(tex, new Color(1f, 1f, 1f, 0.14f));
                    // Sunny skylight arch + mall palm tree
                    FillCircleOutline(tex, 46, 46, 9, gold, ink);
                    FillRectOutline(tex, 28, 10, 8, 26, new Color(0.68f, 0.44f, 0.22f), ink);
                    FillCircleOutline(tex, 20, 38, 9, green, ink);
                    FillCircleOutline(tex, 32, 42, 10, green, ink);
                    FillCircleOutline(tex, 44, 37, 9, green, ink);
                    FillRectOutline(tex, 10, 6, 44, 8, new Color(1.00f, 0.96f, 0.86f), ink);
                    break;
            }

            ApplyComicIconFrame(tex, ink, new Color(1f, 1f, 1f, 0.36f));
            tex.Apply();
            Cache[key] = tex;
            return tex;
        }

        private static Texture2D CreateCanvas(int w, int h, Color bg)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var cols = new Color[w * h];
            for (int i = 0; i < cols.Length; i++) cols[i] = bg;
            tex.SetPixels(cols);
            return tex;
        }

        private static void PaintSubtleCanvasHalftone(Texture2D t, Color dotCol)
        {
            for (int py = 4; py < t.height - 4; py += 6)
            {
                int offset = ((py / 6) & 1) == 0 ? 0 : 3;
                for (int px = 4 + offset; px < t.width - 4; px += 6)
                {
                    BlendPixel(t, px, py, dotCol);
                    BlendPixel(t, px + 1, py, dotCol);
                    BlendPixel(t, px, py + 1, dotCol);
                }
            }
        }

        private static void ApplyComicIconFrame(Texture2D t, Color ink, Color innerRim)
        {
            int w = t.width;
            int h = t.height;
            // 2px outer ink border
            FillRect(t, 0, 0, w, 2, ink);
            FillRect(t, 0, h - 2, w, 2, ink);
            FillRect(t, 0, 0, 2, h, ink);
            FillRect(t, w - 2, 0, 2, h, ink);
            // 1px crisp comic inner highlight rim along top & left
            for (int x = 2; x < w - 2; x++) BlendPixel(t, x, h - 3, innerRim);
            for (int y = 2; y < h - 2; y++) BlendPixel(t, 2, y, innerRim);
        }

        private static void BlendPixel(Texture2D t, int x, int y, Color src)
        {
            if (x < 0 || x >= t.width || y < 0 || y >= t.height) return;
            Color dst = t.GetPixel(x, y);
            float a = src.a;
            Color outCol = new Color(
                dst.r * (1f - a) + src.r * a,
                dst.g * (1f - a) + src.g * a,
                dst.b * (1f - a) + src.b * a,
                Mathf.Clamp01(dst.a + a * (1f - dst.a)));
            t.SetPixel(x, y, outCol);
        }

        private static void DrawSoftHalftoneDot(Texture2D t, int cx, int cy, float radius)
        {
            int rInt = Mathf.CeilToInt(radius + 1f);
            for (int dy = -rInt; dy <= rInt; dy++)
            {
                for (int dx = -rInt; dx <= rInt; dx++)
                {
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > radius + 0.6f) continue;
                    float a = Mathf.Clamp01(1f - Mathf.Max(0f, dist - (radius - 0.55f)) / 1.15f);
                    int px = (cx + dx + t.width) % t.width;
                    int py = (cy + dy + t.height) % t.height;
                    Color cur = t.GetPixel(px, py);
                    if (a > cur.a) t.SetPixel(px, py, new Color(1f, 1f, 1f, a));
                }
            }
        }

        private static float Hash2D(int x, int y, int seed)
        {
            int h = x * 374761393 + y * 668265263 + seed * 1442695041;
            h = (h ^ (h >> 13)) * 1274126177;
            h ^= (h >> 16);
            return (h & 0x7fffffff) / (float)0x7fffffff;
        }

        private static void FillLine(Texture2D t, int x0, int y0, int x1, int y1, int thickness, Color c)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            if (steps <= 0)
            {
                FillCircle(t, x0, y0, Mathf.Max(1, thickness / 2), c);
                return;
            }
            int r = Mathf.Max(0, thickness / 2);
            for (int i = 0; i <= steps; i++)
            {
                float f = i / (float)steps;
                int px = Mathf.RoundToInt(Mathf.Lerp(x0, x1, f));
                int py = Mathf.RoundToInt(Mathf.Lerp(y0, y1, f));
                if (r <= 0)
                {
                    if (px >= 0 && px < t.width && py >= 0 && py < t.height) t.SetPixel(px, py, c);
                }
                else
                {
                    FillCircle(t, px, py, r, c);
                }
            }
        }

        private static void FillPolygonStar(Texture2D t, float cx, float cy, float outerR, float innerR, Color c)
        {
            const int pts = 10;
            float[] vx = new float[pts];
            float[] vy = new float[pts];
            for (int i = 0; i < pts; i++)
            {
                float ang = Mathf.PI * 0.5f + i * (Mathf.PI * 2f / pts);
                float r = (i % 2 == 0) ? outerR : innerR;
                vx[i] = cx + Mathf.Cos(ang) * r;
                vy[i] = cy + Mathf.Sin(ang) * r;
            }

            int minX = Mathf.Max(0, Mathf.FloorToInt(cx - outerR - 1f));
            int maxX = Mathf.Min(t.width - 1, Mathf.CeilToInt(cx + outerR + 1f));
            int minY = Mathf.Max(0, Mathf.FloorToInt(cy - outerR - 1f));
            int maxY = Mathf.Min(t.height - 1, Mathf.CeilToInt(cy + outerR + 1f));

            for (int py = minY; py <= maxY; py++)
            {
                float fy = py + 0.5f;
                for (int px = minX; px <= maxX; px++)
                {
                    float fx = px + 0.5f;
                    bool inside = false;
                    for (int i = 0, j = pts - 1; i < pts; j = i++)
                    {
                        bool intersect = ((vy[i] > fy) != (vy[j] > fy)) &&
                            (fx < (vx[j] - vx[i]) * (fy - vy[i]) / ((vy[j] - vy[i]) + 1e-6f) + vx[i]);
                        if (intersect) inside = !inside;
                    }
                    if (inside) t.SetPixel(px, py, c);
                }
            }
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
