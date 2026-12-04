using System.Collections.Generic;
using UnityEngine;

public class GoblinKingBossAI : MonoBehaviour
{
    [Header("Unit & Health Bars")]
    public BattleUnit Unit;
    public StatusEffectController StatusController;
    public Animator UnitAnimator;
    public BattleUnit LastPrimaryTarget { get; private set; }
    public int LastTargetRow { get; private set; } = -1;
    public int LastTargetCol { get; private set; } = -1;
    public int Phase = 1;
    public int MaxHealthBars = 2;
    public int Phase1MaxHP = GameBalanceConfig.Phase1HP;
    public int Phase2MaxHP = GameBalanceConfig.Phase2HP;
    public int CurrentBossHP;
    public bool HasRoyalAuthority = false;

    public int CurrentPhase
    {
        get => Phase;
        set => Phase = value;
    }

    [Header("Default Position (Ô B2 = Row 1, Col 1)")]
    public int DefaultRow = 1;
    public int DefaultColumn = 1;

    [Header("Minions Management")]
    public List<BattleUnit> ActiveMinions = new List<BattleUnit>();
    public GameObject GoblinMinionPrefab;
    public EnemyStats GoblinMinionStats;

    private bool hasSummonedPhase1Minions = false;
    private bool eventsBound = false;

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

    private void OnEnable()
    {
        if (Unit == null) Unit = GetComponent<BattleUnit>();
        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();

        if (!eventsBound)
        {
            eventsBound = true;
            if (Unit != null)
            {
                Unit.OnBeforeUnitDeath += HandleBossBeforeDeath;
            }
            DamagePipeline.OnUnitDeath += OnMinionDied;
        }
    }

    private void OnDestroy()
    {
        if (eventsBound)
        {
            eventsBound = false;
            if (Unit != null)
            {
                Unit.OnBeforeUnitDeath -= HandleBossBeforeDeath;
            }
            DamagePipeline.OnUnitDeath -= OnMinionDied;
        }
    }

    /// <summary>
    /// US-060: Boss Vua Goblin chuẩn GDD (800 HP x 2 thanh máu = 1600 HP, 90 ATK, 30 DEF Phase 1, ô B2).
    /// </summary>
    public void SetupBoss()
    {
        if (Unit == null) Unit = GetComponent<BattleUnit>();
        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();

        Phase1MaxHP = GameBalanceConfig.Phase1HP;
        Phase2MaxHP = GameBalanceConfig.Phase2HP;
        MaxHealthBars = 2;
        CurrentPhase = 1;
        HasRoyalAuthority = false;

        if (Unit != null)
        {
            Unit.UnitName = "Vua Goblin (Boss)";
            Unit.MaxHP = Phase1MaxHP;
            Unit.CurrentHP = Phase1MaxHP;
            Unit.CurrentATK = GameBalanceConfig.BossATK;
            Unit.CurrentDEF = GameBalanceConfig.BossPhase1DEF;
            Unit.IsPlayerSide = false;
            Unit.Row = DefaultRow;
            Unit.Column = DefaultColumn;
        }

        CurrentBossHP = Phase1MaxHP;
        hasSummonedPhase1Minions = false;
        Debug.Log($"[Boss] Vua Goblin xuất hiện tại B2 ({DefaultRow}, {DefaultColumn}) - Phase 1: {Phase1MaxHP} HP, {GameBalanceConfig.BossATK} ATK, {GameBalanceConfig.BossPhase1DEF} DEF!");
    }

    public void RegisterExistingMinionsFromGrid()
    {
        if (GridManager.Instance == null) return;
        ActiveMinions.Clear();
        BattleUnit[,] enemyGrid = GridManager.Instance.GetGrid(false);
        for (int r = 0; r < GridManager.ROWS; r++)
        {
            for (int c = 0; c < GridManager.COLS; c++)
            {
                BattleUnit u = enemyGrid[r, c];
                if (u != null && !u.IsDead && u != Unit)
                {
                    ActiveMinions.Add(u);
                }
            }
        }
        if (ActiveMinions.Count > 0)
        {
            hasSummonedPhase1Minions = true;
        }
    }

