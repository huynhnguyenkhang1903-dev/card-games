using UnityEngine;

public class HeroPaladin : MonoBehaviour
{
    [Header("Unit Component")]
    public BattleUnit Unit;
    public StatusEffectController StatusController;
    public Animator UnitAnimator;

    private void Awake()
    {
        if (Unit == null) Unit = GetComponent<BattleUnit>();
        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();
        if (UnitAnimator == null) UnitAnimator = GetComponent<Animator>();
    }

    private void TriggerAttackAnimation()
    {
        if (UnitAnimator == null) UnitAnimator = GetComponent<Animator>();
        if (UnitAnimator != null)
        {
            UnitAnimator.SetTrigger("Attack");
        }
    }

    /// <summary>
    /// US-048: Paladin chuẩn GDD (1800 HP, 20 ATK, 80 DEF, 5 AP).
    /// </summary>
    public void SetupPaladin()
    {
        if (Unit == null) Unit = GetComponent<BattleUnit>();
        if (Unit != null)
        {
            Unit.UnitName = "Hiệp Sĩ Ánh Sáng (Paladin)";
            Unit.MaxHP = 1800;
            Unit.CurrentHP = 1800;
            Unit.CurrentATK = 20;
            Unit.CurrentDEF = 80;
            Unit.APContribution = 5;
        }
    }

    /// <summary>
    /// US-049: Đánh thường (Sóng Xung Kích Ánh Sáng) - Kiểm tra Mù / Frontline Lock và gây Blast 100% tâm / 50% ô kề.
    /// </summary>
    public void CastNormalAttack(BattleUnit targetCenter, float buffPercent = 0f)
    {
        if (Unit == null || Unit.IsDead || targetCenter == null || targetCenter.IsDead) return;
        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();

        if (GridManager.Instance != null && !GridManager.Instance.IsValidSingleTarget(Unit, targetCenter, ignoreFrontline: false))
        {
            Debug.LogWarning($"[Paladin] Mục tiêu '{targetCenter.UnitName}' bị chặn bởi Frontline Lock hoặc Taunt!");
            return;
        }

        if (StatusController != null && StatusController.CheckBlindMiss())
        {
            TurnManager.Instance?.NotifyCombatLog($"{Unit.UnitName} bị Mù → Đòn Sóng Xung Kích TRƯỢT!");
            return;
        }

        TriggerAttackAnimation();
        int rawDamage = DamagePipeline.CalculateRawDamage(0, Unit.CurrentATK, buffPercent, 0f);

        if (GridManager.Instance != null)
        {
            Debug.Log($"[Paladin] Sóng Xung Kích kích hoạt tại ({targetCenter.Row}, {targetCenter.Column}): {rawDamage} tâm / {Mathf.RoundToInt(rawDamage * 0.5f)} ô kề.");
            GridManager.Instance.ApplyBlastDamage(targetCenter.Row, targetCenter.Column, rawDamage, targetPlayerSide: !Unit.IsPlayerSide, secondaryRatio: 0.5f);
        }
        else
        {
            DamagePipeline.ApplyDamage(targetCenter, rawDamage);
        }
    }

    /// <summary>
    /// US-050: Kỹ năng (Tường Ánh Sáng) - Tạo 150% DEF (120 Shield) cho 1 đồng minh chỉ định và Cleanse 1 bất lợi ngẫu nhiên.
    /// </summary>
    public void CastLightWall(BattleUnit targetAlly = null)
    {
        if (Unit == null || Unit.IsDead) return;

        BattleUnit recipient = targetAlly != null ? targetAlly : Unit;
        if (recipient == null || recipient.IsDead) return;

        int shieldAmount = Mathf.RoundToInt(Unit.CurrentDEF * 1.5f);
        recipient.AddShield(shieldAmount);

        StatusEffectController recipientStatus = recipient == Unit && StatusController != null
            ? StatusController
            : recipient.GetComponent<StatusEffectController>();
        recipientStatus?.CleanseDebuffs(1);

        Debug.Log($"[Paladin] Tường Ánh Sáng cấp {shieldAmount} khiên và thanh tẩy 1 bất lợi cho {recipient.UnitName}!");
    }

    /// <summary>
    /// US-051: Tuyệt kỹ (Tiên Phong Bất Tử) - Taunt + CC Immunity 2 lượt cho bản thân và Heal toàn đội 10% Max HP (180 HP).
    /// </summary>
    public void CastImmortalVanguard(BattleUnit[] allies)
    {
        if (Unit == null || Unit.IsDead) return;
        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();

        StatusController?.AddStatus(StatusEffectType.Taunt, duration: 2);
        StatusController?.AddStatus(StatusEffectType.CCImmunity, duration: 2);

        int healAmount = Mathf.RoundToInt(Unit.MaxHP * 0.1f);
        bool healedSelf = false;

        if (allies != null)
        {
            foreach (BattleUnit ally in allies)
            {
                if (ally != null && !ally.IsDead)
                {
                    ally.Heal(healAmount);
                    if (ally == Unit) healedSelf = true;
                }
            }
        }

        if (!healedSelf)
        {
            Unit.Heal(healAmount);
        }

        Debug.Log($"[Paladin] Tiên Phong Bất Tử: Taunt + CC Immunity 2 lượt và hồi {healAmount} HP toàn đội!");
    }

    /// <summary>
    /// US-052: Bị động (Ánh Sáng Ban Mai) - Đầu lượt nếu HP > 80% tạo 30 Shield cho đồng minh có HP hiện tại thấp nhất.
    /// </summary>
    public void TriggerPassiveMorningLight(BattleUnit[] allies)
    {
        if (Unit == null || Unit.IsDead || allies == null) return;
        if (Unit.MaxHP <= 0 || Unit.CurrentHP <= Unit.MaxHP * 0.8f) return;

        BattleUnit lowestAlly = null;
        int minCurrentHP = int.MaxValue;

        foreach (BattleUnit ally in allies)
        {
            if (ally != null && !ally.IsDead && ally.CurrentHP < minCurrentHP)
            {
                minCurrentHP = ally.CurrentHP;
                lowestAlly = ally;
            }
        }

        if (lowestAlly != null)
        {
            lowestAlly.AddShield(30);
            Debug.Log($"[Paladin] Bị động Ánh Sáng Ban Mai buff 30 khiên cho {lowestAlly.UnitName}!");
        }
    }
}
