using System.Collections.Generic;
using UnityEngine;

public class StatusEffectController : MonoBehaviour
{
    private const float DefaultPoisonBaseDamage = 10f;
    private const float DefaultBurnBaseDamage = 12f;
    private const float DefaultBleedBaseDamage = 8f;
    private const float DefaultVulnerabilityBonus = 0.5f;

    private BattleUnit unit;
    public List<ActiveStatus> ActiveStatuses { get; private set; } = new List<ActiveStatus>();

    private void Awake()
    {
        unit = GetComponent<BattleUnit>();
    }

    private BattleUnit GetUnit()
    {
        if (unit == null)
        {
            unit = GetComponent<BattleUnit>();
        }
        return unit;
    }

    public static bool IsNegativeEffect(StatusEffectType type)
    {
        return type == StatusEffectType.Stun
            || type == StatusEffectType.Silence
            || type == StatusEffectType.Root
            || type == StatusEffectType.Vulnerability
            || type == StatusEffectType.Poison
            || type == StatusEffectType.Bleed
            || type == StatusEffectType.Blind
            || type == StatusEffectType.Burn;
    }

    public static bool IsDoTEffect(StatusEffectType type)
    {
        return type == StatusEffectType.Poison
            || type == StatusEffectType.Burn
            || type == StatusEffectType.Bleed;
    }

    public bool HasStatus(StatusEffectType type)
    {
        return ActiveStatuses.Exists(s => s.Type == type && (IsDoTEffect(type) ? s.Stack > 0 : s.Duration > 0));
    }

    public bool HasCCImmunity()
    {
        return HasStatus(StatusEffectType.CCImmunity);
    }

    public void AddStatus(StatusEffectType type, int duration, int stack = 1, float value = 0f, bool skipNextEndDecay = false)
    {
        BattleUnit owner = GetUnit();

        if (IsNegativeEffect(type) && HasCCImmunity())
        {
            Debug.Log($"[Status] {owner?.UnitName} đang có CC Immunity -> Chặn hiệu ứng {type}!");
            if (owner != null)
            {
                DamagePipeline.NotifyStatusText(owner, "MIỄN CC!");
            }
            return;
        }

        int safeDuration = Mathf.Max(1, duration);
        int safeStack = Mathf.Max(1, stack);
        bool isAppliedDuringOpposingTurn = !IsDoTEffect(type)
            && TurnManager.Instance != null
            && owner != null
            && owner.IsPlayerSide != TurnManager.Instance.IsPlayerTurn;

        ActiveStatus existing = ActiveStatuses.Find(s => s.Type == type);
        if (existing != null)
        {
            existing.Duration = Mathf.Max(existing.Duration, safeDuration);
            existing.Stack += safeStack;
            if (value > 0f)
            {
                existing.Value = value;
            }
            if (isAppliedDuringOpposingTurn) existing.SkipNextStartTick = true;
            if (skipNextEndDecay) existing.SkipNextEndDecay = true;
        }
        else
        {
            ActiveStatuses.Add(new ActiveStatus
            {
                Type = type,
                Duration = safeDuration,
                Stack = safeStack,
                Value = value,
                SkipNextStartTick = isAppliedDuringOpposingTurn,
                SkipNextEndDecay = skipNextEndDecay
            });
        }

        if (owner != null)
        {
            if (type == StatusEffectType.Taunt) owner.HasTaunt = true;
            if (type == StatusEffectType.Root) owner.IsRooted = true;
        }

        Debug.Log($"[Status] {owner?.UnitName} nhận hiệu ứng {type} trong {safeDuration} lượt (Stack: {safeStack}).");
    }

    /// <summary>
    /// US-034: Kiểm tra bị Stun (không thể dùng bất kỳ bài nào).
    /// </summary>
    public bool IsStunned() => HasStatus(StatusEffectType.Stun);

    /// <summary>
    /// US-035: Kiểm tra bị Silence (chỉ cho phép đánh thường, cấm Skill & Ulti).
    /// </summary>
    public bool IsSilenced() => HasStatus(StatusEffectType.Silence);