    private bool HandleBossBeforeDeath(BattleUnit dyingUnit)
    {
        if (dyingUnit != Unit || CurrentPhase != 1)
        {
            return false;
        }

        TriggerPhase2();
        return Unit != null && !Unit.IsDead;
    }

    /// <summary>
    /// US-061: Phase 1 - Triệu hồi 3 Goblin đầu trận (nếu chưa gọi) và đánh Blast hướng về phe người chơi vào cột giữa.
    /// </summary>
    public void ExecutePhase1Action(BattleUnit centerTarget = null)
    {
        LastPrimaryTarget = null;
        LastTargetRow = -1;
        LastTargetCol = -1;
        if (Unit == null || Unit.IsDead) return;
        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();

        if (StatusController != null && StatusController.IsStunned())
        {
            Debug.Log("[Boss Phase 1] Vua Goblin đang bị Choáng (Stun), bỏ qua lượt.");
            return;
        }

        StatusController?.TriggerBleedOnAction();
        if (Unit.IsDead) return;

        if (StatusController != null && StatusController.CheckBlindMiss())
        {
            TurnManager.Instance?.NotifyCombatLog($"{Unit.UnitName} bị Mù → Đòn Blast Phase 1 TRƯỢT!");
            return;
        }

        if (!hasSummonedPhase1Minions)
        {
            RegisterExistingMinionsFromGrid();
            if (!hasSummonedPhase1Minions)
            {
                SummonMinionsIntoEmptySlots(3);
                hasSummonedPhase1Minions = true;
            }
        }

        Debug.Log("[Boss Phase 1] Vua Goblin tung đòn Blast vào cột giữa đội hình người chơi!");
        TriggerAttackAnimation();

        if (GridManager.Instance != null)
        {
            int targetCol = 1;
            int targetRow = ResolveTargetRowForPlayerSide();
            List<BattleUnit> targets = GridManager.Instance.GetBlastTargets(true, targetRow, targetCol);
            LastTargetRow = targetRow;
            LastTargetCol = targetCol;
            LastPrimaryTarget = targets.Count > 0 ? targets[0] : null;
            GridManager.Instance.ApplyBlastDamage(targetRow, targetCol, Unit.CurrentATK, targetPlayerSide: true, secondaryRatio: 0.5f);
        }
        else if (centerTarget != null && !centerTarget.IsDead)
        {
            LastPrimaryTarget = centerTarget;
            DamagePipeline.ApplyDamage(centerTarget, Unit.CurrentATK);
        }
    }

    /// <summary>
    /// US-062: Phase 2 - Chuyển sang thanh máu 2 (800 HP), dọn Goblin Phase 1, gọi 5 Goblin vào 5 ô trống, bật Uy Quyền Nhà Vua (150 DEF + CC Immunity).
    /// </summary>
    public void TriggerPhase2()
    {
        if (Unit == null || CurrentPhase >= 2) return;
        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();

        CurrentPhase = 2;
        HasRoyalAuthority = true;

        ClearPhase1Minions();

        Unit.MaxHP = Phase2MaxHP;
        Unit.CurrentHP = Phase2MaxHP;
        Unit.CurrentATK = GameBalanceConfig.BossATK;
        Unit.CurrentDEF = GameBalanceConfig.BossPhase2DEF;
        CurrentBossHP = Phase2MaxHP;

        StatusController?.AddStatus(StatusEffectType.CCImmunity, duration: 99);

        SummonMinionsIntoEmptySlots(5);

        string msg = "VUA GOBLIN SANG PHASE 2! Gọi 5 Goblin & kích hoạt UY QUYỀN NHÀ VUA (150 DEF + Miễn CC)!";
        Debug.Log($"[Boss Phase 2] {msg}");
        DamagePipeline.NotifyStatusText(Unit, "PHASE 2: UY QUYỀN!");
        TurnManager.Instance?.NotifyCombatLog(msg);
        TurnManager.Instance?.NotifyTurnStateUpdated();
    }

