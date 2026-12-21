using System;
using System.Collections.Generic;

namespace Aurelia.Core
{
    public class CardEffectContext
    {
        public BattleEngine Engine;
        public UnitState Caster;
        public UnitState PrimaryTarget;
        public CardDefinition Card;
        public CardEffectSpec Spec;
        public float TurnDamageBuff;
        public bool PrimaryTargetLostHp;
        public bool IsFirstStrikeRelicActive;
        public bool DealtDamageToEnemy;
        public bool ShadowPassiveDotHitTriggered;
    }

    public interface ICardEffect
    {
        void Execute(CardEffectContext ctx);
    }

    public static class CardEffectRegistry
    {
        private static readonly Dictionary<CardEffectKind, ICardEffect> handlers = new Dictionary<CardEffectKind, ICardEffect>
        {
            { CardEffectKind.Damage, new SingleDamageEffect() },
            { CardEffectKind.BlastDamage, new BlastDamageEffect() },
            { CardEffectKind.PierceDamage, new PierceDamageEffect() },
            { CardEffectKind.AllEnemiesDamage, new AllEnemiesDamageEffect() },
            { CardEffectKind.ConditionalStunOnHpLoss, new ConditionalStunOnHpLossEffect() },
            { CardEffectKind.ApplyStatus, new ApplyStatusCardEffect() },
            { CardEffectKind.Shield, new ShieldCardEffect() },
            { CardEffectKind.Heal, new HealCardEffect() },
            { CardEffectKind.Cleanse, new CleanseCardEffect() },
            { CardEffectKind.DetonateDoTs, new DetonateDoTEffect() },
            { CardEffectKind.ForcePush, new ForcePushCardEffect() },
            { CardEffectKind.ForcePull, new ForcePullCardEffect() },
            { CardEffectKind.TurnDamageBuff, new TurnDamageBuffEffect() },
            { CardEffectKind.LifestealDamage, new LifestealDamageEffect() },
            { CardEffectKind.AllEnemiesLifestealDamage, new AllEnemiesLifestealDamageEffect() },
            { CardEffectKind.ShadowFrenzy, new ShadowFrenzyEffect() },
            { CardEffectKind.LifeSiphon, new LifeSiphonEffect() }
        };

        public static void ExecuteEffect(CardEffectContext ctx)
        {
            if (ctx == null || ctx.Spec == null) return;
            if (handlers.TryGetValue(ctx.Spec.Kind, out ICardEffect handler))
            {
                handler.Execute(ctx);
            }
        }
    }

    internal static class CardDamageMath
    {
        public static bool IsSniperAttackCard(CardDefinition card)
        {
            if (card == null || string.IsNullOrEmpty(card.CardId)) return false;
            return string.Equals(card.CardId, "CARD_SNIPER_BASIC", StringComparison.OrdinalIgnoreCase)
                || string.Equals(card.CardId, "CARD_SNIPER_SKILL", StringComparison.OrdinalIgnoreCase)
                || string.Equals(card.CardId, "CARD_SNIPER_ULT", StringComparison.OrdinalIgnoreCase);
        }

        public static bool ShouldTriggerNailReaction(CardEffectContext ctx, UnitState target)
        {
            return ctx != null
                && ctx.Engine != null
                && ctx.Engine.Rules != null
                && ctx.Engine.Rules.EnableStanceAndReactions
                && IsSniperAttackCard(ctx.Card)
                && target != null
                && !target.IsDead
                && ctx.Engine.Grid.IsUnitRooted(target);
        }

