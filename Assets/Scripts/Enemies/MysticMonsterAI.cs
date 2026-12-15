using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DaniGame.Player;
using DaniGame.UI;

namespace DaniGame.Enemies
{
    public enum MysticArchetype
    {
        // Pixel Art Monsters Pack (32x32)
        VenomShroom,
        GoblinBerserker,
        FrostGolem,
        VoidBeholder,

        // Bone Monsters Pack (48x48)
        BoneReaper,
        SkullArcher,
        BoneGolem,
        SkeletonHound,
        NecromancerLich,
        BoneSpider,
        SkeletalMinotaur,
        BoneSerpent,
        CursedBoneKnight,

        // Volcanic Monsters Pack (128x128)
        VolcanicBruteMoss,
        VolcanicBruteIndigo,
        VolcanicSkelJade,
        VolcanicSkelAsh,
        VolcanicBullCrimson,
        VolcanicBullShadow,
        VolcanicBullGold,
        VolcanicDemonInferno,
        VolcanicDemonTeal
    }

    public enum MonsterPackKind
    {
        Pixel32,
        Bone48,
        Volcanic128
    }

    /// <summary>
    /// Unified data-driven AI for all Stage 2 and extra Stage 1 monsters
    /// (supporting ground melee, ranged casters/archers, and flying creatures).
    /// </summary>
    public class MysticMonsterAI : EnemyBase
    {
        [Header("Monster Archetype")]
        [SerializeField] private MysticArchetype archetype = MysticArchetype.VenomShroom;

        private struct ArchetypeSpec
        {
            public string displayName;
            public int tier;
            public float maxHp;
            public float atkDmg;
            public float speed;
            public float detectRange;
            public float atkRange;
            public float atkCooldown;
            public int goldMin;
            public int goldMax;
            public bool isFlying;
            public bool usesRangedSkill;
            public float patrolDist;
            public float hoverAlt;
            public Color skillColor;
            public string skillBanner;
            public string rareDropName;
            public MonsterPackKind packKind;
            public string folderName;
            public string volcanicPrefix;
        }

