using UnityEngine;

public class GoblinEnemyAI : MonoBehaviour
{
    public BattleUnit Unit;
    public StatusEffectController StatusController;
    public Animator UnitAnimator;
    public BattleUnit LastPrimaryTarget { get; private set; }

    private void Awake()
    {
        if (Unit == null) Unit = GetComponent<BattleUnit>();
        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();
        if (UnitAnimator == null) UnitAnimator = GetComponent<Animator>();
    }

    public void TriggerAttackAnimation()
    {
        if (UnitAnimator == null) UnitAnimator = GetComponent<Animator>();
        if (UnitAnimator != null)
        {
            UnitAnimator.SetTrigger("Attack");
        }
    }

    /// <summary>
    /// US-058: Quái thường Goblin chuẩn GDD (150 HP, 40 ATK, 10 DEF, phá Frontline Lock).
    /// </summary>
    public void SetupGoblin()
    {
        if (Unit == null) Unit = GetComponent<BattleUnit>();
        if (Unit != null)
        {
            Unit.UnitName = "Goblin Binh Nhì";
            Unit.MaxHP = GameBalanceConfig.GoblinHP;
            Unit.CurrentHP = GameBalanceConfig.GoblinHP;
            Unit.CurrentATK = GameBalanceConfig.GoblinATK;
            Unit.CurrentDEF = GameBalanceConfig.GoblinDEF;
            Unit.IsPlayerSide = false;
            Unit.IgnoreFrontlineLock = true;
        }
    }

    /// <summary>
    /// US-059: Goblin tự động nhắm %HP thấp nhất (ưu tiên Taunt nếu có), dừng lại nếu đang bị Stun.
    /// </summary>
    public void ExecuteAITurn(BattleUnit[] playerUnits)
    {
        LastPrimaryTarget = null;
        if (Unit == null || Unit.IsDead || playerUnits == null || playerUnits.Length == 0) return;

        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();
        if (StatusController != null && StatusController.IsStunned())
        {
            Debug.Log($"[Goblin AI] {Unit.UnitName} đang bị Choáng (Stun), bỏ qua lượt hành động.");
            return;
        }

        StatusController?.TriggerBleedOnAction();
        if (Unit.IsDead) return;

        if (StatusController != null && StatusController.CheckBlindMiss())
        {
            TurnManager.Instance?.NotifyCombatLog($"{Unit.UnitName} bị Mù → Đòn tấn công TRƯỢT!");
            return;
        }

        BattleUnit target = null;
        float minHPRatio = 2.0f;

        foreach (BattleUnit p in playerUnits)
        {
            if (p != null && !p.IsDead)
            {
                if (p.HasTaunt)
                {
                    target = p;
                    break;
                }

                float ratio = p.MaxHP > 0 ? (float)p.CurrentHP / p.MaxHP : 1f;
                if (ratio < minHPRatio)
                {
                    minHPRatio = ratio;
                    target = p;
                }
            }
        }

        if (target != null)
        {
            LastPrimaryTarget = target;
            TriggerAttackAnimation();
            Debug.Log($"[Goblin AI] {Unit.UnitName} nhắm vào mục tiêu: {target.UnitName} (%HP: {minHPRatio:P0})");
            DamagePipeline.ApplyDamage(target, Unit.CurrentATK);
        }
    }
}
