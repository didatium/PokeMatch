using PokeMatch.WPF.ViewModels;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace PokeMatch.WPF.Views
{
    public partial class SettingsMenuView : UserControl
    {
        public SettingsMenuView()
        {
            InitializeComponent();

            SoundEffectsSlider.PreviewMouseLeftButtonUp +=
                SoundEffectsSlider_PreviewMouseLeftButtonUp;
            MusicSlider.PreviewMouseLeftButtonUp +=
                MusicSlider_PreviewMouseLeftButtonUp;
        }
        private void MusicSlider_PreviewMouseLeftButtonUp(
            object sender,
            MouseButtonEventArgs e)
        {
            if (DataContext is SettingsMenuViewModel viewModel)
            {
                viewModel.PreviewMusic();
            }
        }
        private void SoundEffectsSlider_PreviewMouseLeftButtonUp(
            object sender,
            System.Windows.Input.MouseButtonEventArgs e)
        {
            if (DataContext is SettingsMenuViewModel viewModel)
            {
                viewModel.PreviewSoundEffect();
            }
        }
    }
}
