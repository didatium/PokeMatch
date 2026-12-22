using System;
using System.Collections.Generic;

namespace PokeMatch.WPF.Models
{
    /// <summary>
    /// Dữ liệu lưu trữ trạng thái ván chơi dạng JSON phục vụ tính năng Continue.
    /// </summary>
    public sealed class GameSaveData
    {
        public const int CurrentVersion = 1;

        public int Version { get; set; } = CurrentVersion;

        public string Difficulty { get; set; } = "EASY";

        public int Rows { get; set; }

        public int Columns { get; set; }

        public int Score { get; set; }

        public int Level { get; set; } = 1;

        public int LevelStartScore { get; set; }

        public int RemainingSeconds { get; set; }

        public int Lives { get; set; }

        public int RemainingHints { get; set; } = 3;

        public int RemainingShuffles { get; set; } = 3;

        /// <summary>
        /// Ma trận Id các ô theo [row][col]. Giá trị 0 là ô trống/đã ăn.
        /// Dùng mảng răng cưa (jagged array) để System.Text.Json tuần tự hóa trực tiếp.
        /// </summary>
        public int[][] BoardMatrix { get; set; } = Array.Empty<int[]>();

        public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Chụp nhanh trạng thái hiện tại của bàn cờ và thông số HUD sang DTO để lưu JSON.
        /// </summary>
        public static GameSaveData FromBoard(
            BoardModel board,
            int score,
            int remainingSeconds,
            int lives,
            string difficulty = "EASY",
            int level = 1,
            int levelStartScore = 0,
            int remainingHints = 3,
            int remainingShuffles = 3)
        {
            ArgumentNullException.ThrowIfNull(board);
            if (score < 0) throw new ArgumentOutOfRangeException(nameof(score), "Score phải >= 0.");
            if (remainingSeconds < 0) throw new ArgumentOutOfRangeException(nameof(remainingSeconds), "RemainingSeconds phải >= 0.");
            if (lives < 0) throw new ArgumentOutOfRangeException(nameof(lives), "Lives phải >= 0.");
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level), "Level phải >= 1.");
            if (levelStartScore < 0) throw new ArgumentOutOfRangeException(nameof(levelStartScore), "LevelStartScore phải >= 0.");
            if (remainingHints < 0) throw new ArgumentOutOfRangeException(nameof(remainingHints), "RemainingHints phải >= 0.");
            if (remainingShuffles < 0) throw new ArgumentOutOfRangeException(nameof(remainingShuffles), "RemainingShuffles phải >= 0.");

            var matrix = board.ToMatrix();
            var jagged = new int[board.Rows][];
            for (int r = 0; r < board.Rows; r++)
            {
                var row = new int[board.Columns];
                for (int c = 0; c < board.Columns; c++)
                {
                    row[c] = matrix[r, c];
                }
                jagged[r] = row;
            }

            return new GameSaveData
            {
                Version = CurrentVersion,
                Difficulty = string.IsNullOrWhiteSpace(difficulty) ? "EASY" : difficulty.Trim(),
                Rows = board.Rows,
                Columns = board.Columns,
                Score = score,
                Level = level,
                LevelStartScore = Math.Min(levelStartScore, score),
                RemainingSeconds = remainingSeconds,
                Lives = lives,
                RemainingHints = remainingHints,
                RemainingShuffles = remainingShuffles,
                BoardMatrix = jagged,
                SavedAtUtc = DateTime.UtcNow
            };
        }

        /// <summary>
        /// Kiểm tra tính hợp lệ của cấu trúc ma trận và khôi phục thành <see cref="BoardModel"/>.
        /// Đảm bảo không lỗi kích thước, không chứa Id âm và mỗi Pokemon còn lại luôn chẵn cặp.
        /// </summary>
        public bool TryToBoardModel(out BoardModel? board)
        {
            board = null;

            if (Version != CurrentVersion || Rows <= 0 || Columns <= 0 || (Rows * Columns) % 2 != 0)
            {
                return false;
            }

            if (BoardMatrix == null || BoardMatrix.Length != Rows)
            {
                return false;
            }

            var ids = new int[Rows, Columns];
            var countsById = new Dictionary<int, int>();

            for (int r = 0; r < Rows; r++)
            {
                var row = BoardMatrix[r];
                if (row == null || row.Length != Columns)
                {
                    return false;
                }

                for (int c = 0; c < Columns; c++)
                {
                    int id = row[c];
                    if (id < TileModel.EmptyId)
                    {
                        return false;
                    }

                    ids[r, c] = id;
                    if (id > TileModel.EmptyId)
                    {
                        countsById[id] = countsById.TryGetValue(id, out int count) ? count + 1 : 1;
                    }
                }
            }

            // Đảm bảo mọi loại Pokemon còn lại đều có số lượng chẵn để tránh kẹt khi ShuffleRemaining
            foreach (int count in countsById.Values)
            {
                if (count % 2 != 0)
                {
                    return false;
                }
            }

            board = BoardModel.FromMatrix(ids);
            return true;
        }

        /// <summary>
        /// Kiểm tra bản lưu có đủ điều kiện hợp lệ để người chơi tiếp tục (Continue) hay không.
        /// </summary>
        public bool IsResumable(out BoardModel? board)
        {
            board = null;
            if (Score < 0 || Level < 1 || LevelStartScore < 0 || RemainingSeconds <= 0 || Lives <= 0)
            {
                return false;
            }

            if (!TryToBoardModel(out var restored) || restored == null || restored.IsCleared)
            {
                return false;
            }

            board = restored;
            return true;
        }
    }
}

