using System;
using UnityEngine;

public static class DamagePipeline
{
    public static event Action<BattleUnit, int, DamageType> OnDamageCalculated;
    public static event Action<BattleUnit, string, FloatingTextKind> OnFloatingTextRequested;
    public static event Action<BattleUnit> OnUnitDeath;
    public static event Action<BattleUnit> OnCardGrayOutRequired;

    public enum FloatingTextKind
    {
        HPLoss,
        ShieldLoss,
        Heal,
        TrueDamage,
        StatusInfo
    }

    public enum DamageType
    {
        Physical,
        Magical,
        TrueDamage
    }

    /// <summary>
    /// US-004: Tính Raw Damage = (CardBaseDamage + ATK) * (1 + Buff% - Debuff%).
    /// </summary>
    public static int CalculateRawDamage(int cardBaseDamage, int attackerATK, float buffPercent = 0f, float debuffPercent = 0f)
    {
        float multiplier = Mathf.Max(0f, 1f + buffPercent - debuffPercent);
        return Mathf.RoundToInt((cardBaseDamage + attackerATK) * multiplier);
    }

    /// <summary>
    /// US-028 & US-056: Trừ DEF trực tiếp (có hỗ trợ Xuyên giáp) -> ActualDamage = max(1, Raw - max(0, TargetDEF - ArmorPen)).
    /// </summary>
    public static int CalculateActualDamage(int rawDamage, int targetDEF, int armorPenetration = 0)
    {
        int effectiveDEF = Mathf.Max(0, targetDEF - armorPenetration);
        return Mathf.Max(1, rawDamage - effectiveDEF);
    }

    /// <summary>
    /// US-029 & US-042: Tính ActualDamage -> Trừ Shield trước -> Overkill mới nhân Vulnerability và trừ Base HP.
    /// </summary>
    public static void ApplyDamage(BattleUnit target, int rawDamage, bool isTrueDamage = false, float vulnerabilityMultiplier = 1.0f, int armorPenetration = 0)
    {
        if (target == null || target.IsDead) return;

        int loggedActual = rawDamage;
        int loggedHPLoss = 0;

        if (isTrueDamage)
        {
            int trueLoss = Mathf.Max(1, rawDamage);
            target.CurrentHP -= trueLoss;
            loggedActual = trueLoss;
            loggedHPLoss = trueLoss;
            OnDamageCalculated?.Invoke(target, trueLoss, DamageType.TrueDamage);
            OnFloatingTextRequested?.Invoke(target, $"-{trueLoss}", FloatingTextKind.TrueDamage);
        }
        else
        {
            int actualDamage = CalculateActualDamage(rawDamage, target.CurrentDEF, armorPenetration);
            loggedActual = actualDamage;

            int shieldAbsorbed = 0;
            if (target.CurrentShield > 0)
            {
                shieldAbsorbed = Mathf.Min(target.CurrentShield, actualDamage);
                target.CurrentShield -= shieldAbsorbed;
                if (shieldAbsorbed > 0)
                {
                    OnDamageCalculated?.Invoke(target, shieldAbsorbed, DamageType.Physical);
                    OnFloatingTextRequested?.Invoke(target, $"-{shieldAbsorbed}", FloatingTextKind.ShieldLoss);
                }
            }

            int overkill = actualDamage - shieldAbsorbed;
            if (overkill > 0)
            {
                StatusEffectController statusCtrl = target.GetComponent<StatusEffectController>();
                float statusVuln = statusCtrl != null ? statusCtrl.GetVulnerabilityMultiplier() : 1.0f;
                float effectiveVuln = Mathf.Max(vulnerabilityMultiplier, statusVuln);

                int finalHPLoss = Mathf.RoundToInt(overkill * effectiveVuln);
                target.CurrentHP -= finalHPLoss;
                loggedHPLoss = finalHPLoss;
                OnDamageCalculated?.Invoke(target, finalHPLoss, DamageType.Physical);
                OnFloatingTextRequested?.Invoke(target, $"-{finalHPLoss}", FloatingTextKind.HPLoss);
            }
        }

        Debug.Log($"[DamagePipeline] Target: {target.UnitName} | Raw: {rawDamage} | Actual: {loggedActual} | HPLoss: {loggedHPLoss} | HP: {target.CurrentHP}/{target.MaxHP} | Shield: {target.CurrentShield}");

        // US-030, US-031 & US-062: Kiểm tra chặn tử trận (Boss chuyển Phase 2) trước khi tử trận thật
        if (target.IsDead)
        {
            if (target.TryInterceptDeath() && !target.IsDead)
            {
                Debug.Log($"[DamagePipeline] '{target.UnitName}' kích hoạt chuyển Phase, chặn tử trận!");
                return;
            }
            HandleUnitDeath(target);
        }
    }

    public static void NotifyHeal(BattleUnit target, int amount)
    {
        if (target != null && amount > 0)
        {
            OnFloatingTextRequested?.Invoke(target, $"+{amount}", FloatingTextKind.Heal);
        }
    }

    public static void NotifyMiss(BattleUnit target)
    {
        if (target != null)
        {
            OnFloatingTextRequested?.Invoke(target, "TRƯỢT!", FloatingTextKind.StatusInfo);
        }
    }

    public static void NotifyStatusText(BattleUnit target, string text)
    {
        if (target != null && !string.IsNullOrEmpty(text))
        {
            OnFloatingTextRequested?.Invoke(target, text, FloatingTextKind.StatusInfo);
        }
    }

    /// <summary>
    /// US-030 & US-031: Sự kiện Tử trận (giải phóng ô lưới và khóa xám 3 thẻ bài của tướng).
    /// </summary>
    public static void HandleUnitDeath(BattleUnit unit)
    {
        if (unit == null) return;

        Debug.Log($"[DamagePipeline] Unit {unit.UnitName} tử trận! Giải phóng ô ({unit.Row}, {unit.Column}).");

        // Bắn event để GridManager xóa unit khỏi ô
        OnUnitDeath?.Invoke(unit);

        // Bắn event để UI khóa xám các thẻ bài liên quan
        OnCardGrayOutRequired?.Invoke(unit);

        unit.Die();
    }

    /// <summary>
    /// US-032: Tự động reset lớp Shield (Giáp ảo) về 0 khi kích hoạt pha End Turn.
    /// </summary>
    public static void ResetTurnShield(BattleUnit unit)
    {
        if (unit == null || unit.IsDead) return;
        if (unit.CurrentShield > 0)
        {
            Debug.Log($"[DamagePipeline] End Turn: Reset giáp ảo của {unit.UnitName} từ {unit.CurrentShield} về 0.");
            unit.CurrentShield = 0;
        }
    }
}
