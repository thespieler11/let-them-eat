using System;
using UnityEngine;
using LetThemEat.Data;

namespace LetThemEat.Horde
{
    /// <summary>
    /// Spec 031 Romero-paced Mall Elite Zombie controller, directional shield/bumper combat rules,
    /// and sculpted organic ProceduralOrganicMesh prop emitters for:
    /// - CartPusher: tubular-chrome 3D shopping cart w/ grocery boxes, 35% frontal bullet reduction, rolling cart lunge.
    /// - FryerBrute: stocky 1.22x kitchen zombie w/ pleated chef toque, stained apron & glowing fryer basket, sizzling grease pools.
    /// - RiotCop: dark-navy mall cop w/ visor helmet & polycarbonate "MALL SEC" riot shield, 60% frontal reduction, 1.25x flank crit & shield shatter.
    /// </summary>
    public class ZombieController : MonoBehaviour
    {
        public const float FrontalConeCos = 0.42261826f; // cos(65 deg)
        public const float CartPusherFrontalBulletMult = 0.65f; // 35% frontal bullet reduction
        public const float RiotCopFrontalBulletMult = 0.40f;    // 60% frontal bullet reduction
        public const float RiotCopFlankCritMult = 1.25f;        // 1.25x flank/backstab crit
        public const float RiotCopShatterHpRatio = 0.40f;       // Shatters below 40% HP from shield breakers

        public const float CartPusherTelegraphSec = 0.70f;
        public const float CartPusherCooldownSec = 7.50f;
        public const float CartLungeSpeed = 13.5f;
        public const float CartLungeMaxTravel = 11.0f;
        public const float CartLungeDuration = 0.90f;
        public const float CartLungeDamage = 14.0f;
        public const float CartDecoupleLifetime = 3.50f;

        public const float FryerBruteTelegraphSec = 0.80f;
        public const float FryerBruteCooldownSec = 6.50f;
        public const float GreasePoolRadius = 3.0f;
        public const float GreasePoolLifetime = 5.5f;
        public const float GreasePoolDamagePerSec = 6.0f;
        public const int MaxActiveGreasePools = 8;

        public ZombieArchetype Archetype = ZombieArchetype.Normal;
        public int ZombieSlotIndex = -1;
        public HordeManager OwnerHorde;
        public bool CartIntact = true;
        public bool ShieldIntact = true;

        public static bool IsMallElite(ZombieArchetype archetype)
        {
            return archetype == ZombieArchetype.CartPusher ||
                   archetype == ZombieArchetype.FryerBrute ||
                   archetype == ZombieArchetype.RiotCop;
        }