        private static readonly Dictionary<MysticArchetype, ArchetypeSpec> Specs = new Dictionary<MysticArchetype, ArchetypeSpec>
        {
            // === Pixel Art Monsters 2D Pack ===
            {
                MysticArchetype.VenomShroom,
                new ArchetypeSpec
                {
                    displayName = "Venom Shroom", tier = 2, maxHp = 95f, atkDmg = 15f, speed = 3.2f,
                    detectRange = 10.5f, atkRange = 2.0f, atkCooldown = 1.55f, goldMin = 35, goldMax = 65,
                    isFlying = false, usesRangedSkill = false, patrolDist = 3.8f, hoverAlt = 0f,
                    skillColor = new Color(0.55f, 1f, 0.35f, 1f), skillBanner = "Spore Burst!", rareDropName = "Spore Essence",
                    packKind = MonsterPackKind.Pixel32, folderName = "04_venom_shroom"
                }
            },
            {
                MysticArchetype.GoblinBerserker,
                new ArchetypeSpec
                {
                    displayName = "Goblin Berserker", tier = 2, maxHp = 130f, atkDmg = 20f, speed = 4.5f,
                    detectRange = 11.5f, atkRange = 2.1f, atkCooldown = 1.35f, goldMin = 50, goldMax = 88,
                    isFlying = false, usesRangedSkill = false, patrolDist = 4.5f, hoverAlt = 0f,
                    skillColor = new Color(1f, 0.65f, 0.2f, 1f), skillBanner = "Frenzy Cleave!", rareDropName = "Berserker Fang",
                    packKind = MonsterPackKind.Pixel32, folderName = "07_goblin_berserker"
                }
            },
            {
                MysticArchetype.FrostGolem,
                new ArchetypeSpec
                {
                    displayName = "Frost Golem", tier = 3, maxHp = 190f, atkDmg = 24f, speed = 2.6f,
                    detectRange = 10.5f, atkRange = 2.4f, atkCooldown = 1.85f, goldMin = 75, goldMax = 130,
                    isFlying = false, usesRangedSkill = false, patrolDist = 3.2f, hoverAlt = 0f,
                    skillColor = new Color(0.35f, 0.9f, 1f, 1f), skillBanner = "Frost Slam!", rareDropName = "Frost Core",
                    packKind = MonsterPackKind.Pixel32, folderName = "05_frost_golem"
                }
            },
            {
                MysticArchetype.VoidBeholder,
                new ArchetypeSpec
                {
                    displayName = "Void Beholder", tier = 3, maxHp = 100f, atkDmg = 18f, speed = 4.0f,
                    detectRange = 12.5f, atkRange = 6.0f, atkCooldown = 1.75f, goldMin = 55, goldMax = 100,
                    isFlying = true, usesRangedSkill = true, patrolDist = 4.8f, hoverAlt = 1.9f,
                    skillColor = new Color(0.85f, 0.35f, 1f, 1f), skillBanner = "Void Beam!", rareDropName = "Void Shard",
                    packKind = MonsterPackKind.Pixel32, folderName = "06_void_beholder"
                }
            },

            // === Bone Monsters 2D Pack ===
            {
                MysticArchetype.SkeletonHound,
                new ArchetypeSpec
                {
                    displayName = "Skeleton Hound", tier = 1, maxHp = 62f, atkDmg = 12f, speed = 5.0f,
                    detectRange = 11f, atkRange = 1.8f, atkCooldown = 1.25f, goldMin = 24, goldMax = 45,
                    isFlying = false, usesRangedSkill = false, patrolDist = 4.5f, hoverAlt = 0f,
                    skillColor = new Color(1f, 0.85f, 0.45f, 1f), skillBanner = "Feral Bite!", rareDropName = "Hound Fang",
                    packKind = MonsterPackKind.Bone48, folderName = "04_skeleton_hound"
                }
            },
            {
                MysticArchetype.SkullArcher,
                new ArchetypeSpec
                {
                    displayName = "Skull Archer", tier = 2, maxHp = 78f, atkDmg = 15f, speed = 3.2f,
                    detectRange = 12.5f, atkRange = 7.0f, atkCooldown = 1.85f, goldMin = 38, goldMax = 68,
                    isFlying = false, usesRangedSkill = true, patrolDist = 3.5f, hoverAlt = 0f,
                    skillColor = new Color(1f, 0.88f, 0.4f, 1f), skillBanner = "Bone Arrow!", rareDropName = "Bone Quiver",
                    packKind = MonsterPackKind.Bone48, folderName = "02_skull_archer"
                }
            },
            {
                MysticArchetype.BoneSpider,
                new ArchetypeSpec
                {
                    displayName = "Bone Spider", tier = 2, maxHp = 92f, atkDmg = 16f, speed = 4.4f,
                    detectRange = 11f, atkRange = 1.9f, atkCooldown = 1.3f, goldMin = 42, goldMax = 75,
                    isFlying = false, usesRangedSkill = false, patrolDist = 4.2f, hoverAlt = 0f,
                    skillColor = new Color(0.7f, 1f, 0.45f, 1f), skillBanner = "Venom Fang!", rareDropName = "Spider Silk",
                    packKind = MonsterPackKind.Bone48, folderName = "06_bone_spider"
                }
            },
            {
                MysticArchetype.BoneReaper,
                new ArchetypeSpec
                {
                    displayName = "Bone Reaper", tier = 3, maxHp = 135f, atkDmg = 21f, speed = 3.8f,
                    detectRange = 11.5f, atkRange = 2.3f, atkCooldown = 1.45f, goldMin = 65, goldMax = 115,
                    isFlying = false, usesRangedSkill = false, patrolDist = 4.0f, hoverAlt = 0f,
                    skillColor = new Color(0.8f, 0.35f, 1f, 1f), skillBanner = "Soul Scythe!", rareDropName = "Reaper Essence",
                    packKind = MonsterPackKind.Bone48, folderName = "01_bone_reaper"
                }
            },
            {
                MysticArchetype.CursedBoneKnight,
                new ArchetypeSpec
                {
                    displayName = "Cursed Bone Knight", tier = 3, maxHp = 148f, atkDmg = 22f, speed = 3.4f,
                    detectRange = 11f, atkRange = 2.2f, atkCooldown = 1.5f, goldMin = 70, goldMax = 120,
                    isFlying = false, usesRangedSkill = false, patrolDist = 3.8f, hoverAlt = 0f,
                    skillColor = new Color(0.45f, 0.85f, 1f, 1f), skillBanner = "Cursed Slash!", rareDropName = "Cursed Crest",
                    packKind = MonsterPackKind.Bone48, folderName = "09_cursed_bone_knight"
                }
            },
            {
                MysticArchetype.BoneSerpent,
                new ArchetypeSpec
                {
                    displayName = "Bone Serpent", tier = 2, maxHp = 112f, atkDmg = 18f, speed = 3.9f,
                    detectRange = 11.5f, atkRange = 2.1f, atkCooldown = 1.45f, goldMin = 52, goldMax = 90,
                    isFlying = false, usesRangedSkill = false, patrolDist = 4.0f, hoverAlt = 0f,
                    skillColor = new Color(0.45f, 1f, 0.7f, 1f), skillBanner = "Serpent Strike!", rareDropName = "Serpent Scale",
                    packKind = MonsterPackKind.Bone48, folderName = "08_bone_serpent"
                }
            },
            {
                MysticArchetype.NecromancerLich,
                new ArchetypeSpec
                {
                    displayName = "Necromancer Lich", tier = 3, maxHp = 125f, atkDmg = 20f, speed = 3.0f,
                    detectRange = 13f, atkRange = 7.5f, atkCooldown = 1.85f, goldMin = 72, goldMax = 125,
                    isFlying = false, usesRangedSkill = true, patrolDist = 3.2f, hoverAlt = 0f,
                    skillColor = new Color(0.65f, 0.25f, 1f, 1f), skillBanner = "Necro Bolt!", rareDropName = "Lich Tome",
                    packKind = MonsterPackKind.Bone48, folderName = "05_necromancer_lich"
                }
            },
            {
                MysticArchetype.SkeletalMinotaur,
                new ArchetypeSpec
                {
                    displayName = "Skeletal Minotaur", tier = 3, maxHp = 215f, atkDmg = 26f, speed = 3.1f,
                    detectRange = 11f, atkRange = 2.5f, atkCooldown = 1.75f, goldMin = 95, goldMax = 155,
                    isFlying = false, usesRangedSkill = false, patrolDist = 3.2f, hoverAlt = 0f,
                    skillColor = new Color(1f, 0.45f, 0.2f, 1f), skillBanner = "Bull Charge!", rareDropName = "Minotaur Horn",
                    packKind = MonsterPackKind.Bone48, folderName = "07_skeletal_minotaur"
                }
            },
            {
                MysticArchetype.BoneGolem,
                new ArchetypeSpec
                {
                    displayName = "Bone Golem", tier = 3, maxHp = 235f, atkDmg = 27f, speed = 2.5f,
                    detectRange = 10.5f, atkRange = 2.5f, atkCooldown = 1.9f, goldMin = 105, goldMax = 170,
                    isFlying = false, usesRangedSkill = false, patrolDist = 3.0f, hoverAlt = 0f,
                    skillColor = new Color(0.75f, 0.85f, 1f, 1f), skillBanner = "Bone Crush!", rareDropName = "Ancient Relic",
                    packKind = MonsterPackKind.Bone48, folderName = "03_bone_golem"
                }
            },

            // === Volcanic Monsters Pack (128x128) ===
            {
                MysticArchetype.VolcanicBruteMoss,
                new ArchetypeSpec
                {
                    displayName = "Moss Mask Brute", tier = 2, maxHp = 115f, atkDmg = 17f, speed = 3.4f,
                    detectRange = 10.5f, atkRange = 2.2f, atkCooldown = 1.55f, goldMin = 42, goldMax = 75,
                    isFlying = false, usesRangedSkill = false, patrolDist = 3.8f, hoverAlt = 0f,
                    skillColor = new Color(0.45f, 1f, 0.35f, 1f), skillBanner = "Brute Smash!", rareDropName = "Forest Mask",
                    packKind = MonsterPackKind.Volcanic128, folderName = "03_GreenMaskBrute/Moss_Original", volcanicPrefix = "GreenMaskBrute_Moss_Original"
                }
            },
            {
                MysticArchetype.VolcanicBruteIndigo,
                new ArchetypeSpec
                {
                    displayName = "Abyss Brute", tier = 3, maxHp = 185f, atkDmg = 23f, speed = 3.5f,
                    detectRange = 11f, atkRange = 2.3f, atkCooldown = 1.5f, goldMin = 70, goldMax = 120,
                    isFlying = false, usesRangedSkill = false, patrolDist = 4.0f, hoverAlt = 0f,
                    skillColor = new Color(0.55f, 0.45f, 1f, 1f), skillBanner = "Abyss Slam!", rareDropName = "Abyss Core",
                    packKind = MonsterPackKind.Volcanic128, folderName = "03_GreenMaskBrute/Abyss_Indigo", volcanicPrefix = "GreenMaskBrute_Abyss_Indigo"
                }
            },
            {
                MysticArchetype.VolcanicSkelJade,
                new ArchetypeSpec
                {
                    displayName = "Jade Bone Warrior", tier = 3, maxHp = 135f, atkDmg = 20f, speed = 3.8f,
                    detectRange = 11f, atkRange = 2.2f, atkCooldown = 1.4f, goldMin = 60, goldMax = 105,
                    isFlying = false, usesRangedSkill = false, patrolDist = 4.0f, hoverAlt = 0f,
                    skillColor = new Color(0.35f, 1f, 0.75f, 1f), skillBanner = "Jade Slash!", rareDropName = "Jade Bone",
                    packKind = MonsterPackKind.Volcanic128, folderName = "02_WhiteSkeleton/Cursed_Jade", volcanicPrefix = "WhiteSkeleton_Cursed_Jade"
                }
            },
            {
                MysticArchetype.VolcanicSkelAsh,
                new ArchetypeSpec
                {
                    displayName = "Ashen Skeleton", tier = 2, maxHp = 145f, atkDmg = 21f, speed = 3.9f,
                    detectRange = 11f, atkRange = 2.2f, atkCooldown = 1.4f, goldMin = 62, goldMax = 110,
                    isFlying = false, usesRangedSkill = false, patrolDist = 4.0f, hoverAlt = 0f,
                    skillColor = new Color(0.75f, 0.85f, 1f, 1f), skillBanner = "Ash Cleave!", rareDropName = "Ashen Relic",
                    packKind = MonsterPackKind.Volcanic128, folderName = "02_WhiteSkeleton/Volcanic_Ash", volcanicPrefix = "WhiteSkeleton_Volcanic_Ash"
                }
            },
            {
                MysticArchetype.VolcanicBullCrimson,
                new ArchetypeSpec
                {
                    displayName = "Crimson Skull Bull", tier = 3, maxHp = 175f, atkDmg = 24f, speed = 4.2f,
                    detectRange = 12f, atkRange = 2.4f, atkCooldown = 1.5f, goldMin = 80, goldMax = 140,
                    isFlying = false, usesRangedSkill = false, patrolDist = 4.2f, hoverAlt = 0f,
                    skillColor = new Color(1f, 0.3f, 0.2f, 1f), skillBanner = "Crimson Charge!", rareDropName = "Lava Horn",
                    packKind = MonsterPackKind.Volcanic128, folderName = "01_RedSkullBull/Crimson_Original", volcanicPrefix = "RedSkullBull_Crimson_Original"
                }
            },
            {
                MysticArchetype.VolcanicBullShadow,
                new ArchetypeSpec
                {
                    displayName = "Obsidian Shadow Bull", tier = 3, maxHp = 225f, atkDmg = 27f, speed = 4.3f,
                    detectRange = 12f, atkRange = 2.5f, atkCooldown = 1.45f, goldMin = 95, goldMax = 165,
                    isFlying = false, usesRangedSkill = false, patrolDist = 4.2f, hoverAlt = 0f,
                    skillColor = new Color(0.75f, 0.35f, 1f, 1f), skillBanner = "Shadow Gore!", rareDropName = "Obsidian Horn",
                    packKind = MonsterPackKind.Volcanic128, folderName = "01_RedSkullBull/Obsidian_Shadow", volcanicPrefix = "RedSkullBull_Obsidian_Shadow"
                }
            },
            {
                MysticArchetype.VolcanicBullGold,
                new ArchetypeSpec
                {
                    displayName = "Molten Gold Bull", tier = 3, maxHp = 260f, atkDmg = 29f, speed = 4.4f,
                    detectRange = 12.5f, atkRange = 2.6f, atkCooldown = 1.45f, goldMin = 120, goldMax = 200,
                    isFlying = false, usesRangedSkill = false, patrolDist = 3.8f, hoverAlt = 0f,
                    skillColor = new Color(1f, 0.82f, 0.25f, 1f), skillBanner = "Molten Stampede!", rareDropName = "Molten Crown",
                    packKind = MonsterPackKind.Volcanic128, folderName = "01_RedSkullBull/Molten_Gold", volcanicPrefix = "RedSkullBull_Molten_Gold"
                }
            },
            {
                MysticArchetype.VolcanicDemonInferno,
                new ArchetypeSpec
                {
                    displayName = "Inferno Skull Demon", tier = 3, maxHp = 160f, atkDmg = 23f, speed = 4.0f,
                    detectRange = 12.5f, atkRange = 6.5f, atkCooldown = 1.75f, goldMin = 80, goldMax = 135,
                    isFlying = false, usesRangedSkill = true, patrolDist = 3.6f, hoverAlt = 0f,
                    skillColor = new Color(1f, 0.45f, 0.1f, 1f), skillBanner = "Inferno Orb!", rareDropName = "Magma Heart",
                    packKind = MonsterPackKind.Volcanic128, folderName = "04_PinkSkullDemon/Inferno_Flame", volcanicPrefix = "PinkSkullDemon_Inferno_Flame"
                }
            },
            {
                MysticArchetype.VolcanicDemonTeal,
                new ArchetypeSpec
                {
                    displayName = "Venom Skull Demon", tier = 3, maxHp = 185f, atkDmg = 24f, speed = 4.1f,
                    detectRange = 13f, atkRange = 7.0f, atkCooldown = 1.7f, goldMin = 90, goldMax = 150,
                    isFlying = false, usesRangedSkill = true, patrolDist = 3.6f, hoverAlt = 0f,
                    skillColor = new Color(0.25f, 0.95f, 0.85f, 1f), skillBanner = "Venom Bolt!", rareDropName = "Venom Core",
                    packKind = MonsterPackKind.Volcanic128, folderName = "04_PinkSkullDemon/Venom_Teal", volcanicPrefix = "PinkSkullDemon_Venom_Teal"
                }
            }
        };

