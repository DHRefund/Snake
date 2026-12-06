using System.Collections.Generic;
using NUnit.Framework;
using SnakeApple.Domain.Board;
using SnakeApple.Domain.Commands;
using SnakeApple.Domain.Entities;
using SnakeApple.Domain.Levels;
using SnakeApple.Domain.Rules;
using SnakeApple.Infrastructure.Levels;

namespace SnakeApple.Tests.EditMode
{
    public sealed class PuzzleTeleportTests
    {
        private const int Width = 9;
        private const int Height = 7;
        private static readonly GridPos Portal = new GridPos(3, 2);
        private static readonly GridPos Paired = new GridPos(6, 4);

        [TestCase('c', 0, 1)]
        [TestCase('d', 0, -1)]
        [TestCase('e', -1, 0)]
        [TestCase('f', 1, 0)]
        [TestCase('D', 0, -1)]
        public void PocketDirection_FollowsTheCharacter(char value, int x, int y)
        {
            Assert.That(TeleportLayout.TryGetPocketDirection(value, out var direction), Is.True);
            Assert.That(direction, Is.EqualTo(new GridPos(x, y)));
        }

        [Test]
        public void Pocket_IsEnteredAndTheNextCommandLeavesThePairedPortal()
        {
            // 'e' has its pocket on the left; the snake comes from the right and also has a wall under the tile.
            var rules = new PuzzleRules();
            var state = State(new GridPos(4, 2), new GridPos(5, 2), new GridPos(2, 2), new GridPos(3, 1));

            state = Accept(rules, state, Direction.Left);
            state = Accept(rules, state, Direction.Left);
            Assert.That(state.Head, Is.EqualTo(new GridPos(2, 2)));
            state = Accept(rules, state, Direction.Left);

            Assert.That(state.Head, Is.EqualTo(Paired + new GridPos(-1, 0)));
        }

        [Test]
        public void WallOnAnotherSideOfThePortal_IsNotAPocket()
        {
            var rules = new PuzzleRules();
            var state = State(new GridPos(4, 2), new GridPos(5, 2), new GridPos(2, 2), new GridPos(3, 1));
            state = Accept(rules, state, Direction.Left);

            var result = rules.Execute(state, Direction.Down);

            Assert.That(result.IsAccepted, Is.False);
        }

        [Test]
        public void WalkingAcrossThePortal_DoesNotTeleport()
        {
            // The head comes down onto the tile and walks off to the right, away from the pocket on the left.
            var rules = new PuzzleRules();
            var state = State(new GridPos(3, 3), new GridPos(3, 4),
                new GridPos(3, 1), new GridPos(4, 1), new GridPos(5, 1));
            state = Accept(rules, state, Direction.Down);
            state = Accept(rules, state, Direction.Right);
            state = Accept(rules, state, Direction.Right);

            Assert.That(state.Head, Is.EqualTo(new GridPos(5, 2)));
        }

        [Test]
        public void PocketExit_IsReportedOnlyWhileTheHeadIsInThePocket()
        {
            var rules = new PuzzleRules();
            var state = State(new GridPos(4, 2), new GridPos(5, 2), new GridPos(2, 2), new GridPos(3, 1));
            state = Accept(rules, state, Direction.Left);
            Assert.That(PuzzleRules.TryGetPocketExit(state, out _), Is.False);

            state = Accept(rules, state, Direction.Left);

            Assert.That(PuzzleRules.TryGetPocketExit(state, out var exit), Is.True);
            Assert.That(exit, Is.EqualTo(Paired));
        }

        [Test]
        public void TeleportPairs_ListEachAuthoredPairOnce()
        {
            var pairs = PuzzleRules.GetTeleportPairs(State(new GridPos(4, 2), new GridPos(5, 2), new GridPos(3, 1)));

            Assert.That(pairs.Count, Is.EqualTo(1));
            Assert.That(pairs[0].Key, Is.EqualTo(Portal));
            Assert.That(pairs[0].Value, Is.EqualTo(Paired));
        }

        [Test]
        public void EveryTeleportLevel_IsStillSolvedByItsAuthoredSolution()
        {
            var catalog = LegacyLevelCatalogLoader.Load();
            var rules = new PuzzleRules();
            var failed = new List<string>();
            var checkedLevels = 0;
            foreach (var record in catalog.levels)
            {
                if (record.data.IndexOfAny("cdefCDEF".ToCharArray()) < 0) continue;
                checkedLevels++;
                var state = rules.ResolveInitial(PuzzleState.Create(LegacyLevelAdapter.ToDefinition(record)));
                foreach (var command in record.solution)
                {
                    if (state.Status != SessionStatus.Playing) break;
                    var result = rules.Execute(state, Parse(command));
                    if (!result.IsAccepted) break;
                    state = result.State;
                }

                if (state.Status != SessionStatus.Won) failed.Add(record.id);
            }

            Assert.That(checkedLevels, Is.GreaterThan(0));
            Assert.That(failed, Is.Empty);
        }

        // A three cell snake (head, middle, tail in a row) next to the 'e' portal, its 'f' partner far away.
        private static PuzzleState State(GridPos head, GridPos body, params GridPos[] walls)
        {
            var cells = new char[Width * Height];
            for (var i = 0; i < cells.Length; i++) cells[i] = '0';
            Set(cells, Portal, 'e');
            Set(cells, Paired, 'f');
            Set(cells, Paired + new GridPos(1, 0), '1');
            foreach (var wall in walls) Set(cells, wall, '1');
            // Floor under the snake and an apple far away so the level is not already complete.
            for (var x = 0; x < Width; x++) Set(cells, new GridPos(x, 0), '1');
            Set(cells, new GridPos(0, 6), '2');
            var tail = body + new GridPos(body.X - head.X, body.Y - head.Y);
            Set(cells, head, '9');
            Set(cells, body, '3');
            Set(cells, tail, '3');
            var definition = new PuzzleLevelDefinition("teleport-test", "normal", 1, new BoardSize(Width, Height),
                new string(cells), false, null, null, null, null, null, new[] { Portal, Paired }, string.Empty);
            return new PuzzleRules().ResolveInitial(PuzzleState.Create(definition));
        }

        // Cell payload rows run from the top of the board down.
        private static void Set(char[] cells, GridPos position, char value)
        {
            cells[(Height - 1 - position.Y) * Width + position.X] = value;
        }

        private static PuzzleState Accept(PuzzleRules rules, PuzzleState state, Direction direction)
        {
            var result = rules.Execute(state, direction);
            Assert.That(result.IsAccepted, Is.True, direction.ToString());
            return result.State;
        }

        private static Direction Parse(char command)
        {
            return command == 'U' ? Direction.Up : command == 'D' ? Direction.Down :
                command == 'L' ? Direction.Left : Direction.Right;
        }
    }
}
