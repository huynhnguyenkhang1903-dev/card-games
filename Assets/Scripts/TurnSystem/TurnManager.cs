using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance { get; private set; }

    public ITurnState CurrentState { get; private set; }

    public BattleInitState InitState { get; private set; }
    public PlayerTurnState PlayerState { get; private set; }
    public EnemyTurnState EnemyState { get; private set; }

    [Header("Turn Settings")]
    public int TurnCount = 0;
    public int TotalTurnCost = 0;
    public int MaxTurnCost = 0;

    [Header("Runtime Combat State")]
    public float PlayerTurnDamageBuffPercent = 0f;
    public List<CardData> RegisteredCards = new List<CardData>();

    public bool IsBattleEnded { get; private set; } = false;
    public bool IsEnemyTurnExecuting { get; private set; } = false;
    public bool IsPlayerTurn => CurrentState is PlayerTurnState && !IsBattleEnded;

    public event Action OnTurnStateUpdated;
    public event Action<string> OnCombatLog;
    public event Action<bool> OnBattleEnded;
    public event Action<BattleUnit> OnEnemyActionPreparing;
    public event Action<BattleUnit> OnEnemyActionExecuted;
    public event Action<BattleUnit, BattleUnit> OnEnemyAttackTargeted;
    public event Action OnEnemyActionCompleted;

    private Coroutine enemyTurnCoroutine;

    public int CurrentAP
    {
        get => TotalTurnCost;
        set => TotalTurnCost = Mathf.Max(0, value);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitState = new BattleInitState();
        PlayerState = new PlayerTurnState();
        EnemyState = new EnemyTurnState();
    }

    private void Start()
    {
        // Chỉ tự khởi chạy nếu trên GridManager đã có sẵn đơn vị; nếu TacticalCombatUI spawn sau sẽ gọi BeginBattleLoop().
        if (GridManager.Instance != null)
        {
            int players = GridManager.Instance.GetAllLivingUnits(true).Count;
            int enemies = GridManager.Instance.GetAllLivingUnits(false).Count;
            if (players > 0 || enemies > 0)
            {
                BeginBattleLoop();
            }
        }
    }

    private void Update()
    {
        if (!IsBattleEnded)
        {
            CurrentState?.UpdateState(this);
        }
    }

    private void OnDestroy()
    {
        if (enemyTurnCoroutine != null)
        {
            StopCoroutine(enemyTurnCoroutine);
            enemyTurnCoroutine = null;
        }
        OnTurnStateUpdated = null;
        OnCombatLog = null;
        OnBattleEnded = null;
        OnEnemyActionPreparing = null;
        OnEnemyActionExecuted = null;
        OnEnemyAttackTargeted = null;
        OnEnemyActionCompleted = null;
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void BeginBattleLoop()
    {
        if (enemyTurnCoroutine != null)
        {
            StopCoroutine(enemyTurnCoroutine);
            enemyTurnCoroutine = null;
        }
        IsBattleEnded = false;
        IsEnemyTurnExecuting = false;
        PlayerTurnDamageBuffPercent = 0f;
        TurnCount = 0;
        ChangeState(InitState);
    }

    public void RegisterCombatCards(IEnumerable<CardData> cards)
    {
        RegisteredCards.Clear();
        if (cards == null) return;
        foreach (CardData c in cards)
        {
            if (c != null && !RegisteredCards.Contains(c))
            {
                RegisteredCards.Add(c);
            }
        }
    }

    public void ChangeState(ITurnState newState)
    {
        if (newState == null || IsBattleEnded) return;

        CurrentState?.ExitState(this);
        if (IsBattleEnded) return;

        CurrentState = newState;
        CurrentState.EnterState(this);
    }

    /// <summary>
    /// US-026: Logic Đầu Lượt - Tự động cập nhật Total Turn Cost dựa vào tổng APContribution của các tướng còn sống.
    /// </summary>
    public void RecalculateTurnCost(IEnumerable<BattleUnit> livingUnits)
    {
        int sumAP = 0;
        if (livingUnits != null)
        {
            foreach (BattleUnit u in livingUnits)
            {
                if (u != null && !u.IsDead)
                {
                    sumAP += u.APContribution;
                }
            }
        }
        TotalTurnCost = sumAP;
        MaxTurnCost = sumAP;
        Debug.Log($"[TurnManager] Cập nhật Total Turn Cost đầu lượt: {TotalTurnCost} AP.");
    }

    /// <summary>
    /// US-027: Logic Đầu Lượt - Giảm Cooldown các thẻ kỹ năng đi 1 lượt.
    /// </summary>
    public void ReduceSkillCooldowns(IEnumerable<CardData> handCards)
    {
        if (handCards == null) return;
        foreach (CardData card in handCards)
        {
            if (card != null && card.CurrentCooldown > 0)
            {
                card.CurrentCooldown--;
                Debug.Log($"[TurnManager] Giảm Cooldown thẻ '{card.CardName}', còn: {card.CurrentCooldown}.");
            }
        }
    }

    /// <summary>
    /// US-032: Tự động reset lớp Shield (Giáp ảo) về 0 khi kết thúc lượt.
    /// </summary>
    public void ResetShieldsOnEndTurn(IEnumerable<BattleUnit> allUnits)
    {
        if (allUnits == null) return;
        foreach (BattleUnit u in allUnits)
        {
            DamagePipeline.ResetTurnShield(u);
        }
    }

    public void EndPlayerTurn()
    {
        if (IsBattleEnded || IsEnemyTurnExecuting) return;
        if (CurrentState is PlayerTurnState)
        {
            ChangeState(EnemyState);
        }
    }

    public void EndEnemyTurn()
    {
        if (IsBattleEnded) return;
        if (CurrentState is EnemyTurnState)
        {
            TurnCount++;
            ChangeState(PlayerState);
        }
    }

    public void StartEnemyTurnRoutine()
    {
        if (enemyTurnCoroutine != null)
        {
            StopCoroutine(enemyTurnCoroutine);
        }
        enemyTurnCoroutine = StartCoroutine(ExecuteEnemyTurnCoroutine());
    }

    private IEnumerator ExecuteEnemyTurnCoroutine()
    {
        IsEnemyTurnExecuting = true;
        NotifyCombatLog("LƯỢT PHE ĐỊCH - Quái vật đang chuẩn bị hành động...");
        NotifyTurnStateUpdated();

        if (GridManager.Instance != null)
        {
            // 1. Đầu lượt địch: chạy OnTurnStartTick() (giảm Duration-- Buff/Debuff/CC + kích hoạt Poison & Burn)
            List<BattleUnit> initialEnemies = GridManager.Instance.GetAllLivingUnits(false);
            foreach (BattleUnit enemy in initialEnemies)
            {
                if (enemy != null && !enemy.IsDead)
                {
                    enemy.GetComponent<StatusEffectController>()?.OnTurnStartTick();
                }
            }
            NotifyTurnStateUpdated();
            if (CheckBattleEnd())
            {
                OnEnemyActionCompleted?.Invoke();
                IsEnemyTurnExecuting = false;
                enemyTurnCoroutine = null;
                yield break;
            }

            // Nghỉ ngắn đầu lượt địch để người chơi kịp quan sát chuyển pha
            yield return new WaitForSeconds(0.35f);
            if (IsBattleEnded)
            {
                OnEnemyActionCompleted?.Invoke();
                IsEnemyTurnExecuting = false;
                enemyTurnCoroutine = null;
                yield break;
            }

            // 2. Coroutine hành động tuần tự từng quái/Boss (Telegraph -> Lunge/Đánh -> Nghỉ hậu chiêu)
            foreach (BattleUnit enemy in initialEnemies)
            {
                if (IsBattleEnded) break;
                if (enemy == null || enemy.IsDead) continue;

                StatusEffectController status = enemy.GetComponent<StatusEffectController>();
                if (status != null && status.IsStunned())
                {
                    OnEnemyActionPreparing?.Invoke(enemy);
                    NotifyCombatLog($"{enemy.UnitName} bị Choáng — bỏ qua lượt!");
                    yield return new WaitForSeconds(0.55f);
                    OnEnemyActionCompleted?.Invoke();
                    if (IsBattleEnded)
                    {
                        IsEnemyTurnExecuting = false;
                        enemyTurnCoroutine = null;
                        yield break;
                    }
                    continue;
                }

                GoblinKingBossAI bossAI = enemy.GetComponent<GoblinKingBossAI>();
                GoblinEnemyAI goblinAI = enemy.GetComponent<GoblinEnemyAI>();

                // Pha 1: Lấy đà / Định vị (Telegraph)
                OnEnemyActionPreparing?.Invoke(enemy);
                string preparingMsg = bossAI != null
                    ? (bossAI.CurrentPhase >= 2
                        ? $"{enemy.UnitName} [PHASE 2] chuẩn bị tung đòn Blast (30% Choáng)!"
                        : $"{enemy.UnitName} [PHASE 1] chuẩn bị tung đòn Blast!")
                    : $"{enemy.UnitName} đang nhắm mục tiêu...";
                NotifyCombatLog(preparingMsg);
                yield return new WaitForSeconds(0.35f);

                if (IsBattleEnded || enemy == null || enemy.IsDead)
                {
                    OnEnemyActionCompleted?.Invoke();
                    if (IsBattleEnded)
                    {
                        IsEnemyTurnExecuting = false;
                        enemyTurnCoroutine = null;
                        yield break;
                    }
                    continue;
                }

                List<BattleUnit> livingPlayers = GridManager.Instance.GetAllLivingUnits(true);
                if (livingPlayers.Count == 0)
                {
                    OnEnemyActionCompleted?.Invoke();
                    CheckBattleEnd();
                    break;
                }

                // Pha 2: Tung chiêu (phát event Lunge đồng thời gọi AI ra đòn & truyền đúng mục tiêu chính)
                if (bossAI != null)
                {
                    bool wasPhase2 = bossAI.CurrentPhase >= 2;
                    if (wasPhase2)
                    {
                        bossAI.ExecutePhase2Action();
                    }
                    else
                    {
                        bossAI.ExecutePhase1Action();
                    }

                    if (bossAI.LastPrimaryTarget != null || bossAI.LastTargetRow >= 0)
                    {
                        NotifyCombatLog(wasPhase2
                            ? $"{enemy.UnitName} [PHASE 2] giáng đòn Blast ({enemy.CurrentATK} ATK + 30% Choáng)!"
                            : $"{enemy.UnitName} [PHASE 1] tung đòn Blast ({enemy.CurrentATK} ATK) vào đội hình phe ta!");
                        OnEnemyActionExecuted?.Invoke(enemy);
                        OnEnemyAttackTargeted?.Invoke(enemy, bossAI.LastPrimaryTarget);
                    }
                }
                else if (goblinAI != null)
                {
                    goblinAI.ExecuteAITurn(livingPlayers.ToArray());
                    if (goblinAI.LastPrimaryTarget != null)
                    {
                        NotifyCombatLog($"{enemy.UnitName} tập kích mục tiêu yếu máu nhất ({enemy.CurrentATK} ATK)!");
                        OnEnemyActionExecuted?.Invoke(enemy);
                        OnEnemyAttackTargeted?.Invoke(enemy, goblinAI.LastPrimaryTarget);
                    }
                }
                else
                {
                    status?.TriggerBleedOnAction();
                    if (!enemy.IsDead)
                    {
                        if (status != null && status.CheckBlindMiss())
                        {
                            NotifyCombatLog($"{enemy.UnitName} bị Mù → Đòn đánh TRƯỢT!");
                        }
                        else
                        {
                            BattleUnit fallbackTarget = FindFallbackTarget(enemy, livingPlayers);
                            if (fallbackTarget != null)
                            {
                                OnEnemyActionExecuted?.Invoke(enemy);
                                OnEnemyAttackTargeted?.Invoke(enemy, fallbackTarget);
                                DamagePipeline.ApplyDamage(fallbackTarget, enemy.CurrentATK);
                                NotifyCombatLog($"{enemy.UnitName} tấn công {fallbackTarget.UnitName} ({enemy.CurrentATK} ATK)!");
                            }
                        }
                    }
                }

                NotifyTurnStateUpdated();
                if (CheckBattleEnd())
                {
                    OnEnemyActionCompleted?.Invoke();
                    IsEnemyTurnExecuting = false;
                    enemyTurnCoroutine = null;
                    yield break;
                }

                // Pha 3: Nghỉ hậu chiêu (bắt buộc cho cả con cuối / Boss để kịp xem Lunge, rung ô, sát thương & tên chiêu)
                yield return new WaitForSeconds(0.75f);
                OnEnemyActionCompleted?.Invoke();
                if (IsBattleEnded)
                {
                    IsEnemyTurnExecuting = false;
                    enemyTurnCoroutine = null;
                    yield break;
                }
            }

            // 3. Cuối lượt địch: Reset Shield, lây lan Burn & Decay Stack DoT phe địch
            List<BattleUnit> remainingEnemies = GridManager.Instance.GetAllLivingUnits(false);
            ResetShieldsOnEndTurn(remainingEnemies);
            foreach (BattleUnit enemy in remainingEnemies)
            {
                if (enemy != null && !enemy.IsDead)
                {
                    enemy.GetComponent<StatusEffectController>()?.OnTurnEndDecay(GridManager.Instance);
                }
            }

            // 4. Hiệu ứng môi trường Ải 2 (Hầm lửa Rực cháy): cuối mỗi vòng gắn +1 tầng Thiêu đốt (Burn) cho 1 đơn vị ngẫu nhiên
            if (!IsBattleEnded && BattleSessionData.StageIndex == 1)
            {
                TriggerStage2FireEnvironment();
                yield return new WaitForSeconds(0.60f);
            }
        }

        OnEnemyActionCompleted?.Invoke();
        IsEnemyTurnExecuting = false;
        enemyTurnCoroutine = null;

        if (!CheckBattleEnd())
        {
            EndEnemyTurn();
        }
    }

    private void TriggerStage2FireEnvironment()
    {
        if (GridManager.Instance == null) return;

        List<BattleUnit> allLiving = new List<BattleUnit>();
        allLiving.AddRange(GridManager.Instance.GetAllLivingUnits(true));
        allLiving.AddRange(GridManager.Instance.GetAllLivingUnits(false));
        if (allLiving.Count == 0) return;

        BattleUnit victim = allLiving[UnityEngine.Random.Range(0, allLiving.Count)];
        StatusEffectController status = victim.GetComponent<StatusEffectController>();
        if (status != null)
        {
            status.AddStatus(StatusEffectType.Burn, duration: 2, stack: 1);
            DamagePipeline.NotifyStatusText(victim, "+1 THIÊU ĐỐT (Ải)");
            NotifyCombatLog($"[Hầm Lửa Rực Cháy] Tàn lửa rơi trúng {victim.UnitName}, gắn +1 tầng Thiêu Đốt (Burn)!");
            NotifyTurnStateUpdated();
        }
    }

    private BattleUnit FindFallbackTarget(BattleUnit attacker, List<BattleUnit> livingPlayers)
    {
        if (GridManager.Instance == null) return livingPlayers.Count > 0 ? livingPlayers[0] : null;
        foreach (BattleUnit p in livingPlayers)
        {
            if (GridManager.Instance.IsValidSingleTarget(attacker, p, ignoreFrontline: false))
            {
                return p;
            }
        }
        return livingPlayers.Count > 0 ? livingPlayers[0] : null;
    }

    public bool CheckBattleEnd()
    {
        if (IsBattleEnded) return true;
        if (GridManager.Instance == null) return false;

        int alivePlayers = GridManager.Instance.GetAllLivingUnits(true).Count;
        int aliveEnemies = GridManager.Instance.GetAllLivingUnits(false).Count;

        if (aliveEnemies == 0)
        {
            IsBattleEnded = true;
            IsEnemyTurnExecuting = false;
            NotifyCombatLog("CHIẾN THẮNG! Toàn bộ kẻ địch đã bị tiêu diệt!");
            NotifyTurnStateUpdated();
            OnBattleEnded?.Invoke(true);
            return true;
        }

        if (alivePlayers == 0)
        {
            IsBattleEnded = true;
            IsEnemyTurnExecuting = false;
            NotifyCombatLog("THẤT BẠI! Toàn bộ đội hình phe ta đã gục ngã...");
            NotifyTurnStateUpdated();
            OnBattleEnded?.Invoke(false);
            return true;
        }

        return false;
    }

    public void NotifyTurnStateUpdated()
    {
        OnTurnStateUpdated?.Invoke();
    }

    public void NotifyCombatLog(string message)
    {
        if (!string.IsNullOrEmpty(message))
        {
            OnCombatLog?.Invoke(message);
        }
    }
}