    /// <summary>
    /// US-037: Kiểm tra bị Root (cấm dịch chuyển).
    /// </summary>
    public bool IsRooted() => HasStatus(StatusEffectType.Root) || (GetUnit() != null && GetUnit().IsRooted);

    /// <summary>
    /// US-038: Kiểm tra bị Blind (50% xác suất đánh trượt).
    /// </summary>
    public bool IsBlinded() => HasStatus(StatusEffectType.Blind);

    /// <summary>
    /// US-038: Kiểm tra xác suất trượt đòn (50%) khi đang bị Mù; nếu trượt trả về true và phát hiệu ứng "TRƯỢT!".
    /// </summary>
    public bool CheckBlindMiss()
    {
        if (!IsBlinded()) return false;

        if (Random.value < 0.5f)
        {
            BattleUnit owner = GetUnit();
            Debug.Log($"[Status] {owner?.UnitName} đang bị Mù (Blind) -> Đòn đánh TRƯỢT!");
            if (owner != null)
            {
                DamagePipeline.NotifyMiss(owner);
            }
            return true;
        }

        return false;
    }

    /// <summary>
    /// US-042: Lấy hệ số khuếch đại sát thương chạm HP (Vulnerability, mặc định 1.5x khi kích hoạt).
    /// </summary>
    public float GetVulnerabilityMultiplier()
    {
        ActiveStatus vul = ActiveStatuses.Find(s => s.Type == StatusEffectType.Vulnerability && s.Duration > 0);
        if (vul == null) return 1.0f;

        float perStackBonus = vul.Value > 0f ? vul.Value * Mathf.Max(1, vul.Stack) : DefaultVulnerabilityBonus;
        return 1.0f + perStackBonus;
    }

    /// <summary>
    /// US-043: Kích hoạt sát thương Poison đầu lượt (True Damage, bỏ qua DEF & Shield).
    /// </summary>
    public void TriggerPoisonTurnStart()
    {
        BattleUnit owner = GetUnit();
        ActiveStatus poison = ActiveStatuses.Find(s => s.Type == StatusEffectType.Poison && s.Stack > 0);
        if (poison != null && owner != null && !owner.IsDead)
        {
            float basePerStack = poison.Value > 0f ? poison.Value : DefaultPoisonBaseDamage;
            int damage = Mathf.Max(1, Mathf.RoundToInt(basePerStack * Mathf.Max(1, poison.Stack)));
            Debug.Log($"[Status] {owner.UnitName} chịu {damage} sát thương Độc (True Damage) đầu lượt.");
            DamagePipeline.ApplyDamage(owner, damage, isTrueDamage: true);
        }
    }

    /// <summary>
    /// US-044: Kích hoạt sát thương Burn đầu lượt (True Damage, bỏ qua DEF & Shield).
    /// </summary>
    public void TriggerBurnTurnStart()
    {
        BattleUnit owner = GetUnit();
        ActiveStatus burn = ActiveStatuses.Find(s => s.Type == StatusEffectType.Burn && s.Stack > 0);
        if (burn != null && owner != null && !owner.IsDead)
        {
            float basePerStack = burn.Value > 0f ? burn.Value : DefaultBurnBaseDamage;
            int damage = Mathf.Max(1, Mathf.RoundToInt(basePerStack * Mathf.Max(1, burn.Stack)));
            Debug.Log($"[Status] {owner.UnitName} chịu {damage} sát thương Thiêu Đốt (True Damage) đầu lượt.");
            DamagePipeline.ApplyDamage(owner, damage, isTrueDamage: true);
        }
    }