        public static int ComputeRawDamage(CardEffectContext ctx, float overrideMultiplier = -1f, UnitState targetOverride = null)
        {
            UnitState evalTarget = targetOverride ?? ctx.PrimaryTarget;
            float dmgMult = overrideMultiplier >= 0f ? overrideMultiplier : ctx.Card.DamageMultiplier;
            bool stanceEnabled = ctx.Engine != null && ctx.Engine.Rules != null && ctx.Engine.Rules.EnableStanceAndReactions;

            // Paladin Backline Stance ("Cổ Vũ Chiến Tuyến"): 70% normal damage (+1 AP granted after effect execution)
            if (stanceEnabled &&
                string.Equals(ctx.Card.CardId, "CARD_PALADIN_BASIC", StringComparison.OrdinalIgnoreCase) &&
                ctx.Caster.Row == 1)
            {
                dmgMult *= 0.70f;
            }

            float basePart = ctx.Card.FlatDamage + (ctx.Caster.CurrentATK * dmgMult);
            float bonusBuff = ctx.TurnDamageBuff;

            // Cross-Grid Invasion Flank bonus: +25% damage when attacking from enemy board
            if (ctx.Caster.IsInvading)
            {
                bonusBuff += 0.25f;
            }

            // Assassin Passive: +20% damage vs units suffering from any DoT
            if (ctx.Caster.PassiveId == "PASSIVE_ASSASSIN_TOXIC_BLADE" &&
                evalTarget != null &&
                evalTarget.Statuses.HasAnyDoT())
            {
                bonusBuff += 0.20f;
            }

            // Shadow Faction Passive (Lời Nguyền Tro Tàn): +12% damage vs DoT-afflicted enemies (tối đa 1 lần/đơn vị/lượt)
            if (ctx.Engine != null &&
                ctx.Card != null &&
                ctx.Card.CardType != DomainCardType.Tactical &&
                ctx.Engine.CanTriggerShadowFactionPassive(ctx.Caster) &&
                evalTarget != null &&
                evalTarget.OwnerSide != ctx.Caster.OwnerSide &&
                evalTarget.Statuses.HasAnyDoT())
            {
                bonusBuff += 0.12f;
            }

            // ShadowAshScout Ult bonus: +20% extra damage when invading enemy board
            if (ctx.Card != null &&
                string.Equals(ctx.Card.CardId, "CARD_SHADOW_SCOUT_ULT", StringComparison.OrdinalIgnoreCase) &&
                ctx.Caster.IsInvading)
            {
                bonusBuff += 0.20f;
            }

            // Stance Morphing damage bonuses
            if (stanceEnabled)
            {
                if (string.Equals(ctx.Card.CardId, "CARD_ASSASSIN_SKILL", StringComparison.OrdinalIgnoreCase) && ctx.Caster.IsInvading)
                {
                    bonusBuff += 0.35f;
                }
                else if (string.Equals(ctx.Card.CardId, "CARD_SNIPER_BASIC", StringComparison.OrdinalIgnoreCase) && ctx.Caster.Row == 1)
                {
                    bonusBuff += 0.20f;
                }
            }

            // Relic #11: Kiếm Tiên Phong (+30% sát thương đòn đầu lượt phe ta)
            if (ctx.IsFirstStrikeRelicActive)
            {
                bonusBuff += 0.30f;
            }

            // Elemental Reaction #2: DONG DINH (Root + Sniper attack -> +35% damage, or +60% with RELIC_PINPOINT_EXECUTION)
            if (ShouldTriggerNailReaction(ctx, evalTarget))
            {
                bool hasPinpoint = ctx.Caster.OwnerSide == TeamSide.Player
                    && ctx.Engine.HasRelic(TowerAndRelicCatalog.RelicPinpointExecution);
                bonusBuff += hasPinpoint ? 0.60f : 0.35f;
            }

            float totalMult = Math.Max(0f, 1f + bonusBuff);
            return (int)Math.Round(basePart * totalMult, MidpointRounding.AwayFromZero);
        }

        public static int ComputeArmorPenetration(CardEffectContext ctx, UnitState targetOverride = null)
        {
            UnitState evalTarget = targetOverride ?? ctx.PrimaryTarget;
            int pen = ctx.Card.ArmorPenetration;
            if (ctx.Caster.IsInvading && ctx.Caster.PassiveId == "PASSIVE_ASSASSIN_TOXIC_BLADE")
            {
                pen += 30;
            }
            if (ShouldTriggerNailReaction(ctx, evalTarget))
            {
                bool hasPinpoint = ctx.Caster.OwnerSide == TeamSide.Player
                    && ctx.Engine.HasRelic(TowerAndRelicCatalog.RelicPinpointExecution);
                float ignoreRatio = hasPinpoint ? 0.80f : 0.50f;
                pen += (int)Math.Round(evalTarget.CurrentDEF * ignoreRatio, MidpointRounding.AwayFromZero);
            }
            return pen;
        }
    }