        private ArchetypeSpec spec;
        private float attackTimer = 0f;
        private bool isAttacking = false;
        private int patrolDirection = 1;
        private float patrolWaitTimer = 0f;
        private float hoverTimer = 0f;

        public MysticArchetype Archetype => archetype;

        public static MonsterPackKind GetPackKind(MysticArchetype type)
        {
            return Specs.TryGetValue(type, out var s) ? s.packKind : MonsterPackKind.Pixel32;
        }

        public static string GetFolderName(MysticArchetype type)
        {
            return Specs.TryGetValue(type, out var s) ? s.folderName : "04_venom_shroom";
        }

        public static string GetVolcanicPrefix(MysticArchetype type)
        {
            return Specs.TryGetValue(type, out var s) ? s.volcanicPrefix : "";
        }

        public void SetArchetype(MysticArchetype newType)
        {
            archetype = newType;
            ApplyArchetypeConfig();
            ApplyWaveScaling(currentLevel);
        }

        protected override void Awake()
        {
            ApplyArchetypeConfig();
            base.Awake();
            ApplyPhysicsMode();
        }

        private void ApplyArchetypeConfig()
        {
            if (!Specs.TryGetValue(archetype, out spec))
            {
                spec = Specs[MysticArchetype.VenomShroom];
            }

            enemyName = spec.displayName;
            tier = spec.tier;
            baseMaxHealth = spec.maxHp;
            baseAttackDamage = spec.atkDmg;
            moveSpeed = spec.speed;
            detectionRange = spec.detectRange;
            attackRange = spec.atkRange;
            attackCooldown = spec.atkCooldown;
            baseGoldMin = spec.goldMin;
            baseGoldMax = spec.goldMax;

            ApplyPhysicsMode();
        }

