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

            // Dùng bubbling MouseLeftButtonUp (handledEventsToo: true) để Slider cập nhật Value mới trước khi phát âm thanh thử
            SoundEffectsSlider.AddHandler(
                MouseLeftButtonUpEvent,
                new MouseButtonEventHandler(SoundEffectsSlider_MouseLeftButtonUp),
                handledEventsToo: true);
            MusicSlider.AddHandler(
                MouseLeftButtonUpEvent,
                new MouseButtonEventHandler(MusicSlider_MouseLeftButtonUp),
                handledEventsToo: true);
        }

        private void MusicSlider_MouseLeftButtonUp(
            object sender,
            MouseButtonEventArgs e)
        {
            if (DataContext is SettingsMenuViewModel viewModel)
            {
                viewModel.PreviewMusic();
            }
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
