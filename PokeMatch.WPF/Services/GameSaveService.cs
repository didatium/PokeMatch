using System;
using System.IO;
using System.Text;
using System.Text.Json;
using PokeMatch.WPF.Models;

namespace PokeMatch.WPF.Services
{
    public interface IGameSaveService
    {
        string SaveFilePath { get; }
        bool HasValidSave();
        bool Save(GameSaveData data);
        bool Save(BoardModel board, int score, int remainingSeconds, int lives, string difficulty = "EASY", int level = 1, int levelStartScore = 0, int remainingHints = 3, int remainingShuffles = 3);
        GameSaveData? Load();
        bool TryLoad(out GameSaveData? data, out BoardModel? board);
        void DeleteSave();
    }

    /// <summary>
    /// Dịch vụ lưu và khôi phục trạng thái ván chơi dạng JSON với ghi file an toàn (atomic write)
    /// và kiểm tra toàn vẹn dữ liệu để không làm crash game khi file hỏng hoặc rỗng.
    /// </summary>
    public sealed class GameSaveService : IGameSaveService
    {
        private const long MaxSaveFileBytes = 5 * 1024 * 1024;

        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };

        public string SaveFilePath { get; }

        public GameSaveService(string? saveFilePath = null)
        {
            if (!string.IsNullOrWhiteSpace(saveFilePath))
            {
                SaveFilePath = saveFilePath;
                return;
            }

            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            SaveFilePath = Path.Combine(localAppData, "PokeMatch", "savegame.json");
        }

        /// <summary>True nếu tồn tại file save hợp lệ và có thể tiếp tục chơi.</summary>
        public bool HasValidSave() => TryLoad(out _, out _);

        /// <summary>Lưu dữ liệu ván chơi xuống đĩa bằng temp file rồi thay thế nguyên tử.</summary>
        public bool Save(GameSaveData data)
        {
            ArgumentNullException.ThrowIfNull(data);
            if (!data.TryToBoardModel(out _) || data.Score < 0 || data.RemainingSeconds < 0 || data.Lives < 0)
            {
                throw new ArgumentException("Dữ liệu lưu ván chơi không hợp lệ.", nameof(data));
            }

            string? directory = Path.GetDirectoryName(SaveFilePath);
            string tempPath = $"{SaveFilePath}.{Guid.NewGuid():N}.tmp";

            try
            {
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string json = JsonSerializer.Serialize(data, SerializerOptions);
                File.WriteAllText(tempPath, json, Encoding.UTF8);
                File.Move(tempPath, SaveFilePath, overwrite: true);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                System.Diagnostics.Debug.WriteLine($"[GameSaveService] Save failed: {ex.Message}");
                return false;
            }
            finally
            {
                TryDeleteFileQuietly(tempPath);
            }
        }

        /// <summary>Tiện ích chụp trạng thái <see cref="BoardModel"/> hiện tại và lưu thành JSON.</summary>
        public bool Save(BoardModel board, int score, int remainingSeconds, int lives, string difficulty = "EASY", int level = 1, int levelStartScore = 0, int remainingHints = 3, int remainingShuffles = 3)
        {
            var data = GameSaveData.FromBoard(board, score, remainingSeconds, lives, difficulty, level, levelStartScore, remainingHints, remainingShuffles);
            return Save(data);
        }

        /// <summary>Đọc file save. Trả về null an toàn nếu file không tồn tại, rỗng hoặc bị hỏng.</summary>
        public GameSaveData? Load() => TryLoad(out var data, out _) ? data : null;

        /// <summary>Đọc và xác thực toàn vẹn dữ liệu save kèm <see cref="BoardModel"/> tương ứng.</summary>
        public bool TryLoad(out GameSaveData? data, out BoardModel? board)
        {
            data = null;
            board = null;

            try
            {
                var fileInfo = new FileInfo(SaveFilePath);
                if (!fileInfo.Exists || fileInfo.Length == 0 || fileInfo.Length > MaxSaveFileBytes)
                {
                    return false;
                }

                string json = File.ReadAllText(SaveFilePath, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return false;
                }

                var parsed = JsonSerializer.Deserialize<GameSaveData>(json, SerializerOptions);
                if (parsed == null || !parsed.IsResumable(out var restoredBoard) || restoredBoard == null)
                {
                    return false;
                }

                parsed.Difficulty = string.IsNullOrWhiteSpace(parsed.Difficulty)
                    ? "EASY"
                    : parsed.Difficulty.Trim();

                data = parsed;
                board = restoredBoard;
                return true;
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
            {
                System.Diagnostics.Debug.WriteLine($"[GameSaveService] Load failed: {ex.Message}");
                data = null;
                board = null;
                return false;
            }
        }

        /// <summary>Xóa file save hiện tại (dùng khi thắng, thua hoặc bắt đầu ván mới).</summary>
        public void DeleteSave()
        {
            TryDeleteFileQuietly(SaveFilePath);
        }

        private static void TryDeleteFileQuietly(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
            {
                System.Diagnostics.Debug.WriteLine($"[GameSaveService] Delete failed: {ex.Message}");
            }
        }
    }
}

