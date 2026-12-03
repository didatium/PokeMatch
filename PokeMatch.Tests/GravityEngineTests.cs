using PokeMatch.WPF.Core;
using PokeMatch.WPF.Models;
using Xunit;

namespace PokeMatch.Tests
{
    public class GravityEngineTests
    {
        private static int[] Flat(BoardModel board) => board.ToMatrix().Cast<int>().ToArray();

        // ---------- Level 1: đứng yên ----------

        [Fact]
        public void Static_NeverMovesAnything()
        {
            var board = BoardModel.FromLayout("1.2", "...", "2.1");

            var moves = GravityEngine.Apply(board, LevelRule.Static);

            Assert.Empty(moves);
            Assert.Equal(new[] { 1, 0, 2, 0, 0, 0, 2, 0, 1 }, Flat(board));
        }

        // ---------- Level 2: dồn xuống ----------

        [Fact]
        public void GravityDown_CompactsEachColumnToTheBottom()
        {
            var board = BoardModel.FromLayout(
                "1.2",
                "...",
                "3.4");

            var moves = GravityEngine.Apply(board, LevelRule.GravityDown);

            // Cột 0: 1 rơi xuống hàng 1 (trên 3). Cột 2: 2 rơi xuống hàng 1 (trên 4).
            Assert.Equal(new[]
            {
                0, 0, 0,
                1, 0, 2,
                3, 0, 4
            }, Flat(board));
            Assert.Equal(2, moves.Count);
            Assert.Contains(new TileMove(new GridPoint(0, 0), new GridPoint(1, 0)), moves);
            Assert.Contains(new TileMove(new GridPoint(0, 2), new GridPoint(1, 2)), moves);
        }

        [Fact]
        public void GravityDown_KeepsOrderWithinAColumn_AndClosesGaps()
        {
            var board = BoardModel.FromLayout(
                "1",
                ".",
                "2",
                ".",
                "3");

            GravityEngine.Apply(board, LevelRule.GravityDown);

            Assert.Equal(new[] { 0, 0, 1, 2, 3 }, Flat(board));
        }

        [Fact]
        public void GravityDown_ColumnsAreIndependent()
        {
            var board = BoardModel.FromLayout(
                "1.",
                "2.",
                ".3");

            GravityEngine.Apply(board, LevelRule.GravityDown);

            Assert.Equal(new[]
            {
                0, 0,
                1, 0,
                2, 3
            }, Flat(board));
        }

        // ---------- Level 3: dồn lên ----------

        [Fact]
        public void GravityUp_CompactsEachColumnToTheTop()
        {
            var board = BoardModel.FromLayout(
                "1.2",
                "...",
                "3.4");

            var moves = GravityEngine.Apply(board, LevelRule.GravityUp);

            Assert.Equal(new[]
            {
                1, 0, 2,
                3, 0, 4,
                0, 0, 0
            }, Flat(board));
            Assert.Equal(2, moves.Count);
            Assert.Contains(new TileMove(new GridPoint(2, 0), new GridPoint(1, 0)), moves);
            Assert.Contains(new TileMove(new GridPoint(2, 2), new GridPoint(1, 2)), moves);
        }

        [Fact]
        public void GravityUp_KeepsOrderWithinAColumn_AndClosesGaps()
        {
            var board = BoardModel.FromLayout(
                "1",
                ".",
                "2",
                ".",
                "3");

            GravityEngine.Apply(board, LevelRule.GravityUp);

            Assert.Equal(new[] { 1, 2, 3, 0, 0 }, Flat(board));
        }

        // ---------- Chung ----------

        [Theory]
        [InlineData(LevelRule.GravityDown)]
        [InlineData(LevelRule.GravityUp)]
        public void FullBoard_HasNothingToMove(LevelRule rule)
        {
            var board = BoardModel.FromLayout("12", "21");

            var moves = GravityEngine.Apply(board, rule);

            Assert.Empty(moves);
            Assert.Equal(new[] { 1, 2, 2, 1 }, Flat(board));
        }

        [Theory]
        [InlineData(LevelRule.GravityDown)]
        [InlineData(LevelRule.GravityUp)]
        public void EmptyBoard_HasNothingToMove(LevelRule rule)
        {
            var board = new BoardModel(3, 3);

            Assert.Empty(GravityEngine.Apply(board, rule));
            Assert.True(board.IsCleared);
        }

        [Theory]
        [InlineData(LevelRule.GravityDown)]
        [InlineData(LevelRule.GravityUp)]
        public void Apply_IsIdempotent(LevelRule rule)
        {
            var board = BoardModel.FromLayout("1.2", ".3.", "4.5");
            GravityEngine.Apply(board, rule);
            var after = Flat(board);

            var secondMoves = GravityEngine.Apply(board, rule);

            Assert.Empty(secondMoves);
            Assert.Equal(after, Flat(board));
        }

        [Theory]
        [InlineData(LevelRule.GravityDown)]
        [InlineData(LevelRule.GravityUp)]
        public void Apply_KeepsTileCountAndIds(LevelRule rule)
        {
            var board = BoardModel.FromLayout("1.2.", "3.1.", ".4.2", "3.4.");
            var before = board.GetRemainingTiles().Select(t => t.Id).OrderBy(i => i).ToArray();

            GravityEngine.Apply(board, rule);

            var after = board.GetRemainingTiles().Select(t => t.Id).OrderBy(i => i).ToArray();
            Assert.Equal(before, after);
        }

        [Fact]
        public void Apply_PreservesSelectedState_AndTileCoordinates()
        {
            var board = BoardModel.FromLayout("1", ".");
            board[0, 0].Select();

            GravityEngine.Apply(board, LevelRule.GravityDown);

            Assert.True(board[1, 0].IsSelected);
            Assert.True(board[0, 0].IsDeleted);
            Assert.Equal(0, board[1, 0].X); // ô giữ cố định theo toạ độ, chỉ Id/State chuyển chỗ
            Assert.Equal(1, board[1, 0].Y);
        }

        [Fact]
        public void Apply_NullBoard_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => GravityEngine.Apply(null!, LevelRule.Static));
        }

        [Fact]
        public void Apply_UnknownRule_Throws()
        {
            var board = new BoardModel(2, 2);

            Assert.Throws<ArgumentOutOfRangeException>(() => GravityEngine.Apply(board, (LevelRule)99));
        }

        // ---------- LevelRules ----------

        [Theory]
        [InlineData(1, LevelRule.Static)]
        [InlineData(2, LevelRule.GravityDown)]
        [InlineData(3, LevelRule.GravityUp)]
        [InlineData(4, LevelRule.Static)]   // xoay vòng
        [InlineData(5, LevelRule.GravityDown)]
        public void LevelRules_ForLevel_MapsLevelToRule(int level, LevelRule expected)
        {
            Assert.Equal(expected, LevelRules.ForLevel(level));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void LevelRules_ForLevel_InvalidLevel_Throws(int level)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LevelRules.ForLevel(level));
        }
    }
}