        private void ApplyPhysicsMode()
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (rb == null) return;

            if (spec.isFlying)
            {
                rb.gravityScale = 0f;
                rb.linearDamping = 1.2f;
            }
            else
            {
                rb.gravityScale = 3.5f;
                rb.linearDamping = 0f;
            }
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void Update()
        {
            if (IsDead) return;

            hoverTimer += Time.deltaTime;
            if (attackTimer > 0f) attackTimer -= Time.deltaTime;

            if (playerTransform == null)
            {
                FindPlayer();
                if (playerTransform == null) return;
            }

            if (isAttacking) return;

            Transform target = AcquireCombatTarget(spec.detectRange);
            float distToTarget = target != null ? Vector2.Distance(transform.position, target.position) : float.MaxValue;
            if (target != null && distToTarget <= spec.detectRange)
            {
                if (spec.isFlying) HandleFlyingCombat(target, distToTarget);
                else HandleGroundCombat(target, distToTarget);
            }
            else
            {
                if (spec.isFlying) HandleFlyingPatrol();
                else HandleGroundPatrol();
            }
        }

        private void HandleGroundCombat(Transform target, float distToPlayer)
        {
            float dirX = Mathf.Sign(target.position.x - transform.position.x);
            if (anim != null) anim.SetFacing(dirX > 0);

            if (spec.usesRangedSkill)
            {
                if (distToPlayer > attackRange)
                {
                    rb.linearVelocity = new Vector2(dirX * moveSpeed, rb.linearVelocity.y);
                    PlayMoveClip();
                }
                else
                {
                    // Ranged caster/archer keeps a bit of spacing if target gets very close
                    if (distToPlayer < 2.2f)
                    {
                        rb.linearVelocity = new Vector2(-dirX * (moveSpeed * 0.65f), rb.linearVelocity.y);
                        PlayMoveClip();
                    }
                    else
                    {
                        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                        if (anim != null && anim.HasClip("idle")) anim.Play("idle");
                    }

                    if (attackTimer <= 0f)
                    {
                        StartCoroutine(RangedCastRoutine(target, dirX));
                    }
                }
                return;
            }

            if (distToPlayer > attackRange)
            {
                rb.linearVelocity = new Vector2(dirX * moveSpeed, rb.linearVelocity.y);
                PlayMoveClip();
            }
            else
            {
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (attackTimer <= 0f)
                {
                    if (Random.value < 0.35f) StartCoroutine(SkillBurstRoutine(target, dirX));
                    else StartCoroutine(MeleeLungeRoutine(target, dirX));
                }
                else if (anim != null && anim.HasClip("idle"))
                {
                    anim.Play("idle");
                }
            }
        }

