using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;

namespace LetThemEat.UI
{
    /// <summary>
    /// Zero-dependency cheeky arcade UI for Let. Them. Eat.
    /// Displays Character Select, Gameplay HUD, Mall Radar Minimap, HackJob Evolution Draft Cards,
    /// and procedural cartoon item icons (including Silver Spraypaint + Brown Paper Bag!).
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        private GameManager _gm;
        private Texture2D _whiteTex;
        private GUIStyle _titleStyle;
        private GUIStyle _boldStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _hintStyle;
        private GUIStyle _centerStyle;

        public void Initialize(GameManager gm)
        {
            _gm = gm;
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;
            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _titleStyle.normal.textColor = new Color(1f, 0.86f, 0.22f);

            _boldStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = true };
            _boldStyle.normal.textColor = Color.white;

            _smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            _smallStyle.normal.textColor = new Color(0.88f, 0.90f, 0.95f);

            _hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, wordWrap = true };
            _hintStyle.normal.textColor = new Color(1f, 0.84f, 0.28f);

            _centerStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _centerStyle.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            if (_gm == null) return;
            EnsureStyles();

            switch (_gm.State)
            {
                case GameState.CharacterSelect: DrawCharacterSelect(); break;
                case GameState.Playing:         DrawGameplayHUD(); break;
                case GameState.Drafting:        DrawGameplayHUD(); DrawDraftModal(); break;
                case GameState.GameOver:        DrawGameOver(); break;
            }
        }

        private void DrawCharacterSelect()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), new Color(0.05f, 0.06f, 0.10f, 0.72f));

            GUI.Label(new Rect(0, 24, w, 46), "LET. THEM. EAT.", _titleStyle);
            GUI.Label(new Rect(0, 68, w, 26), "Grounded Guns • Procedural Mall Store Raids • Duct-Taped HACKJOB Evolutions", _centerStyle);

            var chars = _gm.Database.Characters;
            float cardW = Mathf.Min(235f, (w - 100f) / chars.Count - 12f);
            float cardH = 285f;
            float totalW = chars.Count * cardW + (chars.Count - 1) * 14f;
            float startX = (w - totalW) * 0.5f;
            float startY = 116f;

            for (int i = 0; i < chars.Count; i++)
            {
                var c = chars[i];
                bool selected = _gm.SelectedCharacter == c.id;
                Rect r = new Rect(startX + i * (cardW + 14f), startY, cardW, cardH);

                DrawRect(r, selected ? new Color(0.18f, 0.24f, 0.38f, 0.96f) : new Color(0.10f, 0.12f, 0.18f, 0.92f));
                DrawRect(new Rect(r.x, r.y, r.width, 8f), c.accentColor);

                GUI.Label(new Rect(r.x + 12, r.y + 16, r.width - 24, 24), c.displayName, _boldStyle);
                GUI.Label(new Rect(r.x + 12, r.y + 38, r.width - 24, 20), c.title, _smallStyle);
                GUI.Label(new Rect(r.x + 12, r.y + 62, r.width - 24, 52), c.cheekyBio, _smallStyle);

                var startW = _gm.Database.GetWeapon(c.startingWeapon);
                var cat = _gm.Database.GetItem(startW.catalystItem);
                GUI.Label(new Rect(r.x + 12, r.y + 118, r.width - 24, 24), $"Gun: {startW.displayName}", _boldStyle);
                GUI.Label(new Rect(r.x + 12, r.y + 140, r.width - 24, 34), $"HackJob (+{cat.displayName}): {startW.hackJobName}", _hintStyle);
                GUI.Label(new Rect(r.x + 12, r.y + 178, r.width - 24, 54), $"Passive ({c.uniqueBuffName}):\n{c.uniqueBuffDescription}", _smallStyle);

                if (GUI.Button(new Rect(r.x + 14, r.y + r.height - 40, r.width - 28, 30), selected ? "SELECTED" : "PICK SURVIVOR"))
                {
                    _gm.SelectedCharacter = c.id;
                }
            }

            float btnY = startY + cardH + 22f;
            if (GUI.Button(new Rect(w * 0.5f - 230, btnY, 200, 42), $"Reroll Mall (#{_gm.MallSeed})"))
            {
                _gm.RerollMallSeed();
            }
            if (GUI.Button(new Rect(w * 0.5f + 10, btnY, 220, 42), "ENTER THE MALL!"))
            {
                _gm.StartRun(_gm.SelectedCharacter);
            }

            GUI.Label(new Rect(0, btnY + 54, w, 46),
                "WASD Move | Mouse Aim + Left-Click Shoot (or Arrow Keys Twin-Stick) | Space Multi-Jump | Shift/Ctrl Escalator Slide | Q/E Rotate Camera",
                _centerStyle);
        }

        private void DrawGameplayHUD()
        {
            var s = _gm.Stats;
            float w = Screen.width;

            // Top-Left Stats Panel
            DrawRect(new Rect(14, 14, 285, 118), new Color(0.06f, 0.08f, 0.13f, 0.86f));
            GUI.Label(new Rect(24, 20, 265, 22), $"{s.Character.displayName}  —  Lv.{s.Level}", _boldStyle);

            DrawBar(new Rect(24, 46, 265, 18), s.CurrentHp / Mathf.Max(1f, s.MaxHp),
                new Color(0.92f, 0.22f, 0.26f), $"HP {Mathf.CeilToInt(s.CurrentHp)} / {Mathf.CeilToInt(s.MaxHp)}");

            DrawBar(new Rect(24, 70, 265, 14), s.CurrentXp / Mathf.Max(1f, s.XpToNextLevel),
                new Color(0.24f, 0.90f, 0.64f), $"XP {Mathf.FloorToInt(s.CurrentXp)} / {Mathf.FloorToInt(s.XpToNextLevel)}");

            GUI.Label(new Rect(24, 92, 265, 22),
                $"Kills: {s.Kills}  |  Horde: {_gm.Horde.AliveCount}  |  HackJobs: {s.HackJobsForged}", _smallStyle);

            // Top-Center Timer & Miniboss Bar
            int mins = Mathf.FloorToInt(s.ElapsedTime / 60f);
            int secs = Mathf.FloorToInt(s.ElapsedTime % 60f);
            DrawRect(new Rect(w * 0.5f - 95, 14, 190, 34), new Color(0.06f, 0.08f, 0.13f, 0.86f));
            GUI.Label(new Rect(w * 0.5f - 95, 16, 190, 30), $"{mins:00}:{secs:00}  •  MALL #{_gm.MallSeed}", _centerStyle);

            if (_gm.Horde.ActiveBossIndex >= 0)
            {
                var boss = _gm.Horde.Zombies[_gm.Horde.ActiveBossIndex];
                DrawRect(new Rect(w * 0.5f - 210, 56, 420, 44), new Color(0.14f, 0.04f, 0.08f, 0.90f));
                GUI.Label(new Rect(w * 0.5f - 205, 58, 410, 20), boss.DisplayName, _centerStyle);
                DrawBar(new Rect(w * 0.5f - 200, 78, 400, 16), boss.Hp / Mathf.Max(1f, boss.MaxHp),
                    new Color(1f, 0.34f, 0.18f), $"{Mathf.CeilToInt(boss.Hp)} HP");
            }

            if (_gm.BannerTimer > 0f)
            {
                DrawRect(new Rect(w * 0.5f - 290, 110, 580, 34), new Color(0.95f, 0.65f, 0.12f, 0.94f));
                GUI.Label(new Rect(w * 0.5f - 285, 112, 570, 30), _gm.BannerText, _centerStyle);
            }

            // Bottom-Left Weapons & Catalyst Icons Bar
            DrawRect(new Rect(14, Screen.height - 108, 560, 94), new Color(0.06f, 0.08f, 0.13f, 0.86f));
            string weaponLine = "ARSENAL: ";
            for (int i = 0; i < s.Weapons.Count; i++)
            {
                var eq = s.Weapons[i];
                string tag = eq.IsHackJob ? "★HACKJOB" : $"Lv.{eq.Level}";
                weaponLine += $"[{eq.ActiveName} {tag}]  ";
            }
            GUI.Label(new Rect(24, Screen.height - 102, 540, 38), weaponLine, _boldStyle);

            float ix = 24;
            foreach (var kv in s.Items)
            {
                var tex = IconGenerator.GetItemIcon(kv.Key);
                GUI.DrawTexture(new Rect(ix, Screen.height - 56, 36, 36), tex);
                GUI.Label(new Rect(ix + 22, Screen.height - 34, 24, 18), $"x{kv.Value}", _hintStyle);
                ix += 44;
                if (ix > 530) break;
            }

            // Bottom-Right Twin-Stick Controls Strip
            float ctrlW = Mathf.Clamp(w - 600f, 280f, 460f);
            float ctrlH = ctrlW < 380f ? 52f : 40f;
            float ctrlX = w - ctrlW - 14f;
            float ctrlY = ctrlX < 582f ? Screen.height - 108f - ctrlH - 8f : Screen.height - ctrlH - 14f;
            DrawRect(new Rect(ctrlX, ctrlY, ctrlW, ctrlH), new Color(0.06f, 0.08f, 0.13f, 0.80f));
            GUI.Label(new Rect(ctrlX + 10f, ctrlY + 4f, ctrlW - 20f, ctrlH - 8f),
                "WASD Move | Mouse Aim + Left-Click Shoot (or Arrow Keys Twin-Stick) | Space Multi-Jump | Shift/Ctrl Escalator Slide | Q/E Rotate Camera",
                _smallStyle);

            // Top-Right Procedural Mall Minimap
            DrawMinimap(new Rect(w - 178, 14, 164, 164));
        }

        private void DrawMinimap(Rect mapRect)
        {
            DrawRect(mapRect, new Color(0.06f, 0.08f, 0.13f, 0.88f));
            float ext = _gm.Mall.HalfExtent;

            System.Func<float, float> toX = wx => mapRect.x + ((wx + ext) / (ext * 2f)) * mapRect.width;
            System.Func<float, float> toY = wz => mapRect.y + ((ext - wz) / (ext * 2f)) * mapRect.height;

            foreach (var wall in _gm.Mall.Walls)
            {
                float x0 = toX(wall.MinX), x1 = toX(wall.MaxX);
                float y0 = toY(wall.MaxZ), y1 = toY(wall.MinZ);
                DrawRect(new Rect(x0, y0, Mathf.Max(2f, x1 - x0), Mathf.Max(2f, y1 - y0)), new Color(0.45f, 0.50f, 0.60f, 0.9f));
            }

            foreach (var c in _gm.Loot.Crates)
            {
                if (c.Opened) continue;
                float cx = toX(c.Position.x), cy = toY(c.Position.z);
                float sz = c.IsBossCrate ? 7f : 5f;
                DrawRect(new Rect(cx - sz * 0.5f, cy - sz * 0.5f, sz, sz),
                    c.IsBossCrate ? new Color(1f, 0.82f, 0.14f) : new Color(0.24f, 0.92f, 1f));
            }

            // Active Anchor Department Store Risk Shrines (red dots)
            foreach (var shrine in _gm.Loot.Shrines)
            {
                if (shrine.Triggered) continue;
                float sx = toX(shrine.Position.x), sy = toY(shrine.Position.z);
                DrawRect(new Rect(sx - 3.5f, sy - 3.5f, 7f, 7f), new Color(1.00f, 0.18f, 0.26f));
            }

            // Pinned Secret Backrooms Maintenance Door (small yellow dot)
            var backPos = _gm.Mall.BackroomsDoorPosition;
            DrawRect(new Rect(toX(backPos.x) - 2.5f, toY(backPos.z) - 2.5f, 5f, 5f), new Color(1.00f, 0.90f, 0.24f));

            if (_gm.Horde.ActiveBossIndex >= 0)
            {
                var bp = _gm.Horde.Zombies[_gm.Horde.ActiveBossIndex].Position;
                DrawRect(new Rect(toX(bp.x) - 4, toY(bp.z) - 4, 8, 8), new Color(1f, 0.22f, 0.22f));
            }

            var pp = _gm.Player.transform.position;
            DrawRect(new Rect(toX(pp.x) - 3.5f, toY(pp.z) - 3.5f, 7, 7), Color.white);

            // Floor Indicator Badge (1F vs 2F)
            bool onSecondFloor = pp.y >= 3.2f;
            string floorTag = onSecondFloor ? "2F" : "1F";
            Rect badgeRect = new Rect(mapRect.x, mapRect.yMax + 4f, mapRect.width, 22f);
            DrawRect(badgeRect, new Color(0.06f, 0.08f, 0.13f, 0.88f));
            DrawRect(new Rect(badgeRect.x + 6f, badgeRect.y + 3f, 28f, 16f),
                onSecondFloor ? new Color(0.14f, 0.50f, 0.72f) : new Color(0.62f, 0.36f, 0.08f));
            GUI.Label(new Rect(badgeRect.x + 12f, badgeRect.y + 2f, 24f, 18f), floorTag, _smallStyle);
            GUI.Label(new Rect(badgeRect.x + 40f, badgeRect.y + 2f, badgeRect.width - 44f, 18f),
                onSecondFloor ? "MEZZANINE 2F" : "MALL RADAR • 1F", _hintStyle);
        }

        private void DrawDraftModal()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), new Color(0.03f, 0.04f, 0.08f, 0.80f));
            GUI.Label(new Rect(0, h * 0.12f, w, 40), _gm.DraftHeader, _titleStyle);

            int n = _gm.ActiveChoices.Count;
            float cardW = 262f, cardH = 265f;
            float totalW = n * cardW + (n - 1) * 18f;
            float startX = (w - totalW) * 0.5f;
            float startY = h * 0.24f;

            for (int i = 0; i < n; i++)
            {
                var c = _gm.ActiveChoices[i];
                bool isHj = c.Kind == DraftCardKind.HackJobEvolution;
                Rect r = new Rect(startX + i * (cardW + 18f), startY, cardW, cardH);

                DrawRect(r, isHj ? new Color(0.24f, 0.13f, 0.05f, 0.98f) : new Color(0.11f, 0.13f, 0.20f, 0.97f));
                DrawRect(new Rect(r.x, r.y, r.width, isHj ? 12f : 9f), c.AccentColor);

                GUI.Label(new Rect(r.x + 12, r.y + 18, r.width - 24, 22), $"[{i + 1}] {c.Subtitle}", isHj ? _hintStyle : _smallStyle);

                float titleY = r.y + 44;
                if (c.HasItemIcon)
                {
                    GUI.DrawTexture(new Rect(r.x + 12, titleY, 48, 48), IconGenerator.GetItemIcon(c.ItemId));
                    GUI.Label(new Rect(r.x + 68, titleY, r.width - 80, 48), c.Title, _boldStyle);
                }
                else
                {
                    GUI.Label(new Rect(r.x + 12, titleY, r.width - 24, 42), c.Title, _boldStyle);
                }

                GUI.Label(new Rect(r.x + 12, r.y + 100, r.width - 24, 72), c.Description, _smallStyle);

                if (!string.IsNullOrEmpty(c.RecipeHint))
                {
                    DrawRect(new Rect(r.x + 10, r.y + 174, r.width - 20, 34), new Color(0.06f, 0.07f, 0.12f, 0.92f));
                    GUI.Label(new Rect(r.x + 14, r.y + 177, r.width - 28, 30), c.RecipeHint, _hintStyle);
                }

                string btnTxt = isHj ? $"FORGE HACKJOB! ({i + 1})" : $"SERVE IT UP ({i + 1})";
                if (GUI.Button(new Rect(r.x + 16, r.y + r.height - 42, r.width - 32, 32), btnTxt))
                {
                    _gm.SelectDraftChoice(i);
                }
            }
        }

        private void DrawGameOver()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), new Color(0.08f, 0.02f, 0.04f, 0.85f));
            var s = _gm.Stats;

            GUI.Label(new Rect(0, h * 0.22f, w, 48), "BUFFET CLOSED!", _titleStyle);
            GUI.Label(new Rect(0, h * 0.34f, w, 130),
                $"Survivor: {s.Character.displayName}  |  Mall #{_gm.MallSeed}\n" +
                $"Zombies Fed Lead: {s.Kills}   |   Minibosses Slain: {s.MinibossKills}\n" +
                $"Level Reached: {s.Level}   |   HackJobs Forged: {s.HackJobsForged}   |   Crates: {s.ChestsOpened}",
                _centerStyle);

            if (GUI.Button(new Rect(w * 0.5f - 210, h * 0.58f, 195, 44), "PLAY NEW MALL"))
            {
                _gm.RerollMallSeed();
                _gm.StartRun(_gm.SelectedCharacter);
            }
            if (GUI.Button(new Rect(w * 0.5f + 15, h * 0.58f, 195, 44), "CHARACTER SELECT"))
            {
                _gm.ReturnToCharacterSelect();
            }
        }

        private void DrawBar(Rect r, float pct, Color fill, string label)
        {
            DrawRect(r, new Color(0.16f, 0.18f, 0.24f, 1f));
            DrawRect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(pct), r.height), fill);
            GUI.Label(new Rect(r.x + 6, r.y - 1, r.width - 12, r.height + 2), label, _smallStyle);
        }

        private void DrawRect(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = prev;
        }
    }
}
