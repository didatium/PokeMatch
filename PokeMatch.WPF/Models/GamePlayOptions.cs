using System;
using System.Collections.Generic;
using System.Linq;

namespace PokeMatch.WPF.Models
{
    /// <summary>Cấu hình một ván chơi (kích thước bàn, thời gian, tim, điểm). Mặc định = độ khó EASY.</summary>
    public sealed class GamePlayOptions
    {
        public int Rows { get; init; } = 6;
        public int Columns { get; init; } = 8;

        /// <summary>Số loại Pokemon khác nhau dùng trong một level.</summary>
        public int TypeCount { get; init; } = 22;

        /// <summary>Số level của một ván (3 level đầu: đứng yên, dồn xuống, dồn lên).</summary>
        public int MaxLevel { get; init; } = LevelRules.SupportedLevels;

        /// <summary>True for Asian Mode, which continues cycling level rules without a final level.</summary>
        public bool IsInfinite { get; init; }

        /// <summary>Thời gian mỗi level (giây). Hết giờ mất 1 tim và chơi lại level hiện tại.</summary>
        public int TimeLimitSeconds { get; init; } = 120;

        public int Lives { get; init; } = 3;

        /// <summary>Điểm cơ bản mỗi cặp ăn được (luật: +10 hoặc +20).</summary>
        public int ScorePerMatch { get; init; } = 10;

        /// <summary>Điểm thưởng cho mỗi giây còn dư khi qua level.</summary>
        public int TimeBonusPerSecond { get; init; } = 2;

        /// <summary>
        /// Mặc định false: bế tắc chỉ tự xáo bài, không trừ tim (đúng luật). Đặt true nếu muốn phạt thêm 1 tim.
        /// </summary>
        public bool StalemateCostsHeart { get; init; } = false;

        /// <summary>Thời gian từ lúc nối đúng đến lúc xoá cặp ô (khớp thời gian vẽ tia sét).</summary>
        public TimeSpan RemoveDelay { get; init; } = TimeSpan.FromMilliseconds(250);

        /// <summary>Thời gian hiệu ứng nổ của ô trước khi ô được ẩn hẳn và các thẻ còn lại được dồn.</summary>
        public TimeSpan ExplosionDuration { get; init; } = TimeSpan.FromMilliseconds(250);

        /// <summary>Thời gian hiện thông báo "SHUFFLE!" / "TIME UP!".</summary>
        public TimeSpan StatusDuration { get; init; } = TimeSpan.FromMilliseconds(1200);

        /// <summary>Thời gian nghỉ (hiện "LEVEL n CLEAR!") trước khi sang level kế tiếp.</summary>
        public TimeSpan LevelTransitionDelay { get; init; } = TimeSpan.FromMilliseconds(1500);



        public static GamePlayOptions CreateForDifficulty(
            GameDifficulty difficulty,
            int? rows = null,
            int? columns = null)
        {
            var options = difficulty switch
            {
                GameDifficulty.Easy => new GamePlayOptions
                {
                    Rows = 6,
                    Columns = 12,
                    TypeCount = 12,
                    TimeLimitSeconds = 180
                },

                GameDifficulty.Medium => new GamePlayOptions
                {
                    Rows = 9,
                    Columns = 16,
                    TypeCount = 36,
                    TimeLimitSeconds = 300
                },

                GameDifficulty.Hard => new GamePlayOptions
                {
                    Rows = 10,
                    Columns = 16,
                    TypeCount = 60,
                    TimeLimitSeconds = 420
                },

                GameDifficulty.AsianMode => new GamePlayOptions
                {
                    Rows = 10,
                    Columns = 20,
                    TypeCount = 80,
                    MaxLevel = int.MaxValue,
                    TimeLimitSeconds = 600,
                    IsInfinite = true
                },

                _ => throw new ArgumentOutOfRangeException(nameof(difficulty))
            };

            return new GamePlayOptions
            {
                Rows = rows ?? options.Rows,
                Columns = columns ?? options.Columns,
                TypeCount = options.TypeCount,
                MaxLevel = options.MaxLevel,
                TimeLimitSeconds = options.TimeLimitSeconds,
                Lives = options.Lives,
                ScorePerMatch = options.ScorePerMatch,
                TimeBonusPerSecond = options.TimeBonusPerSecond,
                StalemateCostsHeart = options.StalemateCostsHeart,
                RemoveDelay = options.RemoveDelay,
                ExplosionDuration = options.ExplosionDuration,
                StatusDuration = options.StatusDuration,
                LevelTransitionDelay = options.LevelTransitionDelay,
                IsInfinite = options.IsInfinite
            };
        }


    }

    /// <summary>Danh sách Id sprite có trong Assets/Sprites (1.png đến 386.png, 64x64).</summary>
    public static class SpriteCatalog
    {
        public const int SpriteCount = 386;

        public static IReadOnlyList<int> AllIds { get; } = Enumerable.Range(1, SpriteCount).ToList();
    }


}
