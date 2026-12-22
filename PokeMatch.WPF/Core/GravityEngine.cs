using PokeMatch.WPF.Models;

namespace PokeMatch.WPF.Core
{
    /// <summary>Một ô dịch chuyển từ vị trí <see cref="From"/> tới <see cref="To"/> sau khi dồn thẻ.</summary>
    public readonly record struct TileMove(GridPoint From, GridPoint To);

    /// <summary>
    /// Dồn các thẻ còn lại theo luật của level. Mỗi ô trong <see cref="BoardModel"/> luôn cố định theo toạ độ,
    /// nên "dịch chuyển" nghĩa là chép Id/State từ ô nguồn sang ô đích rồi làm trống ô nguồn.
    /// </summary>
    public static class GravityEngine
    {
        /// <summary>
        /// Áp dụng luật dồn thẻ lên bàn cờ. Trả về danh sách thẻ đã di chuyển (rỗng nếu không có gì đổi),
        /// dùng để chạy hiệu ứng rơi. Thứ tự các thẻ trong một cột giữ nguyên.
        /// </summary>
        public static IReadOnlyList<TileMove> Apply(BoardModel board, LevelRule rule)
        {
            ArgumentNullException.ThrowIfNull(board);

            switch (rule)
            {
                case LevelRule.Static:
                    return Array.Empty<TileMove>();
                case LevelRule.GravityDown:
                    return CompactColumns(board, towardBottom: true);
                case LevelRule.GravityUp:
                    return CompactColumns(board, towardBottom: false);
                default:
                    throw new ArgumentOutOfRangeException(nameof(rule), rule, "Luật level chưa được hỗ trợ.");
            }
        }

        private static List<TileMove> CompactColumns(BoardModel board, bool towardBottom)
        {
            var moves = new List<TileMove>();
            var live = new List<(int Row, int Id, TileState State)>(board.Rows);

            for (int col = 0; col < board.Columns; col++)
            {
                // Gom thẻ còn sống theo thứ tự từ phía đích ra xa.
                live.Clear();
                if (towardBottom)
                {
                    for (int r = board.Rows - 1; r >= 0; r--) Collect(board, r, col, live);
                }
                else
                {
                    for (int r = 0; r < board.Rows; r++) Collect(board, r, col, live);
                }

                // Xoá cả cột rồi đặt lại từ phía đích.
                for (int r = 0; r < board.Rows; r++) board.SetTile(r, col, TileModel.EmptyId);

                for (int k = 0; k < live.Count; k++)
                {
                    int destRow = towardBottom ? board.Rows - 1 - k : k;
                    var tile = board[destRow, col];
                    tile.Id = live[k].Id;
                    tile.State = live[k].State;

                    if (live[k].Row != destRow)
                    {
                        moves.Add(new TileMove(new GridPoint(live[k].Row, col), new GridPoint(destRow, col)));
                    }
                }
            }
            return moves;
        }

        private static void Collect(BoardModel board, int row, int col, List<(int Row, int Id, TileState State)> live)
        {
            var tile = board[row, col];
            if (!tile.IsDeleted) live.Add((row, tile.Id, tile.State));
        }
    }
}