    /// <summary>
    /// US-062/063: Phase 2 Action - Đòn Blast nhắm giữa Tiền Tuyến (hoặc Hậu Tuyến nếu trống) + 30% gắn Stun 1 lượt.
    /// </summary>
    public void ExecutePhase2Action(BattleUnit centerTarget = null)
    {
        LastPrimaryTarget = null;
        LastTargetRow = -1;
        LastTargetCol = -1;
        if (Unit == null || Unit.IsDead) return;
        if (StatusController == null) StatusController = GetComponent<StatusEffectController>();

        if (StatusController != null && StatusController.IsStunned())
        {
            Debug.Log("[Boss Phase 2] Vua Goblin đang bị Choáng (Stun), bỏ qua lượt.");
            return;
        }

        StatusController?.TriggerBleedOnAction();
        if (Unit.IsDead) return;

        if (StatusController != null && StatusController.CheckBlindMiss())
        {
            TurnManager.Instance?.NotifyCombatLog($"{Unit.UnitName} bị Mù → Đòn Blast Phase 2 TRƯỢT!");
            return;
        }

        TriggerAttackAnimation();

        if (GridManager.Instance != null)
        {
            int targetCol = 1;
            int targetRow = ResolveTargetRowForPlayerSide();
            List<BattleUnit> targets = GridManager.Instance.GetBlastTargets(true, targetRow, targetCol);
            LastTargetRow = targetRow;
            LastTargetCol = targetCol;
            LastPrimaryTarget = targets.Count > 0 ? targets[0] : null;

            GridManager.Instance.ApplyBlastDamage(targetRow, targetCol, Unit.CurrentATK, targetPlayerSide: true, secondaryRatio: 0.5f);

            int stunnedCount = 0;
            foreach (BattleUnit t in targets)
            {
                if (t != null && !t.IsDead && Random.value < 0.30f)
                {
                    StatusEffectController targetStatus = t.GetComponent<StatusEffectController>();
                    if (targetStatus != null)
                    {
                        targetStatus.AddStatus(StatusEffectType.Stun, duration: 1);
                        if (targetStatus.IsStunned())
                        {
                            DamagePipeline.NotifyStatusText(t, "CHOÁNG 1L!");
                            stunnedCount++;
                        }
                    }
                }
            }

            if (stunnedCount > 0)
            {
                TurnManager.Instance?.NotifyCombatLog($"[Boss Phase 2] Đòn trọng kích làm {stunnedCount} Tướng bị Choáng (1 lượt)!");
            }
        }
        else if (centerTarget != null && !centerTarget.IsDead)
        {
            LastPrimaryTarget = centerTarget;
            DamagePipeline.ApplyDamage(centerTarget, Unit.CurrentATK);
            if (!centerTarget.IsDead && Random.value < 0.30f)
            {
                centerTarget.GetComponent<StatusEffectController>()?.AddStatus(StatusEffectType.Stun, duration: 1);
            }
        }
    }

    /// <summary>
    /// US-063: Phá giáp Phase 2 - Khi toàn bộ 5 đệ bị tiêu diệt thì gỡ Uy Quyền Nhà Vua, hạ DEF về 30 và gỡ CC Immunity.
    /// </summary>
    public void OnMinionDied(BattleUnit minion)
    {
        if (minion == null || minion == Unit || minion.IsPlayerSide) return;

        bool removed = ActiveMinions.Remove(minion);
        if (!removed && CurrentPhase != 2) return;

        ActiveMinions.RemoveAll(m => m == null || m.IsDead);
        Debug.Log($"[Boss] Một đệ tử bị hạ gục! Còn lại: {ActiveMinions.Count} đệ.");

        if (CurrentPhase == 2 && HasRoyalAuthority && ActiveMinions.Count == 0 && Unit != null && !Unit.IsDead)
        {
            HasRoyalAuthority = false;
            Unit.CurrentDEF = GameBalanceConfig.BossPhase1DEF;
            if (StatusController == null) StatusController = GetComponent<StatusEffectController>();
            StatusController?.RemoveStatus(StatusEffectType.CCImmunity);

            string breakMsg = "ĐÃ PHÁ GIÁP UY QUYỀN NHÀ VUA! DEF Boss giảm về 30!";
            Debug.Log($"[Boss] {breakMsg}");
            DamagePipeline.NotifyStatusText(Unit, "PHÁ GIÁP UY QUYỀN!");
            TurnManager.Instance?.NotifyCombatLog(breakMsg);
            TurnManager.Instance?.NotifyTurnStateUpdated();
        }
    }

