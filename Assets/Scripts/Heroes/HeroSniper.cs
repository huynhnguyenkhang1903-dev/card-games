using UnityEngine;

public class HeroSniper : MonoBehaviour
{
    [Header("Unit Component")]
    public BattleUnit Unit;
    public StatusEffectController StatusController;
    public Animator UnitAnimator;

    [Header("Passive State")]
    public bool HasUsedFreeMoveThisTurn = false;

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
    /// US-053: Xạ thủ chuẩn GDD (700 HP, 140 ATK, 10 DEF, 1 AP).
    /// </summary>
    public void SetupSniper()
    {
        if (Unit == null) Unit = GetComponent<BattleUnit>();
        if (Unit != null)
        {
            Unit.UnitName = "Xạ Thủ Tinh Anh (Sniper)";
            Unit.MaxHP = 700;
            Unit.CurrentHP = 700;
            Unit.CurrentATK = 140;
            Unit.CurrentDEF = 10;
            Unit.APContribution = 1;
        }
        HasUsedFreeMoveThisTurn = false;
    }

    /// <summary>
    /// US-054: Đánh thường (Mũi Tên Gió) - 100% ATK (140) lên 1 mục tiêu Hàng trước theo Frontline Lock.
    /// </summary>
    public void CastWindArrow(BattleUnit target, float buffPercent = 0f)
    {
        if (Unit == null || Unit.IsDead || target == null || target.IsDead) return;
        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();

        if (GridManager.Instance != null && !GridManager.Instance.IsValidSingleTarget(Unit, target, ignoreFrontline: false))
        {
            Debug.LogWarning($"[Sniper] Mục tiêu '{target.UnitName}' bị chặn bởi Frontline Lock hoặc Taunt!");
            return;
        }

        if (StatusController != null && StatusController.CheckBlindMiss())
        {
            TurnManager.Instance?.NotifyCombatLog($"{Unit.UnitName} bị Mù → Mũi Tên Gió TRƯỢT!");
            return;
        }

        TriggerAttackAnimation();
        int rawDamage = DamagePipeline.CalculateRawDamage(0, Unit.CurrentATK, buffPercent, 0f);
        Debug.Log($"[Sniper] Mũi Tên Gió bắn trúng {target.UnitName} (Raw {rawDamage})!");
        DamagePipeline.ApplyDamage(target, rawDamage);
    }

    /// <summary>
    /// US-055: Kỹ năng (Mũi Tên Chấn Động) - 80% ATK (112); nếu trừ trực tiếp vào HP thì gắn Stun 1 lượt.
    /// </summary>
    public void CastConcussiveArrow(BattleUnit target, float buffPercent = 0f)
    {
        if (Unit == null || Unit.IsDead || target == null || target.IsDead) return;
        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();

        if (GridManager.Instance != null && !GridManager.Instance.IsValidSingleTarget(Unit, target, ignoreFrontline: false))
        {
            Debug.LogWarning($"[Sniper] Mục tiêu '{target.UnitName}' bị chặn bởi Frontline Lock hoặc Taunt!");
            return;
        }

        if (StatusController != null && StatusController.CheckBlindMiss())
        {
            TurnManager.Instance?.NotifyCombatLog($"{Unit.UnitName} bị Mù → Mũi Tên Chấn Động TRƯỢT!");
            return;
        }

        int hpBefore = target.CurrentHP;
        int rawDamage = DamagePipeline.CalculateRawDamage(0, Mathf.RoundToInt(Unit.CurrentATK * 0.8f), buffPercent, 0f);

        TriggerAttackAnimation();
        DamagePipeline.ApplyDamage(target, rawDamage);

        if (target.CurrentHP < hpBefore && !target.IsDead)
        {
            StatusEffectController targetStatus = target.GetComponent<StatusEffectController>();
            targetStatus?.AddStatus(StatusEffectType.Stun, duration: 1);
            Debug.Log($"[Sniper] Mũi Tên Chấn Động xuyên giáp thành công! Gắn Stun 1 lượt lên {target.UnitName}.");
        }
    }

    /// <summary>
    /// US-056: Tuyệt kỹ (Xuyên Tâm Tiễn) - Pierce dọc cột +50 Xuyên giáp: 150% ATK (210) Hàng trước & 100% ATK (140) Hàng sau.
    /// </summary>
    public void CastPiercingArrow(int column, float buffPercent = 0f)
    {
        if (Unit == null || Unit.IsDead) return;
        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();

        if (StatusController != null && StatusController.CheckBlindMiss())
        {
            TurnManager.Instance?.NotifyCombatLog($"{Unit.UnitName} bị Mù → Xuyên Tâm Tiễn TRƯỢT!");
            return;
        }

        TriggerAttackAnimation();
        int rawDamage = DamagePipeline.CalculateRawDamage(0, Unit.CurrentATK, buffPercent, 0f);
        Debug.Log($"[Sniper] Xuyên Tâm Tiễn phóng dọc cột {column} (+50 Xuyên giáp, Raw {rawDamage}, 150%/100%)!");
        GridManager.Instance?.ApplyPierceDamage(
            column,
            rawDamage,
            targetPlayerSide: !Unit.IsPlayerSide,
            frontRatio: 1.5f,
            backRatio: 1.0f,
            armorPenetration: 50
        );
    }

    /// <summary>
    /// US-057: Bị động (Bước Chân Khinh Linh) - Reset mỗi đầu lượt để lần di chuyển đầu tiên trong lượt tốn 0 Cost.
    /// </summary>
    public void ResetTurnPassive()
    {
        HasUsedFreeMoveThisTurn = false;
    }

    public int GetTacticalMoveCost()
    {
        if (!HasUsedFreeMoveThisTurn)
        {
            HasUsedFreeMoveThisTurn = true;
            Debug.Log("[Sniper] Bước Chân Khinh Linh kích hoạt: Miễn phí lần di chuyển đầu tiên trong lượt!");
            return 0;
        }
        return 1;
    }
}