        private void HandleFlyingCombat(Transform target, float distToPlayer)
        {
            float dirX = Mathf.Sign(target.position.x - transform.position.x);
            if (anim != null) anim.SetFacing(dirX > 0);

            Vector2 perchPos = new Vector2(
                target.position.x - (dirX * 3.4f),
                target.position.y + spec.hoverAlt + Mathf.Sin(hoverTimer * 3.0f) * 0.35f
            );

            if (Vector2.Distance(transform.position, perchPos) > 0.5f)
            {
                Vector2 moveDir = (perchPos - (Vector2)transform.position).normalized;
                rb.linearVelocity = moveDir * moveSpeed;
                PlayMoveClip();
            }
            else
            {
                rb.linearVelocity = Vector2.zero;
                if (anim != null && anim.HasClip("idle")) anim.Play("idle");
            }

            if (distToPlayer <= attackRange + 2.5f && attackTimer <= 0f)
            {
                StartCoroutine(RangedCastRoutine(target, dirX));
            }
        }

        private IEnumerator MeleeLungeRoutine(Transform target, float dirX)
        {
            isAttacking = true;
            attackTimer = attackCooldown;

            if (anim != null)
            {
                if (anim.HasClip("attack")) anim.Play("attack", true);
                else if (anim.HasClip("attack1")) anim.Play("attack1", true);
            }

            rb.linearVelocity = new Vector2(dirX * (moveSpeed * 1.3f), rb.linearVelocity.y);
            yield return new WaitForSeconds(0.24f);

            if (!IsDead && target != null && Vector2.Distance(transform.position, target.position) <= attackRange + 0.8f)
            {
                DealDamageToTarget(target, currentDamage, new Vector2(dirX * 6.5f, 3.2f));
            }

            yield return new WaitForSeconds(0.32f);
            isAttacking = false;
        }

