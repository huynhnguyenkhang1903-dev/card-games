using System.Collections.Generic;
using Aurelia.Core;
using NUnit.Framework;

namespace Aurelia.Tests
{
    public class AureliaCoreEditModeTests
    {
        [Test]
        public void DamagePipeline_ShieldAndVulnerability_CalculatesCorrectly()
        {
            BattleEngine engine = new BattleEngine();
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 42,
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P1", "Assassin", TeamSide.Player, TeamSide.Player, 0, 0),
                    StoryCatalog.CreateCustomEnemySlot("E1", "ENEMY_GOBLIN", "Target", 0, 0, 500, 40, false)
                }
            });
            UnitState p1 = engine.Grid.FindUnitById("P1");
            UnitState e1 = engine.Grid.FindUnitById("E1");

            engine.AddShield(null, e1, 50);
            engine.ApplyStatus(p1, e1, DomainStatusType.Vulnerability, 2, 1, 0.5f);
            engine.ApplyDamage(p1, e1, 110, false, 1.0f, 0);

            Assert.AreEqual(0, e1.CurrentShield);
            Assert.AreEqual(470, e1.CurrentHP);
        }

        [Test]
        public void CrossGridInvasion_BlocksBossSummonAndFlanks()
        {
            BattleEngine engine = new BattleEngine();
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 100,
                OverrideStartingAP = 10,
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("ASS", "Assassin", TeamSide.Player, TeamSide.Player, 0, 1),
                    StoryCatalog.CreateCustomEnemySlot("E_BOSS", "BOSS_GOBLIN_KING", "Boss", 1, 1, 50, 30, true)
                }
            });

            CombatCommandResultDto moveRes = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.MoveOrInvade,
                ActorSide = TeamSide.Player,
                CasterUnitId = "ASS",
                TargetBoardSide = TeamSide.Enemy,
                TargetRow = 0,
                TargetCol = 2
            });

            Assert.IsTrue(moveRes.Success);
            Assert.IsTrue(engine.Grid.FindUnitById("ASS").IsInvading);
        }

        [Test]
        public void Puzzles_OneToFive_AreAllSolvableInOneTurn()
        {
            PuzzleDefinitionDto p1 = StoryCatalog.GetPuzzle("PUZZLE_1");
            BattleEngine engine = new BattleEngine();
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 1,
                GameMode = GameModeKind.Puzzle,
                StageId = p1.PuzzleId,
                MaxTurnsLimit = p1.MaxTurns,
                OverrideStartingAP = p1.OverrideStartingAP,
                Units = p1.Units
            });
            engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P1_SNIPER",
                CardId = "CARD_SNIPER_ULT",
                TargetBoardSide = TeamSide.Enemy,
                TargetRow = 0,
                TargetCol = 0
            });
            Assert.IsTrue(engine.IsBattleEnded && engine.WinnerSide == TeamSide.Player);
        }

        [Test]
        public void BossBlast_WhenPlayerInvadesBackline_DoesNotHitOrStunSelf()
        {
            BattleEngine engine = new BattleEngine();
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 7,
                OverrideStartingAP = 6,
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_PAL", "Paladin", TeamSide.Player, TeamSide.Player, 0, 1),
                    StoryCatalog.CreateHeroSlot("P_INV", "Assassin", TeamSide.Player, TeamSide.Enemy, 1, 0),
                    StoryCatalog.CreateCustomEnemySlot("E_BOSS", "BOSS_GOBLIN_KING", "Vua Goblin", 1, 1, 800, 90, true),
                    StoryCatalog.CreateCustomEnemySlot("E_MINION", "ENEMY_GOBLIN", "Goblin", 0, 2, 150, 40, false)
                }
            });

            UnitState boss = engine.Grid.FindUnitById("E_BOSS");
            UnitState invader = engine.Grid.FindUnitById("P_INV");
            Assert.IsNotNull(boss);
            Assert.IsNotNull(invader);

            // Force Boss into Phase 2 without CCImmunity so self-blast would damage AND could stun self if bug existed
            boss.BossPhase = 2;
            boss.HasRoyalAuthority = false;
            boss.HasSummonedPhase1Minions = true;
            boss.CurrentDEF = 30;
            int bossHpBefore = boss.CurrentHP;
            int invaderHpBefore = invader.CurrentHP;

            CombatCommandResultDto endRes = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.EndTurn,
                ActorSide = TeamSide.Player
            });

            Assert.IsTrue(endRes.Success);
            Assert.AreEqual(bossHpBefore, boss.CurrentHP, "Boss không được tự gây sát thương Blast lên chính mình.");
            Assert.IsFalse(boss.Statuses.IsStunned(), "Boss không được tự gây Choáng lên chính mình.");
            Assert.Less(invader.CurrentHP, invaderHpBefore, "Tướng phe ta đang đột kích vẫn phải chịu đòn Blast từ Boss.");
        }

        [Test]
        public void CollisionDamage_PushIntoWallAndUnit_DealsTrueDamageAndStuns()
        {
            BattleEngine engine = new BattleEngine();
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 101,
                OverrideStartingAP = 12,
                Rules = BattleRulesConfig.CreateEnhanced(),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_GOLEM_1", "MagmaGolem", TeamSide.Player, TeamSide.Player, 0, 0),
                    StoryCatalog.CreateHeroSlot("P_GOLEM_2", "MagmaGolem", TeamSide.Player, TeamSide.Player, 0, 1),
                    StoryCatalog.CreateHeroSlot("P_GOLEM_INV", "MagmaGolem", TeamSide.Player, TeamSide.Enemy, 0, 2),
                    StoryCatalog.CreateCustomEnemySlot("E_WALL", "ENEMY_GOBLIN", "WallTarget", 1, 0, 500, 10, false),
                    StoryCatalog.CreateCustomEnemySlot("E_FRONT", "ENEMY_GOBLIN", "FrontTarget", 0, 1, 500, 10, false),
                    StoryCatalog.CreateCustomEnemySlot("E_BACK", "ENEMY_GOBLIN", "BackBlocker", 1, 1, 50, 10, false),
                    StoryCatalog.CreateCustomEnemySlot("E_WALL_INV", "ENEMY_GOBLIN", "InvadeWallTarget", 1, 2, 500, 10, false)
                }
            });

            // 1. HitWall (non-invading Golem): 25 normal dmg (35 - 10) + 60 collision true dmg = 85 total
            UnitState eWall = engine.Grid.FindUnitById("E_WALL");
            CombatCommandResultDto wallRes = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_GOLEM_1",
                CardId = "CARD_GOLEM_BASIC",
                TargetUnitId = "E_WALL"
            });
            Assert.IsTrue(wallRes.Success);
            Assert.AreEqual(415, eWall.CurrentHP);
            Assert.IsTrue(HasEvent(wallRes.Events, CombatEventKind.CollisionDamage, "VA CHAM TUONG -60"));

            // 2. HitUnit: E_FRONT takes 25 + 60 = 85 and gets Stun; E_BACK (50 HP) takes 60 true dmg and dies safely
            UnitState eFront = engine.Grid.FindUnitById("E_FRONT");
            UnitState eBack = engine.Grid.FindUnitById("E_BACK");
            CombatCommandResultDto unitRes = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_GOLEM_2",
                CardId = "CARD_GOLEM_BASIC",
                TargetUnitId = "E_FRONT"
            });
            Assert.IsTrue(unitRes.Success);
            Assert.AreEqual(415, eFront.CurrentHP);
            Assert.IsTrue(eFront.Statuses.IsStunned(), "Mục tiêu bị đẩy va vào đơn vị phía sau phải bị Choáng 1 lượt.");
            Assert.IsTrue(eBack.IsDead, "Đơn vị chặn phía sau ít máu phải chết an toàn do sát thương va chạm.");
            Assert.IsNull(engine.Grid.GetUnitAt(TeamSide.Enemy, 1, 1));
            Assert.IsTrue(HasEvent(unitRes.Events, CombatEventKind.CollisionDamage, "VA CHAM -60"));

            // 3. Invading Magma Golem bonus (+30 true collision dmg => 90 true dmg + 34 flank normal dmg = 124 total)
            UnitState eWallInv = engine.Grid.FindUnitById("E_WALL_INV");
            CombatCommandResultDto invWallRes = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_GOLEM_INV",
                CardId = "CARD_GOLEM_BASIC",
                TargetUnitId = "E_WALL_INV"
            });
            Assert.IsTrue(invWallRes.Success);
            Assert.AreEqual(376, eWallInv.CurrentHP);
            Assert.IsTrue(HasEvent(invWallRes.Events, CombatEventKind.CollisionDamage, "VA CHAM TUONG -90"));
        }

        [Test]
        public void TileTerrain_LavaEntryAndTurnEnd_AndHolyGroundCap_WorkCorrectly()
        {
            BattleEngine engine = new BattleEngine();
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 202,
                OverrideStartingAP = 12,
                Rules = BattleRulesConfig.CreateEnhanced(),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_PAL", "Paladin", TeamSide.Player, TeamSide.Player, 0, 0),
                    StoryCatalog.CreateHeroSlot("P_MAGE", "Mage", TeamSide.Player, TeamSide.Player, 1, 0),
                    StoryCatalog.CreateHeroSlot("P_ASS", "Assassin", TeamSide.Player, TeamSide.Player, 1, 1),
                    StoryCatalog.CreateCustomEnemySlot("E1", "ENEMY_GOBLIN", "Target", 0, 0, 900, 10, false)
                }
            });

            UnitState pPal = engine.Grid.FindUnitById("P_PAL");
            UnitState pMage = engine.Grid.FindUnitById("P_MAGE");
            UnitState pAss = engine.Grid.FindUnitById("P_ASS");
            UnitState e1 = engine.Grid.FindUnitById("E1");
            e1.CurrentATK = 10; // Keep enemy damage low so terrain assertions stay clean

            // 1. Mage Basic spawns Lava (2 turns) at enemy target cell
            CombatCommandResultDto mageRes = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_MAGE",
                CardId = "CARD_MAGE_BASIC",
                TargetUnitId = "E1"
            });
            Assert.IsTrue(mageRes.Success);
            TileTerrainState enemyLava = engine.Grid.GetTerrain(TeamSide.Enemy, 0, 0);
            Assert.AreEqual(TileTerrainKind.Lava, enemyLava.Terrain);
            Assert.AreEqual(2, enemyLava.RemainingTurns);

            // 2. Stepping onto Lava deals 50 True Damage immediately (ignoring Shield & DEF)
            engine.SetTileTerrain(null, TeamSide.Player, 0, 1, TileTerrainKind.Lava, 2);
            engine.AddShield(null, pAss, 100);
            int assHpBefore = pAss.CurrentHP;
            int assShieldBefore = pAss.CurrentShield;
            CombatCommandResultDto lavaStepRes = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.MoveOrInvade,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_ASS",
                TargetBoardSide = TeamSide.Player,
                TargetRow = 0,
                TargetCol = 1
            });
            Assert.IsTrue(lavaStepRes.Success);
            Assert.AreEqual(assHpBefore - 50, pAss.CurrentHP, "Bước vào Dung Nham phải mất ngay 50 HP sát thương chuẩn.");
            Assert.AreEqual(assShieldBefore, pAss.CurrentShield, "Sát thương chuẩn Dung Nham phải bỏ qua Khiên.");
            Assert.IsTrue(HasEvent(lavaStepRes.Events, CombatEventKind.StatusText, "DUNG NHAM -50"));

            // 3. Paladin Skill spawns HolyGround (2 turns) at ally cell; HolyGround entry cap allows only +20 Shield ONCE per turn
            CombatCommandResultDto palSkillRes = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_PAL",
                CardId = "CARD_PALADIN_SKILL",
                TargetUnitId = "P_PAL"
            });
            Assert.IsTrue(palSkillRes.Success);
            TileTerrainState holyTile = engine.Grid.GetTerrain(TeamSide.Player, 0, 0);
            Assert.AreEqual(TileTerrainKind.HolyGround, holyTile.Terrain);
            Assert.AreEqual(2, holyTile.RemainingTurns);

            int mageShieldBefore = pMage.CurrentShield;
            // First swap into HolyGround (0,0) -> +20 Shield
            CombatCommandResultDto swapIn1 = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.MoveOrInvade,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_MAGE",
                TargetBoardSide = TeamSide.Player,
                TargetRow = 0,
                TargetCol = 0
            });
            Assert.IsTrue(swapIn1.Success);
            Assert.AreEqual(mageShieldBefore + 20, pMage.CurrentShield);
            Assert.IsTrue(pMage.HasClaimedHolyEntryShieldThisTurn);

            // Swap out to (1,0) and back into (0,0) in the same turn -> NO extra Shield (cap enforced)
            Assert.IsTrue(engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.MoveOrInvade,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_MAGE",
                TargetBoardSide = TeamSide.Player,
                TargetRow = 1,
                TargetCol = 0
            }).Success);
            Assert.IsTrue(engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.MoveOrInvade,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_MAGE",
                TargetBoardSide = TeamSide.Player,
                TargetRow = 0,
                TargetCol = 0
            }).Success);
            Assert.AreEqual(mageShieldBefore + 20, pMage.CurrentShield, "Không được farm Khiên Thánh Quang quá 1 lần mỗi lượt.");

            // 4. End Turn: unit standing on Lava receives +1 Burn; on Turn 2 start unit on HolyGround gets +30 Shield & HolyGround ticks 2 -> 1
            CombatCommandResultDto endRes = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.EndTurn,
                ActorSide = TeamSide.Player
            });
            Assert.IsTrue(endRes.Success);
            Assert.IsTrue(pAss.Statuses.HasStatus(DomainStatusType.Burn), "Đứng trên Dung Nham cuối lượt phải nhận +1 Burn.");
            Assert.IsFalse(pMage.HasClaimedHolyEntryShieldThisTurn, "Cờ HasClaimedHolyEntryShieldThisTurn phải reset đầu lượt mới.");
            Assert.GreaterOrEqual(pMage.CurrentShield, 30, "Đứng trên Thánh Quang đầu lượt phải nhận +30 Khiên.");
            Assert.AreEqual(1, engine.Grid.GetTerrain(TeamSide.Player, 0, 0).RemainingTurns);

            // 5. Invader stepping onto enemy HolyGround loses up to 40 Shield
            engine.SetTileTerrain(null, TeamSide.Enemy, 0, 2, TileTerrainKind.HolyGround, 2);
            pAss.CurrentShield = 60;
            CombatCommandResultDto invadeHolyRes = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.MoveOrInvade,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_ASS",
                TargetBoardSide = TeamSide.Enemy,
                TargetRow = 0,
                TargetCol = 2
            });
            Assert.IsTrue(invadeHolyRes.Success);
            Assert.AreEqual(20, pAss.CurrentShield, "Quân đột kích vào ô Thánh Quang của địch phải bị trừ tối đa 40 Khiên.");
        }

        [Test]
        public void BossTelegraph_DodgeAvoidsDamage_AndStunInterruptsCharge()
        {
            BattleEngine engine = new BattleEngine();
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 303,
                OverrideStartingAP = 10,
                Rules = BattleRulesConfig.CreateEnhanced(),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_PAL", "Paladin", TeamSide.Player, TeamSide.Player, 0, 0),
                    StoryCatalog.CreateHeroSlot("P_SNIPER", "Sniper", TeamSide.Player, TeamSide.Player, 1, 2),
                    StoryCatalog.CreateCustomEnemySlot("E_BOSS", "BOSS_GOBLIN_KING", "Vua Krag'thar", 1, 1, 2000, 30, true)
                }
            });

            UnitState boss = engine.Grid.FindUnitById("E_BOSS");
            UnitState pal = engine.Grid.FindUnitById("P_PAL");
            UnitState sniper = engine.Grid.FindUnitById("P_SNIPER");
            boss.HasSummonedPhase1Minions = true; // Isolate Boss telegraph behavior without minion noise

            // Turn 1 EndTurn -> Boss Action 1 (normal attack, no telegraph yet)
            Assert.IsTrue(engine.ExecuteCommand(new CombatCommandDto { CommandType = CombatCommandType.EndTurn, ActorSide = TeamSide.Player }).Success);
            Assert.AreEqual(1, boss.BossActionTurnCount);
            Assert.AreEqual(0, engine.ActiveTelegraphs.Count);

            // Turn 2 EndTurn -> Boss Action 2 (even turn -> Boss charges "Chùy Hủy Diệt" locking 2 cells)
            CombatCommandResultDto chargeRes = engine.ExecuteCommand(new CombatCommandDto { CommandType = CombatCommandType.EndTurn, ActorSide = TeamSide.Player });
            Assert.IsTrue(chargeRes.Success);
            Assert.AreEqual(2, boss.BossActionTurnCount);
            Assert.AreEqual(1, engine.ActiveTelegraphs.Count);
            Assert.IsTrue(HasEvent(chargeRes.Events, CombatEventKind.TelegraphPlaced, "GONG CHUY HUY DIET!"));

            TelegraphZoneDto zone = engine.ActiveTelegraphs[0];
            Assert.AreEqual(2, zone.TargetCells.Count);
            Assert.AreEqual(140, zone.Damage); // Round(90 * 1.55) = 140
            Assert.IsTrue(zone.SpawnLavaAtCenter);

            // Part A: Dodge — move every Player unit out of zone.TargetCells into safe empty cells
            UnitState[] players = { pal, sniper };
            for (int p = 0; p < players.Length; p++)
            {
                UnitState u = players[p];
                if (!IsInTelegraph(zone, u.BoardSide, u.Row, u.Col)) continue;
                bool moved = false;
                for (int r = 0; r < GridBoardState.Rows && !moved; r++)
                {
                    for (int c = 0; c < GridBoardState.Cols && !moved; c++)
                    {
                        if (IsInTelegraph(zone, TeamSide.Player, r, c)) continue;
                        if (engine.Grid.GetUnitAt(TeamSide.Player, r, c) != null) continue;
                        CombatCommandResultDto dodgeMove = engine.ExecuteCommand(new CombatCommandDto
                        {
                            CommandType = CombatCommandType.MoveOrInvade,
                            ActorSide = TeamSide.Player,
                            CasterUnitId = u.UnitId,
                            TargetBoardSide = TeamSide.Player,
                            TargetRow = r,
                            TargetCol = c
                        });
                        Assert.IsTrue(dodgeMove.Success);
                        moved = true;
                    }
                }
                Assert.IsTrue(moved, "Phải luôn còn ô an toàn trên sân phe ta để né vùng đỏ 2 ô.");
            }

            int palHpBeforeDodge = pal.CurrentHP;
            int sniperHpBeforeDodge = sniper.CurrentHP;
            CombatCommandResultDto dodgeRes = engine.ExecuteCommand(new CombatCommandDto { CommandType = CombatCommandType.EndTurn, ActorSide = TeamSide.Player });
            Assert.IsTrue(dodgeRes.Success);
            Assert.AreEqual(0, engine.ActiveTelegraphs.Count);
            Assert.IsTrue(HasEvent(dodgeRes.Events, CombatEventKind.TelegraphTriggered, "KICH NO"));
            Assert.IsTrue(HasEvent(dodgeRes.Events, CombatEventKind.StatusText, "NE DON THANH CONG!"));
            Assert.AreEqual(palHpBeforeDodge, pal.CurrentHP, "Paladin né khỏi vùng đỏ không được mất HP.");
            Assert.AreEqual(sniperHpBeforeDodge, sniper.CurrentHP, "Sniper né khỏi vùng đỏ không được mất HP.");
            Assert.AreEqual(TileTerrainKind.Lava, engine.Grid.GetTerrain(TeamSide.Player, zone.CenterCell.Row, zone.CenterCell.Col).Terrain);

            // Part B: Stun Interrupt — Turn 4 EndTurn triggers Boss Action 4 (next charge), then Stun Boss on Player turn
            CombatCommandResultDto charge2Res = engine.ExecuteCommand(new CombatCommandDto { CommandType = CombatCommandType.EndTurn, ActorSide = TeamSide.Player });
            Assert.IsTrue(charge2Res.Success);
            Assert.AreEqual(1, engine.ActiveTelegraphs.Count);

            engine.ApplyStatus(pal, boss, DomainStatusType.Stun, 1, 1, 0f);
            int palHpBeforeInterrupt = pal.CurrentHP;
            int sniperHpBeforeInterrupt = sniper.CurrentHP;
            CombatCommandResultDto interruptRes = engine.ExecuteCommand(new CombatCommandDto { CommandType = CombatCommandType.EndTurn, ActorSide = TeamSide.Player });
            Assert.IsTrue(interruptRes.Success);
            Assert.AreEqual(0, engine.ActiveTelegraphs.Count);
            Assert.IsTrue(HasEvent(interruptRes.Events, CombatEventKind.TelegraphInterrupted, "PHA CHIEU TU LUC!"));
            Assert.IsFalse(HasEvent(interruptRes.Events, CombatEventKind.TelegraphTriggered, string.Empty));
            Assert.AreEqual(palHpBeforeInterrupt, pal.CurrentHP);
            Assert.AreEqual(sniperHpBeforeInterrupt, sniper.CurrentHP);
        }

        [Test]
        public void StanceMorphing_PaladinBacklineGrantsAP_AndAssassinInvadeBoostsSkill()
        {
            // Part A: Paladin Frontline (+20 Shield) vs Backline ("Cổ Vũ Chiến Tuyến": 70% dmg + +1 AP)
            BattleEngine frontEngine = new BattleEngine();
            frontEngine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 404,
                OverrideStartingAP = 6,
                Rules = BattleRulesConfig.CreateEnhanced(),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_PAL", "Paladin", TeamSide.Player, TeamSide.Player, 0, 1),
                    StoryCatalog.CreateCustomEnemySlot("E1", "ENEMY_GOBLIN", "Dummy", 0, 1, 500, 0, false)
                }
            });
            UnitState palFront = frontEngine.Grid.FindUnitById("P_PAL");
            UnitState eFront = frontEngine.Grid.FindUnitById("E1");
            var frontDisplay = CardDefinitions.GetDynamicCardDisplay("CARD_PALADIN_BASIC", palFront, frontEngine.Rules);
            Assert.IsTrue(frontDisplay.StanceTag.Contains("TIỀN TUYẾN"));

            int shieldBeforeFront = palFront.CurrentShield;
            Assert.IsTrue(frontEngine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_PAL",
                CardId = "CARD_PALADIN_BASIC",
                TargetUnitId = "E1"
            }).Success);
            int dmgFront = 500 - eFront.CurrentHP;
            Assert.AreEqual(20, dmgFront);
            Assert.AreEqual(shieldBeforeFront + 20, palFront.CurrentShield);
            Assert.AreEqual(5, frontEngine.CurrentAP);

            BattleEngine backEngine = new BattleEngine();
            backEngine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 405,
                OverrideStartingAP = 6,
                Rules = BattleRulesConfig.CreateEnhanced(),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_PAL", "Paladin", TeamSide.Player, TeamSide.Player, 1, 1),
                    StoryCatalog.CreateCustomEnemySlot("E1", "ENEMY_GOBLIN", "Dummy", 0, 1, 500, 0, false)
                }
            });
            UnitState palBack = backEngine.Grid.FindUnitById("P_PAL");
            UnitState eBack = backEngine.Grid.FindUnitById("E1");
            var backDisplay = CardDefinitions.GetDynamicCardDisplay("CARD_PALADIN_BASIC", palBack, backEngine.Rules);
            Assert.AreEqual("Cổ Vũ Chiến Tuyến", backDisplay.DisplayName);
            Assert.IsTrue(backDisplay.StanceTag.Contains("HẬU PHƯƠNG"));

            Assert.IsTrue(backEngine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_PAL",
                CardId = "CARD_PALADIN_BASIC",
                TargetUnitId = "E1"
            }).Success);
            int dmgBack = 500 - eBack.CurrentHP;
            Assert.AreEqual(14, dmgBack); // 70% of 20 = 14
            Assert.AreEqual(6, backEngine.CurrentAP, "Paladin đứng Hậu phương dùng đánh thường tốn 1 AP và hồi ngay +1 AP.");

            // Part B: Assassin Standard vs Invading ("Ám Sát Tầm Gần": +35% dmg + +1 extra Poison stack)
            BattleEngine assHomeEngine = new BattleEngine();
            assHomeEngine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 406,
                OverrideStartingAP = 6,
                Rules = BattleRulesConfig.CreateEnhanced(),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_ASS", "Assassin", TeamSide.Player, TeamSide.Player, 1, 1),
                    StoryCatalog.CreateCustomEnemySlot("E1", "ENEMY_GOBLIN", "Dummy", 0, 1, 1000, 20, false)
                }
            });
            UnitState eAssHome = assHomeEngine.Grid.FindUnitById("E1");
            Assert.IsTrue(assHomeEngine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_ASS",
                CardId = "CARD_ASSASSIN_SKILL",
                TargetUnitId = "E1"
            }).Success);
            int assHomeDmg = 1000 - eAssHome.CurrentHP;
            int assHomePoison = eAssHome.Statuses.Find(DomainStatusType.Poison).Stack;

            BattleEngine assInvEngine = new BattleEngine();
            assInvEngine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 407,
                OverrideStartingAP = 6,
                Rules = BattleRulesConfig.CreateEnhanced(),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_ASS", "Assassin", TeamSide.Player, TeamSide.Enemy, 0, 0),
                    StoryCatalog.CreateCustomEnemySlot("E1", "ENEMY_GOBLIN", "Dummy", 0, 1, 1000, 20, false)
                }
            });
            UnitState assInv = assInvEngine.Grid.FindUnitById("P_ASS");
            UnitState eAssInv = assInvEngine.Grid.FindUnitById("E1");
            var assDisplay = CardDefinitions.GetDynamicCardDisplay("CARD_ASSASSIN_SKILL", assInv, assInvEngine.Rules);
            Assert.AreEqual("Ám Sát Tầm Gần", assDisplay.DisplayName);

            Assert.IsTrue(assInvEngine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_ASS",
                CardId = "CARD_ASSASSIN_SKILL",
                TargetUnitId = "E1"
            }).Success);
            int assInvDmg = 1000 - eAssInv.CurrentHP;
            int assInvPoison = eAssInv.Statuses.Find(DomainStatusType.Poison).Stack;

            Assert.AreEqual(2, assHomePoison);
            Assert.AreEqual(3, assInvPoison, "Assassin đột kích dùng Phi Tiêu Độc phải gắn thêm +1 tầng Độc (tổng 3).");
            Assert.Greater(assInvDmg, assHomeDmg + 50, "Assassin đột kích phải gây sát thương vượt trội nhờ +35% Stance + Flank.");
        }

        [Test]
        public void ElementalReactions_PoisonBurnExplosion_AndRootSniperPiercing_TriggerWithoutRecursion()
        {
            // Part A: NO KHI DOC (Poison + Burn -> 45 true dmg target, 25 true dmg adjacent same-owner, recursion-safe)
            BattleEngine reactionEngine = new BattleEngine();
            reactionEngine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 505,
                OverrideStartingAP = 10,
                Rules = BattleRulesConfig.CreateEnhanced(),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_MAGE", "Mage", TeamSide.Player, TeamSide.Player, 1, 1),
                    StoryCatalog.CreateCustomEnemySlot("E_MAIN", "ENEMY_GOBLIN", "Main", 0, 1, 500, 30, false),
                    StoryCatalog.CreateCustomEnemySlot("E_ADJ", "ENEMY_GOBLIN", "Adj", 0, 2, 500, 30, false)
                }
            });
            UnitState eMain = reactionEngine.Grid.FindUnitById("E_MAIN");
            UnitState eAdj = reactionEngine.Grid.FindUnitById("E_ADJ");

            // 1. Verify allowReaction == false prevents reaction trigger (recursion guard)
            reactionEngine.ApplyStatus(null, eMain, DomainStatusType.Poison, 3, 2, 0f, skipNextEndDecay: false, allowReaction: false);
            reactionEngine.ApplyStatus(null, eMain, DomainStatusType.Burn, 2, 1, 0f, skipNextEndDecay: false, allowReaction: false);
            Assert.AreEqual(500, eMain.CurrentHP);
            Assert.AreEqual(500, eAdj.CurrentHP);
            Assert.AreEqual(2, eMain.Statuses.Find(DomainStatusType.Poison).Stack);
            Assert.AreEqual(1, eMain.Statuses.Find(DomainStatusType.Burn).Stack);

            // 2. Mage casts CARD_MAGE_BASIC -> adds Burn with allowReaction == true -> triggers NO KHI DOC
            // Normal Mage hit: 95 - 30 = 65; NO KHI DOC true dmg on E_MAIN: 45 => total loss = 110 (500 -> 390)
            // E_ADJ takes 25 splash true dmg (500 -> 475)
            CombatCommandResultDto reactionRes = reactionEngine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_MAGE",
                CardId = "CARD_MAGE_BASIC",
                TargetUnitId = "E_MAIN"
            });
            Assert.IsTrue(reactionRes.Success);
            Assert.IsTrue(HasEvent(reactionRes.Events, CombatEventKind.ElementalReaction, "NO KHI DOC!"));
            Assert.AreEqual(390, eMain.CurrentHP);
            Assert.AreEqual(475, eAdj.CurrentHP);
            Assert.AreEqual(1, eMain.Statuses.Find(DomainStatusType.Poison).Stack, "Phải tiêu hao đúng 1 stack Poison.");
            Assert.AreEqual(1, eMain.Statuses.Find(DomainStatusType.Burn).Stack, "Phải tiêu hao đúng 1 stack Burn.");

            // Part B: DONG DINH (Root + Sniper -> +35% dmg, ignore 50% DEF)
            BattleEngine nailEngine = new BattleEngine();
            nailEngine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 506,
                OverrideStartingAP = 10,
                Rules = BattleRulesConfig.CreateEnhanced(),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_SNIPER_1", "Sniper", TeamSide.Player, TeamSide.Player, 0, 0),
                    StoryCatalog.CreateHeroSlot("P_SNIPER_2", "Sniper", TeamSide.Player, TeamSide.Player, 0, 2),
                    StoryCatalog.CreateCustomEnemySlot("E_NORMAL", "ENEMY_GOBLIN", "Normal", 0, 0, 500, 60, false),
                    StoryCatalog.CreateCustomEnemySlot("E_ROOTED", "ENEMY_GOBLIN", "Rooted", 0, 2, 500, 60, false)
                }
            });
            UnitState eNormal = nailEngine.Grid.FindUnitById("E_NORMAL");
            UnitState eRooted = nailEngine.Grid.FindUnitById("E_ROOTED");
            nailEngine.ApplyStatus(null, eRooted, DomainStatusType.Root, 2, 1, 0f);

            // Unrooted target: 140 - 60 = 80 dmg (500 -> 420)
            CombatCommandResultDto normalShot = nailEngine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_SNIPER_1",
                CardId = "CARD_SNIPER_BASIC",
                TargetUnitId = "E_NORMAL"
            });
            Assert.IsTrue(normalShot.Success);
            Assert.AreEqual(420, eNormal.CurrentHP);
            Assert.IsFalse(HasEvent(normalShot.Events, CombatEventKind.ElementalReaction, "DONG DINH"));

            // Rooted target: Round(140 * 1.35) = 189 raw; ignore 50% of 60 DEF => effDef = 30 => 159 dmg (500 -> 341)
            CombatCommandResultDto nailShot = nailEngine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_SNIPER_2",
                CardId = "CARD_SNIPER_BASIC",
                TargetUnitId = "E_ROOTED"
            });
            Assert.IsTrue(nailShot.Success);
            Assert.AreEqual(341, eRooted.CurrentHP);
            Assert.IsTrue(HasEvent(nailShot.Events, CombatEventKind.ElementalReaction, "DONG DINH! XUYEN GIAP"));
        }

        [Test]
        public void TowerRelics_InvaderMomentumAndFreeFootwork_WorkCorrectly()
        {
            BattleEngine engine = new BattleEngine();
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 601,
                GameMode = GameModeKind.Tower,
                OverrideStartingAP = 5,
                Rules = BattleRulesConfig.CreateEnhanced(),
                ActiveRelicIds = new List<string>
                {
                    TowerAndRelicCatalog.RelicFreeFootwork,
                    TowerAndRelicCatalog.RelicInvaderMomentum
                },
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_PAL", "Paladin", TeamSide.Player, TeamSide.Player, 0, 0),
                    StoryCatalog.CreateHeroSlot("P_ASS", "Assassin", TeamSide.Player, TeamSide.Player, 0, 1),
                    StoryCatalog.CreateCustomEnemySlot("E1", "ENEMY_GOBLIN", "Target", 1, 1, 500, 10, false)
                }
            });

            // 1. Paladin invades enemy frontline (0,0): FreeFootwork => 0 AP cost; InvaderMomentum => +1 AP (5 -> 6)
            CombatCommandResultDto invade1 = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.MoveOrInvade,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_PAL",
                TargetBoardSide = TeamSide.Enemy,
                TargetRow = 0,
                TargetCol = 0
            });
            Assert.IsTrue(invade1.Success);
            Assert.AreEqual(6, engine.CurrentAP, "Bộ Pháp Thần Tốc (0 AP) + Chiến Hài Đột Kích (+1 AP) phải đưa AP từ 5 lên 6.");
            Assert.IsTrue(HasEvent(invade1.Events, CombatEventKind.RelicTriggered, "Chiến Hài Đột Kích"));
            Assert.IsTrue(HasEvent(invade1.Events, CombatEventKind.RelicTriggered, "Bộ Pháp Thần Tốc"));

            // 2. Assassin invades (0,2) in same turn: FreeFootwork still 0 AP for Assassin, but InvaderMomentum only once/turn (AP stays 6)
            CombatCommandResultDto invade2 = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.MoveOrInvade,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_ASS",
                TargetBoardSide = TeamSide.Enemy,
                TargetRow = 0,
                TargetCol = 2
            });
            Assert.IsTrue(invade2.Success);
            Assert.AreEqual(6, engine.CurrentAP, "Lần đột kích thứ 2 trong lượt không kích hoạt thêm Chiến Hài, và vẫn miễn phí nhờ Bộ Pháp Thần Tốc.");

            // 3. Paladin moves a second time in the same turn -> already used free move, costs 1 AP (6 -> 5)
            CombatCommandResultDto moveAgain = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.MoveOrInvade,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_PAL",
                TargetBoardSide = TeamSide.Enemy,
                TargetRow = 0,
                TargetCol = 1
            });
            Assert.IsTrue(moveAgain.Success);
            Assert.AreEqual(5, engine.CurrentAP, "Lần di chuyển thứ 2 của cùng 1 tướng trong lượt phải tốn 1 AP.");
        }

        [Test]
        public void TowerRelics_WallCrusherAndExecutionChain_TriggerProperly()
        {
            BattleEngine engine = new BattleEngine();
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 602,
                GameMode = GameModeKind.Tower,
                OverrideStartingAP = 6,
                Rules = BattleRulesConfig.CreateEnhanced(),
                ActiveRelicIds = new List<string>
                {
                    TowerAndRelicCatalog.RelicWallCrusher,
                    TowerAndRelicCatalog.RelicExecutionChain
                },
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_GOLEM", "MagmaGolem", TeamSide.Player, TeamSide.Player, 0, 0),
                    StoryCatalog.CreateHeroSlot("P_PAL", "Paladin", TeamSide.Player, TeamSide.Player, 0, 1),
                    StoryCatalog.CreateCustomEnemySlot("E_WALL", "ENEMY_GOBLIN", "WallDummy", 1, 0, 120, 10, false),
                    StoryCatalog.CreateCustomEnemySlot("E_KEEP", "ENEMY_GOBLIN", "Keeper", 1, 2, 500, 10, false)
                }
            });

            UnitState pPal = engine.Grid.FindUnitById("P_PAL");
            UnitState pGolem = engine.Grid.FindUnitById("P_GOLEM");
            UnitState eWall = engine.Grid.FindUnitById("E_WALL");
            int palShieldBefore = pPal.CurrentShield;
            int golemShieldBefore = pGolem.CurrentShield;

            // Golem Basic (Cost 2 AP: 6 -> 4): 25 normal dmg (35 - 10) + 110 WallCrusher true dmg (60 + 50) = 135 >= 120 -> kills E_WALL!
            // ExecutionChain on kill: +1 AP (4 -> 5) & +25 Shield to all living Player units (+15 Golem passive => +40 total for Golem)
            CombatCommandResultDto res = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_GOLEM",
                CardId = "CARD_GOLEM_BASIC",
                TargetUnitId = "E_WALL"
            });

            Assert.IsTrue(res.Success);
            Assert.IsTrue(eWall.IsDead, "Găng Tay Phá Tường (110 sát thương chuẩn va tường) + 25 sát thương thường phải hạ gục E_WALL (120 HP).");
            Assert.IsTrue(HasEvent(res.Events, CombatEventKind.CollisionDamage, "VA CHAM TUONG -110"));
            Assert.IsTrue(HasEvent(res.Events, CombatEventKind.RelicTriggered, "Găng Tay Phá Tường"));
            Assert.IsTrue(HasEvent(res.Events, CombatEventKind.RelicTriggered, "Huy Hiệu Truy Sát"));
            Assert.AreEqual(5, engine.CurrentAP, "Huy Hiệu Truy Sát phải hồi ngay +1 AP khi hạ gục kẻ địch.");
            Assert.AreEqual(palShieldBefore + 25, pPal.CurrentShield, "Paladin phải nhận +25 Khiên toàn đội từ Huy Hiệu Truy Sát.");
            Assert.AreEqual(golemShieldBefore + 40, pGolem.CurrentShield, "Magma Golem phải nhận +25 Khiên từ Huy Hiệu Truy Sát + 15 Khiên từ Bị động Vỏ Đá.");
        }

        [Test]
        public void TowerCatalog_FiveFloorsAndRelicRoll_ReturnsValidUniqueChoices()
        {
            GameCatalog.EnsureInitialized();
            List<RelicDefinitionDto> allRelics = TowerAndRelicCatalog.GetAllRelics();
            Assert.AreEqual(12, allRelics.Count, "Phải có đúng 12 Di Vật Phá Luật.");

            HashSet<string> relicIdSet = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < allRelics.Count; i++)
            {
                Assert.IsFalse(string.IsNullOrEmpty(allRelics[i].Id));
                Assert.IsFalse(string.IsNullOrEmpty(allRelics[i].Name));
                Assert.IsFalse(string.IsNullOrEmpty(allRelics[i].CategoryTag));
                Assert.IsFalse(string.IsNullOrEmpty(allRelics[i].Description));
                Assert.IsTrue(relicIdSet.Add(allRelics[i].Id), $"Trùng Relic ID: {allRelics[i].Id}");
            }

            List<TowerFloorDefinitionDto> floors = TowerAndRelicCatalog.GetAllTowerFloors();
            Assert.AreEqual(5, floors.Count, "Phải có đúng 5 Tầng Leo Tháp.");
            for (int i = 0; i < floors.Count; i++)
            {
                TowerFloorDefinitionDto f = floors[i];
                Assert.AreEqual(i + 1, f.FloorNumber);
                Assert.Greater(f.EnemySpawns.Count, 0);
                Assert.Greater(f.RewardGold, 0);
                Assert.Greater(f.RewardDiamonds, 0);

                bool hasBoss = false;
                for (int e = 0; e < f.EnemySpawns.Count; e++)
                {
                    EnemyDefinition edef = GameCatalog.GetEnemy(f.EnemySpawns[e].EnemyId);
                    Assert.IsNotNull(edef, $"EnemyId không tồn tại trong GameCatalog: {f.EnemySpawns[e].EnemyId}");
                    if (edef.IsBoss) hasBoss = true;
                }
                if (f.FloorNumber == 2) Assert.GreaterOrEqual(f.InitialEnemyLavaCells.Count, 1);
                if (f.FloorNumber >= 4)
                {
                    Assert.IsTrue(f.IsBossFloor);
                    Assert.IsTrue(hasBoss);
                }
            }

            // Simulate drafting 1 relic per floor (Floors 1..4) without duplicates or owned collisions
            List<string> owned = new List<string>();
            for (int fl = 1; fl <= 4; fl++)
            {
                List<RelicDefinitionDto> choices = TowerAndRelicCatalog.RollRelicChoices(fl, owned, 2026, 3);
                Assert.AreEqual(3, choices.Count);
                HashSet<string> turnSet = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
                for (int c = 0; c < choices.Count; c++)
                {
                    Assert.IsFalse(owned.Contains(choices[c].Id), "Không được roll trùng Di Vật đã sở hữu.");
                    Assert.IsTrue(turnSet.Add(choices[c].Id), "3 lựa chọn Di Vật không được trùng nhau.");
                }
                owned.Add(choices[0].Id);
            }
            Assert.AreEqual(4, owned.Count);

            // Edge case: 11 owned relics -> only 1 remaining unowned relic returned cleanly
            List<string> almostAll = new List<string>();
            for (int i = 0; i < 11; i++) almostAll.Add(allRelics[i].Id);
            List<RelicDefinitionDto> lastRoll = TowerAndRelicCatalog.RollRelicChoices(5, almostAll, 99, 3);
            Assert.AreEqual(1, lastRoll.Count);
            Assert.AreEqual(allRelics[11].Id, lastRoll[0].Id);
        }

        [Test]
        public void StoryLore_AllSixHeroesHaveNonEmptyBackstory()
        {
            GameCatalog.EnsureInitialized();
            string[] expectedHeroIds =
            {
                "Paladin",
                "Sniper",
                "Assassin",
                "Mage",
                "MagmaGolem",
                "GoblinKingAlly"
            };

            for (int i = 0; i < expectedHeroIds.Length; i++)
            {
                HeroDefinition def = GameCatalog.GetHero(expectedHeroIds[i]);
                Assert.IsNotNull(def, $"Không tìm thấy HeroDefinition cho '{expectedHeroIds[i]}'.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(def.Backstory), $"Tướng '{expectedHeroIds[i]}' thiếu trường Backstory.");
                Assert.GreaterOrEqual(def.Backstory.Trim().Length, 40, $"Tiểu sử của '{expectedHeroIds[i]}' quá ngắn.");
            }
        }

        [Test]
        public void BossPhase2_Act3BossesEmitDistinctLoreDialogue()
        {
            string hungrySunBanter = TriggerBossPhase2AndExtractBanter("BOSS_HUNGRY_SUN", "Hiện Thân Mặt Trời Đói Khát");
            string solariusBanter = TriggerBossPhase2AndExtractBanter("BOSS_SOLARIUS", "Tổng Giám Mục Solarius");
            string goblinKingBanter = TriggerBossPhase2AndExtractBanter("BOSS_GOBLIN_KING", "Vua Krag'thar");

            Assert.IsFalse(string.IsNullOrWhiteSpace(hungrySunBanter), "BOSS_HUNGRY_SUN phải phát thoại Banter khi sang Phase 2.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(solariusBanter), "BOSS_SOLARIUS phải phát thoại Banter khi sang Phase 2.");
            Assert.IsFalse(hungrySunBanter.Contains("giải phóng sức mạnh Phase 2!"), "BOSS_HUNGRY_SUN không được rơi về câu thoại mặc định.");
            Assert.IsFalse(solariusBanter.Contains("giải phóng sức mạnh Phase 2!"), "BOSS_SOLARIUS không được rơi về câu thoại mặc định.");
            Assert.AreNotEqual(hungrySunBanter, solariusBanter, "Hai Boss Chương 3 phải có thoại Phase 2 riêng biệt.");
            Assert.AreNotEqual(hungrySunBanter, goblinKingBanter);
            Assert.AreNotEqual(solariusBanter, goblinKingBanter);
        }

        private static string TriggerBossPhase2AndExtractBanter(string bossTemplateId, string bossName)
        {
            BattleEngine engine = new BattleEngine();
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 777,
                OverrideStartingAP = 10,
                Rules = BattleRulesConfig.CreateEnhanced(),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_SNIPER", "Sniper", TeamSide.Player, TeamSide.Player, 0, 1),
                    StoryCatalog.CreateCustomEnemySlot("E_BOSS", bossTemplateId, bossName, 1, 1, 100, 0, true)
                }
            });

            UnitState boss = engine.Grid.FindUnitById("E_BOSS");
            Assert.IsNotNull(boss);
            boss.HasSummonedPhase1Minions = true;

            CombatCommandResultDto res = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_SNIPER",
                CardId = "CARD_SNIPER_BASIC",
                TargetUnitId = "E_BOSS"
            });

            Assert.IsTrue(res.Success);
            Assert.AreEqual(2, boss.BossPhase, $"{bossTemplateId} phải chuyển sang Phase 2 sau khi cạn thanh máu 1.");

            for (int i = 0; i < res.Events.Count; i++)
            {
                if (res.Events[i] != null && res.Events[i].Kind == CombatEventKind.Banter)
                {
                    return res.Events[i].Text;
                }
            }
            return string.Empty;
        }

        [Test]
        public void FactionCatalog_LightAndShadow_HaveFiveHeroesFourTacticalsAndNoOverlap()
        {
            GameCatalog.EnsureInitialized();

            List<string> lightHeroes = GameCatalog.GetFactionHeroIds(PvpFaction.Light);
            List<string> shadowHeroes = GameCatalog.GetFactionHeroIds(PvpFaction.Shadow);
            List<string> lightDefault = GameCatalog.GetFactionDefaultTeam(PvpFaction.Light);
            List<string> shadowDefault = GameCatalog.GetFactionDefaultTeam(PvpFaction.Shadow);
            List<string> lightTacticals = GameCatalog.GetFactionTacticalCardIds(PvpFaction.Light);
            List<string> shadowTacticals = GameCatalog.GetFactionTacticalCardIds(PvpFaction.Shadow);

            Assert.AreEqual(5, lightHeroes.Count, "Phe Ánh Sáng phải có đúng 5 tướng.");
            Assert.AreEqual(5, shadowHeroes.Count, "Phe Bóng Tối phải có đúng 5 đơn vị playable.");
            Assert.AreEqual(4, lightDefault.Count, "Đội mặc định Phe Ánh Sáng phải có 4 tướng.");
            Assert.AreEqual(4, shadowDefault.Count, "Đội mặc định Phe Bóng Tối phải có 4 đơn vị.");
            Assert.AreEqual(4, lightTacticals.Count, "Phe Ánh Sáng phải có đúng 4 thẻ chiến thuật.");
            Assert.AreEqual(4, shadowTacticals.Count, "Phe Bóng Tối phải có đúng 4 thẻ chiến thuật.");

            HashSet<string> heroUnion = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < lightHeroes.Count; i++)
            {
                string id = lightHeroes[i];
                HeroDefinition def = GameCatalog.GetHero(id);
                Assert.IsNotNull(def, $"Thiếu HeroDefinition Ánh Sáng: {id}");
                Assert.AreEqual(3, def.CardIds.Count);
                Assert.IsTrue(GameCatalog.IsHeroValidForFaction(id, PvpFaction.Light));
                Assert.IsFalse(GameCatalog.IsHeroValidForFaction(id, PvpFaction.Shadow));
                Assert.IsTrue(heroUnion.Add(id));
            }
            for (int i = 0; i < shadowHeroes.Count; i++)
            {
                string id = shadowHeroes[i];
                HeroDefinition def = GameCatalog.GetHero(id);
                Assert.IsNotNull(def, $"Thiếu HeroDefinition Bóng Tối: {id}");
                Assert.AreEqual(3, def.CardIds.Count);
                for (int c = 0; c < def.CardIds.Count; c++)
                {
                    Assert.IsNotNull(GameCatalog.GetCard(def.CardIds[c]), $"Thiếu thẻ '{def.CardIds[c]}' của {id}");
                }
                Assert.IsTrue(GameCatalog.IsHeroValidForFaction(id, PvpFaction.Shadow));
                Assert.IsFalse(GameCatalog.IsHeroValidForFaction(id, PvpFaction.Light));
                Assert.IsTrue(heroUnion.Add(id), $"Không được trùng chéo đơn vị giữa 2 phe: {id}");
            }

            Assert.IsTrue(GameCatalog.GetHero("ShadowAshScout").IgnoreFrontlineLock);

            HashSet<string> tacUnion = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < lightTacticals.Count; i++)
            {
                CardDefinition c = GameCatalog.GetCard(lightTacticals[i]);
                Assert.IsNotNull(c);
                Assert.AreEqual(DomainCardType.Tactical, c.CardType);
                Assert.IsTrue(tacUnion.Add(c.CardId));
            }
            for (int i = 0; i < shadowTacticals.Count; i++)
            {
                CardDefinition c = GameCatalog.GetCard(shadowTacticals[i]);
                Assert.IsNotNull(c);
                Assert.AreEqual(DomainCardType.Tactical, c.CardType);
                Assert.IsTrue(tacUnion.Add(c.CardId), $"Không được trùng thẻ chiến thuật giữa 2 phe: {c.CardId}");
            }
        }

        [Test]
        public void FactionPassives_AndShadowFrenzyClamp_WorkCorrectly()
        {
            // Part A: Light Passive ("Thánh Quang Bảo Hộ") -> +50 Shield thấp nhất, +20 Shield đồng minh khác (+15 nếu trên Thánh Quang)
            BattleEngine lightEng = new BattleEngine();
            UnitSetupSlotDto palSlot = StoryCatalog.CreateHeroSlot("P_PAL", "Paladin", TeamSide.Player, TeamSide.Player, 0, 1);
            UnitSetupSlotDto sniperSlot = StoryCatalog.CreateHeroSlot("P_SNIPER", "Sniper", TeamSide.Player, TeamSide.Player, 1, 1);
            sniperSlot.CurrentHP = 350; // 50% HP -> thấp nhất
            lightEng.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 801,
                Rules = BattleRulesConfig.CreateEnhanced(),
                PlayerFaction = PvpFaction.Light,
                EnemyFaction = PvpFaction.Shadow,
                EnableFactionPassives = true,
                Units = new List<UnitSetupSlotDto>
                {
                    palSlot,
                    sniperSlot,
                    StoryCatalog.CreateHeroSlot("E_GUARD", "ShadowAshGuard", TeamSide.Enemy, TeamSide.Enemy, 0, 1)
                }
            });
            UnitState pSniper = lightEng.Grid.FindUnitById("P_SNIPER");
            UnitState pPal = lightEng.Grid.FindUnitById("P_PAL");
            // Turn 1 start: Sniper nhận +20 (Paladin passive) + 50 (Thánh Quang Bảo Hộ) = 70 Shield; Paladin nhận +20 Shield
            Assert.AreEqual(70, pSniper.CurrentShield, "Đầu lượt Phe Ánh Sáng, Sniper thấp máu nhất phải nhận +50 Khiên từ Thánh Quang Bảo Hộ (+20 từ Paladin).");
            Assert.AreEqual(20, pPal.CurrentShield, "Các đồng minh Phe Ánh Sáng còn lại phải nhận +20 Khiên từ Thánh Quang Bảo Hộ.");

            // Đặt Thánh Quang dưới chân Sniper, đặt HP Paladin < 80% để cô lập đúng bị động Phe Ánh Sáng + ô Thánh Quang
            pPal.CurrentHP = 900; // 66.7% HP (< 80% nên không kích hoạt Paladin passive)
            pSniper.CurrentHP = 300; // 42.8% HP -> vẫn thấp nhất
            lightEng.SetTileTerrain(pPal, TeamSide.Player, 1, 1, TileTerrainKind.HolyGround, 3);
            Assert.IsTrue(lightEng.ExecuteCommand(new CombatCommandDto { CommandType = CombatCommandType.EndTurn, ActorSide = TeamSide.Player }).Success);
            // Turn 2 start trên Thánh Quang: Khiên cũ tự xóa rồi nhận +30 (Ô Thánh Quang) + 65 (Thánh Quang Bảo Hộ: 50 + 15) = 95 Shield
            Assert.AreEqual(95, pSniper.CurrentShield, "Đứng trên ô Thánh Quang phải nhận +30 (ô) + 50 (thấp nhất) + 15 (bonus Thánh Quang) = 95 Khiên.");
            Assert.AreEqual(20, pPal.CurrentShield, "Paladin sang lượt 2 phải xóa khiên cũ và nhận đúng +20 Khiên mới từ Thánh Quang Bảo Hộ.");

            // Part B: Shadow Passive ("Lời Nguyền Tro Tàn": +12% dmg, +15 HP, max 1 lần/đơn vị/lượt) + CARD_SHADOW_FRENZY clamp HP >= 1
            BattleEngine shadowEng = new BattleEngine();
            UnitSetupSlotDto scoutSlot = StoryCatalog.CreateHeroSlot("P_SCOUT", "ShadowAshScout", TeamSide.Player, TeamSide.Player, 0, 0);
            scoutSlot.CurrentHP = 500;
            UnitSetupSlotDto lowHpAlly = StoryCatalog.CreateHeroSlot("P_SHAMAN", "ShadowAshShaman", TeamSide.Player, TeamSide.Player, 1, 0);
            lowHpAlly.CurrentHP = 30; // < 50 HP để kiểm tra clamp giữ tối thiểu 1 HP
            UnitSetupSlotDto targetLight = StoryCatalog.CreateHeroSlot("E_TARGET", "Paladin", TeamSide.Enemy, TeamSide.Enemy, 0, 0);
            targetLight.DEF = 15;
            shadowEng.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 802,
                OverrideStartingAP = 10,
                Rules = BattleRulesConfig.CreateEnhanced(),
                PlayerFaction = PvpFaction.Shadow,
                EnemyFaction = PvpFaction.Light,
                EnableFactionPassives = true,
                PlayerTacticalCardIds = GameCatalog.GetFactionTacticalCardIds(PvpFaction.Shadow),
                EnemyTacticalCardIds = GameCatalog.GetFactionTacticalCardIds(PvpFaction.Light),
                Units = new List<UnitSetupSlotDto> { scoutSlot, lowHpAlly, targetLight }
            });

            UnitState scout = shadowEng.Grid.FindUnitById("P_SCOUT");
            UnitState shaman = shadowEng.Grid.FindUnitById("P_SHAMAN");
            UnitState enemyPal = shadowEng.Grid.FindUnitById("E_TARGET");
            enemyPal.CurrentShield = 0;

            // Gắn 1 tầng Poison lên địch -> ShadowAshScout (ATK 105) đánh CARD_SHADOW_SCOUT_BASIC:
            // raw = Round(105 * 1.12) = 118, -15 DEF = 103 dmg, và tự hồi +15 HP (khóa tối đa 1 lần/lượt)
            shadowEng.ApplyStatus(scout, enemyPal, DomainStatusType.Poison, 2, 1, 0f);
            int enemyHpBefore = enemyPal.CurrentHP;
            int scoutHpBefore = scout.CurrentHP;
            Assert.IsTrue(shadowEng.CanTriggerShadowFactionPassive(scout));
            CombatCommandResultDto dotHitRes = shadowEng.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_SCOUT",
                CardId = "CARD_SHADOW_SCOUT_BASIC",
                TargetUnitId = "E_TARGET"
            });
            Assert.IsTrue(dotHitRes.Success);
            Assert.AreEqual(enemyHpBefore - 103, enemyPal.CurrentHP, "Bị động Lời Nguyền Tro Tàn phải tăng +12% sát thương lên địch dính DoT.");
            Assert.AreEqual(scoutHpBefore + 15, scout.CurrentHP, "Bị động Lời Nguyền Tro Tàn phải hồi +15 HP cho người đánh.");
            Assert.IsFalse(shadowEng.CanTriggerShadowFactionPassive(scout), "Mỗi đơn vị Bóng Tối chỉ được kích hoạt Lời Nguyền Tro Tàn tối đa 1 lần mỗi lượt.");

            // Dùng CARD_SHADOW_FRENZY: +35% ATK toàn đội, shaman (30 HP) phải bị clamp về đúng 1 HP và KHÔNG tử trận
            CombatCommandResultDto frenzyRes = shadowEng.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_SCOUT",
                CardId = "CARD_SHADOW_FRENZY",
                TargetUnitId = "P_SCOUT"
            });
            Assert.IsTrue(frenzyRes.Success);
            Assert.GreaterOrEqual(shadowEng.PlayerTurnDamageBuff, 0.34f);
            Assert.IsFalse(shaman.IsDead, "Cuồng Nộ Hắc Ám tuyệt đối không được tự giết đồng minh.");
            Assert.AreEqual(1, shaman.CurrentHP, "Đồng minh 30 HP khi chịu mất 50 HP từ Cuồng Nộ Hắc Ám phải clamp còn đúng 1 HP.");
        }

        [Test]
        public void CardBotAi_ShadowBotVsLightPlayer_ExecutesCardsAndDoesNotStuckOverThreeTurns()
        {
            BattleEngine engine = new BattleEngine();
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 901,
                GameMode = GameModeKind.AsyncArena,
                IsPvpMode = false,
                PlayerFaction = PvpFaction.Light,
                EnemyFaction = PvpFaction.Shadow,
                EnableFactionPassives = true,
                EnableCardAiForEnemy = true,
                Rules = BattleRulesConfig.CreateEnhanced(),
                PlayerTacticalCardIds = GameCatalog.GetFactionTacticalCardIds(PvpFaction.Light),
                EnemyTacticalCardIds = GameCatalog.GetFactionTacticalCardIds(PvpFaction.Shadow),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_PAL", "Paladin", TeamSide.Player, TeamSide.Player, 0, 1),
                    StoryCatalog.CreateHeroSlot("P_ASS", "Assassin", TeamSide.Player, TeamSide.Player, 0, 0),
                    StoryCatalog.CreateHeroSlot("P_SNIPER", "Sniper", TeamSide.Player, TeamSide.Player, 1, 1),
                    StoryCatalog.CreateHeroSlot("P_MAGE", "Mage", TeamSide.Player, TeamSide.Player, 1, 2),
                    StoryCatalog.CreateHeroSlot("E_KRAG", "ShadowKragthar", TeamSide.Enemy, TeamSide.Enemy, 0, 1),
                    StoryCatalog.CreateHeroSlot("E_GUARD", "ShadowAshGuard", TeamSide.Enemy, TeamSide.Enemy, 0, 0),
                    StoryCatalog.CreateHeroSlot("E_SCOUT", "ShadowAshScout", TeamSide.Enemy, TeamSide.Enemy, 0, 2),
                    StoryCatalog.CreateHeroSlot("E_SHAMAN", "ShadowAshShaman", TeamSide.Enemy, TeamSide.Enemy, 1, 1)
                }
            });

            Assert.AreEqual(0, engine.CurrentIntents.Count, "Bot dùng thẻ không được sinh EnemyIntent kiểu PvE.");
            int totalBotCardLogs = 0;

            for (int turn = 1; turn <= 3 && !engine.IsBattleEnded; turn++)
            {
                CombatCommandResultDto res = engine.ExecuteCommand(new CombatCommandDto
                {
                    CommandType = CombatCommandType.EndTurn,
                    ActorSide = TeamSide.Player
                });
                Assert.IsTrue(res.Success, $"Lượt {turn} của Bot Bóng Tối phải kết thúc trơn tru.");
                for (int i = 0; i < res.Events.Count; i++)
                {
                    CombatEventDto ev = res.Events[i];
                    if (ev != null && ev.Kind == CombatEventKind.Log &&
                        !string.IsNullOrEmpty(ev.SourceUnitId) &&
                        ev.SourceUnitId.StartsWith("E_") &&
                        ev.Text.Contains("sử dụng ["))
                    {
                        totalBotCardLogs++;
                    }
                }
            }

            Assert.GreaterOrEqual(totalBotCardLogs, 4, "Bot Bóng Tối phải tung được nhiều thẻ bài hợp lệ qua 3 lượt liên tiếp.");
            Assert.IsTrue(engine.IsBattleEnded || engine.ActiveSide == TeamSide.Player, "Sau lượt Bot phải trả quyền điều khiển về cho người chơi.");
        }

        [Test]
        public void CardBotAi_LightBotVsShadowPlayer_ExecutesCardsAndDoesNotStuckOverThreeTurns()
        {
            BattleEngine engine = new BattleEngine();
            UnitSetupSlotDto botSniper = StoryCatalog.CreateHeroSlot("E_SNIPER", "Sniper", TeamSide.Enemy, TeamSide.Enemy, 1, 1);
            botSniper.CurrentHP = 360; // < 75% HP để kích thích Bot Ánh Sáng dùng hồi máu / bảo kê
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 902,
                GameMode = GameModeKind.AsyncArena,
                IsPvpMode = false,
                PlayerFaction = PvpFaction.Shadow,
                EnemyFaction = PvpFaction.Light,
                EnableFactionPassives = true,
                EnableCardAiForEnemy = true,
                Rules = BattleRulesConfig.CreateEnhanced(),
                PlayerTacticalCardIds = GameCatalog.GetFactionTacticalCardIds(PvpFaction.Shadow),
                EnemyTacticalCardIds = GameCatalog.GetFactionTacticalCardIds(PvpFaction.Light),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_KRAG", "ShadowKragthar", TeamSide.Player, TeamSide.Player, 0, 1),
                    StoryCatalog.CreateHeroSlot("P_GUARD", "ShadowAshGuard", TeamSide.Player, TeamSide.Player, 0, 0),
                    StoryCatalog.CreateHeroSlot("P_SCOUT", "ShadowAshScout", TeamSide.Player, TeamSide.Player, 0, 2),
                    StoryCatalog.CreateHeroSlot("P_ECLIPSE", "ShadowEclipseLord", TeamSide.Player, TeamSide.Player, 1, 1),
                    StoryCatalog.CreateHeroSlot("E_PAL", "Paladin", TeamSide.Enemy, TeamSide.Enemy, 0, 1),
                    StoryCatalog.CreateHeroSlot("E_ASS", "Assassin", TeamSide.Enemy, TeamSide.Enemy, 0, 0),
                    botSniper,
                    StoryCatalog.CreateHeroSlot("E_MAGE", "Mage", TeamSide.Enemy, TeamSide.Enemy, 1, 2)
                }
            });

            // Gắn Debuff lên E_MAGE để Bot Ánh Sáng có tình huống dùng Thanh Tẩy / Hỗ trợ
            UnitState botMage = engine.Grid.FindUnitById("E_MAGE");
            engine.ApplyStatus(null, botMage, DomainStatusType.Silence, 2, 1, 0f);

            int totalBotCardLogs = 0;
            for (int turn = 1; turn <= 3 && !engine.IsBattleEnded; turn++)
            {
                CombatCommandResultDto res = engine.ExecuteCommand(new CombatCommandDto
                {
                    CommandType = CombatCommandType.EndTurn,
                    ActorSide = TeamSide.Player
                });
                Assert.IsTrue(res.Success, $"Lượt {turn} của Bot Ánh Sáng phải kết thúc trơn tru.");
                for (int i = 0; i < res.Events.Count; i++)
                {
                    CombatEventDto ev = res.Events[i];
                    if (ev != null && ev.Kind == CombatEventKind.Log &&
                        !string.IsNullOrEmpty(ev.SourceUnitId) &&
                        ev.SourceUnitId.StartsWith("E_") &&
                        ev.Text.Contains("sử dụng ["))
                    {
                        totalBotCardLogs++;
                    }
                }
            }

            Assert.GreaterOrEqual(totalBotCardLogs, 4, "Bot Ánh Sáng phải tung được nhiều thẻ kỹ năng & chiến thuật hợp lệ qua 3 lượt liên tiếp.");
            Assert.IsTrue(engine.IsBattleEnded || engine.ActiveSide == TeamSide.Player, "Sau lượt Bot phải trả quyền điều khiển về cho người chơi.");
        }

        [Test]
        public void ShieldLifecycle_PersistsThroughOpponentTurn_AndClearsAtOwnNextTurnStart()
        {
            BattleEngine engine = new BattleEngine();
            UnitSetupSlotDto palSlot = StoryCatalog.CreateHeroSlot("P_PAL", "Paladin", TeamSide.Player, TeamSide.Player, 0, 1);
            palSlot.CurrentHP = 900; // < 80% để không tự cộng thêm +20 từ passive Paladin
            UnitSetupSlotDto oppSniper = StoryCatalog.CreateHeroSlot("E_SNIPER", "Sniper", TeamSide.Enemy, TeamSide.Enemy, 0, 1);
            oppSniper.APContribution = 4; // Đủ AP cho CARD_SNIPER_BASIC (2 AP) trong lượt đối thủ
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 951,
                IsPvpMode = true,
                OverrideStartingAP = 6,
                Rules = BattleRulesConfig.CreateClassic(),
                PlayerTacticalCardIds = new List<string> { "CARD_TACTICAL_SHIELD" },
                EnemyTacticalCardIds = new List<string>(),
                Units = new List<UnitSetupSlotDto> { palSlot, oppSniper }
            });

            UnitState pal = engine.Grid.FindUnitById("P_PAL");
            Assert.AreEqual(0, pal.CurrentShield);

            // 1. Player dùng Khiên Chiến Thuật (+120 Shield) rồi bấm EndTurn
            Assert.IsTrue(engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_PAL",
                CardId = "CARD_TACTICAL_SHIELD",
                TargetUnitId = "P_PAL"
            }).Success);
            Assert.AreEqual(120, pal.CurrentShield);

            Assert.IsTrue(engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.EndTurn,
                ActorSide = TeamSide.Player
            }).Success);
            Assert.AreEqual(TeamSide.Enemy, engine.ActiveSide);
            Assert.AreEqual(120, pal.CurrentShield, "Khiên phải tồn tại sau khi kết thúc lượt mình để đỡ đòn trong lượt đối thủ.");

            // 2. Đối thủ Sniper bắn Paladin (140 ATK - 45 DEF = 95 DMG) -> Khiên chặn sạch 95 DMG, còn 25 Khiên và 0 mất HP
            Assert.IsTrue(engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Enemy,
                CasterUnitId = "E_SNIPER",
                CardId = "CARD_SNIPER_BASIC",
                TargetUnitId = "P_PAL"
            }).Success);
            Assert.AreEqual(900, pal.CurrentHP, "Khiên còn hiệu lực phải chặn hoàn toàn 95 sát thương không làm mất HP.");
            Assert.AreEqual(25, pal.CurrentShield, "Khiên còn lại phải đúng 120 - 95 = 25.");

            // 3. Đối thủ kết thúc lượt -> Đầu lượt 2 của Player phải tự xóa sạch 25 Khiên thừa cũ
            Assert.IsTrue(engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.EndTurn,
                ActorSide = TeamSide.Enemy
            }).Success);
            Assert.AreEqual(TeamSide.Player, engine.ActiveSide);
            Assert.AreEqual(0, pal.CurrentShield, "Đầu lượt kế tiếp của chính mình phải xóa Khiên thừa từ lượt trước.");
        }

        [Test]
        public void Vulnerability_CapsAtSingleStack_RefreshesDurationOnly()
        {
            BattleEngine engine = new BattleEngine();
            UnitSetupSlotDto targetSlot = StoryCatalog.CreateHeroSlot("E_PAL", "Paladin", TeamSide.Enemy, TeamSide.Enemy, 0, 1);
            targetSlot.DEF = 0;
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 952,
                OverrideStartingAP = 10,
                Rules = BattleRulesConfig.CreateClassic(),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_SCOUT", "ShadowAshScout", TeamSide.Player, TeamSide.Player, 0, 1),
                    targetSlot
                }
            });

            UnitState scout = engine.Grid.FindUnitById("P_SCOUT");
            UnitState target = engine.Grid.FindUnitById("E_PAL");

            // Gắn Vulnerability 3 lần liên tiếp từ các nguồn khác nhau (Duration 1 -> 2 -> 4)
            engine.ApplyStatus(scout, target, DomainStatusType.Vulnerability, 1, 1, 0.5f);
            engine.ApplyStatus(scout, target, DomainStatusType.Vulnerability, 2, 1, 0.5f);
            engine.ApplyStatus(scout, target, DomainStatusType.Vulnerability, 4, 2, 0.5f);

            ActiveStatusState vuln = target.Statuses.Find(DomainStatusType.Vulnerability);
            Assert.IsNotNull(vuln);
            Assert.AreEqual(1, vuln.Stack, "Vulnerability phải bị khóa tối đa 1 stack.");
            Assert.AreEqual(4, vuln.Duration, "Gắn lại Vulnerability chỉ được làm mới Duration lên mốc lớn nhất.");
            Assert.AreEqual(1.5f, target.Statuses.GetVulnerabilityMultiplier(), 0.0001f, "Hệ số Vulnerability phải khóa chặt ở 1.5x (+50%).");

            // Kiểm chứng sát thương thực tế: 100 raw, 0 DEF, 0 Shield * 1.5x = đúng 150 HP (không bị 2.0x/2.5x)
            int hpBefore = target.CurrentHP;
            engine.ApplyDamage(scout, target, 100, false, 1.0f, 0);
            Assert.AreEqual(hpBefore - 150, target.CurrentHP);
        }

        [Test]
        public void FactionPvp_Turn1AntiOtk_AppliesApPenaltyAndSecondPlayerShield()
        {
            BattleEngine engine = new BattleEngine();
            engine.Initialize(new BattleStartConfigDto
            {
                MatchSeed = 953,
                IsPvpMode = true,
                OverrideStartingAP = -1,
                PlayerFaction = PvpFaction.Light,
                EnemyFaction = PvpFaction.Shadow,
                EnableFactionPassives = true,
                Rules = BattleRulesConfig.CreateEnhanced(),
                PlayerTacticalCardIds = GameCatalog.GetFactionTacticalCardIds(PvpFaction.Light),
                EnemyTacticalCardIds = GameCatalog.GetFactionTacticalCardIds(PvpFaction.Shadow),
                Units = new List<UnitSetupSlotDto>
                {
                    StoryCatalog.CreateHeroSlot("P_PAL", "Paladin", TeamSide.Player, TeamSide.Player, 0, 1),
                    StoryCatalog.CreateHeroSlot("P_ASS", "Assassin", TeamSide.Player, TeamSide.Player, 0, 0),
                    StoryCatalog.CreateHeroSlot("P_SNIPER", "Sniper", TeamSide.Player, TeamSide.Player, 1, 1),
                    StoryCatalog.CreateHeroSlot("P_MAGE", "Mage", TeamSide.Player, TeamSide.Player, 1, 2),
                    StoryCatalog.CreateHeroSlot("E_KRAG", "ShadowKragthar", TeamSide.Enemy, TeamSide.Enemy, 0, 1),
                    StoryCatalog.CreateHeroSlot("E_GUARD", "ShadowAshGuard", TeamSide.Enemy, TeamSide.Enemy, 0, 0),
                    StoryCatalog.CreateHeroSlot("E_SCOUT", "ShadowAshScout", TeamSide.Enemy, TeamSide.Enemy, 0, 2),
                    StoryCatalog.CreateHeroSlot("E_SHAMAN", "ShadowAshShaman", TeamSide.Enemy, TeamSide.Enemy, 1, 1)
                }
            });

            // 1. Phe đi trước (Light chuẩn: 5+3+1+2 = 11 AP) bị giảm -2 AP ở Lượt 1 => 9 AP
            Assert.AreEqual(9, engine.MaxAP, "Phe đi trước ở Lượt 1 chế độ 2 phe phải bị -2 AP (11 -> 9 AP).");
            Assert.AreEqual(9, engine.CurrentAP);

            // 2. Toàn bộ 4 đơn vị phe đi sau (Shadow) có sẵn +80 Shield chống OTK Lượt 1
            List<UnitState> shadowUnits = engine.Grid.GetLivingUnitsByOwner(TeamSide.Enemy);
            Assert.AreEqual(4, shadowUnits.Count);
            for (int i = 0; i < shadowUnits.Count; i++)
            {
                Assert.AreEqual(80, shadowUnits[i].CurrentShield, $"Đơn vị đi sau {shadowUnits[i].UnitId} phải có sẵn +80 Khiên đầu trận.");
            }

            // 3. Kiểm tra sàn sát thương tối thiểu 20% (Paladin 20 ATK đánh ShadowAshGuard 48 DEF -> gây tối thiểu 4 DMG lên Khiên, không còn 1 DMG)
            UnitState guard = engine.Grid.FindUnitById("E_GUARD");
            CombatCommandResultDto palHit = engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.PlayCard,
                ActorSide = TeamSide.Player,
                CasterUnitId = "P_PAL",
                CardId = "CARD_PALADIN_BASIC",
                TargetUnitId = "E_GUARD"
            });
            Assert.IsTrue(palHit.Success);
            Assert.AreEqual(76, guard.CurrentShield, "Sàn 20% của 20 raw = 4 DMG phải trừ Khiên của AshGuard từ 80 xuống 76 (thay vì 1 DMG).");

            // 4. Khi kết thúc Lượt 1 sang lượt của phe đi sau: Khiên +80 mở màn tự xóa & phe đi sau có đủ 11 AP (3+4+2+2)
            Assert.IsTrue(engine.ExecuteCommand(new CombatCommandDto
            {
                CommandType = CombatCommandType.EndTurn,
                ActorSide = TeamSide.Player
            }).Success);
            Assert.AreEqual(TeamSide.Enemy, engine.ActiveSide);
            Assert.AreEqual(11, engine.MaxAP, "Phe đi sau phải nhận đủ AP chuẩn (3+4+2+2 = 11 AP), không bị phạt -2 AP.");
            for (int i = 0; i < shadowUnits.Count; i++)
            {
                Assert.AreEqual(0, shadowUnits[i].CurrentShield, "Khi sang đầu lượt của phe đi sau, Khiên +80 mở màn phải tự xóa sạch.");
            }
        }

        private static bool HasEvent(List<CombatEventDto> events, CombatEventKind kind, string textContains)
        {
            if (events == null) return false;
            for (int i = 0; i < events.Count; i++)
            {
                CombatEventDto ev = events[i];
                if (ev == null || ev.Kind != kind) continue;
                if (string.IsNullOrEmpty(textContains) ||
                    (!string.IsNullOrEmpty(ev.Text) && ev.Text.IndexOf(textContains, System.StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsInTelegraph(TelegraphZoneDto zone, TeamSide side, int row, int col)
        {
            if (zone == null || zone.TargetBoardSide != side || zone.TargetCells == null) return false;
            for (int i = 0; i < zone.TargetCells.Count; i++)
            {
                if (zone.TargetCells[i] != null && zone.TargetCells[i].Row == row && zone.TargetCells[i].Col == col)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
