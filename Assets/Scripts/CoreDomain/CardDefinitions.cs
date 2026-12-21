using System;
using System.Collections.Generic;

namespace Aurelia.Core
{
    public enum CardEffectKind
    {
        Damage = 0,
        BlastDamage = 1,
        PierceDamage = 2,
        AllEnemiesDamage = 3,
        ConditionalStunOnHpLoss = 4,
        ApplyStatus = 5,
        Shield = 6,
        Heal = 7,
        Cleanse = 8,
        DetonateDoTs = 9,
        ForcePush = 10,
        ForcePull = 11,
        TurnDamageBuff = 12,
        LifestealDamage = 13,
        AllEnemiesLifestealDamage = 14,
        ShadowFrenzy = 15,
        LifeSiphon = 16
    }

    [Serializable]
    public class CardEffectSpec
    {
        public CardEffectKind Kind;
        public float FloatParam = 1.0f;
        public int IntParam = 0;
        public DomainStatusType StatusType;
        public int Duration = 1;
        public int Stack = 1;
        public bool ApplyToBlastNeighbors;
        public bool ApplyToAllEnemies;
        public bool ApplyToSelf;
        public bool ApplyToAllAllies;
    }

    [Serializable]
    public class CardDefinition
    {
        public string CardId = string.Empty;
        public string CardName = string.Empty;
        public DomainCardType CardType;
        public DomainTargetRange TargetRange;
        public int Cost;
        public int Cooldown;
        public float DamageMultiplier = 1.0f;
        public int FlatDamage;
        public int ArmorPenetration;
        public float ShieldMultiplier;
        public string Description = string.Empty;
        public List<CardEffectSpec> Effects = new List<CardEffectSpec>();
    }

    [Serializable]
    public class HeroDefinition
    {
        public string HeroId = string.Empty;
        public string HeroName = string.Empty;
        public int BaseHP;
        public int BaseATK;
        public int BaseDEF;
        public int APContribution;
        public bool IgnoreFrontlineLock;
        public string PassiveId = string.Empty;
        public string PassiveName = string.Empty;
        public string PassiveDescription = string.Empty;
        public string Backstory = string.Empty;
        public List<string> CardIds = new List<string>();
    }

    [Serializable]
    public class EnemyDefinition
    {
        public string EnemyId = string.Empty;
        public string EnemyName = string.Empty;
        public bool IsBoss;
        public int MaxHealthBars = 1;
        public int BaseHP;
        public int BaseATK;
        public int BaseDEF;
        public bool IgnoreFrontlineLock;
        public int DefaultRow;
        public int DefaultCol;
    }

    public static class GameCatalog
    {
        private static readonly Dictionary<string, HeroDefinition> heroes = new Dictionary<string, HeroDefinition>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, EnemyDefinition> enemies = new Dictionary<string, EnemyDefinition>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, CardDefinition> cards = new Dictionary<string, CardDefinition>(StringComparer.OrdinalIgnoreCase);
        private static bool initialized;

        public static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;
            RegisterCards();
            RegisterHeroes();
            RegisterEnemies();
        }

