using PokeMatch.WPF.ViewModels;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace PokeMatch.WPF.Views
{
    public partial class SettingsMenuView : UserControl
    {
        public SettingsMenuView()
        {
            InitializeComponent();

            SoundEffectsSlider.AddHandler(
                Thumb.DragCompletedEvent,
                new DragCompletedEventHandler(SoundEffectsSlider_DragCompleted)
            );
        }
        private void SoundEffectsSlider_DragCompleted(
            object sender,
            DragCompletedEventArgs e)
        {
            if (DataContext is SettingsMenuViewModel viewModel)
            {
                viewModel.PreviewSoundEffect();
            }
        }
    }
}