        private IEnumerator SkillBurstRoutine(Transform target, float dirX)
        {
            isAttacking = true;
            attackTimer = attackCooldown;
            rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);

            if (anim != null)
            {
                if (anim.HasClip("skill")) anim.Play("skill", true);
                else if (anim.HasClip("attack")) anim.Play("attack", true);
            }

            yield return new WaitForSeconds(0.34f);

            if (!IsDead && target != null && Vector2.Distance(transform.position, target.position) <= attackRange + 1.1f)
            {
                if (DealDamageToTarget(target, currentDamage * 1.25f, new Vector2(dirX * 7f, 3.8f)))
                {
                    FloatingTextManager.ShowText(spec.skillBanner, target.position + Vector3.up * 1.3f, spec.skillColor);
                }
            }

            yield return new WaitForSeconds(0.35f);
            isAttacking = false;
        }

        private IEnumerator RangedCastRoutine(Transform target, float dirX)
        {
            isAttacking = true;
            attackTimer = attackCooldown;
            rb.linearVelocity = new Vector2(0f, spec.isFlying ? 0f : rb.linearVelocity.y);

            if (anim != null)
            {
                if (anim.HasClip("skill")) anim.Play("skill", true);
                else if (anim.HasClip("attack")) anim.Play("attack", true);
            }

            yield return new WaitForSeconds(0.28f);

            if (!IsDead && target != null)
            {
                Vector2 aimDir = (target.position + Vector3.up * 0.4f - transform.position).normalized;
                var projObj = new GameObject($"{spec.displayName}_Bolt");
                projObj.transform.position = transform.position + (Vector3)(aimDir * 0.7f);
                var wave = projObj.AddComponent<BatSonicWave>();
                wave.Initialize(aimDir, currentDamage, spec.skillColor, 8.8f, 1.35f);
            }

            yield return new WaitForSeconds(0.35f);
            isAttacking = false;
        }