    /// <summary>
    /// US-045: Kích hoạt sát thương Bleed khi xuất chiêu (True Damage, bỏ qua DEF & Shield).
    /// </summary>
    public void TriggerBleedOnAction()
    {
        BattleUnit owner = GetUnit();
        ActiveStatus bleed = ActiveStatuses.Find(s => s.Type == StatusEffectType.Bleed && s.Stack > 0);
        if (bleed != null && owner != null && !owner.IsDead)
        {
            float basePerStack = bleed.Value > 0f ? bleed.Value : DefaultBleedBaseDamage;
            int damage = Mathf.Max(1, Mathf.RoundToInt(basePerStack * Mathf.Max(1, bleed.Stack)));
            Debug.Log($"[Status] {owner.UnitName} chịu {damage} sát thương Chảy máu khi hành động.");
            DamagePipeline.ApplyDamage(owner, damage, isTrueDamage: true);
        }
    }

    /// <summary>
    /// US-046: Kích nổ toàn bộ stack DoT (Poison, Burn, Bleed) đang bám trên đơn vị, gây True Damage 1 lần rồi xóa sạch DoT.
    /// </summary>
    public int DetonateAllDoTs()
    {
        BattleUnit owner = GetUnit();
        if (owner == null || owner.IsDead) return 0;

        int totalDamage = 0;
        for (int i = ActiveStatuses.Count - 1; i >= 0; i--)
        {
            ActiveStatus s = ActiveStatuses[i];
            if (!IsDoTEffect(s.Type)) continue;

            if (s.Stack > 0)
            {
                float basePerStack = s.Value > 0f ? s.Value : GetDefaultDoTBaseDamage(s.Type);
                totalDamage += Mathf.Max(1, Mathf.RoundToInt(basePerStack * s.Stack));
            }
            ActiveStatuses.RemoveAt(i);
        }

        if (totalDamage > 0)
        {
            Debug.Log($"[Status] Kích nổ toàn bộ DoT trên {owner.UnitName}: gây {totalDamage} sát thương chuẩn!");
            DamagePipeline.ApplyDamage(owner, totalDamage, isTrueDamage: true);
            DamagePipeline.NotifyStatusText(owner, $"KÍCH NỔ DoT: -{totalDamage}!");
        }

        return totalDamage;
    }

    private static float GetDefaultDoTBaseDamage(StatusEffectType type)
    {
        return type switch
        {
            StatusEffectType.Poison => DefaultPoisonBaseDamage,
            StatusEffectType.Burn => DefaultBurnBaseDamage,
            StatusEffectType.Bleed => DefaultBleedBaseDamage,
            _ => DefaultPoisonBaseDamage
        };
    }

    /// <summary>
    /// US-047: Vòng đời đầu lượt - Giảm Duration-- các Buff/Debuff/CC và kích hoạt Poison + Burn đầu lượt.
    /// </summary>
    public void OnTurnStartTick()
    {
        BattleUnit owner = GetUnit();

        for (int i = ActiveStatuses.Count - 1; i >= 0; i--)
        {
            ActiveStatus s = ActiveStatuses[i];
            if (IsDoTEffect(s.Type)) continue;

            if (s.SkipNextStartTick)
            {
                s.SkipNextStartTick = false;
                continue;
            }

            s.Duration--;
            if (s.Duration <= 0)
            {
                StatusEffectType expiredType = s.Type;
                ActiveStatuses.RemoveAt(i);

                if (owner != null)
                {
                    if (expiredType == StatusEffectType.Taunt && !HasStatus(StatusEffectType.Taunt))
                    {
                        owner.HasTaunt = false;
                    }
                    else if (expiredType == StatusEffectType.Root && !HasStatus(StatusEffectType.Root))
                    {
                        owner.IsRooted = false;
                    }
                }
            }
        }

        TriggerPoisonTurnStart();
        if (owner != null && !owner.IsDead)
        {
            TriggerBurnTurnStart();
        }
    }

