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
        StatTome,
        PassiveItem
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
                Title = readyW.Data.hackJobName,
                Subtitle = "HACKJOB EVOLUTION!",
                Description = readyW.Data.hackJobDescription,
                RecipeHint = $"{readyW.Data.displayName} + {cat.displayName}",
                Rarity = Rarity.Legendary,
                AccentColor = readyW.Data.hackJobColor,
                WeaponId = readyW.Data.id,
                ItemId = cat.id,
                HasItemIcon = true
            };
        }

        private void OpenLevelUpDraft()
        {
            State = GameState.Drafting;
            DraftHeader = $"LEVEL {Stats.Level}! — PICK YOUR UPGRADE";
            ActiveChoices.Clear();

            // If any HackJob Evolution is ready, guarantee it in Slot 1!
            var readyHackJobs = Stats.GetReadyHackJobs();
            int startSlot = 0;
            if (readyHackJobs.Count > 0)
            {
                ActiveChoices.Add(MakeHackJobCard(readyHackJobs[0]));
                startSlot = 1;
            }

            for (int i = startSlot; i < 3; i++)
            {
                Rarity rar = Database.RollRarity(Stats.Luck);
                float roll = Random.value;

                if (roll < 0.25f && Stats.Weapons.Count < RunStats.MaxWeaponSlots)
                {
                    var pool = new List<WeaponData>();
                    foreach (var w in Database.Weapons)
                        if (!Stats.HasWeapon(w.id)) pool.Add(w);
                    if (pool.Count > 0)
                    {
                        var pick = pool[Random.Range(0, pool.Count)];
                        var cat = Database.GetItem(pick.catalystItem);
                        ActiveChoices.Add(new DraftChoice
                        {
                            Kind = DraftCardKind.NewWeapon,
                            Title = pick.displayName,
                            Subtitle = "NEW GROUNDED WEAPON",
                            Description = pick.description,
                            RecipeHint = $"HackJob w/ {cat.displayName} -> {pick.hackJobName}",
                            Rarity = Rarity.Rare,
                            AccentColor = pick.tintColor,
                            WeaponId = pick.id
                        });
                        continue;
                    }
                }

                if (roll < 0.62f && Stats.Weapons.Count > 0)
                {
                    var eq = Stats.Weapons[Random.Range(0, Stats.Weapons.Count)];
                    var cat = Database.GetItem(eq.Data.catalystItem);
                    string hint = eq.IsHackJob
                        ? "HACKJOB OVERCLOCK!"
                        : $"HackJob at Lv.{eq.Data.requiredWeaponLevel} + {cat.displayName} ({(Stats.GetItemLevel(cat.id) > 0 ? "OWNED!" : "NEED ITEM")})";
                    ActiveChoices.Add(new DraftChoice
                    {
                        Kind = DraftCardKind.UpgradeWeapon,
                        Title = $"{eq.ActiveName} Lv.{eq.Level + 1}",
                        Subtitle = $"{rar.ToString().ToUpper()} WEAPON UPGRADE",
                        Description = $"Boosts Damage, Fire Rate & Size ({RarityColors.GetMultiplier(rar):0.0}x rarity scaling).",
                        RecipeHint = hint,
                        Rarity = rar,
                        AccentColor = RarityColors.GetColor(rar),
                        WeaponId = eq.Data.id
                    });
                }
                else
                {
                    var tome = Database.Tomes[Random.Range(0, Database.Tomes.Count)];
                    ActiveChoices.Add(new DraftChoice
                    {
                        Kind = DraftCardKind.StatTome,
                        Title = tome.displayName,
                        Subtitle = $"{rar.ToString().ToUpper()} TOME",
                        Description = tome.description,
                        RecipeHint = "",
                        Rarity = rar,
                        AccentColor = RarityColors.GetColor(rar),
                        TomeId = tome.id
                    });
                }
            }
        }

        private void OpenCrateDraft(LootCrate crate)
        {
            State = GameState.Drafting;
            DraftHeader = crate.IsBossCrate
                ? "MINIBOSS SUPPLY CRATE — ORDER UP!"
                : $"STORE CHEST ({crate.Label.ToUpper()}) — PICK YOUR LOOT!";
            ActiveChoices.Clear();

            float luckBoost = Stats.Luck + (crate.IsBossCrate ? 0.55f : 0.25f);
            int startSlot = 0;

            // Survivor.io style: Crates ALWAYS surface a ready HACKJOB first!
            var readyHackJobs = Stats.GetReadyHackJobs();
            if (readyHackJobs.Count > 0)
            {
                ActiveChoices.Add(MakeHackJobCard(readyHackJobs[0]));
                startSlot = 1;
            }

            for (int i = startSlot; i < 3; i++)
            {
                // Offer a compatible HackJob Catalyst item for one of the player's weapons with high chance!
                if (i == startSlot && Random.value < 0.60f)
                {
                    var neededCats = new List<ItemData>();
                    foreach (var eq in Stats.Weapons)
                    {
                        if (!eq.IsHackJob && Stats.GetItemLevel(eq.Data.catalystItem) == 0)
                            neededCats.Add(Database.GetItem(eq.Data.catalystItem));
                    }
                    if (neededCats.Count > 0)
                    {
                        var cat = neededCats[Random.Range(0, neededCats.Count)];
                        var pairW = Database.GetWeapon(cat.pairsWithWeapon);
                        ActiveChoices.Add(new DraftChoice
                        {
                            Kind = DraftCardKind.PassiveItem,
                            Title = cat.displayName,
                            Subtitle = "HACKJOB CATALYST ITEM",
                            Description = cat.description,
                            RecipeHint = $"Pairs w/ {pairW.displayName} -> {pairW.hackJobName}!",
                            Rarity = cat.rarity,
                            AccentColor = RarityColors.GetColor(cat.rarity),
                            ItemId = cat.id,
                            HasItemIcon = true
                        });
                        continue;
                    }
                }

                // Offer a new grounded weapon if slots remain
                if (i == 1 && Stats.Weapons.Count < RunStats.MaxWeaponSlots && Random.value < (crate.IsBossCrate ? 0.65f : 0.40f))
                {
                    var pool = new List<WeaponData>();
                    foreach (var w in Database.Weapons)
                        if (!Stats.HasWeapon(w.id)) pool.Add(w);
                    if (pool.Count > 0)
                    {
                        var pick = pool[Random.Range(0, pool.Count)];
                        var cat = Database.GetItem(pick.catalystItem);
                        ActiveChoices.Add(new DraftChoice
                        {
                            Kind = DraftCardKind.NewWeapon,
                            Title = pick.displayName,
                            Subtitle = "CRATE WEAPON",
                            Description = pick.description,
                            RecipeHint = $"HackJob w/ {cat.displayName} -> {pick.hackJobName}",
                            Rarity = Rarity.Epic,
                            AccentColor = pick.tintColor,
                            WeaponId = pick.id
                        });
                        continue;
                    }
                }

                Rarity targetRar = Database.RollRarity(luckBoost);
                var candidates = new List<ItemData>();
                foreach (var it in Database.Items)
                    if (it.rarity == targetRar || (targetRar == Rarity.Uncommon && it.rarity == Rarity.Common))
                        candidates.Add(it);
                if (candidates.Count == 0) candidates.AddRange(Database.Items);

                var item = candidates[Random.Range(0, candidates.Count)];
                string hint = item.isHackJobCatalyst
                    ? $"HackJob Catalyst: + {Database.GetWeapon(item.pairsWithWeapon).displayName} -> {Database.GetWeapon(item.pairsWithWeapon).hackJobName}"
                    : "";
                ActiveChoices.Add(new DraftChoice
                {
                    Kind = DraftCardKind.PassiveItem,
                    Title = item.displayName,
                    Subtitle = $"{item.rarity.ToString().ToUpper()} ITEM",
                    Description = item.description,
                    RecipeHint = hint,
                    Rarity = item.rarity,
                    AccentColor = RarityColors.GetColor(item.rarity),
                    ItemId = item.id,
                    HasItemIcon = true
                });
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
                    ShowBanner($"HACKJOB FORGED: {c.Title.ToUpper()}! LET. THEM. EAT!", 4.5f);
                    break;
                case DraftCardKind.NewWeapon:
                case DraftCardKind.UpgradeWeapon:
                    Stats.AddOrUpgradeWeapon(Database.GetWeapon(c.WeaponId), c.Rarity);
                    break;
                case DraftCardKind.StatTome:
                    Stats.ApplyTome(c.TomeId, c.Rarity);
                    break;
                case DraftCardKind.PassiveItem:
                    var item = Database.GetItem(c.ItemId);
                    Stats.AddItem(item);
                    if (item.id == ItemId.VipMallPass)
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