        public static HeroDefinition GetHero(string heroId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(heroId)) return null;
            return heroes.TryGetValue(heroId, out HeroDefinition def) ? def : null;
        }

        public static EnemyDefinition GetEnemy(string enemyId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(enemyId)) return null;
            return enemies.TryGetValue(enemyId, out EnemyDefinition def) ? def : null;
        }

        public static CardDefinition GetCard(string cardId)
        {
            EnsureInitialized();
            if (string.IsNullOrEmpty(cardId)) return null;
            return cards.TryGetValue(cardId, out CardDefinition def) ? def : null;
        }

        public static IEnumerable<HeroDefinition> GetAllHeroes()
        {
            EnsureInitialized();
            return heroes.Values;
        }

        public static IEnumerable<CardDefinition> GetAllCards()
        {
            EnsureInitialized();
            return cards.Values;
        }

        public static List<string> GetFactionHeroIds(PvpFaction faction)
        {
            EnsureInitialized();
            if (faction == PvpFaction.Shadow)
            {
                return new List<string>
                {
                    "ShadowKragthar",
                    "ShadowAshGuard",
                    "ShadowAshScout",
                    "ShadowAshShaman",
                    "ShadowEclipseLord"
                };
            }
            return new List<string>
            {
                "Paladin",
                "Sniper",
                "Assassin",
                "Mage",
                "MagmaGolem"
            };
        }

        public static List<string> GetFactionDefaultTeam(PvpFaction faction)
        {
            EnsureInitialized();
            if (faction == PvpFaction.Shadow)
            {
                return new List<string>
                {
                    "ShadowKragthar",
                    "ShadowAshGuard",
                    "ShadowAshScout",
                    "ShadowAshShaman"
                };
            }
            return new List<string>
            {
                "Paladin",
                "Assassin",
                "Sniper",
                "Mage"
            };
        }

        public static List<string> GetFactionTacticalCardIds(PvpFaction faction)
        {
            EnsureInitialized();
            if (faction == PvpFaction.Shadow)
            {
                return new List<string>
                {
                    "CARD_SHADOW_CURSE",
                    "CARD_SHADOW_FRENZY",
                    "CARD_SHADOW_PLAGUE",
                    "CARD_SHADOW_SIPHON"
                };
            }
            return new List<string>
            {
                "CARD_TACTICAL_SHIELD",
                "CARD_TACTICAL_ATTACK_UP",
                "CARD_TACTICAL_CLEANSE",
                "CARD_TACTICAL_HEAL"
            };
        }

        public static bool IsHeroValidForFaction(string heroId, PvpFaction faction)
        {
            if (string.IsNullOrWhiteSpace(heroId)) return false;
            List<string> allowed = GetFactionHeroIds(faction);
            for (int i = 0; i < allowed.Count; i++)
            {
                if (string.Equals(allowed[i], heroId.Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static string GetFactionDisplayName(PvpFaction faction)
        {
            return faction == PvpFaction.Shadow ? "PHE BÓNG TỐI" : "PHE ÁNH SÁNG";
        }

        public static string GetFactionPassiveName(PvpFaction faction)
        {
            return faction == PvpFaction.Shadow ? "Lời Nguyền Tro Tàn" : "Thánh Quang Bảo Hộ";
        }

        public static string GetFactionPassiveDescription(PvpFaction faction)
        {
            return faction == PvpFaction.Shadow
                ? "Đánh bằng thẻ lên địch đang dính DoT tăng +12% sát thương và hồi +15 HP (tối đa 1 lần/đơn vị/lượt)."
                : "Đầu lượt, đồng minh % HP thấp nhất nhận +50 Khiên, đồng minh khác +20 Khiên (+15 Khiên nếu đứng trên ô Thánh Quang).";
        }

        private static void RegisterCards()
        {
            // Paladin
            AddCard(new CardDefinition
            {
                CardId = "CARD_PALADIN_BASIC",
                CardName = "Sóng Xung Kích Ánh Sáng",
                CardType = DomainCardType.BasicAttack,
                TargetRange = DomainTargetRange.BlastRow,
                Cost = 1,
                Cooldown = 0,
                DamageMultiplier = 1.0f,
                Description = "Đánh lan hàng ngang (100% ATK tâm, 50% ATK hai ô kề).",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.BlastDamage, FloatParam = 0.5f }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_PALADIN_SKILL",
                CardName = "Tường Ánh Sáng",
                CardType = DomainCardType.Skill,
                TargetRange = DomainTargetRange.AnyAlly,
                Cost = 3,
                Cooldown = 2,
                DamageMultiplier = 0f,
                ShieldMultiplier = 1.5f,
                Description = "Tạo 150% DEF Khiên cho 1 đồng minh và thanh tẩy 1 bất lợi.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Shield, FloatParam = 1.5f },
                    new CardEffectSpec { Kind = CardEffectKind.Cleanse, IntParam = 1 }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_PALADIN_ULT",
                CardName = "Tiên Phong Bất Tử",
                CardType = DomainCardType.Ultimate,
                TargetRange = DomainTargetRange.AllAllies,
                Cost = 5,
                Cooldown = 4,
                DamageMultiplier = 0f,
                Description = "Nhận Khiêu khích + Miễn CC 2 lượt và hồi 10% Max HP cho toàn đội.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Taunt, Duration = 2, Stack = 1, ApplyToSelf = true },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.CCImmunity, Duration = 2, Stack = 1, ApplyToSelf = true },
                    new CardEffectSpec { Kind = CardEffectKind.Heal, FloatParam = 0.1f, ApplyToAllAllies = true }
                }
            });

            // Sniper
            AddCard(new CardDefinition
            {
                CardId = "CARD_SNIPER_BASIC",
                CardName = "Mũi Tên Gió",
                CardType = DomainCardType.BasicAttack,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 2,
                Cooldown = 0,
                DamageMultiplier = 1.0f,
                Description = "Gây 100% ATK sát thương lên 1 mục tiêu.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SNIPER_SKILL",
                CardName = "Mũi Tên Chấn Động",
                CardType = DomainCardType.Skill,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 3,
                Cooldown = 3,
                DamageMultiplier = 0.8f,
                Description = "Gây 80% ATK; nếu xuyên khiên làm mất HP thì gắn Choáng 1 lượt.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.ConditionalStunOnHpLoss, Duration = 1 }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SNIPER_ULT",
                CardName = "Xuyên Tâm Tiễn",
                CardType = DomainCardType.Ultimate,
                TargetRange = DomainTargetRange.PierceColumn,
                Cost = 4,
                Cooldown = 4,
                DamageMultiplier = 1.0f,
                ArmorPenetration = 50,
                Description = "Bắn xuyên dọc cột (+50 Xuyên giáp): 150% ATK hàng trước, 100% ATK hàng sau.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.PierceDamage, FloatParam = 1.5f, IntParam = 100 }
                }
            });

            // Assassin
            AddCard(new CardDefinition
            {
                CardId = "CARD_ASSASSIN_BASIC",
                CardName = "Nhát Chém Chảy Máu",
                CardType = DomainCardType.BasicAttack,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 1,
                Cooldown = 0,
                DamageMultiplier = 1.0f,
                Description = "Gây 100% ATK và gắn 1 tầng Chảy máu (2 lượt).",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Bleed, Duration = 2, Stack = 1 }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_ASSASSIN_SKILL",
                CardName = "Phi Tiêu Độc Dược",
                CardType = DomainCardType.Skill,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 2,
                Cooldown = 2,
                DamageMultiplier = 0.8f,
                Description = "Gây 80% ATK, gắn 2 tầng Độc và Dễ tổn thương (+50%).",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Poison, Duration = 3, Stack = 2 },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Vulnerability, Duration = 2, Stack = 1, FloatParam = 0.5f }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_ASSASSIN_ULT",
                CardName = "Ám Sát Kích Nổ",
                CardType = DomainCardType.Ultimate,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 4,
                Cooldown = 4,
                DamageMultiplier = 1.2f,
                ArmorPenetration = 20,
                Description = "Gây 120% ATK (+20 Xuyên giáp) và kích nổ toàn bộ DoT trên mục tiêu thành True Damage.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage },
                    new CardEffectSpec { Kind = CardEffectKind.DetonateDoTs }
                }
            });

            // Mage
            AddCard(new CardDefinition
            {
                CardId = "CARD_MAGE_BASIC",
                CardName = "Cầu Lửa",
                CardType = DomainCardType.BasicAttack,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 2,
                Cooldown = 0,
                DamageMultiplier = 1.0f,
                Description = "Gây 100% ATK và gắn 1 tầng Thiêu đốt.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Burn, Duration = 2, Stack = 1 }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_MAGE_SKILL",
                CardName = "Sương Mù Hỗn Loạn",
                CardType = DomainCardType.Skill,
                TargetRange = DomainTargetRange.BlastRow,
                Cost = 2,
                Cooldown = 3,
                DamageMultiplier = 0.6f,
                Description = "Nổ lan 60% ATK, gắn Mù (50% trượt) & Câm lặng 2 lượt.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.BlastDamage, FloatParam = 0.5f },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Blind, Duration = 2, Stack = 1, ApplyToBlastNeighbors = true },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Silence, Duration = 2, Stack = 1, ApplyToBlastNeighbors = true }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_MAGE_ULT",
                CardName = "Bão Lửa Thiên Thạch",
                CardType = DomainCardType.Ultimate,
                TargetRange = DomainTargetRange.AllEnemies,
                Cost = 4,
                Cooldown = 4,
                DamageMultiplier = 1.3f,
                Description = "Gây 130% ATK toàn bộ kẻ địch và gắn +2 tầng Thiêu đốt.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.AllEnemiesDamage },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Burn, Duration = 2, Stack = 2, ApplyToAllEnemies = true }
                }
            });

            // Magma Golem
            AddCard(new CardDefinition
            {
                CardId = "CARD_GOLEM_BASIC",
                CardName = "Cú Đấm Địa Chấn",
                CardType = DomainCardType.BasicAttack,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 2,
                Cooldown = 0,
                DamageMultiplier = 1.0f,
                Description = "Gây 100% ATK và đẩy lùi mục tiêu ra Hàng sau nếu ô sau trống.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage },
                    new CardEffectSpec { Kind = CardEffectKind.ForcePush }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_GOLEM_SKILL",
                CardName = "Trói Dung Nham",
                CardType = DomainCardType.Skill,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 2,
                Cooldown = 2,
                DamageMultiplier = 0.7f,
                ShieldMultiplier = 1.2f,
                Description = "Gây 70% ATK, Trói chân 2 lượt và tạo 120% DEF Khiên cho bản thân.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Root, Duration = 2, Stack = 1 },
                    new CardEffectSpec { Kind = CardEffectKind.Shield, FloatParam = 1.2f, ApplyToSelf = true }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_GOLEM_ULT",
                CardName = "Hấp Dẫn Nham Thạch",
                CardType = DomainCardType.Ultimate,
                TargetRange = DomainTargetRange.PierceColumn,
                Cost = 4,
                Cooldown = 4,
                DamageMultiplier = 1.2f,
                Description = "Kéo mục tiêu từ Hàng sau lên Hàng trước rồi kích nổ Blast 120% ATK.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.ForcePull },
                    new CardEffectSpec { Kind = CardEffectKind.BlastDamage, FloatParam = 0.5f }
                }
            });

            // Goblin King Ally (unlocked in Act 3B - Liên Minh Tro Tàn)
            AddCard(new CardDefinition
            {
                CardId = "CARD_GOBLINKING_BASIC",
                CardName = "Chùy Địa Đạo",
                CardType = DomainCardType.BasicAttack,
                TargetRange = DomainTargetRange.BlastRow,
                Cost = 2,
                Cooldown = 0,
                DamageMultiplier = 1.0f,
                Description = "Giáng chùy Blast 100% ATK tâm / 50% ô kề.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.BlastDamage, FloatParam = 0.5f }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_GOBLINKING_SKILL",
                CardName = "Hiệu Triệu Ash-Kin",
                CardType = DomainCardType.Skill,
                TargetRange = DomainTargetRange.AllAllies,
                Cost = 3,
                Cooldown = 3,
                DamageMultiplier = 0f,
                ShieldMultiplier = 1.0f,
                Description = "Tăng +25% Sát thương lượt này và tạo 100% DEF Khiên cho bản thân.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.TurnDamageBuff, FloatParam = 0.25f },
                    new CardEffectSpec { Kind = CardEffectKind.Shield, FloatParam = 1.0f, ApplyToSelf = true }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_GOBLINKING_ULT",
                CardName = "Uy Quyền Địa Tâm",
                CardType = DomainCardType.Ultimate,
                TargetRange = DomainTargetRange.BlastRow,
                Cost = 4,
                Cooldown = 4,
                DamageMultiplier = 1.4f,
                Description = "Đập Blast 140% ATK, gắn Choáng 1 lượt và nhận Miễn CC 2 lượt.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.BlastDamage, FloatParam = 0.5f },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Stun, Duration = 1, Stack = 1 },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.CCImmunity, Duration = 2, Stack = 1, ApplyToSelf = true }
                }
            });

            // Tactical Cards
            AddCard(new CardDefinition
            {
                CardId = "CARD_TACTICAL_SHIELD",
                CardName = "Khiên Chiến Thuật",
                CardType = DomainCardType.Tactical,
                TargetRange = DomainTargetRange.AnyAlly,
                Cost = 2,
                Cooldown = 2,
                Description = "Cấp ngay 120 Khiên cho 1 đồng minh.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Shield, IntParam = 120, FloatParam = 0f }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_TACTICAL_ATTACK_UP",
                CardName = "Cổ Vũ Công Kích",
                CardType = DomainCardType.Tactical,
                TargetRange = DomainTargetRange.AllAllies,
                Cost = 2,
                Cooldown = 2,
                Description = "Tăng +25% sát thương cho toàn đội trong lượt hiện tại.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.TurnDamageBuff, FloatParam = 0.25f }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_TACTICAL_CLEANSE",
                CardName = "Thanh Tẩy",
                CardType = DomainCardType.Tactical,
                TargetRange = DomainTargetRange.AnyAlly,
                Cost = 2,
                Cooldown = 3,
                Description = "Xóa toàn bộ hiệu ứng bất lợi & CC trên 1 đồng minh.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Cleanse, IntParam = -1 }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_TACTICAL_HEAL",
                CardName = "Cứu Thương Khẩn Cấp",
                CardType = DomainCardType.Tactical,
                TargetRange = DomainTargetRange.AnyAlly,
                Cost = 3,
                Cooldown = 3,
                Description = "Hồi ngay 250 HP cho 1 đồng minh.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Heal, IntParam = 250 }
                }
            });

            // ==================== SHADOW FACTION PLAYABLE UNIT CARDS ====================
            // ShadowAshGuard
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_GUARD_BASIC",
                CardName = "Chùy Hắc Thiết",
                CardType = DomainCardType.BasicAttack,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 1,
                Cooldown = 0,
                DamageMultiplier = 1.0f,
                Description = "Gây 100% ATK (Tiền tuyến) và tự nhận 55 Khiên.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage },
                    new CardEffectSpec { Kind = CardEffectKind.Shield, IntParam = 55, FloatParam = 0f, ApplyToSelf = true }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_GUARD_SKILL",
                CardName = "Chiến Khiên Tro Tàn",
                CardType = DomainCardType.Skill,
                TargetRange = DomainTargetRange.Self,
                Cost = 2,
                Cooldown = 2,
                DamageMultiplier = 0f,
                Description = "Tự kích hoạt Khiêu khích 2 lượt và nhận 110 Khiên.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Taunt, Duration = 2, Stack = 1, ApplyToSelf = true },
                    new CardEffectSpec { Kind = CardEffectKind.Shield, IntParam = 110, FloatParam = 0f, ApplyToSelf = true }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_GUARD_ULT",
                CardName = "Xung Kích Phá Trận",
                CardType = DomainCardType.Ultimate,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 4,
                Cooldown = 4,
                DamageMultiplier = 1.3f,
                Description = "Gây 130% ATK, đẩy lùi mục tiêu, gắn Trói chân 1 lượt và nhận 140 Khiên.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage },
                    new CardEffectSpec { Kind = CardEffectKind.ForcePush },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Root, Duration = 1, Stack = 1 },
                    new CardEffectSpec { Kind = CardEffectKind.Shield, IntParam = 140, FloatParam = 0f, ApplyToSelf = true }
                }
            });

            // ShadowAshScout
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_SCOUT_BASIC",
                CardName = "Dao Găm Tro Lạnh",
                CardType = DomainCardType.BasicAttack,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 1,
                Cooldown = 0,
                DamageMultiplier = 1.0f,
                Description = "Đánh đơn 100% ATK (bỏ khóa tiền tuyến) và gắn 1 tầng Chảy máu (2 lượt).",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Bleed, Duration = 2, Stack = 1 }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_SCOUT_SKILL",
                CardName = "Mũi Tên Độc Tro",
                CardType = DomainCardType.Skill,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 2,
                Cooldown = 2,
                DamageMultiplier = 0.9f,
                Description = "Gây 90% ATK, gắn 2 tầng Độc (3 lượt) và Dễ tổn thương (+50%, 2 lượt).",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Poison, Duration = 3, Stack = 2 },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Vulnerability, Duration = 2, Stack = 1, FloatParam = 0.5f }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_SCOUT_ULT",
                CardName = "Đoạt Mệnh Tro Tàn",
                CardType = DomainCardType.Ultimate,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 4,
                Cooldown = 4,
                DamageMultiplier = 1.25f,
                ArmorPenetration = 20,
                Description = "Gây 125% ATK (+20 Xuyên giáp, +20% nếu Đột kích) và kích nổ toàn bộ DoT thành sát thương chuẩn.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage },
                    new CardEffectSpec { Kind = CardEffectKind.DetonateDoTs }
                }
            });

            // ShadowAshShaman
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_SHAMAN_BASIC",
                CardName = "Hắc Hỏa Địa Tâm",
                CardType = DomainCardType.BasicAttack,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 2,
                Cooldown = 0,
                DamageMultiplier = 1.0f,
                Description = "Gây 100% ATK, gắn 1 tầng Thiêu đốt (2 lượt) và tạo ô Dung Nham dưới chân mục tiêu.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.Damage },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Burn, Duration = 2, Stack = 1 }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_SHAMAN_SKILL",
                CardName = "Lời Nguyền Câm Lặng",
                CardType = DomainCardType.Skill,
                TargetRange = DomainTargetRange.BlastRow,
                Cost = 2,
                Cooldown = 2,
                DamageMultiplier = 0.85f,
                Description = "Nổ lan hàng ngang (85% ATK chính, 45% kề) và gắn Câm lặng 1 lượt lên mục tiêu chính.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.BlastDamage, FloatParam = 0.45f / 0.85f },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Silence, Duration = 1, Stack = 1 }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_SHAMAN_ULT",
                CardName = "Bão Tro Tàn Hút Hồn",
                CardType = DomainCardType.Ultimate,
                TargetRange = DomainTargetRange.AllEnemies,
                Cost = 4,
                Cooldown = 4,
                DamageMultiplier = 0.8f,
                Description = "Gây 80% ATK toàn địch, gắn 1 Thiêu đốt (2 lượt) và hồi 25% tổng sát thương gây ra.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.AllEnemiesLifestealDamage, FloatParam = 0.25f },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Burn, Duration = 2, Stack = 1, ApplyToAllEnemies = true }
                }
            });

            // ShadowEclipseLord
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_ECLIPSE_BASIC",
                CardName = "Tia Nhật Thực",
                CardType = DomainCardType.BasicAttack,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 2,
                Cooldown = 0,
                DamageMultiplier = 1.0f,
                Description = "Gây 100% ATK và hút máu bằng 35% sát thương thực gây ra.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.LifestealDamage, FloatParam = 0.35f }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_ECLIPSE_SKILL",
                CardName = "Thương Bóng Đêm",
                CardType = DomainCardType.Skill,
                TargetRange = DomainTargetRange.PierceColumn,
                Cost = 3,
                Cooldown = 3,
                DamageMultiplier = 1.0f,
                Description = "Bắn xuyên dọc cột (120% ATK trước, 85% ATK sau) và gắn Dễ tổn thương (+50%, 2 lượt).",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.PierceDamage, FloatParam = 1.2f, IntParam = 85 },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Vulnerability, Duration = 2, Stack = 1, FloatParam = 0.5f }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_ECLIPSE_ULT",
                CardName = "Nguyền Rủa Nhật Thực",
                CardType = DomainCardType.Ultimate,
                TargetRange = DomainTargetRange.AllEnemies,
                Cost = 4,
                Cooldown = 4,
                DamageMultiplier = 0.85f,
                Description = "Gây 85% ATK toàn bộ địch, gắn 1 Thiêu đốt và 1 Chảy máu (2 lượt).",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.AllEnemiesDamage },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Burn, Duration = 2, Stack = 1, ApplyToAllEnemies = true },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Bleed, Duration = 2, Stack = 1, ApplyToAllEnemies = true }
                }
            });

            // ==================== SHADOW FACTION TACTICAL CARDS ====================
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_CURSE",
                CardName = "Ấn Ký Suy Yếu",
                CardType = DomainCardType.Tactical,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 2,
                Cooldown = 2,
                Description = "Gắn Dễ tổn thương (+50%, 2 lượt) và 1 tầng Độc (2 lượt) lên 1 kẻ địch.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Vulnerability, Duration = 2, Stack = 1, FloatParam = 0.5f },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Poison, Duration = 2, Stack = 1 }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_FRENZY",
                CardName = "Cuồng Nộ Hắc Ám",
                CardType = DomainCardType.Tactical,
                TargetRange = DomainTargetRange.AllAllies,
                Cost = 2,
                Cooldown = 2,
                Description = "+35% ATK toàn đội lượt này; mỗi đồng minh mất 50 HP (giữ tối thiểu 1 HP).",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.ShadowFrenzy, FloatParam = 0.35f, IntParam = 50 }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_PLAGUE",
                CardName = "Dịch Bệnh Tro Tàn",
                CardType = DomainCardType.Tactical,
                TargetRange = DomainTargetRange.BlastRow,
                Cost = 2,
                Cooldown = 3,
                Description = "Gắn 1 Chảy máu và 1 Thiêu đốt (2 lượt) lên 1 kẻ địch và tối đa 2 ô kề cùng hàng.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Bleed, Duration = 2, Stack = 1, ApplyToBlastNeighbors = true },
                    new CardEffectSpec { Kind = CardEffectKind.ApplyStatus, StatusType = DomainStatusType.Burn, Duration = 2, Stack = 1, ApplyToBlastNeighbors = true }
                }
            });
            AddCard(new CardDefinition
            {
                CardId = "CARD_SHADOW_SIPHON",
                CardName = "Hút Huyết Địa Tâm",
                CardType = DomainCardType.Tactical,
                TargetRange = DomainTargetRange.SingleFrontline,
                Cost = 3,
                Cooldown = 3,
                Description = "Gây 75 Sát thương chuẩn lên 1 kẻ địch và hồi 150 HP cho đồng minh % HP thấp nhất.",
                Effects = new List<CardEffectSpec>
                {
                    new CardEffectSpec { Kind = CardEffectKind.LifeSiphon, IntParam = 75, FloatParam = 150f }
                }
            });
        }

        private static void RegisterHeroes()
        {
            AddHero(new HeroDefinition
            {
                HeroId = "Paladin",
                HeroName = "Hiệp Sĩ Ánh Sáng (Paladin)",
                BaseHP = 1350,
                BaseATK = 20,
                BaseDEF = 45,
                APContribution = 5,
                PassiveId = "PASSIVE_PALADIN_MORNING_LIGHT",
                PassiveName = "Ánh Sáng Ban Mai",
                PassiveDescription = "Đầu lượt, nếu HP > 80% Max HP, tạo 20 Khiên cho đồng minh có HP hiện tại thấp nhất.",
                Backstory = "Ser Aurelius là đội trưởng Đội Sunsworn, từng đặt trọn niềm tin vào Giáo Hội Aurelia trước khi phát hiện bí mật đen tối phía sau Lò Thái Dương. Anh giương khiên trấn giữ tiền tuyến để bảo vệ đồng đội khỏi trở thành vật tế cho ngọn lửa giả tạo.",
                CardIds = new List<string> { "CARD_PALADIN_BASIC", "CARD_PALADIN_SKILL", "CARD_PALADIN_ULT" }
            });
            AddHero(new HeroDefinition
            {
                HeroId = "Sniper",
                HeroName = "Xạ Thủ Tinh Anh (Sniper)",
                BaseHP = 700,
                BaseATK = 140,
                BaseDEF = 10,
                APContribution = 1,
                PassiveId = "PASSIVE_SNIPER_LIGHT_STEP",
                PassiveName = "Bước Chân Khinh Linh",
                PassiveDescription = "Lần Di chuyển chiến thuật hoặc Rút lui đầu tiên mỗi lượt tốn 0 AP.",
                Backstory = "Lyra trưởng thành nơi biên ải Tro Tàn và gia nhập Sunsworn nhằm bảo vệ người em trai vừa nhận lệnh Khắc Ấn của Giáo Hội. Ống ngắm sắc bén giúp cô bắn xuyên mọi phòng tuyến và vạch trần sự thật ẩn sau những mật lệnh xâm lược.",
                CardIds = new List<string> { "CARD_SNIPER_BASIC", "CARD_SNIPER_SKILL", "CARD_SNIPER_ULT" }
            });
            AddHero(new HeroDefinition
            {
                HeroId = "Assassin",
                HeroName = "Sát Thủ Bóng Đêm (Shadow Assassin)",
                BaseHP = 1000,
                BaseATK = 110,
                BaseDEF = 20,
                APContribution = 3,
                PassiveId = "PASSIVE_ASSASSIN_TOXIC_BLADE",
                PassiveName = "Lưỡi Dao Tẩm Độc",
                PassiveDescription = "Gây +20% sát thương lên mục tiêu đang dính DoT; khi Đột kích sân địch nhận +30 Xuyên giáp.",
                Backstory = "Vesper từng là đặc vụ thu thập mật thư cho Thánh Đường trước khi rời bỏ tổ chức vì những vụ thanh trừng nhân chứng dưới lòng đất. Hắn thông thạo chiến thuật đột kích hậu phương và kết liễu mục tiêu bằng lưỡi dao tẩm độc.",
                CardIds = new List<string> { "CARD_ASSASSIN_BASIC", "CARD_ASSASSIN_SKILL", "CARD_ASSASSIN_ULT" }
            });
            AddHero(new HeroDefinition
            {
                HeroId = "Mage",
                HeroName = "Phù Thủy Tinh Tú (Celestial Mage)",
                BaseHP = 800,
                BaseATK = 95,
                BaseDEF = 10,
                APContribution = 2,
                PassiveId = "PASSIVE_MAGE_ETERNAL_FLAME",
                PassiveName = "Ngọn Lửa Vĩnh Hằng",
                PassiveDescription = "Đòn đánh Thiêu đốt tự động lan +1 tầng Burn sang 1 kẻ địch ở ô kề bên.",
                Backstory = "Ignis Vael là học giả trận pháp nghiên cứu mạch nhiệt Địa Tâm tại Aurelia, người đầu tiên giải mã hoa văn hút sinh khí khắc trên ấn chú Sunsworn. Ngọn lửa tinh tú của ông vừa thiêu rụi kẻ cản đường, vừa mở lối trả hơi ấm tự nhiên về lòng đất.",
                CardIds = new List<string> { "CARD_MAGE_BASIC", "CARD_MAGE_SKILL", "CARD_MAGE_ULT" }
            });
            AddHero(new HeroDefinition
            {
                HeroId = "MagmaGolem",
                HeroName = "Người Đá Nham Thạch (Magma Golem)",
                BaseHP = 1450,
                BaseATK = 35,
                BaseDEF = 55,
                APContribution = 4,
                PassiveId = "PASSIVE_GOLEM_LAVA_CRUST",
                PassiveName = "Vỏ Đá Dung Nham",
                PassiveDescription = "Khi dùng chiêu Đẩy/Kéo hoặc chịu đòn trực tiếp, tự tích +15 Khiên và phản 15% DEF sát thương chuẩn.",
                Backstory = "Kael-04 mang trong lõi đá linh hồn bị phong ấn của Kael — Đội trưởng Sunsworn khóa thứ I bị Solarius ném vào Lò Thái Dương trong Đêm Nhật Thực 10 năm trước. Bước vào địa đạo cổ đại, ký ức của người chiến binh ấy thức tỉnh để đòi lại công lý.",
                CardIds = new List<string> { "CARD_GOLEM_BASIC", "CARD_GOLEM_SKILL", "CARD_GOLEM_ULT" }
            });
            AddHero(new HeroDefinition
            {
                HeroId = "GoblinKingAlly",
                HeroName = "Vua Krag'thar (Liên Minh Ash-Kin)",
                BaseHP = 1600,
                BaseATK = 85,
                BaseDEF = 45,
                APContribution = 4,
                PassiveId = "PASSIVE_GOBLIN_ROYAL_VOW",
                PassiveName = "Lời Thề Tro Tàn",
                PassiveDescription = "Khi Đột kích hoặc đứng Tiền tuyến, nhận +25 DEF và hồi 40 HP đầu lượt.",
                Backstory = "Vị vua kiêu hãnh của tộc Ash-Kin, người suốt một thập kỷ qua đã giữ Mảnh Lõi Lửa cuối cùng trước những đường ống hút sinh khí của Giáo Hội. Khi nhận ra Đội Sunsworn cũng là nạn nhân của Solarius, ông lập lời thề liên minh đòi lại bình minh cho cả hai tộc.",
                CardIds = new List<string> { "CARD_GOBLINKING_BASIC", "CARD_GOBLINKING_SKILL", "CARD_GOBLINKING_ULT" }
            });

            // ==================== SHADOW FACTION PLAYABLE HEROES (PVP) ====================
            AddHero(new HeroDefinition
            {
                HeroId = "ShadowKragthar",
                HeroName = "Vua Krag'thar (Bạo Chúa Tro Tàn)",
                BaseHP = 1200,
                BaseATK = 75,
                BaseDEF = 35,
                APContribution = 3,
                PassiveId = "PASSIVE_GOBLIN_ROYAL_VOW",
                PassiveName = "Lời Thề Tro Tàn",
                PassiveDescription = "Đầu lượt khi đứng Tiền tuyến hoặc đang Đột kích, hồi 40 HP.",
                Backstory = "Bạo Chúa Địa Tâm chỉ huy đội quân Bóng Tối Ash-Kin trong đấu trường bất đối xứng, nghiền nát tuyến đầu bằng Chùy Địa Đạo và Uy Quyền Địa Tâm.",
                CardIds = new List<string> { "CARD_GOBLINKING_BASIC", "CARD_GOBLINKING_SKILL", "CARD_GOBLINKING_ULT" }
            });
            AddHero(new HeroDefinition
            {
                HeroId = "ShadowAshGuard",
                HeroName = "Vệ Binh Hắc Thiết",
                BaseHP = 1250,
                BaseATK = 35,
                BaseDEF = 48,
                APContribution = 4,
                PassiveId = "PASSIVE_SHADOW_IRON_BULWARK",
                PassiveName = "Giáp Tro Bất Hoại",
                PassiveDescription = "Tấm khiên kiên cố nhất của Phe Bóng Tối, giữ chân địch bằng Khiêu khích, Đẩy lùi và Trói chân.",
                Backstory = "Hộ vệ tiên phong rèn giáp từ quặng hắc thiết dưới đáy hầm lửa, luôn đứng chắn trước mũi tên Ánh Sáng để bảo vệ các pháp sư hắc ám.",
                CardIds = new List<string> { "CARD_SHADOW_GUARD_BASIC", "CARD_SHADOW_GUARD_SKILL", "CARD_SHADOW_GUARD_ULT" }
            });
            AddHero(new HeroDefinition
            {
                HeroId = "ShadowAshScout",
                HeroName = "Sát Thủ Đột Kích Ash-Kin",
                BaseHP = 820,
                BaseATK = 105,
                BaseDEF = 15,
                APContribution = 2,
                IgnoreFrontlineLock = true,
                PassiveId = "PASSIVE_SHADOW_AMBUSH",
                PassiveName = "Bóng Ma Phá Tuyến",
                PassiveDescription = "Bỏ qua Khóa tiền tuyến (vẫn tôn trọng Khiêu khích) và kích nổ DoT cực mạnh khi Đột kích.",
                Backstory = "Bậc thầy tập kích bóng đêm của tộc Ash-Kin, chuyên lẻn qua tuyến phòng thủ để tẩm độc và kết liễu xạ thủ hậu phương.",
                CardIds = new List<string> { "CARD_SHADOW_SCOUT_BASIC", "CARD_SHADOW_SCOUT_SKILL", "CARD_SHADOW_SCOUT_ULT" }
            });
            AddHero(new HeroDefinition
            {
                HeroId = "ShadowAshShaman",
                HeroName = "Thầy Cúng Hắc Hỏa",
                BaseHP = 820,
                BaseATK = 95,
                BaseDEF = 12,
                APContribution = 2,
                PassiveId = "PASSIVE_SHADOW_EMBER_CURSE",
                PassiveName = "Nghi Thức Hắc Hỏa",
                PassiveDescription = "Thao túng Dung Nham, Câm lặng kẻ địch và hút sinh lực từ biển lửa Tro Tàn.",
                Backstory = "Tư tế giữ ngọn lửa đen của lòng đất, triệu gọi bão tro tàn thiêu rụi toàn bộ đội hình Ánh Sáng.",
                CardIds = new List<string> { "CARD_SHADOW_SHAMAN_BASIC", "CARD_SHADOW_SHAMAN_SKILL", "CARD_SHADOW_SHAMAN_ULT" }
            });
            AddHero(new HeroDefinition
            {
                HeroId = "ShadowEclipseLord",
                HeroName = "Hiện Thân Nhật Thực",
                BaseHP = 920,
                BaseATK = 95,
                BaseDEF = 16,
                APContribution = 3,
                PassiveId = "PASSIVE_SHADOW_ECLIPSE_DRAIN",
                PassiveName = "Hút Hồn Nhật Thực",
                PassiveDescription = "Chuyên xuyên cột, hút máu bền bỉ và phủ Thiêu đốt cùng Chảy máu khắp chiến trường.",
                Backstory = "Thực thể sinh ra từ Đêm Nhật Thực mười năm trước, hấp thụ sinh lực chiến binh để gieo rắc bóng tối vĩnh hằng.",
                CardIds = new List<string> { "CARD_SHADOW_ECLIPSE_BASIC", "CARD_SHADOW_ECLIPSE_SKILL", "CARD_SHADOW_ECLIPSE_ULT" }
            });
        }

        private static void RegisterEnemies()
        {
            AddEnemy(new EnemyDefinition
            {
                EnemyId = "ENEMY_GOBLIN",
                EnemyName = "Trinh Sát Ash-Kin",
                IsBoss = false,
                MaxHealthBars = 1,
                BaseHP = 150,
                BaseATK = 40,
                BaseDEF = 10,
                IgnoreFrontlineLock = true,
                DefaultRow = 0,
                DefaultCol = 0
            });
            AddEnemy(new EnemyDefinition
            {
                EnemyId = "ENEMY_GOBLIN_GUARD",
                EnemyName = "Vệ Binh Khiên Ash-Kin",
                IsBoss = false,
                MaxHealthBars = 1,
                BaseHP = 260,
                BaseATK = 32,
                BaseDEF = 35,
                IgnoreFrontlineLock = false,
                DefaultRow = 0,
                DefaultCol = 1
            });
            AddEnemy(new EnemyDefinition
            {
                EnemyId = "ENEMY_GOBLIN_SHAMAN",
                EnemyName = "Thầy Cúng Tro Tàn",
                IsBoss = false,
                MaxHealthBars = 1,
                BaseHP = 190,
                BaseATK = 52,
                BaseDEF = 12,
                IgnoreFrontlineLock = false,
                DefaultRow = 1,
                DefaultCol = 0
            });
            AddEnemy(new EnemyDefinition
            {
                EnemyId = "BOSS_GOBLIN_KING",
                EnemyName = "Vua Krag'thar (Boss)",
                IsBoss = true,
                MaxHealthBars = 2,
                BaseHP = 800,
                BaseATK = 90,
                BaseDEF = 30,
                IgnoreFrontlineLock = false,
                DefaultRow = 1,
                DefaultCol = 1
            });
            AddEnemy(new EnemyDefinition
            {
                EnemyId = "ENEMY_SUN_KNIGHT",
                EnemyName = "Hiệp Sĩ Thánh Quang",
                IsBoss = false,
                MaxHealthBars = 1,
                BaseHP = 340,
                BaseATK = 55,
                BaseDEF = 45,
                IgnoreFrontlineLock = false,
                DefaultRow = 0,
                DefaultCol = 0
            });
            AddEnemy(new EnemyDefinition
            {
                EnemyId = "BOSS_HUNGRY_SUN",
                EnemyName = "Hiện Thân Mặt Trời Đói Khát",
                IsBoss = true,
                MaxHealthBars = 2,
                BaseHP = 950,
                BaseATK = 100,
                BaseDEF = 35,
                IgnoreFrontlineLock = false,
                DefaultRow = 1,
                DefaultCol = 1
            });
            AddEnemy(new EnemyDefinition
            {
                EnemyId = "BOSS_SOLARIUS",
                EnemyName = "Tổng Giám Mục Solarius",
                IsBoss = true,
                MaxHealthBars = 2,
                BaseHP = 950,
                BaseATK = 98,
                BaseDEF = 40,
                IgnoreFrontlineLock = false,
                DefaultRow = 1,
                DefaultCol = 1
            });
        }

        private static void AddCard(CardDefinition def) => cards[def.CardId] = def;
        private static void AddHero(HeroDefinition def) => heroes[def.HeroId] = def;
        private static void AddEnemy(EnemyDefinition def) => enemies[def.EnemyId] = def;
    }

    public static class CardDefinitions
    {
        public static (string DisplayName, string DisplayDescription, string StanceTag) GetDynamicCardDisplay(
            string cardId,
            UnitState caster,
            BattleRulesConfig rules)
        {
            CardDefinition baseCard = GameCatalog.GetCard(cardId);
            if (baseCard == null)
            {
                return (cardId ?? string.Empty, string.Empty, string.Empty);
            }

            if (caster == null || rules == null || !rules.EnableStanceAndReactions)
            {
                return (baseCard.CardName, baseCard.Description, string.Empty);
            }

            if (string.Equals(baseCard.CardId, "CARD_PALADIN_BASIC", StringComparison.OrdinalIgnoreCase))
            {
                if (caster.Row == 1)
                {
                    return (
                        "Cổ Vũ Chiến Tuyến",
                        "Đánh lan hàng ngang (70% ATK tâm, 35% ATK hai ô kề) và hồi ngay +1 AP cho đội.",
                        "[HẬU PHƯƠNG: +1 AP]");
                }

                return (
                    baseCard.CardName,
                    "Đánh lan hàng ngang (100% ATK tâm, 50% ATK hai ô kề) và nhận thêm +20 Khiên cho bản thân.",
                    "[TIỀN TUYẾN: +20 KHIÊN]");
            }

            if (string.Equals(baseCard.CardId, "CARD_ASSASSIN_SKILL", StringComparison.OrdinalIgnoreCase))
            {
                if (caster.IsInvading)
                {
                    return (
                        "Ám Sát Tầm Gần",
                        "Đột kích gây thêm +35% sát thương, gắn 3 tầng Độc và Dễ tổn thương (+50%).",
                        "[ĐỘT KÍCH: +35% DMG, +1 ĐỘC]");
                }

                return (baseCard.CardName, baseCard.Description, "[TIÊU CHUẨN]");
            }

            if (string.Equals(baseCard.CardId, "CARD_SNIPER_BASIC", StringComparison.OrdinalIgnoreCase))
            {
                if (caster.Row == 1)
                {
                    return (
                        "Mũi Tên Gió — Tầm Bắn Chuẩn",
                        "Gây 100% ATK (+20% sát thương tầm xa) lên 1 mục tiêu.",
                        "[HẬU PHƯƠNG: +20% DMG]");
                }

                return (
                    "Mũi Tên Gió — Bắn Phòng Thủ",
                    "Gây 100% ATK lên 1 mục tiêu và tự nhận +15 Khiên phòng thủ.",
                    "[TIỀN TUYẾN: +15 KHIÊN]");
            }

            if (string.Equals(baseCard.CardId, "CARD_MAGE_BASIC", StringComparison.OrdinalIgnoreCase))
            {
                if (caster.IsInvading)
                {
                    return (
                        "Bùng Cháy Cận Chiến",
                        "Gây 100% ATK, gắn 1 tầng Thiêu đốt và lan ô Dung Nham (2 lượt) sang các ô kề cùng hàng.",
                        "[ĐỘT KÍCH: LAN DUNG NHAM]");
                }

                string desc = rules.EnableInteractiveBoard
                    ? "Gây 100% ATK, gắn 1 tầng Thiêu đốt và tạo ô Dung Nham (2 lượt) tại ô mục tiêu."
                    : baseCard.Description;
                string tag = rules.EnableInteractiveBoard ? "[HẬU PHƯƠNG: DUNG NHAM]" : string.Empty;
                return (baseCard.CardName, desc, tag);
            }

            if (string.Equals(baseCard.CardId, "CARD_GOLEM_BASIC", StringComparison.OrdinalIgnoreCase))
            {
                if (caster.IsInvading)
                {
                    return (
                        "Cú Đấm Địa Chấn — Phá Trận",
                        "Gây 100% ATK, đẩy lùi mục tiêu và tăng +30 sát thương chuẩn cho đòn đẩy va chạm.",
                        "[ĐỘT KÍCH: +30 VA CHẠM]");
                }

                string desc = rules.EnableInteractiveBoard
                    ? "Gây 100% ATK và đẩy lùi mục tiêu; va tường hoặc đơn vị gây 60 sát thương chuẩn."
                    : baseCard.Description;
                string tag = rules.EnableInteractiveBoard ? "[VA CHẠM: 60 DMG]" : string.Empty;
                return (baseCard.CardName, desc, tag);
            }

            return (baseCard.CardName, baseCard.Description, string.Empty);
        }
    }
}
