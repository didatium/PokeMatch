using PokeMatch.WPF.ViewModels;
using System.Windows.Controls;
using System.Windows.Input;

namespace PokeMatch.WPF.Views
{
    public partial class SettingsMenuView : UserControl
    {
        public SettingsMenuView()
        {
            InitializeComponent();

            // Dùng bubbling MouseLeftButtonUp (handledEventsToo: true) để Slider cập nhật Value mới trước khi phát SFX nghe thử.
            // Thanh Music Volume không phát kèm chime vì nhạc nền BGM đã phát liên tục và đổi âm lượng trực tiếp theo slider.
            SoundEffectsSlider.AddHandler(
                MouseLeftButtonUpEvent,
                new MouseButtonEventHandler(SoundEffectsSlider_MouseLeftButtonUp),
                handledEventsToo: true);
        }

        private void SoundEffectsSlider_MouseLeftButtonUp(
            object sender,
            MouseButtonEventArgs e)
        {
            if (DataContext is SettingsMenuViewModel viewModel)
            {
                viewModel.PreviewSoundEffect();
            }
        }
    }
}
