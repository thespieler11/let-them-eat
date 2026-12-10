using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Combat;
using LetThemEat.Data;
using LetThemEat.Horde;
using LetThemEat.Mall;
using LetThemEat.Player;

namespace LetThemEat.Core
{
    public enum GameState
    {
        CharacterSelect,
        Playing,
        Drafting,
        GameOver
    }

    public enum DraftCardKind
    {
        NewWeapon,
        UpgradeWeapon,
        HackJobEvolution,
        ItemHackJob,
        StatTome,
        PassiveItem,
        UpgradeItem
    }

    public struct DraftChoice
    {
        public DraftCardKind Kind;
        public string Title;
        public string Subtitle;
        public string Description;
        public string RecipeHint;
        public Rarity Rarity;
        public Color AccentColor;
        public WeaponId WeaponId;
        public StatTomeId TomeId;
        public ItemId ItemId;
        public bool HasItemIcon;
    }

    /// <summary>
    /// Top-level game loop controller for Let. Them. Eat.
    /// Handles Character Select, Procedural Mall runs, XP Level-Ups, Miniboss/Store Supply Crates,
    /// and Survivor.io-style HACKJOB weapon evolutions!
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public GameState State { get; private set; } = GameState.CharacterSelect;
        public GameDatabase Database { get; private set; }
        public RunStats Stats { get; private set; } = new RunStats();

        public MallGenerator Mall { get; private set; }
        public PlayerController Player { get; private set; }
        public HordeManager Horde { get; private set; }
        public WeaponSystem Weapons { get; private set; }
        public LootManager Loot { get; private set; }

        public CharacterId SelectedCharacter = CharacterId.ChefBuck;
        public int MallSeed = 1998;
        public string DraftHeader { get; private set; } = "";
        public readonly List<DraftChoice> ActiveChoices = new List<DraftChoice>();

        public string BannerText { get; private set; } = "";
        public float BannerTimer { get; private set; }

        private Camera _mainCam;

        public void WireSystems(Camera cam, MallGenerator mall, PlayerController player,
            HordeManager horde, WeaponSystem weapons, LootManager loot)
        {
            _mainCam = cam;
            Mall = mall;
            Player = player;
            Horde = horde;
            Weapons = weapons;
            Loot = loot;
            Database = GameDatabase.EnsureLoaded();
            MallSeed = Random.Range(1000, 99999);

            Horde.OnZombieKilled += (pos, xp, isBoss) => Loot.SpawnXpGem(pos, xp);
            Horde.OnBossCrateDropped += (pos, bossName) =>
            {
                Loot.SpawnCrate(pos, true, $"{bossName} Supply Crate");
                ShowBanner("SUPPLY CRATE DROPPED! Grab it for Weapons, Items, or a HACKJOB!", 4.5f);
            };
            Horde.OnAnnouncement += msg => ShowBanner(msg, 4.0f);
            Loot.OnLevelUp += OpenLevelUpDraft;
            Loot.OnCrateCollected += OpenCrateDraft;
            Loot.OnRiskShrineActivated += shrine =>
            {
                Horde.SpawnAnchorAmbush(shrine.Position, shrine.StoreName);
                Vector3 bonusPos = shrine.Position + Vector3.right * 2f;
                Vector2 safeXZ = Mall.ResolveWallsXZ(bonusPos.x, bonusPos.z, 0.8f, shrine.Position.y);
                float safeY = Mall.SampleFloorHeight(safeXZ.x, safeXZ.y, out _, shrine.Position.y);
                Loot.SpawnCrate(new Vector3(safeXZ.x, safeY, safeXZ.y), false, $"{shrine.StoreName} Shrine Bonus");
            };

            Mall.Generate(MallSeed);
        }

        public void RerollMallSeed()
        {
            MallSeed = Random.Range(1000, 99999);
            Mall.Generate(MallSeed);
        }

