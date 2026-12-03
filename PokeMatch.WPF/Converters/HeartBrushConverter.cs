using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace PokeMatch.WPF.Converters
{
    /// <summary>
    /// Đổi số tim còn lại thành màu của một trái tim trên HUD.
    /// ConverterParameter = thứ tự trái tim (1, 2, 3): đỏ nếu Lives >= thứ tự, xám nếu đã mất.
    /// </summary>
    public sealed class HeartBrushConverter : IValueConverter
    {
        private static readonly Brush FullHeart = Frozen(Color.FromRgb(0xFF, 0x59, 0x5E));
        private static readonly Brush LostHeart = Frozen(Color.FromRgb(0x3A, 0x45, 0x60));

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            int lives = value is int l ? l : 0;
            int index = parameter is string s
                && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n) ? n : 1;
            return lives >= index ? FullHeart : LostHeart;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();

        private static Brush Frozen(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
    }
}
