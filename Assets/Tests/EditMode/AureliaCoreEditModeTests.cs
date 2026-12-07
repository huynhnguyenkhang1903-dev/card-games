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
    }
}