    private int ResolveTargetRowForPlayerSide()
    {
        if (GridManager.Instance == null) return (int)GridRow.Frontline;
        BattleUnit[,] playerGrid = GridManager.Instance.GetGrid(true);
        for (int c = 0; c < GridManager.COLS; c++)
        {
            if (playerGrid[(int)GridRow.Frontline, c] != null && !playerGrid[(int)GridRow.Frontline, c].IsDead)
            {
                return (int)GridRow.Frontline;
            }
        }
        return (int)GridRow.Backline;
    }

    private void ClearPhase1Minions()
    {
        if (GridManager.Instance != null)
        {
            BattleUnit[,] enemyGrid = GridManager.Instance.GetGrid(false);
            for (int r = 0; r < GridManager.ROWS; r++)
            {
                for (int c = 0; c < GridManager.COLS; c++)
                {
                    BattleUnit existing = enemyGrid[r, c];
                    if (existing != null && existing != Unit)
                    {
                        enemyGrid[r, c] = null;
                        Destroy(existing.gameObject);
                    }
                }
            }
        }

        for (int i = 0; i < ActiveMinions.Count; i++)
        {
            if (ActiveMinions[i] != null && ActiveMinions[i] != Unit)
            {
                Destroy(ActiveMinions[i].gameObject);
            }
        }
        ActiveMinions.Clear();
    }

    private void SummonMinionsIntoEmptySlots(int maxCount)
    {
        int spawned = 0;

        if (GridManager.Instance != null)
        {
            BattleUnit[,] enemyGrid = GridManager.Instance.GetGrid(false);
            for (int r = 0; r < GridManager.ROWS && spawned < maxCount; r++)
            {
                for (int c = 0; c < GridManager.COLS && spawned < maxCount; c++)
                {
                    if (Unit != null && r == Unit.Row && c == Unit.Column) continue;
                    if (enemyGrid[r, c] != null && !enemyGrid[r, c].IsDead) continue;

                    BattleUnit minion = CreateMinionUnit(spawned + 1);
                    GridManager.Instance.PlaceUnit(minion, false, r, c);
                    ActiveMinions.Add(minion);
                    spawned++;
                }
            }
        }
        else
        {
            for (int i = 0; i < maxCount; i++)
            {
                ActiveMinions.Add(CreateMinionUnit(i + 1));
            }
        }
    }

    private BattleUnit CreateMinionUnit(int index)
    {
        Transform parentTransform = Unit != null ? Unit.transform.parent : null;
        GameObject prefabToUse = GoblinMinionPrefab != null
            ? GoblinMinionPrefab
            : (GoblinMinionStats != null ? GoblinMinionStats.EnemyPrefab : null);

        GameObject obj = prefabToUse != null
            ? Instantiate(prefabToUse, parentTransform)
            : new GameObject($"Goblin_Minion_P{CurrentPhase}_{index}");

        if (parentTransform != null)
        {
            obj.transform.SetParent(parentTransform, false);
        }

        SpriteRenderer[] renderers = obj.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].enabled = false;
        }

        BattleUnit minion = obj.GetComponent<BattleUnit>();
        if (minion == null) minion = obj.AddComponent<BattleUnit>();

        GoblinEnemyAI minionAI = obj.GetComponent<GoblinEnemyAI>();
        if (minionAI == null) minionAI = obj.AddComponent<GoblinEnemyAI>();

        StatusEffectController minionStatus = obj.GetComponent<StatusEffectController>();
        if (minionStatus == null) minionStatus = obj.AddComponent<StatusEffectController>();

        minionAI.Unit = minion;
        minionAI.StatusController = minionStatus;
        if (GoblinMinionStats != null)
        {
            minion.Initialize(GoblinMinionStats, false);
        }
        else
        {
            minionAI.SetupGoblin();
        }
        minion.UnitName = $"Đệ Goblin #{index}";
        return minion;
    }
}