        public void StartRun(CharacterId characterId)
        {
            SelectedCharacter = characterId;
            var ch = Database.GetCharacter(characterId);
            Stats.Initialize(ch, Database);

            Mall.Generate(MallSeed);
            Player.Initialize(Stats, Mall, _mainCam);
            Horde.Initialize(Mall, Player, Stats);
            Weapons.Initialize(Player, Stats, Horde, Mall);
            Loot.Initialize(Mall, Player, Stats);

            State = GameState.Playing;
            ShowBanner($"LET. THEM. EAT. — {ch.displayName} enters Mall #{MallSeed}!", 4.0f);
        }

        public void ReturnToCharacterSelect()
        {
            State = GameState.CharacterSelect;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void ShowBanner(string text, float duration = 3.5f)
        {
            BannerText = text;
            BannerTimer = duration;
        }

        private void Update()
        {
            if (BannerTimer > 0f) BannerTimer -= Time.unscaledDeltaTime;

            if (State == GameState.CharacterSelect)
            {
                float t = Time.unscaledTime * 0.16f;
                _mainCam.transform.position = new Vector3(Mathf.Cos(t) * 34f, 26f, Mathf.Sin(t) * 34f);
                _mainCam.transform.LookAt(Vector3.zero);
                return;
            }

            if (State == GameState.Drafting)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1) && ActiveChoices.Count > 0) SelectDraftChoice(0);
                if (Input.GetKeyDown(KeyCode.Alpha2) && ActiveChoices.Count > 1) SelectDraftChoice(1);
                if (Input.GetKeyDown(KeyCode.Alpha3) && ActiveChoices.Count > 2) SelectDraftChoice(2);
                return;
            }

            if (State != GameState.Playing) return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Stats.ElapsedTime += dt;

            Player.Tick(dt);
            Horde.Tick(dt);
            Weapons.Tick(dt);
            Loot.Tick(dt);

            if (Stats.CurrentHp <= 0f)
            {
                State = GameState.GameOver;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private DraftChoice MakeHackJobCard(EquippedWeapon readyW)
        {
            var cat = Database.GetItem(readyW.Data.catalystItem);
            return new DraftChoice
            {
                Kind = DraftCardKind.HackJobEvolution,
                Title = $"{readyW.Data.hackJobName} Lv.1",
                Subtitle = "WEAPON HACKJOB EVOLUTION!",
                Description = readyW.Data.hackJobDescription,
                RecipeHint = $"Consumes {cat.displayName} (+1 free item slot) • Starts Lv.1!",
                Rarity = Rarity.OhWow,
                AccentColor = readyW.Data.hackJobColor,
                WeaponId = readyW.Data.id,
                ItemId = cat.id,
                HasItemIcon = true
            };
        }

        private DraftChoice MakeItemHackJobCard(ItemHackJobRecipe recipe)
        {
            var res = Database.GetItem(recipe.resultItem);
            var ingA = Database.GetItem(recipe.ingredientA);
            var ingB = Database.GetItem(recipe.ingredientB);
            return new DraftChoice
            {
                Kind = DraftCardKind.ItemHackJob,
                Title = $"{res.displayName} Lv.1",
                Subtitle = "ITEM + ITEM HACKJOB!",
                Description = res.description,
                RecipeHint = $"Consumes {ingA.displayName} + {ingB.displayName} (+1 free slot)!",
                Rarity = Rarity.OhWow,
                AccentColor = res.iconColor,
                ItemId = res.id,
                HasItemIcon = true
            };
        }

        private DraftChoice MakeNewWeaponCard(WeaponData pick, Rarity rar, bool isCrate)
        {
            var cat = Database.GetItem(pick.catalystItem);
            string rarLabel = RarityColors.GetLabel(rar);
            return new DraftChoice
            {
                Kind = DraftCardKind.NewWeapon,
                Title = pick.displayName,
                Subtitle = isCrate ? $"{rarLabel} • NEW CRATE WEAPON" : $"{rarLabel} • NEW WEAPON ({Stats.Weapons.Count + 1}/{RunStats.MaxWeaponSlots})",
                Description = pick.description,
                RecipeHint = $"HackJob w/ {cat.displayName} -> {pick.hackJobName}",
                Rarity = rar,
                AccentColor = RarityColors.GetColor(rar),
                WeaponId = pick.id
            };
        }

        private DraftChoice MakeUpgradeWeaponCard(EquippedWeapon eq, Rarity rar)
        {
            var cat = Database.GetItem(eq.Data.catalystItem);
            string rarLabel = RarityColors.GetLabel(rar);
            string hint = eq.IsHackJob
                ? "HACKJOB OVERCLOCK!"
                : $"HackJob at Lv.{eq.Data.requiredWeaponLevel} + {cat.displayName} ({(Stats.GetItemLevel(cat.id) > 0 ? "OWNED!" : "NEED ITEM")})";
            return new DraftChoice
            {
                Kind = DraftCardKind.UpgradeWeapon,
                Title = $"{eq.ActiveName} Lv.{eq.Level + 1}",
                Subtitle = $"{rarLabel} • WEAPON UPGRADE",
                Description = $"Boosts Damage, Fire Rate & Size ({RarityColors.GetMultiplier(rar):0.00}x {rarLabel} scaling).",
                RecipeHint = hint,
                Rarity = rar,
                AccentColor = RarityColors.GetColor(rar),
                WeaponId = eq.Data.id
            };
        }

        private string BuildItemRecipeHint(ItemData item)
        {
            if (item.isHackJobItem)
                return "EVOLVED HACKJOB ITEM — Permanent & Levelable!";

            var hints = new List<string>(2);
            if (item.isHackJobCatalyst)
            {
                var pairW = Database.GetWeapon(item.pairsWithWeapon);
                hints.Add($"Weapon HJ: +{pairW.displayName} -> {pairW.hackJobName}");
            }
            var itemRecipe = Database.GetItemHackJobRecipeFor(item.id);
            if (itemRecipe != null)
            {
                bool isA = itemRecipe.ingredientA == item.id;
                ItemId partnerId = isA ? itemRecipe.ingredientB : itemRecipe.ingredientA;
                int reqLv = Mathf.Max(itemRecipe.requiredItemALevel, itemRecipe.requiredItemBLevel);
                var partner = Database.GetItem(partnerId);
                var result = Database.GetItem(itemRecipe.resultItem);
                hints.Add($"Item HJ (Lv.{reqLv}+): +{partner.displayName} -> {result.displayName}");
            }
            return hints.Count > 0 ? string.Join(" | ", hints) : "";
        }

        private DraftChoice MakeNewItemCard(ItemData item, Rarity rar, bool highlightCatalyst)
        {
            string rarLabel = RarityColors.GetLabel(rar);
            string sub = highlightCatalyst
                ? $"{rarLabel} • HACKJOB CATALYST ({Stats.EquippedItems.Count + 1}/{RunStats.MaxItemSlots})"
                : $"{rarLabel} • NEW ITEM ({Stats.EquippedItems.Count + 1}/{RunStats.MaxItemSlots})";
            return new DraftChoice
            {
                Kind = DraftCardKind.PassiveItem,
                Title = $"{item.displayName} Lv.1",
                Subtitle = sub,
                Description = $"{item.description} ({RarityColors.GetMultiplier(rar):0.00}x {rarLabel})",
                RecipeHint = BuildItemRecipeHint(item),
                Rarity = rar,
                AccentColor = RarityColors.GetColor(rar),
                ItemId = item.id,
                HasItemIcon = true
            };
        }

        private DraftChoice MakeUpgradeItemCard(EquippedItem eq, Rarity rar)
        {
            string rarLabel = RarityColors.GetLabel(rar);
            string sub = eq.IsHackJob
                ? $"{rarLabel} • HACKJOB ITEM UPGRADE"
                : $"{rarLabel} • ITEM UPGRADE";
            return new DraftChoice
            {
                Kind = DraftCardKind.UpgradeItem,
                Title = $"{eq.Data.displayName} Lv.{eq.Level + 1}",
                Subtitle = sub,
                Description = $"{eq.Data.description} ({RarityColors.GetMultiplier(rar):0.00}x {rarLabel})",
                RecipeHint = BuildItemRecipeHint(eq.Data),
                Rarity = rar,
                AccentColor = RarityColors.GetColor(rar),
                ItemId = eq.Data.id,
                HasItemIcon = true
            };
        }

        private void OpenLevelUpDraft()
        {
            State = GameState.Drafting;
            DraftHeader = $"LEVEL {Stats.Level}! — PICK YOUR UPGRADE";
            BuildSlotAwareDraft(Stats.Luck, isCrate: false, isBossCrate: false);
        }

        private void OpenCrateDraft(LootCrate crate)
        {
            State = GameState.Drafting;
            DraftHeader = crate.IsBossCrate
                ? "MINIBOSS SUPPLY CRATE — ORDER UP!"
                : $"STORE CHEST ({crate.Label.ToUpper()}) — PICK YOUR LOOT!";
            float luckBoost = Stats.Luck + (crate.IsBossCrate ? 0.55f : 0.25f);
            BuildSlotAwareDraft(luckBoost, isCrate: true, isBossCrate: crate.IsBossCrate);
        }

        /// <summary>
        /// Strictly slot-aware draft builder enforcing Max 2 Weapons & Max 4 Items:
        /// - Surfaces ready Weapon HackJobs & Item+Item HackJobs first.
        /// - NEVER offers unowned weapons at 2/2 weapons.
        /// - NEVER offers unowned items at 4/4 items (and never offers evolved HackJob items as unowned base drops).
        /// - At 2/2 weapons & 4/4 items, 100% of non-HackJob cards upgrade currently equipped weapons & items
        ///   with cheeky 5-tier rarities (Common / Decent / Good / Nice / Oh wow.).
        /// </summary>
        private void BuildSlotAwareDraft(float luckBonus, bool isCrate, bool isBossCrate)
        {
            ActiveChoices.Clear();

            var usedWeapons = new HashSet<WeaponId>();
            var usedItems = new HashSet<ItemId>();

            // 1. Always surface ready Weapon HackJobs & Item+Item HackJobs first!
            var readyWeaponHjs = Stats.GetReadyHackJobs();
            var readyItemHjs = Stats.GetReadyItemHackJobs(Database);

            if (readyWeaponHjs.Count > 0)
            {
                ActiveChoices.Add(MakeHackJobCard(readyWeaponHjs[0]));
                usedWeapons.Add(readyWeaponHjs[0].Data.id);
            }
            if (readyItemHjs.Count > 0 && ActiveChoices.Count < 2)
            {
                ActiveChoices.Add(MakeItemHackJobCard(readyItemHjs[0]));
                usedItems.Add(readyItemHjs[0].resultItem);
            }

            bool canAddWeapon = Stats.HasOpenWeaponSlot;
            bool canAddItem = Stats.HasOpenItemSlot;

            // 2. If 2/2 weapons AND 4/4 items, 100% of remaining cards upgrade equipped weapons & items!
            if (!canAddWeapon && !canAddItem)
            {
                var upgradePool = new List<(bool isWeapon, int index)>(Stats.Weapons.Count + Stats.EquippedItems.Count);
                for (int i = 0; i < Stats.Weapons.Count; i++)
                    if (!usedWeapons.Contains(Stats.Weapons[i].Data.id))
                        upgradePool.Add((true, i));
                for (int i = 0; i < Stats.EquippedItems.Count; i++)
                    if (!usedItems.Contains(Stats.EquippedItems[i].Data.id))
                        upgradePool.Add((false, i));

                ShuffleList(upgradePool);
                int cursor = 0;
                while (ActiveChoices.Count < 3)
                {
                    Rarity rar = Database.RollRarity(luckBonus);
                    if (cursor < upgradePool.Count)
                    {
                        var pick = upgradePool[cursor++];
                        if (pick.isWeapon)
                            ActiveChoices.Add(MakeUpgradeWeaponCard(Stats.Weapons[pick.index], rar));
                        else
                            ActiveChoices.Add(MakeUpgradeItemCard(Stats.EquippedItems[pick.index], rar));
                    }
                    else if (Stats.Weapons.Count > 0)
                    {
                        var eq = Stats.Weapons[UnityEngine.Random.Range(0, Stats.Weapons.Count)];
                        ActiveChoices.Add(MakeUpgradeWeaponCard(eq, rar));
                    }
                    else if (Stats.EquippedItems.Count > 0)
                    {
                        var eq = Stats.EquippedItems[UnityEngine.Random.Range(0, Stats.EquippedItems.Count)];
                        ActiveChoices.Add(MakeUpgradeItemCard(eq, rar));
                    }
                    else
                    {
                        break;
                    }
                }
                return;
            }

            // 3. Open weapon and/or item slots remain: build strict slot-aware cards
            bool offeredCatalyst = false;
            while (ActiveChoices.Count < 3)
            {
                Rarity rar = Database.RollRarity(luckBonus);

                // On crates (high chance) or level-ups (moderate chance), surface a needed Weapon HackJob catalyst if an item slot is open!
                if (!offeredCatalyst && canAddItem && UnityEngine.Random.value < (isCrate ? 0.60f : 0.25f))
                {
                    var neededCats = new List<ItemData>();
                    for (int i = 0; i < Stats.Weapons.Count; i++)
                    {
                        var eq = Stats.Weapons[i];
                        if (!eq.IsHackJob && !Stats.HasItem(eq.Data.catalystItem) && !usedItems.Contains(eq.Data.catalystItem))
                            neededCats.Add(Database.GetItem(eq.Data.catalystItem));
                    }
                    if (neededCats.Count > 0)
                    {
                        var cat = neededCats[UnityEngine.Random.Range(0, neededCats.Count)];
                        usedItems.Add(cat.id);
                        offeredCatalyst = true;
                        ActiveChoices.Add(MakeNewItemCard(cat, rar, highlightCatalyst: true));
                        continue;
                    }
                }

                // Collect available unowned weapons (ONLY if < 2 weapons) and unowned base items (ONLY if < 4 items)
                var unownedWeapons = new List<WeaponData>();
                if (canAddWeapon)
                {
                    for (int i = 0; i < Database.Weapons.Count; i++)
                    {
                        var w = Database.Weapons[i];
                        if (!Stats.HasWeapon(w.id) && !usedWeapons.Contains(w.id))
                            unownedWeapons.Add(w);
                    }
                }

                var unownedItems = new List<ItemData>();
                if (canAddItem)
                {
                    for (int i = 0; i < Database.Items.Count; i++)
                    {
                        var it = Database.Items[i];
                        if (it.id == ItemId.GunsTrikimbo && Stats.HasGunsGoro) continue;
                        if (!it.isHackJobItem && !Stats.HasItem(it.id) && !usedItems.Contains(it.id))
                            unownedItems.Add(it);
                    }
                }

                var upgradeableWeapons = new List<EquippedWeapon>();
                for (int i = 0; i < Stats.Weapons.Count; i++)
                    if (!usedWeapons.Contains(Stats.Weapons[i].Data.id))
                        upgradeableWeapons.Add(Stats.Weapons[i]);

                var upgradeableItems = new List<EquippedItem>();
                for (int i = 0; i < Stats.EquippedItems.Count; i++)
                    if (!usedItems.Contains(Stats.EquippedItems[i].Data.id))
                        upgradeableItems.Add(Stats.EquippedItems[i]);

                float roll = UnityEngine.Random.value;

                // Roll priority tuned for crates vs level-ups while strictly respecting slot caps
                if (unownedWeapons.Count > 0 && roll < (isCrate ? (isBossCrate ? 0.42f : 0.28f) : 0.26f))
                {
                    var pick = unownedWeapons[UnityEngine.Random.Range(0, unownedWeapons.Count)];
                    usedWeapons.Add(pick.id);
                    ActiveChoices.Add(MakeNewWeaponCard(pick, rar, isCrate));
                    continue;
                }

                if (unownedItems.Count > 0 && roll < (isCrate ? 0.72f : 0.56f))
                {
                    var pick = unownedItems[UnityEngine.Random.Range(0, unownedItems.Count)];
                    usedItems.Add(pick.id);
                    ActiveChoices.Add(MakeNewItemCard(pick, rar, highlightCatalyst: false));
                    continue;
                }

                if (upgradeableWeapons.Count > 0 && (roll < 0.84f || upgradeableItems.Count == 0))
                {
                    var eq = upgradeableWeapons[UnityEngine.Random.Range(0, upgradeableWeapons.Count)];
                    usedWeapons.Add(eq.Data.id);
                    ActiveChoices.Add(MakeUpgradeWeaponCard(eq, rar));
                    continue;
                }

                if (upgradeableItems.Count > 0)
                {
                    var eq = upgradeableItems[UnityEngine.Random.Range(0, upgradeableItems.Count)];
                    usedItems.Add(eq.Data.id);
                    ActiveChoices.Add(MakeUpgradeItemCard(eq, rar));
                    continue;
                }

                // Clean fallbacks (never violate 2/2 or 4/4 caps)
                if (unownedItems.Count > 0)
                {
                    var pick = unownedItems[UnityEngine.Random.Range(0, unownedItems.Count)];
                    usedItems.Add(pick.id);
                    ActiveChoices.Add(MakeNewItemCard(pick, rar, highlightCatalyst: false));
                }
                else if (unownedWeapons.Count > 0)
                {
                    var pick = unownedWeapons[UnityEngine.Random.Range(0, unownedWeapons.Count)];
                    usedWeapons.Add(pick.id);
                    ActiveChoices.Add(MakeNewWeaponCard(pick, rar, isCrate));
                }
                else if (Stats.Weapons.Count > 0)
                {
                    var eq = Stats.Weapons[UnityEngine.Random.Range(0, Stats.Weapons.Count)];
                    ActiveChoices.Add(MakeUpgradeWeaponCard(eq, rar));
                }
                else if (Stats.EquippedItems.Count > 0)
                {
                    var eq = Stats.EquippedItems[UnityEngine.Random.Range(0, Stats.EquippedItems.Count)];
                    ActiveChoices.Add(MakeUpgradeItemCard(eq, rar));
                }
                else
                {
                    break;
                }
            }
        }

        private static void ShuffleList<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        public void SelectDraftChoice(int index)
        {
            if (index < 0 || index >= ActiveChoices.Count) return;
            var c = ActiveChoices[index];
            switch (c.Kind)
            {
                case DraftCardKind.HackJobEvolution:
                    Stats.ForgeHackJob(c.WeaponId);
                    ShowBanner($"HACKJOB FORGED: {c.Title.ToUpper()}! (+1 FREE ITEM SLOT!)", 4.5f);
                    break;
                case DraftCardKind.ItemHackJob:
                    var recipe = Database.GetItemHackJobByResult(c.ItemId);
                    if (recipe != null && Stats.ForgeItemHackJob(recipe, Database))
                        ShowBanner($"ITEM HACKJOB FORGED: {c.Title.ToUpper()}! (+1 FREE ITEM SLOT!)", 4.5f);
                    break;
                case DraftCardKind.NewWeapon:
                case DraftCardKind.UpgradeWeapon:
                    Stats.AddOrUpgradeWeapon(Database.GetWeapon(c.WeaponId), c.Rarity);
                    break;
                case DraftCardKind.StatTome:
                    Stats.ApplyTome(c.TomeId, c.Rarity);
                    break;
                case DraftCardKind.PassiveItem:
                case DraftCardKind.UpgradeItem:
                    var item = Database.GetItem(c.ItemId);
                    if (Stats.AddOrUpgradeItem(item, c.Rarity) && item.id == ItemId.VipMallPass)
                    {
                        Stats.Level += 2;
                        Stats.ApplyLevelUpCharacterPassive();
                        Stats.ApplyLevelUpCharacterPassive();
                    }
                    break;
            }
            ActiveChoices.Clear();
            State = GameState.Playing;
        }
    }
}
