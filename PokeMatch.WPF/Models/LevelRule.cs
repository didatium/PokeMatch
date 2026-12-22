namespace PokeMatch.WPF.Models
{
    /// <summary>
    /// Quy luật dịch chuyển thẻ sau mỗi lần ăn cặp (Pikachu 2003).
    /// Hiện hỗ trợ 3 level đầu; các luật còn lại (dồn trái/phải, vào giữa, tách ra hai biên) thêm vào đây sau.
    /// </summary>
    public enum LevelRule
    {
        /// <summary>Level 1: đứng yên, để lại ô trống tại chỗ vừa ăn.</summary>
        Static = 0,

        /// <summary>Level 2: thẻ phía trên rơi thẳng xuống đáy cột để lấp ô trống.</summary>
        GravityDown = 1,

        /// <summary>Level 3: thẻ phía dưới đẩy thẳng lên đỉnh cột.</summary>
        GravityUp = 2
    }

    public static class LevelRules
    {
        /// <summary>Số level đang hỗ trợ.</summary>
        public const int SupportedLevels = 3;

        /// <summary>Luật của level (bắt đầu từ 1). Level vượt quá số hỗ trợ sẽ xoay vòng.</summary>
        public static LevelRule ForLevel(int level)
        {
            if (level < 1) throw new ArgumentOutOfRangeException(nameof(level), "Level bắt đầu từ 1.");
            return (LevelRule)((level - 1) % SupportedLevels);
        }

        public static string DisplayName(LevelRule rule) => rule switch
        {
            LevelRule.Static => "STATIC",
            LevelRule.GravityDown => "GRAVITY DOWN",
            LevelRule.GravityUp => "GRAVITY UP",
            _ => rule.ToString().ToUpperInvariant()
        };
    }
}