    public class SingleDamageEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            if (ctx.PrimaryTarget == null || ctx.PrimaryTarget.IsDead) return;
            int hpBefore = ctx.PrimaryTarget.CurrentHP;
            if (CardDamageMath.ShouldTriggerNailReaction(ctx, ctx.PrimaryTarget))
            {
                ctx.Engine.EmitEvent(CombatEventKind.ElementalReaction, ctx.Caster.UnitId, ctx.PrimaryTarget.UnitId,
                    ctx.PrimaryTarget.BoardSide, ctx.PrimaryTarget.Row, ctx.PrimaryTarget.Col, 0, "DONG DINH! XUYEN GIAP");
                if (ctx.Caster.OwnerSide == TeamSide.Player && ctx.Engine.HasRelic(TowerAndRelicCatalog.RelicPinpointExecution))
                {
                    ctx.Engine.EmitRelicTriggered(TowerAndRelicCatalog.RelicPinpointExecution, ctx.PrimaryTarget);
                }
            }
            int raw = CardDamageMath.ComputeRawDamage(ctx, -1f, ctx.PrimaryTarget);
            int pen = CardDamageMath.ComputeArmorPenetration(ctx, ctx.PrimaryTarget);
            if (ctx.PrimaryTarget.OwnerSide != ctx.Caster.OwnerSide && ctx.PrimaryTarget.Statuses.HasAnyDoT())
            {
                ctx.ShadowPassiveDotHitTriggered = true;
            }
            ctx.Engine.ApplyDamage(ctx.Caster, ctx.PrimaryTarget, raw, false, 1.0f, pen);
            if (ctx.PrimaryTarget.OwnerSide != ctx.Caster.OwnerSide) ctx.DealtDamageToEnemy = true;
            ctx.PrimaryTargetLostHp = ctx.PrimaryTarget.CurrentHP < hpBefore;
        }
    }

    public class ConditionalStunOnHpLossEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            if (ctx.PrimaryTarget == null || ctx.PrimaryTarget.IsDead) return;
            int hpBefore = ctx.PrimaryTarget.CurrentHP;
            if (CardDamageMath.ShouldTriggerNailReaction(ctx, ctx.PrimaryTarget))
            {
                ctx.Engine.EmitEvent(CombatEventKind.ElementalReaction, ctx.Caster.UnitId, ctx.PrimaryTarget.UnitId,
                    ctx.PrimaryTarget.BoardSide, ctx.PrimaryTarget.Row, ctx.PrimaryTarget.Col, 0, "DONG DINH! XUYEN GIAP");
                if (ctx.Caster.OwnerSide == TeamSide.Player && ctx.Engine.HasRelic(TowerAndRelicCatalog.RelicPinpointExecution))
                {
                    ctx.Engine.EmitRelicTriggered(TowerAndRelicCatalog.RelicPinpointExecution, ctx.PrimaryTarget);
                }
            }
            int raw = CardDamageMath.ComputeRawDamage(ctx, -1f, ctx.PrimaryTarget);
            int pen = CardDamageMath.ComputeArmorPenetration(ctx, ctx.PrimaryTarget);
            if (ctx.PrimaryTarget.OwnerSide != ctx.Caster.OwnerSide && ctx.PrimaryTarget.Statuses.HasAnyDoT())
            {
                ctx.ShadowPassiveDotHitTriggered = true;
            }
            ctx.Engine.ApplyDamage(ctx.Caster, ctx.PrimaryTarget, raw, false, 1.0f, pen);
            if (ctx.PrimaryTarget.OwnerSide != ctx.Caster.OwnerSide) ctx.DealtDamageToEnemy = true;
            if (!ctx.PrimaryTarget.IsDead && ctx.PrimaryTarget.CurrentHP < hpBefore)
            {
                ctx.Engine.ApplyStatus(ctx.Caster, ctx.PrimaryTarget, DomainStatusType.Stun, ctx.Spec.Duration, 1, 0f);
            }
        }
    }

    public class BlastDamageEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            if (ctx.PrimaryTarget == null || ctx.PrimaryTarget.IsDead) return;
            float secondaryRatio = ctx.Spec.FloatParam > 0f ? ctx.Spec.FloatParam : 0.5f;
            int pen = CardDamageMath.ComputeArmorPenetration(ctx);

            List<UnitState> targets = ctx.Engine.Grid.GetBlastTargets(ctx.PrimaryTarget.BoardSide, ctx.PrimaryTarget.Row, ctx.PrimaryTarget.Col);
            for (int i = 0; i < targets.Count; i++)
            {
                UnitState t = targets[i];
                if (t == null || t.IsDead || t == ctx.Caster) continue;
                bool isCenter = t.Col == ctx.PrimaryTarget.Col;
                int rawForTarget = CardDamageMath.ComputeRawDamage(ctx, -1f, t);
                int hitDmg = isCenter ? rawForTarget : (int)Math.Round(rawForTarget * secondaryRatio, MidpointRounding.AwayFromZero);
                if (t.OwnerSide != ctx.Caster.OwnerSide && t.Statuses.HasAnyDoT())
                {
                    ctx.ShadowPassiveDotHitTriggered = true;
                }
                ctx.Engine.ApplyDamage(ctx.Caster, t, hitDmg, false, 1.0f, pen);
                if (t.OwnerSide != ctx.Caster.OwnerSide) ctx.DealtDamageToEnemy = true;
            }
        }
    }

    public class PierceDamageEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            if (ctx.PrimaryTarget == null) return;
            float frontRatio = ctx.Spec.FloatParam > 0f ? ctx.Spec.FloatParam : 1.0f;
            float backRatio = ctx.Spec.IntParam > 0 ? ctx.Spec.IntParam / 100f : 0.5f;

            List<UnitState> targets = ctx.Engine.Grid.GetPierceTargets(ctx.PrimaryTarget.BoardSide, ctx.PrimaryTarget.Col);
            for (int i = 0; i < targets.Count; i++)
            {
                UnitState t = targets[i];
                if (t == null || t.IsDead || t == ctx.Caster) continue;
                if (CardDamageMath.ShouldTriggerNailReaction(ctx, t))
                {
                    ctx.Engine.EmitEvent(CombatEventKind.ElementalReaction, ctx.Caster.UnitId, t.UnitId,
                        t.BoardSide, t.Row, t.Col, 0, "DONG DINH! XUYEN GIAP");
                    if (ctx.Caster.OwnerSide == TeamSide.Player && ctx.Engine.HasRelic(TowerAndRelicCatalog.RelicPinpointExecution))
                    {
                        ctx.Engine.EmitRelicTriggered(TowerAndRelicCatalog.RelicPinpointExecution, t);
                    }
                }
                int raw = CardDamageMath.ComputeRawDamage(ctx, -1f, t);
                int pen = CardDamageMath.ComputeArmorPenetration(ctx, t);
                float ratio = t.Row == 0 ? frontRatio : backRatio;
                int hitDmg = (int)Math.Round(raw * ratio, MidpointRounding.AwayFromZero);
                if (t.OwnerSide != ctx.Caster.OwnerSide && t.Statuses.HasAnyDoT())
                {
                    ctx.ShadowPassiveDotHitTriggered = true;
                }
                ctx.Engine.ApplyDamage(ctx.Caster, t, hitDmg, false, 1.0f, pen);
                if (t.OwnerSide != ctx.Caster.OwnerSide) ctx.DealtDamageToEnemy = true;
            }
        }
    }

    public class AllEnemiesDamageEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            int pen = CardDamageMath.ComputeArmorPenetration(ctx);
            TeamSide targetOwner = ctx.Caster.OwnerSide == TeamSide.Player ? TeamSide.Enemy : TeamSide.Player;
            List<UnitState> targets = ctx.Engine.Grid.GetLivingUnitsByOwner(targetOwner);
            for (int i = 0; i < targets.Count; i++)
            {
                if (!targets[i].IsDead)
                {
                    if (targets[i].Statuses.HasAnyDoT())
                    {
                        ctx.ShadowPassiveDotHitTriggered = true;
                    }
                    int rawEach = CardDamageMath.ComputeRawDamage(ctx, -1f, targets[i]);
                    ctx.Engine.ApplyDamage(ctx.Caster, targets[i], rawEach, false, 1.0f, pen);
                    ctx.DealtDamageToEnemy = true;
                }
            }
        }
    }

    public class ApplyStatusCardEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            float statusVal = ctx.Spec.StatusType == DomainStatusType.Vulnerability ? ctx.Spec.FloatParam : 0f;

            if (ctx.Spec.ApplyToSelf)
            {
                ctx.Engine.ApplyStatus(ctx.Caster, ctx.Caster, ctx.Spec.StatusType, ctx.Spec.Duration, ctx.Spec.Stack, statusVal);
                return;
            }

            if (ctx.Spec.ApplyToAllEnemies)
            {
                TeamSide targetOwner = ctx.Caster.OwnerSide == TeamSide.Player ? TeamSide.Enemy : TeamSide.Player;
                List<UnitState> enemies = ctx.Engine.Grid.GetLivingUnitsByOwner(targetOwner);
                for (int i = 0; i < enemies.Count; i++)
                {
                    ctx.Engine.ApplyStatus(ctx.Caster, enemies[i], ctx.Spec.StatusType, ctx.Spec.Duration, ctx.Spec.Stack, statusVal);
                }
                return;
            }

            if (ctx.Spec.ApplyToBlastNeighbors && ctx.PrimaryTarget != null)
            {
                List<UnitState> targets = ctx.Engine.Grid.GetBlastTargets(ctx.PrimaryTarget.BoardSide, ctx.PrimaryTarget.Row, ctx.PrimaryTarget.Col);
                for (int i = 0; i < targets.Count; i++)
                {
                    if (!targets[i].IsDead && targets[i] != ctx.Caster)
                    {
                        ctx.Engine.ApplyStatus(ctx.Caster, targets[i], ctx.Spec.StatusType, ctx.Spec.Duration, ctx.Spec.Stack, statusVal);
                    }
                }
                return;
            }

            if (ctx.PrimaryTarget != null && !ctx.PrimaryTarget.IsDead)
            {
                int stackCount = ctx.Spec.Stack;
                if (ctx.Engine.Rules != null &&
                    ctx.Engine.Rules.EnableStanceAndReactions &&
                    ctx.Spec.StatusType == DomainStatusType.Poison &&
                    ctx.Caster != null &&
                    ctx.Caster.IsInvading &&
                    ctx.Card != null &&
                    string.Equals(ctx.Card.CardId, "CARD_ASSASSIN_SKILL", StringComparison.OrdinalIgnoreCase))
                {
                    stackCount += 1;
                }
                ctx.Engine.ApplyStatus(ctx.Caster, ctx.PrimaryTarget, ctx.Spec.StatusType, ctx.Spec.Duration, stackCount, statusVal);
            }
        }
    }

    public class ShieldCardEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            int amount = ctx.Spec.IntParam > 0
                ? ctx.Spec.IntParam
                : (int)Math.Round(ctx.Caster.CurrentDEF * ctx.Spec.FloatParam, MidpointRounding.AwayFromZero);

            if (amount <= 0) return;

            UnitState recipient = ctx.Spec.ApplyToSelf || ctx.PrimaryTarget == null ? ctx.Caster : ctx.PrimaryTarget;
            if (recipient != null && !recipient.IsDead)
            {
                ctx.Engine.AddShield(ctx.Caster, recipient, amount);
                if (ctx.Engine.Rules != null &&
                    ctx.Engine.Rules.EnableInteractiveBoard &&
                    ctx.Card != null &&
                    string.Equals(ctx.Card.CardId, "CARD_PALADIN_SKILL", StringComparison.OrdinalIgnoreCase))
                {
                    ctx.Engine.SetTileTerrain(ctx.Caster, recipient.BoardSide, recipient.Row, recipient.Col, TileTerrainKind.HolyGround, 2);
                }
            }
        }
    }

    public class HealCardEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            if (ctx.Spec.ApplyToAllAllies)
            {
                List<UnitState> allies = ctx.Engine.Grid.GetLivingUnitsByOwner(ctx.Caster.OwnerSide);
                int pctHeal = (int)Math.Round(ctx.Caster.MaxHP * ctx.Spec.FloatParam, MidpointRounding.AwayFromZero);
                int amount = ctx.Spec.IntParam > 0 ? ctx.Spec.IntParam : pctHeal;
                for (int i = 0; i < allies.Count; i++)
                {
                    ctx.Engine.HealUnit(ctx.Caster, allies[i], amount);
                }
                return;
            }

            UnitState recipient = ctx.Spec.ApplyToSelf || ctx.PrimaryTarget == null ? ctx.Caster : ctx.PrimaryTarget;
            if (recipient != null && !recipient.IsDead)
            {
                int amount = ctx.Spec.IntParam > 0
                    ? ctx.Spec.IntParam
                    : (int)Math.Round(recipient.MaxHP * ctx.Spec.FloatParam, MidpointRounding.AwayFromZero);
                ctx.Engine.HealUnit(ctx.Caster, recipient, amount);
            }
        }
    }

    public class CleanseCardEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            UnitState recipient = ctx.PrimaryTarget ?? ctx.Caster;
            if (recipient == null || recipient.IsDead) return;
            int maxCount = ctx.Spec.IntParam == 0 ? -1 : ctx.Spec.IntParam;
            ctx.Engine.CleanseDebuffs(recipient, maxCount);
        }
    }

    public class DetonateDoTEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            if (ctx.PrimaryTarget == null || ctx.PrimaryTarget.IsDead) return;
            bool hadDoT = ctx.PrimaryTarget.Statuses.HasAnyDoT();
            ctx.Engine.DetonateAllDoTs(ctx.Caster, ctx.PrimaryTarget);
            if (hadDoT && ctx.PrimaryTarget.OwnerSide != ctx.Caster.OwnerSide)
            {
                ctx.DealtDamageToEnemy = true;
            }
        }
    }

    public class ForcePushCardEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            if (ctx.PrimaryTarget == null || ctx.PrimaryTarget.IsDead) return;
            ctx.Engine.ExecutePushOrPull(ctx.Caster, ctx.PrimaryTarget, isPush: true, sourceCard: ctx.Card);
        }
    }

    public class ForcePullCardEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            if (ctx.PrimaryTarget == null || ctx.PrimaryTarget.IsDead) return;
            ctx.Engine.ExecutePushOrPull(ctx.Caster, ctx.PrimaryTarget, isPush: false, sourceCard: ctx.Card);
        }
    }

    public class TurnDamageBuffEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            float bonus = ctx.Spec.FloatParam > 0f ? ctx.Spec.FloatParam : 0.25f;
            ctx.Engine.AddTurnDamageBuff(ctx.Caster.OwnerSide, bonus);
        }
    }

    public class LifestealDamageEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            if (ctx.PrimaryTarget == null || ctx.PrimaryTarget.IsDead) return;
            int hpBefore = ctx.PrimaryTarget.CurrentHP;
            int shieldBefore = ctx.PrimaryTarget.CurrentShield;
            int raw = CardDamageMath.ComputeRawDamage(ctx, -1f, ctx.PrimaryTarget);
            int pen = CardDamageMath.ComputeArmorPenetration(ctx, ctx.PrimaryTarget);
            if (ctx.PrimaryTarget.OwnerSide != ctx.Caster.OwnerSide && ctx.PrimaryTarget.Statuses.HasAnyDoT())
            {
                ctx.ShadowPassiveDotHitTriggered = true;
            }
            ctx.Engine.ApplyDamage(ctx.Caster, ctx.PrimaryTarget, raw, false, 1.0f, pen);
            if (ctx.PrimaryTarget.OwnerSide != ctx.Caster.OwnerSide) ctx.DealtDamageToEnemy = true;
            ctx.PrimaryTargetLostHp = ctx.PrimaryTarget.CurrentHP < hpBefore;

            int actualDealt = Math.Max(0, (hpBefore - ctx.PrimaryTarget.CurrentHP) + (shieldBefore - ctx.PrimaryTarget.CurrentShield));
            float ratio = ctx.Spec.FloatParam > 0f ? ctx.Spec.FloatParam : 0.35f;
            int healAmt = (int)Math.Round(actualDealt * ratio, MidpointRounding.AwayFromZero);
            if (healAmt > 0 && !ctx.Caster.IsDead)
            {
                ctx.Engine.HealUnit(ctx.Caster, ctx.Caster, healAmt);
            }
        }
    }

    public class AllEnemiesLifestealDamageEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            int pen = CardDamageMath.ComputeArmorPenetration(ctx);
            TeamSide targetOwner = ctx.Caster.OwnerSide == TeamSide.Player ? TeamSide.Enemy : TeamSide.Player;
            List<UnitState> targets = ctx.Engine.Grid.GetLivingUnitsByOwner(targetOwner);
            int totalDealt = 0;

            for (int i = 0; i < targets.Count; i++)
            {
                UnitState t = targets[i];
                if (t == null || t.IsDead) continue;
                int hpBefore = t.CurrentHP;
                int shieldBefore = t.CurrentShield;
                if (t.Statuses.HasAnyDoT())
                {
                    ctx.ShadowPassiveDotHitTriggered = true;
                }
                int rawEach = CardDamageMath.ComputeRawDamage(ctx, -1f, t);
                ctx.Engine.ApplyDamage(ctx.Caster, t, rawEach, false, 1.0f, pen);
                ctx.DealtDamageToEnemy = true;
                totalDealt += Math.Max(0, (hpBefore - t.CurrentHP) + (shieldBefore - t.CurrentShield));
            }

            float ratio = ctx.Spec.FloatParam > 0f ? ctx.Spec.FloatParam : 0.25f;
            int healAmt = (int)Math.Round(totalDealt * ratio, MidpointRounding.AwayFromZero);
            if (healAmt > 0 && !ctx.Caster.IsDead)
            {
                ctx.Engine.HealUnit(ctx.Caster, ctx.Caster, healAmt);
            }
        }
    }

    public class ShadowFrenzyEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            float bonus = ctx.Spec.FloatParam > 0f ? ctx.Spec.FloatParam : 0.35f;
            int hpCost = ctx.Spec.IntParam > 0 ? ctx.Spec.IntParam : 50;
            ctx.Engine.AddTurnDamageBuff(ctx.Caster.OwnerSide, bonus);

            List<UnitState> allies = ctx.Engine.Grid.GetLivingUnitsByOwner(ctx.Caster.OwnerSide);
            for (int i = 0; i < allies.Count; i++)
            {
                UnitState ally = allies[i];
                if (ally == null || ally.IsDead) continue;
                int maxRemovable = Math.Max(0, ally.CurrentHP - 1);
                int actualLoss = Math.Min(hpCost, maxRemovable);
                if (actualLoss > 0)
                {
                    ally.CurrentHP -= actualLoss;
                    ctx.Engine.EmitEvent(CombatEventKind.TrueDamage, ctx.Caster.UnitId, ally.UnitId,
                        ally.BoardSide, ally.Row, ally.Col, actualLoss, $"-{actualLoss}");
                }
            }
        }
    }

    public class LifeSiphonEffect : ICardEffect
    {
        public void Execute(CardEffectContext ctx)
        {
            int trueDmg = ctx.Spec.IntParam > 0 ? ctx.Spec.IntParam : 75;
            int healAmt = ctx.Spec.FloatParam > 0f ? (int)Math.Round(ctx.Spec.FloatParam, MidpointRounding.AwayFromZero) : 150;

            if (ctx.PrimaryTarget != null && !ctx.PrimaryTarget.IsDead && ctx.PrimaryTarget.OwnerSide != ctx.Caster.OwnerSide)
            {
                ctx.Engine.ApplyDamage(ctx.Caster, ctx.PrimaryTarget, trueDmg, true, 1.0f, 0);
                ctx.DealtDamageToEnemy = true;
            }

            List<UnitState> allies = ctx.Engine.Grid.GetLivingUnitsByOwner(ctx.Caster.OwnerSide);
            UnitState lowest = null;
            float minRatio = 2.0f;
            for (int i = 0; i < allies.Count; i++)
            {
                UnitState a = allies[i];
                if (a == null || a.IsDead) continue;
                float ratio = a.MaxHP > 0 ? (float)a.CurrentHP / a.MaxHP : 1f;
                if (lowest == null || ratio < minRatio || (Math.Abs(ratio - minRatio) < 0.0001f && a.CurrentHP < lowest.CurrentHP))
                {
                    minRatio = ratio;
                    lowest = a;
                }
            }
            if (lowest != null && healAmt > 0)
            {
                ctx.Engine.HealUnit(ctx.Caster, lowest, healAmt);
            }
        }
    }
}