        public static bool TryParseEliteArchetype(string raw, out ZombieArchetype archetype)
        {
            archetype = ZombieArchetype.Normal;
            if (string.IsNullOrEmpty(raw)) return false;
            string norm = raw.Trim().ToLowerInvariant().Replace("-", "").Replace("_", "").Replace(" ", "");
            if (norm == "cartpusher" || norm == "cart" || norm == "shoppingcart")
            {
                archetype = ZombieArchetype.CartPusher;
                return true;
            }
            if (norm == "fryerbrute" || norm == "fryer" || norm == "chef" || norm == "grease")
            {
                archetype = ZombieArchetype.FryerBrute;
                return true;
            }
            if (norm == "riotcop" || norm == "riot" || norm == "shieldcop" || norm == "mallsec")
            {
                archetype = ZombieArchetype.RiotCop;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Configures Romero-paced stats, colors, scale, and initial timers for one of the 3 Mall Elite archetypes.
        /// </summary>
        public static void ConfigureEliteUnit(
            ref ZombieUnit z,
            ZombieArchetype archetype,
            float baseShamblerHp,
            float baseShamblerSpeed,
            float hpScale,
            float dmgMult)
        {
            z.Archetype = archetype;
            z.IsBoss = false;
            z.IsStageBoss = false;
            z.IsMastermind = false;
            z.RailingDiver = false; // Heavy elites stay grounded on walkways instead of diving over railings
            z.TelegraphTimer = 0f;
            z.TelegraphMax = 0f;
            z.TelegraphDir = Vector3.forward;
            z.FacingDir = Vector3.forward;
            z.CartIntact = false;
            z.CartRecoverTimer = 0f;
            z.ShieldIntact = false;

            switch (archetype)
            {
                case ZombieArchetype.CartPusher:
                    z.Kind = ZombieKind.Shambler;
                    z.DisplayName = "Shopping Cart Pusher";
                    z.MaxHp = baseShamblerHp * 1.75f * hpScale;
                    z.Speed = baseShamblerSpeed * 0.96f;
                    z.Radius = 0.68f;
                    z.Damage = 13f * dmgMult;
                    z.Scale = 1.08f;
                    z.BodyColor = new Color(0.76f, 0.28f, 0.24f); // Bright 90s shopper polo
                    z.CartIntact = true;
                    z.AbilityTimer = UnityEngine.Random.Range(2.2f, 4.4f);
                    break;

                case ZombieArchetype.FryerBrute:
                    z.Kind = ZombieKind.MallCop;
                    z.DisplayName = "Food Court Fryer Brute";
                    z.MaxHp = baseShamblerHp * 2.40f * hpScale;
                    z.Speed = baseShamblerSpeed * 0.88f;
                    z.Radius = 0.80f;
                    z.Damage = 16f * dmgMult;
                    z.Scale = 1.22f;
                    z.BodyColor = new Color(0.92f, 0.90f, 0.84f); // Stained kitchen coat & apron
                    z.AbilityTimer = UnityEngine.Random.Range(2.4f, 4.6f);
                    break;

                case ZombieArchetype.RiotCop:
                    z.Kind = ZombieKind.MallCop;
                    z.DisplayName = "Mall Cop Riot Zombie";
                    z.MaxHp = baseShamblerHp * 2.10f * hpScale;
                    z.Speed = baseShamblerSpeed * 0.85f;
                    z.Radius = 0.74f;
                    z.Damage = 15f * dmgMult;
                    z.Scale = 1.16f;
                    z.BodyColor = new Color(0.11f, 0.17f, 0.34f); // Deep dark-navy mall security gear
                    z.ShieldIntact = true;
                    z.AbilityTimer = 0f;
                    break;

                default:
                    z.Archetype = ZombieArchetype.Normal;
                    break;
            }

            z.Hp = z.MaxHp;
        }

        /// <summary>
        /// Evaluates directional hit mitigation, flank backstab crit, and shield-breaker bypass for Mall Elites.
        /// impactDir is the travel direction of the projectile/swing (attacker -> zombie).
        /// </summary>
        public static void EvaluateDirectionalHit(
            in ZombieUnit z,
            Vector3 impactDir,
            ZombieDamageFlags damageFlags,
            out float damageMult,
            out float knockResist,
            out bool isFlankCrit,
            out bool ricocheted,
            out bool shieldBreakerHit)
        {
            damageMult = 1.0f;
            knockResist = z.IsBoss ? 0.15f : (z.Kind == ZombieKind.MallCop ? 0.45f : 1.0f);
            isFlankCrit = false;
            ricocheted = false;
            shieldBreakerHit = (damageFlags & ZombieDamageFlags.ShieldBreaker) != 0;

            if (!IsMallElite(z.Archetype))
                return;

            Vector3 facing = new Vector3(z.FacingDir.x, 0f, z.FacingDir.z);
            if (facing.sqrMagnitude < 0.0001f) facing = Vector3.forward;
            else facing.Normalize();

            Vector3 toAttacker = new Vector3(-impactDir.x, 0f, -impactDir.z);
            if (toAttacker.sqrMagnitude < 0.0001f) toAttacker = facing;
            else toAttacker.Normalize();

            float frontDot = Vector3.Dot(facing, toAttacker);
            bool isFrontal = frontDot >= FrontalConeCos; // Within +/-65 deg of front facing

            if (z.Archetype == ZombieArchetype.CartPusher)
            {
                knockResist = z.CartIntact ? 0.52f : 0.90f;
                if (z.CartIntact && z.CartRecoverTimer <= 0f && isFrontal &&
                    (damageFlags & ZombieDamageFlags.Bullet) != 0 && !shieldBreakerHit)
                {
                    damageMult = CartPusherFrontalBulletMult; // 35% frontal bullet reduction
                    ricocheted = true;
                }
            }
            else if (z.Archetype == ZombieArchetype.FryerBrute)
            {
                knockResist = 0.42f;
            }
            else if (z.Archetype == ZombieArchetype.RiotCop)
            {
                if (z.ShieldIntact)
                {
                    if (shieldBreakerHit)
                    {
                        // Explosives, Flame, Melee, and Pistol +PP bypass frontal penalty completely!
                        damageMult = 1.0f;
                        knockResist = 0.55f;
                    }
                    else if (isFrontal)
                    {
                        // 60% frontal damage reduction + heavy knockback resistance + ricochet sparks!
                        damageMult = RiotCopFrontalBulletMult;
                        knockResist = 0.22f;
                        ricocheted = true;
                    }
                    else
                    {
                        // Flanking / behind (> 65 deg off front): full 100% damage + 1.25x BACKSTAB CRIT!
                        damageMult = RiotCopFlankCritMult;
                        knockResist = 0.80f;
                        isFlankCrit = true;
                    }
                }
                else
                {
                    // Shield shattered! Vulnerable from all angles; flanking still rewards 1.25x crit!
                    knockResist = 0.72f;
                    if (!isFrontal)
                    {
                        damageMult = RiotCopFlankCritMult;
                        isFlankCrit = true;
                    }
                }
            }
        }

        public static Color ResolveTelegraphOuterColor(bool highContrast, Color normalColorA, Color normalColorB, float pulse)
        {
            return highContrast
                ? Color.Lerp(HighContrastTelegraphPalette.ElectricCyan, HighContrastTelegraphPalette.CanaryYellow, 0.35f * pulse)
                : Color.Lerp(normalColorA, normalColorB, pulse);
        }

        public static Color ResolveTelegraphInnerColor(bool highContrast, Color normalColorA, Color normalColorB, float t)
        {
            return highContrast
                ? Color.Lerp(HighContrastTelegraphPalette.CanaryYellow, HighContrastTelegraphPalette.ElectricCyan, 0.30f * t)
                : Color.Lerp(normalColorA, normalColorB, t);
        }

        /// <summary>
        /// Emits a sculpted tubular-chrome 3D shopping cart (~1.2u wide, rounded wire basket frame,
        /// 4 caster wheels, bright red push handle & stacked colorful grocery/cereal boxes)
        /// into the GPU-instanced organic/bevel batches. Shared by Cart Pusher AND rolling/decoupled carts!
        /// </summary>
        public static void EmitShoppingCartParts(
            Matrix4x4 cartMtx,
            float wheelSpinDeg,
            float hitFlash,
            bool telegraphGlow,
            float pulse,
            Action<OrganicMeshKind, Matrix4x4, Color> pushOrganic,
            Action<BevelStyle, Matrix4x4, Color> pushBevel,
            bool highContrastTelegraphs = false)
        {
            Color chrome = telegraphGlow
                ? (highContrastTelegraphs
                    ? Color.Lerp(HighContrastTelegraphPalette.ElectricCyan, HighContrastTelegraphPalette.CanaryYellow, 0.45f * pulse)
                    : Color.Lerp(new Color(0.84f, 0.88f, 0.94f), new Color(1.00f, 0.78f, 0.16f), 0.45f + 0.35f * pulse))
                : new Color(0.82f, 0.86f, 0.92f);
            Color chromeDark = new Color(0.46f, 0.50f, 0.58f);
            Color handleRed = (telegraphGlow && highContrastTelegraphs)
                ? HighContrastTelegraphPalette.CanaryYellow
                : new Color(0.92f, 0.16f, 0.18f);
            Color wheelRubber = new Color(0.11f, 0.12f, 0.16f);
            Color boxCereal = new Color(1.00f, 0.78f, 0.14f);
            Color boxSoda = new Color(0.88f, 0.16f, 0.22f);
            Color boxSoap = new Color(0.20f, 0.74f, 0.96f);
            Color boxGreens = new Color(0.24f, 0.78f, 0.36f);

            if (hitFlash > 0.001f)
            {
                chrome = Color.Lerp(chrome, Color.white, hitFlash * 0.75f);
                handleRed = Color.Lerp(handleRed, Color.white, hitFlash * 0.75f);
            }

            // 4 tubular-chrome caster wheels & vertical fork posts
            float[] wx = { -0.46f, 0.46f, -0.44f, 0.44f };
            float[] wz = { -0.46f, -0.46f, 0.46f, 0.46f };
            Quaternion wheelRot = Quaternion.Euler(wheelSpinDeg, 0f, 90f);
            for (int w = 0; w < 4; w++)
            {
                pushOrganic(OrganicMeshKind.Cylinder, cartMtx * Matrix4x4.TRS(new Vector3(wx[w], 0.11f, wz[w]), wheelRot, new Vector3(0.20f, 0.08f, 0.20f)), wheelRubber);
                pushOrganic(OrganicMeshKind.Cylinder, cartMtx * Matrix4x4.TRS(new Vector3(wx[w], 0.24f, wz[w]), Quaternion.identity, new Vector3(0.06f, 0.22f, 0.06f)), chromeDark);
            }

            // Lower tubular chassis rails (left, right, front, back)
            pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(-0.46f, 0.30f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.07f, 1.02f, 0.07f)), chrome);
            pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(0.46f, 0.30f, 0f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.07f, 1.02f, 0.07f)), chrome);
            pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(0f, 0.30f, 0.48f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.07f, 0.96f, 0.07f)), chrome);
            pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(0f, 0.30f, -0.48f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.07f, 0.96f, 0.07f)), chrome);

            // Angled upright tubular rear push struts + chunky red plastic grip handlebar!
            pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(-0.48f, 0.72f, -0.50f), Quaternion.Euler(-14f, 0f, 0f), new Vector3(0.075f, 0.88f, 0.075f)), chrome);
            pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(0.48f, 0.72f, -0.50f), Quaternion.Euler(-14f, 0f, 0f), new Vector3(0.075f, 0.88f, 0.075f)), chrome);
            pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(0f, 1.10f, -0.60f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.11f, 1.08f, 0.11f)), handleRed);

            // Front angled basket struts
            pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(-0.44f, 0.68f, 0.48f), Quaternion.Euler(10f, 0f, 0f), new Vector3(0.068f, 0.76f, 0.068f)), chrome);
            pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(0.44f, 0.68f, 0.48f), Quaternion.Euler(10f, 0f, 0f), new Vector3(0.068f, 0.76f, 0.068f)), chrome);

            // Rounded tubular wire basket top & mid rims (~1.16u wide x 1.08u deep)
            float[] rimY = { 0.56f, 0.80f, 1.04f };
            for (int r = 0; r < rimY.Length; r++)
            {
                float y = rimY[r];
                float w = Mathf.Lerp(0.96f, 1.16f, r * 0.5f);
                float d = Mathf.Lerp(0.96f, 1.10f, r * 0.5f);
                pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(-w * 0.5f, y, 0.02f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.055f, d, 0.055f)), chrome);
                pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(w * 0.5f, y, 0.02f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.055f, d, 0.055f)), chrome);
                pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(0f, y, 0.02f + d * 0.5f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.055f, w, 0.055f)), chrome);
                pushOrganic(OrganicMeshKind.Capsule, cartMtx * Matrix4x4.TRS(new Vector3(0f, y, 0.02f - d * 0.5f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.055f, w, 0.055f)), chrome);
            }

            // Basket floor tray + front red corner bumper guards
            pushBevel(BevelStyle.Tight, cartMtx * Matrix4x4.TRS(new Vector3(0f, 0.53f, 0.02f), Quaternion.identity, new Vector3(0.94f, 0.06f, 0.94f)), chromeDark);
            pushOrganic(OrganicMeshKind.Head, cartMtx * Matrix4x4.TRS(new Vector3(-0.56f, 1.04f, 0.55f), Quaternion.identity, new Vector3(0.14f, 0.14f, 0.14f)), handleRed);
            pushOrganic(OrganicMeshKind.Head, cartMtx * Matrix4x4.TRS(new Vector3(0.56f, 1.04f, 0.55f), Quaternion.identity, new Vector3(0.14f, 0.14f, 0.14f)), handleRed);

            // Bright chunky grocery / cereal boxes stacked inside the wire basket!
            pushBevel(BevelStyle.Chunky, cartMtx * Matrix4x4.TRS(new Vector3(-0.22f, 0.84f, 0.14f), Quaternion.Euler(0f, 14f, 6f), new Vector3(0.36f, 0.54f, 0.22f)), boxCereal);
            pushBevel(BevelStyle.Chunky, cartMtx * Matrix4x4.TRS(new Vector3(0.24f, 0.80f, -0.06f), Quaternion.Euler(0f, -18f, -5f), new Vector3(0.34f, 0.44f, 0.34f)), boxSoda);
            pushBevel(BevelStyle.Chunky, cartMtx * Matrix4x4.TRS(new Vector3(0.16f, 0.92f, 0.28f), Quaternion.Euler(6f, 8f, 0f), new Vector3(0.32f, 0.42f, 0.24f)), boxSoap);
            pushOrganic(OrganicMeshKind.Head, cartMtx * Matrix4x4.TRS(new Vector3(-0.18f, 0.90f, -0.22f), Quaternion.identity, new Vector3(0.34f, 0.30f, 0.34f)), boxGreens);
        }

        /// <summary>
        /// Emits Food Court Fryer Brute's sculpted stained kitchen apron, red neckerchief,
        /// tall pleated chef toque hat, and sizzling glowing fryer basket!
        /// </summary>
        public static void EmitFryerBruteProps(
            Matrix4x4 torsoPivot,
            Matrix4x4 headPivot,
            Matrix4x4 rightHandPivot,
            float torsoW,
            float torsoH,
            float torsoD,
            float headS,
            float hitFlash,
            bool telegraphGlow,
            float pulse,
            Action<OrganicMeshKind, Matrix4x4, Color> pushOrganic,
            Action<BevelStyle, Matrix4x4, Color> pushBevel,
            bool highContrastTelegraphs = false)
        {
            Color apronWhite = new Color(0.95f, 0.92f, 0.84f);
            Color greaseStain = new Color(0.76f, 0.46f, 0.10f);
            Color neckRed = new Color(0.88f, 0.14f, 0.16f);
            Color toqueWhite = new Color(0.98f, 0.98f, 0.96f);
            Color chrome = new Color(0.80f, 0.84f, 0.90f);
            Color amberGlow = telegraphGlow
                ? (highContrastTelegraphs
                    ? Color.Lerp(HighContrastTelegraphPalette.ElectricCyan, HighContrastTelegraphPalette.CanaryYellow, pulse)
                    : Color.Lerp(new Color(1.00f, 0.68f, 0.08f), new Color(1.00f, 0.95f, 0.48f), pulse))
                : Color.Lerp(new Color(0.98f, 0.56f, 0.08f), new Color(1.00f, 0.82f, 0.22f), pulse * 0.6f);

            if (hitFlash > 0.001f)
            {
                apronWhite = Color.Lerp(apronWhite, Color.white, hitFlash);
                toqueWhite = Color.Lerp(toqueWhite, Color.white, hitFlash);
            }

            // Chunky stained kitchen apron bib over stocky belly + grease stain blotch + red chef neckerchief
            pushOrganic(OrganicMeshKind.Torso, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.38f, 0.11f), Quaternion.identity, new Vector3(torsoW * 0.90f, torsoH * 0.84f, torsoD * 0.90f)), apronWhite);
            pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(0.14f, torsoH * 0.32f, torsoD * 0.52f), Quaternion.identity, new Vector3(0.32f, 0.28f, 0.10f)), greaseStain);
            pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(-0.18f, torsoH * 0.52f, torsoD * 0.50f), Quaternion.identity, new Vector3(0.22f, 0.18f, 0.09f)), greaseStain);
            pushOrganic(OrganicMeshKind.Cylinder, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.94f, 0.04f), Quaternion.identity, new Vector3(0.54f, 0.12f, 0.46f)), neckRed);

            // Tall pleated white chef toque hat (band + 3 plump organic crown pleats!)
            pushOrganic(OrganicMeshKind.Cylinder, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.94f, 0f), Quaternion.Euler(0f, 0f, -6f), new Vector3(headS * 0.90f, headS * 0.30f, headS * 0.88f)), toqueWhite);
            pushOrganic(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(-headS * 0.24f, headS * 1.24f, 0.02f), Quaternion.identity, new Vector3(headS * 0.62f, headS * 0.52f, headS * 0.60f)), toqueWhite);
            pushOrganic(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(headS * 0.26f, headS * 1.26f, -0.02f), Quaternion.identity, new Vector3(headS * 0.62f, headS * 0.54f, headS * 0.60f)), toqueWhite);
            pushOrganic(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(0.02f, headS * 1.38f, 0.02f), Quaternion.identity, new Vector3(headS * 0.72f, headS * 0.56f, headS * 0.68f)), toqueWhite);

            // Glowing chrome wire fryer basket held in front of right hand (handle + wire frame + glowing sizzling amber oil/fries!)
            Matrix4x4 basketMtx = rightHandPivot * Matrix4x4.TRS(new Vector3(0.04f, -0.34f, 0.26f), Quaternion.Euler(78f, 0f, 0f), Vector3.one);
            pushOrganic(OrganicMeshKind.Capsule, basketMtx * Matrix4x4.TRS(new Vector3(0f, 0.08f, -0.24f), Quaternion.Euler(70f, 0f, 0f), new Vector3(0.08f, 0.44f, 0.08f)), new Color(0.14f, 0.15f, 0.19f));
            pushBevel(BevelStyle.Tight, basketMtx * Matrix4x4.TRS(new Vector3(0f, 0.02f, 0.22f), Quaternion.identity, new Vector3(0.46f, 0.32f, 0.52f)), chrome);
            // Bubbling sizzling golden-amber fryer oil + drip beads inside basket
            pushBevel(BevelStyle.Chunky, basketMtx * Matrix4x4.TRS(new Vector3(0f, 0.08f, 0.22f), Quaternion.identity, new Vector3(0.40f, 0.22f, 0.46f)), amberGlow);
            pushOrganic(OrganicMeshKind.Head, basketMtx * Matrix4x4.TRS(new Vector3(-0.10f, -0.18f - pulse * 0.12f, 0.24f), Quaternion.identity, Vector3.one * 0.11f), amberGlow);
            pushOrganic(OrganicMeshKind.Head, basketMtx * Matrix4x4.TRS(new Vector3(0.12f, -0.22f - (1f - pulse) * 0.10f, 0.18f), Quaternion.identity, Vector3.one * 0.09f), amberGlow);
        }

        /// <summary>
        /// Emits Mall Cop Riot Zombie's rounded riot helmet + tinted acrylic visor, gold badge,
        /// and curved-top chunky polycarbonate "MALL SEC" riot shield across its front (when shield intact!).
        /// </summary>
        public static void EmitRiotCopProps(
            Matrix4x4 rootMtx,
            Matrix4x4 torsoPivot,
            Matrix4x4 headPivot,
            float torsoW,
            float torsoH,
            float torsoD,
            float headS,
            bool shieldIntact,
            float hitFlash,
            float pulse,
            Action<OrganicMeshKind, Matrix4x4, Color> pushOrganic,
            Action<BevelStyle, Matrix4x4, Color> pushBevel)
        {
            Color navyHelmet = new Color(0.09f, 0.14f, 0.28f);
            Color visorTint = new Color(0.16f, 0.46f, 0.64f);
            Color goldBadge = new Color(1.00f, 0.80f, 0.16f);
            Color shieldPoly = new Color(0.24f, 0.58f, 0.88f);
            Color shieldFrame = new Color(0.10f, 0.15f, 0.26f);

            if (hitFlash > 0.001f)
            {
                navyHelmet = Color.Lerp(navyHelmet, Color.white, hitFlash * 0.7f);
                shieldPoly = Color.Lerp(shieldPoly, Color.white, hitFlash * 0.8f);
            }

            // Heavy armored tactical shoulder pauldrons + shiny gold mall-cop badge
            float armX = torsoW * 0.48f + 0.06f;
            pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(-armX, torsoH - 0.06f, 0.02f), Quaternion.identity, new Vector3(0.38f, 0.34f, 0.38f)), navyHelmet);
            pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(armX, torsoH - 0.06f, 0.02f), Quaternion.identity, new Vector3(0.38f, 0.34f, 0.38f)), navyHelmet);
            pushOrganic(OrganicMeshKind.Cylinder, torsoPivot * Matrix4x4.TRS(new Vector3(0.20f, torsoH * 0.70f, torsoD * 0.48f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.15f, 0.06f, 0.15f)), goldBadge);

            // Rounded tactical riot helmet dome + neck guard + tinted acrylic face visor
            pushOrganic(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.78f, -0.02f), Quaternion.identity, new Vector3(headS * 1.18f, headS * 0.72f, headS * 1.18f)), navyHelmet);
            pushOrganic(OrganicMeshKind.Cylinder, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.62f, headS * 0.44f), Quaternion.Euler(90f, 0f, 0f), new Vector3(headS * 0.94f, headS * 0.14f, headS * 0.46f)), visorTint);
            pushOrganic(OrganicMeshKind.Capsule, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.86f, headS * 0.48f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.08f, headS * 0.96f, 0.08f)), goldBadge);

            // Curved-top chunky polycarbonate "MALL SEC" riot shield across the front (vanishes permanently once shattered!)
            if (shieldIntact)
            {
                Matrix4x4 shieldMtx = rootMtx * Matrix4x4.TRS(new Vector3(0.06f, 0.98f, 0.64f), Quaternion.Euler(4f, -6f, 0f), Vector3.one);
                // Reinforced dark tactical outer border
                pushBevel(BevelStyle.Chunky, shieldMtx * Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1.06f, 1.38f, 0.12f)), shieldFrame);
                // Curved rounded top arch (capsule dome so top silhouette is curved, not boxy!)
                pushOrganic(OrganicMeshKind.Capsule, shieldMtx * Matrix4x4.TRS(new Vector3(0f, 0.66f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.16f, 1.04f, 0.16f)), shieldFrame);
                // Clear-blue polycarbonate central ballistic body
                pushBevel(BevelStyle.Tight, shieldMtx * Matrix4x4.TRS(new Vector3(0f, 0.02f, 0.03f), Quaternion.identity, new Vector3(0.88f, 1.18f, 0.10f)), Color.Lerp(shieldPoly, new Color(0.56f, 0.86f, 1.00f), 0.18f * pulse));
                // Bold gold "MALL SEC" security banner bar across the mid-face + bright viewport cutout strip
                pushBevel(BevelStyle.Tight, shieldMtx * Matrix4x4.TRS(new Vector3(0f, 0.04f, 0.085f), Quaternion.identity, new Vector3(0.86f, 0.22f, 0.04f)), goldBadge);
                pushBevel(BevelStyle.Tight, shieldMtx * Matrix4x4.TRS(new Vector3(0f, 0.36f, 0.085f), Quaternion.identity, new Vector3(0.72f, 0.24f, 0.03f)), new Color(0.68f, 0.92f, 1.00f));
                // Lower dark stencil bar accent
                pushBevel(BevelStyle.Tight, shieldMtx * Matrix4x4.TRS(new Vector3(0f, -0.34f, 0.085f), Quaternion.identity, new Vector3(0.76f, 0.10f, 0.03f)), shieldFrame);
            }
        }

        /// <summary>
        /// Builds a standalone sculpted organic GameObject rig via ProceduralOrganicMesh for editor/prefab preview.
        /// </summary>
        public static GameObject BuildStandaloneEliteVisualRig(Transform parent, ZombieArchetype archetype, Shader shader = null)
        {
            var sh = shader ?? Shader.Find("LetThemEat/ToonMallURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var root = new GameObject($"EliteZombie_{archetype}");
            if (parent != null) root.transform.SetParent(parent, false);

            Material MakeMat(Color c)
            {
                var m = new Material(sh) { color = c };
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                return m;
            }

            float girth = archetype == ZombieArchetype.FryerBrute ? 1.22f : (archetype == ZombieArchetype.RiotCop ? 1.12f : 1.02f);
            Color skin = new Color(0.48f, 0.68f, 0.42f);
            Color cloth = archetype == ZombieArchetype.RiotCop
                ? new Color(0.11f, 0.17f, 0.34f)
                : (archetype == ZombieArchetype.FryerBrute ? new Color(0.94f, 0.91f, 0.84f) : new Color(0.76f, 0.28f, 0.24f));

            ProceduralOrganicMesh.CreatePart("Torso", OrganicMeshKind.Torso, root.transform, new Vector3(0f, 0.98f, 0f), new Vector3(0.84f * girth, 0.78f, 0.62f * girth), MakeMat(cloth));
            ProceduralOrganicMesh.CreatePart("Head", OrganicMeshKind.Head, root.transform, new Vector3(0f, 1.62f, 0.06f), new Vector3(0.74f, 0.72f, 0.72f), MakeMat(skin));
            ProceduralOrganicMesh.CreatePart("LegL", OrganicMeshKind.Capsule, root.transform, new Vector3(-0.22f * girth, 0.36f, 0f), new Vector3(0.25f, 0.56f, 0.25f), MakeMat(new Color(0.18f, 0.20f, 0.26f)));
            ProceduralOrganicMesh.CreatePart("LegR", OrganicMeshKind.Capsule, root.transform, new Vector3(0.22f * girth, 0.36f, 0f), new Vector3(0.25f, 0.56f, 0.25f), MakeMat(new Color(0.18f, 0.20f, 0.26f)));
            ProceduralOrganicMesh.CreatePart("BootL", OrganicMeshKind.Boot, root.transform, new Vector3(-0.22f * girth, 0.10f, 0.06f), new Vector3(0.30f, 0.20f, 0.42f), MakeMat(new Color(0.12f, 0.13f, 0.17f)));
            ProceduralOrganicMesh.CreatePart("BootR", OrganicMeshKind.Boot, root.transform, new Vector3(0.22f * girth, 0.10f, 0.06f), new Vector3(0.30f, 0.20f, 0.42f), MakeMat(new Color(0.12f, 0.13f, 0.17f)));
            ProceduralOrganicMesh.CreatePart("ArmL", OrganicMeshKind.Capsule, root.transform, new Vector3(-0.50f * girth, 1.12f, 0.26f), new Vector3(0.22f, 0.56f, 0.22f), MakeMat(skin), Quaternion.Euler(78f, 0f, 0f));
            ProceduralOrganicMesh.CreatePart("ArmR", OrganicMeshKind.Capsule, root.transform, new Vector3(0.50f * girth, 1.12f, 0.26f), new Vector3(0.22f, 0.56f, 0.22f), MakeMat(skin), Quaternion.Euler(78f, 0f, 0f));

            if (archetype == ZombieArchetype.FryerBrute)
            {
                ProceduralOrganicMesh.CreatePart("ToqueBand", OrganicMeshKind.Cylinder, root.transform, new Vector3(0f, 2.02f, 0.04f), new Vector3(0.66f, 0.24f, 0.64f), MakeMat(Color.white));
                ProceduralOrganicMesh.CreatePart("ToqueCrown", OrganicMeshKind.Head, root.transform, new Vector3(0f, 2.28f, 0.04f), new Vector3(0.84f, 0.46f, 0.80f), MakeMat(Color.white));
            }
            else if (archetype == ZombieArchetype.RiotCop)
            {
                ProceduralOrganicMesh.CreatePart("Helmet", OrganicMeshKind.Head, root.transform, new Vector3(0f, 1.88f, 0.04f), new Vector3(0.86f, 0.52f, 0.86f), MakeMat(new Color(0.09f, 0.14f, 0.28f)));
                ProceduralBevelMesh.CreateBevelBox("RiotShield", root.transform, new Vector3(0.06f, 0.98f, 0.66f), new Vector3(1.02f, 1.32f, 0.12f), MakeMat(new Color(0.24f, 0.58f, 0.88f)), BevelStyle.Chunky);
            }
            else if (archetype == ZombieArchetype.CartPusher)
            {
                ProceduralBevelMesh.CreateBevelBox("ShoppingCartBasket", root.transform, new Vector3(0f, 0.82f, 1.18f), new Vector3(1.12f, 0.52f, 1.02f), MakeMat(new Color(0.82f, 0.86f, 0.92f)), BevelStyle.Tight);
            }

            return root;
        }

        // =====================================================================
        // SPEC 034: 4 ICONIC SCULPTED STAGE BOSSES (ProceduralOrganicMesh Rigs)
        // =====================================================================

        public const int StageBossVariantCount = 4;

        /// <summary>
        /// Returns the canonical Stage Boss name and non-blocking Comic Intro Strip tagline for stages 1..4.
        /// Strictly zero banned copy.
        /// </summary>
        public static void GetStageBossIdentity(int stageIndex, out string bossName, out string tagline)
        {
            switch (Mathf.Clamp(stageIndex, 1, 4))
            {
                case 2:
                    bossName = "BLACK FRIDAY MEGA-SANTA";
                    tagline = "DOORBUSTER!";
                    break;
                case 3:
                    bossName = "MAINTENANCE COLOSSUS";
                    tagline = "CLEANUP ON ALL AISLES!";
                    break;
                case 4:
                    bossName = "THE SHIFT WARDEN";
                    tagline = "OVERTIME FOREVER!";
                    break;
                default:
                    bossName = "THE MALL MANAGER";
                    tagline = "NO REFUNDS!";
                    break;
            }
        }

        /// <summary>
        /// Returns the primary garment palette for each sculpted Stage Boss (1..4).
        /// </summary>
        public static void GetStageBossGarmentColors(int stageIndex, out Color coatColor, out Color pantsColor, out Color accentColor)
        {
            switch (Mathf.Clamp(stageIndex, 1, 4))
            {
                case 2: // Black Friday Mega-Santa — crimson velvet coat & matching Santa pants
                    coatColor = new Color(0.84f, 0.10f, 0.16f);
                    pantsColor = new Color(0.72f, 0.08f, 0.14f);
                    accentColor = new Color(0.98f, 0.97f, 0.95f);
                    break;
                case 3: // Maintenance Colossus — bright-yellow industrial hazmat suit
                    coatColor = new Color(0.96f, 0.78f, 0.12f);
                    pantsColor = new Color(0.84f, 0.66f, 0.10f);
                    accentColor = new Color(0.14f, 0.15f, 0.18f);
                    break;
                case 4: // The Shift Warden — dark-charcoal armored trenchcoat
                    coatColor = new Color(0.16f, 0.19f, 0.24f);
                    pantsColor = new Color(0.11f, 0.13f, 0.18f);
                    accentColor = new Color(0.22f, 0.78f, 1.00f);
                    break;
                default: // The Mall Manager — broad-shouldered maroon blazer & dark dress slacks
                    coatColor = new Color(0.50f, 0.10f, 0.18f);
                    pantsColor = new Color(0.16f, 0.17f, 0.22f);
                    accentColor = new Color(1.00f, 0.82f, 0.18f);
                    break;
            }
        }

        /// <summary>
        /// Emits bespoke sculpted organic ProceduralOrganicMesh & ProceduralBevelMesh set-piece props
        /// for each of the 4 iconic Stage Bosses (Stages 1..4) into the GPU-instanced render batches.
        /// </summary>
        public static void EmitStageBossParts(
            int stageIndex,
            Matrix4x4 rootMtx,
            Matrix4x4 torsoPivot,
            Matrix4x4 headPivot,
            Matrix4x4 leftHandPivot,
            Matrix4x4 rightHandPivot,
            float torsoW,
            float torsoH,
            float torsoD,
            float headS,
            float hitFlash,
            float pulse,
            Action<OrganicMeshKind, Matrix4x4, Color> pushOrganic,
            Action<BevelStyle, Matrix4x4, Color> pushBevel)
        {
            Color Flash(Color c, float strength = 0.75f)
            {
                return hitFlash > 0.001f ? Color.Lerp(c, Color.white, hitFlash * strength) : c;
            }

            float armX = torsoW * 0.48f + 0.08f;
            int stage = Mathf.Clamp(stageIndex, 1, 4);

            if (stage == 1)
            {
                // STAGE 1: THE MALL MANAGER ("NO REFUNDS!")
                // Broad-shouldered maroon blazer, white dress shirt, oversized golden tie & gleaming badge,
                // spiky sculpted comb-over toupee, and chrome-and-red bullhorn megaphone in right hand!
                Color maroon = Flash(new Color(0.54f, 0.10f, 0.20f));
                Color maroonLapel = Flash(new Color(0.38f, 0.07f, 0.14f));
                Color whiteShirt = Flash(new Color(0.96f, 0.96f, 0.98f));
                Color gold = Flash(new Color(1.00f, 0.80f, 0.16f));
                Color hairBrown = Flash(new Color(0.36f, 0.23f, 0.13f));
                Color chrome = Flash(new Color(0.86f, 0.90f, 0.95f));
                Color bullhornRed = Flash(new Color(0.94f, 0.14f, 0.18f));
                Color darkCore = new Color(0.11f, 0.12f, 0.16f);

                // Broad padded maroon blazer shoulders & sculpted jacket lapels
                pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(-armX, torsoH - 0.05f, 0.02f), Quaternion.identity, new Vector3(0.46f, 0.38f, 0.44f)), maroon);
                pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(armX, torsoH - 0.05f, 0.02f), Quaternion.identity, new Vector3(0.46f, 0.38f, 0.44f)), maroon);
                // Crisp white dress-shirt V-insert on chest
                pushBevel(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.68f, torsoD * 0.46f), Quaternion.identity, new Vector3(0.36f, 0.44f, 0.08f)), whiteShirt);
                pushBevel(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(-0.20f, torsoH * 0.66f, torsoD * 0.48f), Quaternion.Euler(0f, 0f, 14f), new Vector3(0.14f, 0.46f, 0.07f)), maroonLapel);
                pushBevel(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(0.20f, torsoH * 0.66f, torsoD * 0.48f), Quaternion.Euler(0f, 0f, -14f), new Vector3(0.14f, 0.46f, 0.07f)), maroonLapel);

                // Oversized golden tie + knot + gleaming "MANAGER" gold name badge on left chest
                pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.84f, torsoD * 0.52f), Quaternion.identity, new Vector3(0.16f, 0.14f, 0.09f)), gold);
                pushBevel(BevelStyle.Chunky, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.48f, torsoD * 0.52f), Quaternion.Euler(0f, 0f, -4f), new Vector3(0.18f, 0.56f, 0.06f)), gold);
                pushBevel(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(0.30f, torsoH * 0.72f, torsoD * 0.50f), Quaternion.identity, new Vector3(0.26f, 0.13f, 0.05f)), Color.Lerp(gold, Color.white, 0.25f * pulse));

                // Sculpted spiky comb-over toupee swept across crown
                pushOrganic(OrganicMeshKind.Capsule, headPivot * Matrix4x4.TRS(new Vector3(-headS * 0.04f, headS * 0.90f, headS * 0.04f), Quaternion.Euler(8f, 0f, 82f), new Vector3(headS * 0.30f, headS * 0.96f, headS * 0.66f)), hairBrown);
                pushOrganic(OrganicMeshKind.Capsule, headPivot * Matrix4x4.TRS(new Vector3(headS * 0.24f, headS * 0.98f, headS * 0.16f), Quaternion.Euler(18f, 0f, -34f), new Vector3(headS * 0.18f, headS * 0.42f, headS * 0.22f)), hairBrown);
                pushOrganic(OrganicMeshKind.Capsule, headPivot * Matrix4x4.TRS(new Vector3(-headS * 0.22f, headS * 0.96f, headS * 0.12f), Quaternion.Euler(10f, 0f, 44f), new Vector3(headS * 0.16f, headS * 0.36f, headS * 0.20f)), hairBrown);

                // Chunky chrome-and-red bullhorn megaphone gripped in right hand!
                Matrix4x4 hornMtx = rightHandPivot * Matrix4x4.TRS(new Vector3(0.02f, -0.34f, 0.24f), Quaternion.Euler(78f, 0f, 0f), Vector3.one);
                // Pistol-grip handle & chrome rear battery housing
                pushOrganic(OrganicMeshKind.Capsule, hornMtx * Matrix4x4.TRS(new Vector3(0f, -0.14f, -0.04f), Quaternion.Euler(-14f, 0f, 0f), new Vector3(0.11f, 0.28f, 0.11f)), darkCore);
                pushOrganic(OrganicMeshKind.Cylinder, hornMtx * Matrix4x4.TRS(new Vector3(0f, 0.04f, -0.02f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.26f, 0.30f, 0.26f)), chrome);
                // Stepped flared red megaphone bell + white-chrome acoustic lip + inner dark speaker cone
                pushOrganic(OrganicMeshKind.Cylinder, hornMtx * Matrix4x4.TRS(new Vector3(0f, 0.04f, 0.24f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.38f, 0.28f, 0.38f)), bullhornRed);
                pushOrganic(OrganicMeshKind.Cylinder, hornMtx * Matrix4x4.TRS(new Vector3(0f, 0.04f, 0.46f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.56f, 0.22f, 0.56f)), bullhornRed);
                pushOrganic(OrganicMeshKind.Cylinder, hornMtx * Matrix4x4.TRS(new Vector3(0f, 0.04f, 0.56f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.60f, 0.07f, 0.60f)), Color.Lerp(chrome, gold, 0.35f * pulse));
                pushOrganic(OrganicMeshKind.Sphere, hornMtx * Matrix4x4.TRS(new Vector3(0f, 0.04f, 0.48f), Quaternion.identity, new Vector3(0.24f, 0.24f, 0.24f)), darkCore);
            }
            else if (stage == 2)
            {
                // STAGE 2: BLACK FRIDAY MEGA-SANTA ("DOORBUSTER!")
                // Huge crimson velvet Santa coat w/ fluffy white fur trim & black-and-gold buckled belt,
                // pointed red-and-white Santa hat w/ pom-pom, sculpted fluffy white beard, and bulging burlap gift sack!
                Color velvetRed = Flash(new Color(0.86f, 0.10f, 0.16f));
                Color furWhite = Flash(new Color(0.98f, 0.98f, 0.97f));
                Color beltBlack = Flash(new Color(0.10f, 0.11f, 0.14f));
                Color goldBuckle = Flash(new Color(1.00f, 0.82f, 0.16f));
                Color burlap = Flash(new Color(0.66f, 0.50f, 0.30f));
                Color burlapRope = Flash(new Color(0.42f, 0.28f, 0.14f));

                // Jolly oversized Santa belly & crimson velvet shoulder puffs
                pushOrganic(OrganicMeshKind.Sphere, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.40f, torsoD * 0.22f), Quaternion.identity, new Vector3(torsoW * 1.10f, torsoH * 0.88f, torsoD * 1.04f)), velvetRed);
                pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(-armX, torsoH - 0.04f, 0f), Quaternion.identity, new Vector3(0.48f, 0.42f, 0.48f)), velvetRed);
                pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(armX, torsoH - 0.04f, 0f), Quaternion.identity, new Vector3(0.48f, 0.42f, 0.48f)), velvetRed);

                // Fluffy sculpted white fur trim (collar ring, vertical coat placket, bottom coat hem, wrist cuffs!)
                pushOrganic(OrganicMeshKind.Cylinder, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.94f, 0.03f), Quaternion.identity, new Vector3(torsoW * 0.78f, 0.16f, torsoD * 0.74f)), furWhite);
                pushOrganic(OrganicMeshKind.Capsule, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.46f, torsoD * 0.64f), Quaternion.identity, new Vector3(0.20f, torsoH * 0.88f, 0.16f)), furWhite);
                pushOrganic(OrganicMeshKind.Cylinder, torsoPivot * Matrix4x4.TRS(new Vector3(0f, 0.02f, 0.04f), Quaternion.identity, new Vector3(torsoW * 1.08f, 0.18f, torsoD * 1.08f)), furWhite);
                pushOrganic(OrganicMeshKind.Cylinder, leftHandPivot * Matrix4x4.TRS(new Vector3(0f, -0.22f, 0f), Quaternion.identity, new Vector3(0.28f, 0.12f, 0.28f)), furWhite);
                pushOrganic(OrganicMeshKind.Cylinder, rightHandPivot * Matrix4x4.TRS(new Vector3(0f, -0.22f, 0f), Quaternion.identity, new Vector3(0.28f, 0.12f, 0.28f)), furWhite);

                // Wide black leather belt + oversized gleaming gold buckle
                pushOrganic(OrganicMeshKind.Cylinder, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.26f, 0.06f), Quaternion.identity, new Vector3(torsoW * 1.12f, 0.18f, torsoD * 1.14f)), beltBlack);
                pushBevel(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.26f, torsoD * 0.66f), Quaternion.identity, new Vector3(0.32f, 0.26f, 0.10f)), goldBuckle);
                pushBevel(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.26f, torsoD * 0.70f), Quaternion.identity, new Vector3(0.16f, 0.12f, 0.06f)), beltBlack);

                // Big sculpted fluffy multi-lobe white Santa beard & bushy mustache
                pushOrganic(OrganicMeshKind.Sphere, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.12f, headS * 0.40f), Quaternion.identity, new Vector3(headS * 0.90f, headS * 0.56f, headS * 0.46f)), furWhite);
                pushOrganic(OrganicMeshKind.Sphere, headPivot * Matrix4x4.TRS(new Vector3(-headS * 0.22f, headS * 0.20f, headS * 0.38f), Quaternion.identity, new Vector3(headS * 0.46f, headS * 0.42f, headS * 0.34f)), furWhite);
                pushOrganic(OrganicMeshKind.Sphere, headPivot * Matrix4x4.TRS(new Vector3(headS * 0.22f, headS * 0.20f, headS * 0.38f), Quaternion.identity, new Vector3(headS * 0.46f, headS * 0.42f, headS * 0.34f)), furWhite);
                pushOrganic(OrganicMeshKind.Capsule, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.34f, headS * 0.52f), Quaternion.Euler(0f, 0f, 90f), new Vector3(headS * 0.16f, headS * 0.64f, headS * 0.18f)), furWhite);

                // Plush red-and-white pointed Santa hat with fur band & dangling pom-pom!
                pushOrganic(OrganicMeshKind.Cylinder, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.88f, 0f), Quaternion.identity, new Vector3(headS * 1.16f, headS * 0.24f, headS * 1.14f)), furWhite);
                pushOrganic(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 1.14f, -0.05f), Quaternion.Euler(-16f, 0f, 8f), new Vector3(headS * 0.88f, headS * 0.58f, headS * 0.86f)), velvetRed);
                pushOrganic(OrganicMeshKind.Capsule, headPivot * Matrix4x4.TRS(new Vector3(headS * 0.14f, headS * 1.38f, -0.22f), Quaternion.Euler(-48f, 0f, -24f), new Vector3(headS * 0.36f, headS * 0.58f, headS * 0.36f)), velvetRed);
                pushOrganic(OrganicMeshKind.Sphere, headPivot * Matrix4x4.TRS(new Vector3(headS * 0.26f, headS * 1.44f, -0.44f), Quaternion.identity, Vector3.one * (headS * 0.32f)), furWhite);

                // Bulging burlap bargain-bin gift sack slung over left shoulder/back w/ peeking colorful boxes!
                Matrix4x4 sackMtx = torsoPivot * Matrix4x4.TRS(new Vector3(-torsoW * 0.42f, torsoH * 0.72f, -torsoD * 0.56f), Quaternion.Euler(-18f, 12f, 14f), Vector3.one);
                pushOrganic(OrganicMeshKind.Sphere, sackMtx * Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.96f, 1.12f, 0.88f)), burlap);
                pushOrganic(OrganicMeshKind.Sphere, sackMtx * Matrix4x4.TRS(new Vector3(-0.18f, -0.24f, -0.16f), Quaternion.identity, new Vector3(0.72f, 0.70f, 0.68f)), burlap);
                pushOrganic(OrganicMeshKind.Cylinder, sackMtx * Matrix4x4.TRS(new Vector3(0.08f, 0.54f, 0.08f), Quaternion.identity, new Vector3(0.32f, 0.12f, 0.32f)), burlapRope);
                pushBevel(BevelStyle.Chunky, sackMtx * Matrix4x4.TRS(new Vector3(-0.08f, 0.68f, 0.04f), Quaternion.Euler(14f, 22f, -12f), new Vector3(0.36f, 0.34f, 0.36f)), new Color(0.18f, 0.78f, 0.36f));
                pushBevel(BevelStyle.Chunky, sackMtx * Matrix4x4.TRS(new Vector3(0.20f, 0.62f, -0.10f), Quaternion.Euler(-10f, -16f, 18f), new Vector3(0.30f, 0.28f, 0.30f)), goldBuckle);
            }
            else if (stage == 3)
            {
                // STAGE 3: MAINTENANCE COLOSSUS ("CLEANUP ON ALL AISLES!")
                // Bright-yellow hazmat jumpsuit w/ dark hazard stripes, round breathing respirator mask & headlamp hard-hat,
                // rusted cylindrical back boiler tank, and massive chunky red-handled pipe wrench held aloft!
                Color hazYellow = Flash(new Color(0.97f, 0.80f, 0.12f));
                Color hazardBlack = Flash(new Color(0.13f, 0.14f, 0.17f));
                Color rustBoiler = Flash(new Color(0.58f, 0.27f, 0.14f));
                Color rustDark = Flash(new Color(0.38f, 0.18f, 0.10f));
                Color brassPipe = Flash(new Color(0.84f, 0.64f, 0.22f));
                Color wrenchRed = Flash(new Color(0.90f, 0.14f, 0.16f));
                Color steelGrey = Flash(new Color(0.68f, 0.73f, 0.80f));
                Color amberLens = Color.Lerp(new Color(1.00f, 0.76f, 0.12f), new Color(1.00f, 0.98f, 0.68f), 0.45f + 0.55f * pulse);

                // Heavy industrial yellow hazmat pauldrons + dark hazard stripes across chest & waist
                pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(-armX, torsoH - 0.04f, 0f), Quaternion.identity, new Vector3(0.50f, 0.44f, 0.50f)), hazYellow);
                pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(armX, torsoH - 0.04f, 0f), Quaternion.identity, new Vector3(0.50f, 0.44f, 0.50f)), hazYellow);
                pushOrganic(OrganicMeshKind.Cylinder, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.58f, 0.02f), Quaternion.identity, new Vector3(torsoW * 1.02f, 0.13f, torsoD * 1.02f)), hazardBlack);
                pushOrganic(OrganicMeshKind.Cylinder, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.30f, 0.02f), Quaternion.identity, new Vector3(torsoW * 0.98f, 0.12f, torsoD * 0.98f)), hazardBlack);
                // Diagonal front hazard chevrons
                pushBevel(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(-0.22f, torsoH * 0.58f, torsoD * 0.52f), Quaternion.Euler(0f, 0f, 28f), new Vector3(0.14f, 0.24f, 0.05f)), hazYellow);
                pushBevel(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(0.06f, torsoH * 0.58f, torsoD * 0.52f), Quaternion.Euler(0f, 0f, 28f), new Vector3(0.14f, 0.24f, 0.05f)), hazYellow);
                pushBevel(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(0.32f, torsoH * 0.58f, torsoD * 0.52f), Quaternion.Euler(0f, 0f, 28f), new Vector3(0.14f, 0.24f, 0.05f)), hazYellow);

                // Domed yellow industrial hard-hat + brim + glowing amber headlamp!
                pushOrganic(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.92f, -0.02f), Quaternion.identity, new Vector3(headS * 1.18f, headS * 0.58f, headS * 1.18f)), hazYellow);
                pushOrganic(OrganicMeshKind.Cylinder, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.78f, headS * 0.06f), Quaternion.identity, new Vector3(headS * 1.26f, headS * 0.11f, headS * 1.32f)), hazYellow);
                pushOrganic(OrganicMeshKind.Cylinder, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.98f, headS * 0.56f), Quaternion.Euler(90f, 0f, 0f), new Vector3(headS * 0.34f, headS * 0.16f, headS * 0.34f)), hazardBlack);
                pushOrganic(OrganicMeshKind.Sphere, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.98f, headS * 0.62f), Quaternion.identity, Vector3.one * (headS * 0.26f)), amberLens);

                // Round breathing respirator mask + twin side filter canisters
                pushOrganic(OrganicMeshKind.Cylinder, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.28f, headS * 0.50f), Quaternion.Euler(90f, 0f, 0f), new Vector3(headS * 0.44f, headS * 0.26f, headS * 0.44f)), hazardBlack);
                pushOrganic(OrganicMeshKind.Cylinder, headPivot * Matrix4x4.TRS(new Vector3(-headS * 0.32f, headS * 0.24f, headS * 0.44f), Quaternion.Euler(90f, -28f, 0f), new Vector3(headS * 0.26f, headS * 0.22f, headS * 0.26f)), steelGrey);
                pushOrganic(OrganicMeshKind.Cylinder, headPivot * Matrix4x4.TRS(new Vector3(headS * 0.32f, headS * 0.24f, headS * 0.44f), Quaternion.Euler(90f, 28f, 0f), new Vector3(headS * 0.26f, headS * 0.22f, headS * 0.26f)), steelGrey);

                // Rusted cylindrical back boiler tank + iron straps + brass top exhaust valve & gauge!
                Matrix4x4 boilerMtx = torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.58f, -torsoD * 0.72f), Quaternion.identity, Vector3.one);
                pushOrganic(OrganicMeshKind.Cylinder, boilerMtx * Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.76f, 1.06f, 0.70f)), rustBoiler);
                pushOrganic(OrganicMeshKind.Sphere, boilerMtx * Matrix4x4.TRS(new Vector3(0f, 0.50f, 0f), Quaternion.identity, new Vector3(0.74f, 0.30f, 0.68f)), rustDark);
                pushOrganic(OrganicMeshKind.Cylinder, boilerMtx * Matrix4x4.TRS(new Vector3(0f, 0.22f, 0f), Quaternion.identity, new Vector3(0.80f, 0.09f, 0.74f)), hazardBlack);
                pushOrganic(OrganicMeshKind.Cylinder, boilerMtx * Matrix4x4.TRS(new Vector3(0f, -0.22f, 0f), Quaternion.identity, new Vector3(0.80f, 0.09f, 0.74f)), hazardBlack);
                pushOrganic(OrganicMeshKind.Cylinder, boilerMtx * Matrix4x4.TRS(new Vector3(0.18f, 0.74f, -0.04f), Quaternion.identity, new Vector3(0.16f, 0.36f, 0.16f)), brassPipe);
                pushOrganic(OrganicMeshKind.Cylinder, boilerMtx * Matrix4x4.TRS(new Vector3(-0.20f, 0.56f, -0.28f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.24f, 0.08f, 0.24f)), Color.Lerp(amberLens, Color.white, 0.3f));

                // Massive chunky red-handled pipe wrench held aloft in right hand!
                Matrix4x4 wrenchMtx = rightHandPivot * Matrix4x4.TRS(new Vector3(0.06f, -0.34f, 0.14f), Quaternion.Euler(-22f, 0f, -12f), Vector3.one);
                pushOrganic(OrganicMeshKind.Capsule, wrenchMtx * Matrix4x4.TRS(new Vector3(0f, 0.42f, 0f), Quaternion.identity, new Vector3(0.16f, 1.38f, 0.16f)), wrenchRed);
                pushOrganic(OrganicMeshKind.Cylinder, wrenchMtx * Matrix4x4.TRS(new Vector3(0f, 0.96f, 0.04f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.22f, 0.18f, 0.22f)), brassPipe);
                pushBevel(BevelStyle.Chunky, wrenchMtx * Matrix4x4.TRS(new Vector3(0f, 1.18f, 0.12f), Quaternion.identity, new Vector3(0.24f, 0.34f, 0.54f)), steelGrey);
                pushBevel(BevelStyle.Tight, wrenchMtx * Matrix4x4.TRS(new Vector3(0f, 1.38f, 0.26f), Quaternion.Euler(14f, 0f, 0f), new Vector3(0.22f, 0.16f, 0.38f)), steelGrey);
                pushBevel(BevelStyle.Tight, wrenchMtx * Matrix4x4.TRS(new Vector3(0f, 1.04f, 0.28f), Quaternion.Euler(-12f, 0f, 0f), new Vector3(0.22f, 0.15f, 0.34f)), steelGrey);
            }
            else
            {
                // STAGE 4: THE SHIFT WARDEN ("OVERTIME FOREVER!")
                // Dark-charcoal armored executive security trenchcoat w/ gold epaulettes, amber-visor riot helmet,
                // glowing crimson keycard lanyard on chest, and twin crackling electric-blue stun batons in both hands!
                Color charcoal = Flash(new Color(0.15f, 0.18f, 0.24f));
                Color armorSlate = Flash(new Color(0.24f, 0.28f, 0.36f));
                Color goldEpaulette = Flash(new Color(1.00f, 0.80f, 0.18f));
                Color amberVisor = Color.Lerp(new Color(1.00f, 0.62f, 0.08f), new Color(1.00f, 0.90f, 0.28f), 0.45f + 0.55f * pulse);
                Color crimsonCard = Color.Lerp(new Color(0.96f, 0.10f, 0.20f), new Color(1.00f, 0.42f, 0.46f), 0.35f + 0.65f * pulse);
                Color batonGlow = Color.Lerp(new Color(0.14f, 0.78f, 1.00f), new Color(0.72f, 0.97f, 1.00f), 0.35f + 0.65f * pulse);

                // Armored chest breastplate + flaring lower trenchcoat tails + twin gleaming gold shoulder epaulettes!
                pushBevel(BevelStyle.Chunky, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.56f, torsoD * 0.44f), Quaternion.identity, new Vector3(torsoW * 0.86f, torsoH * 0.64f, 0.20f)), armorSlate);
                pushOrganic(OrganicMeshKind.Torso, rootMtx * Matrix4x4.TRS(new Vector3(0f, 0.48f, -0.06f), Quaternion.identity, new Vector3(torsoW * 1.06f, 0.56f, torsoD * 1.02f)), charcoal);
                pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(-armX, torsoH - 0.04f, 0f), Quaternion.identity, new Vector3(0.48f, 0.36f, 0.46f)), charcoal);
                pushOrganic(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(armX, torsoH - 0.04f, 0f), Quaternion.identity, new Vector3(0.48f, 0.36f, 0.46f)), charcoal);
                pushBevel(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(-armX * 0.92f, torsoH + 0.12f, 0.02f), Quaternion.Euler(0f, 0f, 12f), new Vector3(0.42f, 0.11f, 0.24f)), goldEpaulette);
                pushBevel(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(armX * 0.92f, torsoH + 0.12f, 0.02f), Quaternion.Euler(0f, 0f, -12f), new Vector3(0.42f, 0.11f, 0.24f)), goldEpaulette);

                // Glowing crimson executive keycard lanyard hanging on chest!
                pushOrganic(OrganicMeshKind.Capsule, torsoPivot * Matrix4x4.TRS(new Vector3(-0.08f, torsoH * 0.78f, torsoD * 0.54f), Quaternion.Euler(0f, 0f, -16f), new Vector3(0.045f, 0.32f, 0.045f)), crimsonCard);
                pushOrganic(OrganicMeshKind.Capsule, torsoPivot * Matrix4x4.TRS(new Vector3(0.08f, torsoH * 0.78f, torsoD * 0.54f), Quaternion.Euler(0f, 0f, 16f), new Vector3(0.045f, 0.32f, 0.045f)), crimsonCard);
                pushBevel(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.54f, torsoD * 0.58f), Quaternion.identity, new Vector3(0.22f, 0.28f, 0.06f)), crimsonCard);

                // Rounded executive riot helmet dome + glowing amber tactical visor + gold crown trim
                pushOrganic(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.80f, -0.02f), Quaternion.identity, new Vector3(headS * 1.22f, headS * 0.76f, headS * 1.22f)), charcoal);
                pushOrganic(OrganicMeshKind.Cylinder, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.62f, headS * 0.46f), Quaternion.Euler(90f, 0f, 0f), new Vector3(headS * 0.98f, headS * 0.16f, headS * 0.44f)), amberVisor);
                pushOrganic(OrganicMeshKind.Capsule, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.92f, headS * 0.48f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.09f, headS * 0.98f, 0.09f)), goldEpaulette);

                // Twin crackling electric-blue stun batons gripped in BOTH left and right hands!
                Matrix4x4[] handPivots = { leftHandPivot, rightHandPivot };
                for (int h = 0; h < 2; h++)
                {
                    float side = h == 0 ? -1f : 1f;
                    Matrix4x4 batonMtx = handPivots[h] * Matrix4x4.TRS(new Vector3(side * 0.04f, -0.34f, 0.18f), Quaternion.Euler(84f, 0f, side * -8f), Vector3.one);
                    // Insulated dark grip + hand guard
                    pushOrganic(OrganicMeshKind.Cylinder, batonMtx * Matrix4x4.TRS(new Vector3(0f, -0.04f, 0f), Quaternion.identity, new Vector3(0.11f, 0.30f, 0.11f)), charcoal);
                    pushOrganic(OrganicMeshKind.Cylinder, batonMtx * Matrix4x4.TRS(new Vector3(0f, 0.14f, 0f), Quaternion.identity, new Vector3(0.20f, 0.07f, 0.20f)), goldEpaulette);
                    // Glowing electric-blue stun rod + crackling plasma arc beads along tip!
                    pushOrganic(OrganicMeshKind.Capsule, batonMtx * Matrix4x4.TRS(new Vector3(0f, 0.58f, 0f), Quaternion.identity, new Vector3(0.13f, 0.88f, 0.13f)), batonGlow);
                    float arcJitter = (h == 0 ? pulse : (1f - pulse)) * 0.14f;
                    pushOrganic(OrganicMeshKind.Sphere, batonMtx * Matrix4x4.TRS(new Vector3(side * 0.10f, 0.72f + arcJitter, 0.06f), Quaternion.identity, Vector3.one * 0.16f), Color.white);
                    pushOrganic(OrganicMeshKind.Sphere, batonMtx * Matrix4x4.TRS(new Vector3(-side * 0.08f, 0.96f - arcJitter * 0.5f, -0.05f), Quaternion.identity, Vector3.one * 0.19f), batonGlow);
                }
            }
        }

        /// <summary>
        /// Builds a standalone sculpted organic ProceduralOrganicMesh GameObject rig for any of the 4 Stage Bosses (1..4).
        /// </summary>
        public static GameObject BuildStandaloneStageBossVisualRig(Transform parent, int stageIndex, Shader shader = null)
        {
            int stage = Mathf.Clamp(stageIndex, 1, 4);
            GetStageBossIdentity(stage, out string bossName, out _);
            GetStageBossGarmentColors(stage, out Color coatCol, out Color pantsCol, out Color accentCol);

            var sh = shader ?? Shader.Find("LetThemEat/ToonMallURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var root = new GameObject($"StageBoss_{stage}_{bossName.Replace(" ", "_")}");
            if (parent != null) root.transform.SetParent(parent, false);

            Material MakeMat(Color c)
            {
                var m = new Material(sh) { color = c };
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                return m;
            }

            Color skin = new Color(0.42f, 0.62f, 0.36f);
            ProceduralOrganicMesh.CreatePart("Torso", OrganicMeshKind.Torso, root.transform, new Vector3(0f, 1.06f, 0f), new Vector3(1.18f, 0.86f, 0.74f), MakeMat(coatCol));
            ProceduralOrganicMesh.CreatePart("Head", OrganicMeshKind.Head, root.transform, new Vector3(0f, 1.78f, 0.06f), new Vector3(0.80f, 0.78f, 0.78f), MakeMat(skin));
            ProceduralOrganicMesh.CreatePart("LegL", OrganicMeshKind.Capsule, root.transform, new Vector3(-0.30f, 0.38f, 0f), new Vector3(0.30f, 0.62f, 0.30f), MakeMat(pantsCol));
            ProceduralOrganicMesh.CreatePart("LegR", OrganicMeshKind.Capsule, root.transform, new Vector3(0.30f, 0.38f, 0f), new Vector3(0.30f, 0.62f, 0.30f), MakeMat(pantsCol));
            ProceduralOrganicMesh.CreatePart("ArmL", OrganicMeshKind.Capsule, root.transform, new Vector3(-0.68f, 1.24f, 0.24f), new Vector3(0.26f, 0.64f, 0.26f), MakeMat(coatCol), Quaternion.Euler(74f, 0f, 0f));
            ProceduralOrganicMesh.CreatePart("ArmR", OrganicMeshKind.Capsule, root.transform, new Vector3(0.68f, 1.24f, 0.24f), new Vector3(0.26f, 0.64f, 0.26f), MakeMat(coatCol), Quaternion.Euler(74f, 0f, 0f));

            if (stage == 1)
            {
                ProceduralBevelMesh.CreateBevelBox("GoldTie", root.transform, new Vector3(0f, 1.02f, 0.42f), new Vector3(0.18f, 0.56f, 0.06f), MakeMat(accentCol), BevelStyle.Chunky);
                ProceduralOrganicMesh.CreatePart("BullhornBell", OrganicMeshKind.Cylinder, root.transform, new Vector3(0.72f, 1.28f, 0.86f), new Vector3(0.56f, 0.32f, 0.56f), MakeMat(new Color(0.94f, 0.14f, 0.18f)), Quaternion.Euler(90f, 0f, 0f));
            }
            else if (stage == 2)
            {
                ProceduralOrganicMesh.CreatePart("SantaBeard", OrganicMeshKind.Sphere, root.transform, new Vector3(0f, 1.56f, 0.36f), new Vector3(0.76f, 0.48f, 0.40f), MakeMat(accentCol));
                ProceduralOrganicMesh.CreatePart("SantaHat", OrganicMeshKind.Head, root.transform, new Vector3(0f, 2.26f, -0.04f), new Vector3(0.74f, 0.52f, 0.72f), MakeMat(coatCol));
                ProceduralOrganicMesh.CreatePart("GiftSack", OrganicMeshKind.Sphere, root.transform, new Vector3(-0.56f, 1.34f, -0.46f), new Vector3(0.92f, 1.06f, 0.84f), MakeMat(new Color(0.66f, 0.50f, 0.30f)));
            }
            else if (stage == 3)
            {
                ProceduralOrganicMesh.CreatePart("HardHat", OrganicMeshKind.Head, root.transform, new Vector3(0f, 2.18f, 0.04f), new Vector3(0.92f, 0.46f, 0.92f), MakeMat(coatCol));
                ProceduralOrganicMesh.CreatePart("BoilerTank", OrganicMeshKind.Cylinder, root.transform, new Vector3(0f, 1.18f, -0.58f), new Vector3(0.76f, 1.04f, 0.70f), MakeMat(new Color(0.58f, 0.27f, 0.14f)));
                ProceduralOrganicMesh.CreatePart("PipeWrench", OrganicMeshKind.Capsule, root.transform, new Vector3(0.76f, 1.72f, 0.38f), new Vector3(0.16f, 1.32f, 0.16f), MakeMat(new Color(0.90f, 0.14f, 0.16f)));
            }
            else
            {
                ProceduralOrganicMesh.CreatePart("RiotHelmet", OrganicMeshKind.Head, root.transform, new Vector3(0f, 2.08f, 0.04f), new Vector3(0.96f, 0.60f, 0.96f), MakeMat(coatCol));
                ProceduralOrganicMesh.CreatePart("StunBatonL", OrganicMeshKind.Capsule, root.transform, new Vector3(-0.72f, 1.24f, 0.88f), new Vector3(0.13f, 0.86f, 0.13f), MakeMat(accentCol), Quaternion.Euler(90f, 0f, 0f));
                ProceduralOrganicMesh.CreatePart("StunBatonR", OrganicMeshKind.Capsule, root.transform, new Vector3(0.72f, 1.24f, 0.88f), new Vector3(0.13f, 0.86f, 0.13f), MakeMat(accentCol), Quaternion.Euler(90f, 0f, 0f));
            }

            return root;
        }
    }
}