    /// <summary>
    /// US-044 & US-047: Vòng đời cuối lượt - Lây lan Burn 50% sang 1 ô kề trên cùng lưới và giảm 1 tầng Stack-- cho DoT.
    /// </summary>
    public void OnTurnEndDecay(GridManager grid)
    {
        BattleUnit owner = GetUnit();
        if (owner == null || owner.IsDead) return;

        // 1. Kiểm tra lây lan Thiêu đốt (Burn) 50% sang 1 đồng đội ở ô kề
        ActiveStatus activeBurn = ActiveStatuses.Find(s => s.Type == StatusEffectType.Burn && s.Stack > 0);
        if (activeBurn != null && !activeBurn.SkipNextEndDecay && grid != null && Random.value < 0.5f)
        {
            List<BattleUnit> adjacentUnits = grid.GetAdjacentLivingUnits(owner);
            if (adjacentUnits.Count > 0)
            {
                BattleUnit target = adjacentUnits[Random.Range(0, adjacentUnits.Count)];
                StatusEffectController neighborStatus = target.GetComponent<StatusEffectController>();
                if (neighborStatus != null)
                {
                    neighborStatus.AddStatus(StatusEffectType.Burn, duration: 2, stack: 1, skipNextEndDecay: true);
                    DamagePipeline.NotifyStatusText(target, "LÂY THIÊU ĐỐT!");
                    TurnManager.Instance?.NotifyCombatLog($"Ngọn lửa từ {owner.UnitName} lây sang {target.UnitName}!");
                }
            }
        }

        // 2. Giảm 1 tầng Stack-- (Decay) của các DoT cuối lượt
        for (int i = ActiveStatuses.Count - 1; i >= 0; i--)
        {
            ActiveStatus s = ActiveStatuses[i];
            if (!IsDoTEffect(s.Type)) continue;

            if (s.SkipNextEndDecay)
            {
                s.SkipNextEndDecay = false;
                continue;
            }

            s.Stack--;
            if (s.Stack <= 0)
            {
                ActiveStatuses.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// US-040: Hồi phục sinh lực (tùy chọn chuyển phần tràn sang Shield).
    /// </summary>
    public void ApplyHeal(int amount, bool convertOverflowToShield = false)
    {
        BattleUnit owner = GetUnit();
        if (owner != null && !owner.IsDead)
        {
            owner.Heal(amount, convertOverflowToShield);
        }
    }

    /// <summary>
    /// US-041 & US-050: Xóa các trạng thái bất lợi/CC. Nếu maxCount > 0 sẽ chọn xóa ngẫu nhiên maxCount bất lợi; nếu maxCount < 0 xóa toàn bộ.
    /// </summary>
    public int CleanseDebuffs(int maxCount = -1)
    {
        if (maxCount == 0) return 0;

        BattleUnit owner = GetUnit();
        int removedCount = 0;

        if (maxCount < 0)
        {
            removedCount = ActiveStatuses.RemoveAll(s => IsNegativeEffect(s.Type));
        }
        else
        {
            List<ActiveStatus> debuffs = ActiveStatuses.FindAll(s => IsNegativeEffect(s.Type));
            while (removedCount < maxCount && debuffs.Count > 0)
            {
                int pick = Random.Range(0, debuffs.Count);
                ActiveStatuses.Remove(debuffs[pick]);
                debuffs.RemoveAt(pick);
                removedCount++;
            }
        }

        if (owner != null && !HasStatus(StatusEffectType.Root))
        {
            owner.IsRooted = false;
        }

        Debug.Log($"[Status] {owner?.UnitName} đã được Thanh Tẩy {removedCount} hiệu ứng bất lợi!");
        return removedCount;
    }

    public bool RemoveStatus(StatusEffectType type)
    {
        int removed = ActiveStatuses.RemoveAll(s => s.Type == type);
        if (removed > 0)
        {
            BattleUnit owner = GetUnit();
            if (owner != null)
            {
                if (type == StatusEffectType.Taunt) owner.HasTaunt = false;
                if (type == StatusEffectType.Root) owner.IsRooted = false;
            }
            return true;
        }
        return false;
    }

    public void CleanseAllDebuffs()
    {
        CleanseDebuffs(-1);
    }

    public void OnTurnEnd()
    {
        OnTurnEndDecay(GridManager.Instance);
    }
}
