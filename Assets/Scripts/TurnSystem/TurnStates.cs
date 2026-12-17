using System.Collections.Generic;
using UnityEngine;

public class BattleInitState : ITurnState
{
    public void EnterState(TurnManager turnManager)
    {
        Debug.Log("[TurnSystem] Bắt đầu trạng thái khởi tạo trận đấu (BattleInitState).");
        turnManager.TurnCount = 1;
        turnManager.PlayerTurnDamageBuffPercent = 0f;

        if (GridManager.Instance != null)
        {
            foreach (BattleUnit enemy in GridManager.Instance.GetAllLivingUnits(false))
            {
                GoblinKingBossAI bossAI = enemy.GetComponent<GoblinKingBossAI>();
                if (bossAI != null)
                {
                    bossAI.RegisterExistingMinionsFromGrid();
                }
            }
        }

        turnManager.ChangeState(turnManager.PlayerState);
    }

    public void UpdateState(TurnManager turnManager)
    {
    }

    public void ExitState(TurnManager turnManager)
    {
        Debug.Log("[TurnSystem] Kết thúc khởi tạo trận đấu.");
    }
}

public class PlayerTurnState : ITurnState
{
    public void EnterState(TurnManager turnManager)
    {
        if (turnManager.CheckBattleEnd()) return;

        Debug.Log($"[TurnSystem] Bắt đầu lượt Người Chơi (Turn {turnManager.TurnCount}).");
        turnManager.PlayerTurnDamageBuffPercent = 0f;

        if (GridManager.Instance != null)
        {
            List<BattleUnit> livingPlayers = GridManager.Instance.GetAllLivingUnits(true);

            // 1. Làm mới quỹ AP theo tổng APContribution của các tướng còn sống
            turnManager.RecalculateTurnCost(livingPlayers);

            // 2. Giảm Cooldown của toàn bộ thẻ đang hồi đi 1 lượt
            turnManager.ReduceSkillCooldowns(turnManager.RegisteredCards);

            // 3. Đầu lượt: chạy OnTurnStartTick() (giảm Duration-- Buff/Debuff/CC + kích hoạt Poison & Burn)
            foreach (BattleUnit ally in livingPlayers)
            {
                if (ally != null && !ally.IsDead)
                {
                    ally.GetComponent<StatusEffectController>()?.OnTurnStartTick();
                }
            }

            if (turnManager.CheckBattleEnd()) return;

            // 4. Refresh lại danh sách tướng sống sau DoT, reset & kích hoạt Bị động đầu lượt
            livingPlayers = GridManager.Instance.GetAllLivingUnits(true);
            BattleUnit[] alliesArray = livingPlayers.ToArray();

            foreach (BattleUnit ally in livingPlayers)
            {
                if (ally == null || ally.IsDead) continue;

                HeroSniper sniper = ally.GetComponent<HeroSniper>();
                if (sniper != null)
                {
                    sniper.ResetTurnPassive();
                }

                HeroPaladin paladin = ally.GetComponent<HeroPaladin>();
                if (paladin != null)
                {
                    paladin.TriggerPassiveMorningLight(alliesArray);
                }
            }
        }

        // 5. Thông báo UI cập nhật AP, thẻ bài và trạng thái lượt
        turnManager.NotifyCombatLog($"LƯỢT {turnManager.TurnCount} - LƯỢT PHE TA (AP: {turnManager.CurrentAP}/{turnManager.MaxTurnCost})");
        turnManager.NotifyTurnStateUpdated();
    }

    public void UpdateState(TurnManager turnManager)
    {
    }

    public void ExitState(TurnManager turnManager)
    {
        Debug.Log("[TurnSystem] Kết thúc lượt Người Chơi.");
        turnManager.PlayerTurnDamageBuffPercent = 0f;

        if (GridManager.Instance != null)
        {
            List<BattleUnit> livingPlayers = GridManager.Instance.GetAllLivingUnits(true);
            turnManager.ResetShieldsOnEndTurn(livingPlayers);

            foreach (BattleUnit ally in livingPlayers)
            {
                if (ally != null && !ally.IsDead)
                {
                    ally.GetComponent<StatusEffectController>()?.OnTurnEndDecay(GridManager.Instance);
                }
            }
        }

        turnManager.NotifyTurnStateUpdated();
    }
}

public class EnemyTurnState : ITurnState
{
    public void EnterState(TurnManager turnManager)
    {
        if (turnManager.CheckBattleEnd()) return;

        Debug.Log($"[TurnSystem] Bắt đầu lượt Kẻ Địch (Turn {turnManager.TurnCount}).");
        turnManager.StartEnemyTurnRoutine();
    }

    public void UpdateState(TurnManager turnManager)
    {
    }

    public void ExitState(TurnManager turnManager)
    {
        Debug.Log("[TurnSystem] Kết thúc lượt Kẻ Địch.");
    }
}