        private void HandleGroundPatrol()
        {
            if (patrolWaitTimer > 0f)
            {
                patrolWaitTimer -= Time.deltaTime;
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
                if (anim != null && anim.HasClip("idle")) anim.Play("idle");
                return;
            }

            float offset = transform.position.x - initialPosition.x;
            if (Mathf.Abs(offset) >= spec.patrolDist)
            {
                patrolDirection = -Mathf.RoundToInt(Mathf.Sign(offset));
                patrolWaitTimer = Random.Range(0.7f, 1.4f);
                return;
            }

            rb.linearVelocity = new Vector2(patrolDirection * (moveSpeed * 0.6f), rb.linearVelocity.y);
            if (anim != null) anim.SetFacing(patrolDirection > 0);
            PlayMoveClip();
        }

        private void HandleFlyingPatrol()
        {
            float offset = transform.position.x - initialPosition.x;
            if (Mathf.Abs(offset) >= spec.patrolDist)
            {
                patrolDirection = -Mathf.RoundToInt(Mathf.Sign(offset));
            }

            float targetY = initialPosition.y + Mathf.Sin(hoverTimer * 2.8f) * 0.35f;
            float vy = (targetY - transform.position.y) * 2.0f;
            rb.linearVelocity = new Vector2(patrolDirection * (moveSpeed * 0.55f), vy);

            if (anim != null) anim.SetFacing(patrolDirection > 0);
            PlayMoveClip();
        }

        private void PlayMoveClip()
        {
            if (anim == null) return;
            if (anim.HasClip("walk_right")) anim.Play("walk_right");
            else if (anim.HasClip("walk")) anim.Play("walk");
            else if (anim.HasClip("idle")) anim.Play("idle");
        }

        protected override void Die()
        {
            if (IsDead) return;

            if (Random.value <= 0.45f && PlayerStats.Instance != null)
            {
                if (Random.value <= 0.45f)
                {
                    float missing = PlayerStats.Instance.MaxHealth - PlayerStats.Instance.CurrentHealth;
                    if (missing > 5f)
                    {
                        float heal = Mathf.Min(35f, missing);
                        PlayerStats.Instance.Heal(heal);
                    }
                    else
                    {
                        PlayerStats.Instance.AddGold(30);
                        FloatingTextManager.ShowText($"{spec.rareDropName} (+30 G)", transform.position + Vector3.up * 1.4f, spec.skillColor);
                    }
                }
                else
                {
                    int bonus = Random.Range(20, 45);
                    PlayerStats.Instance.AddGold(bonus);
                    FloatingTextManager.ShowText($"{spec.rareDropName} (+{bonus} G)", transform.position + Vector3.up * 1.4f, spec.skillColor);
                }
            }

            if (spec.isFlying && rb != null)
            {
                rb.gravityScale = 2.0f;
            }

            base.Die();
        }

        public override void ResetForNextWave(Vector3 respawnPos, int waveNumber)
        {
            base.ResetForNextWave(respawnPos, waveNumber);
            ApplyPhysicsMode();
            isAttacking = false;
        }
    }
}
