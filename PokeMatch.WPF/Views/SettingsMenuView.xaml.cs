using PokeMatch.WPF.ViewModels;
using PokeMatch.WPF;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;

namespace PokeMatch.WPF.Views
{
    public partial class SettingsMenuView : UserControl
    {
        public SettingsMenuView()
        {
            InitializeComponent();
            Loaded += SettingsMenuView_Loaded;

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
        private void FullscreenButton_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.ToggleFullscreen();
            }
        }

        private void SettingsMenuView_Loaded(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                FullscreenSwitch.IsChecked = mainWindow.IsFullscreen;
            }
        }
        private void FullscreenSwitch_Checked(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                if (!mainWindow.IsFullscreen)
                    mainWindow.ToggleFullscreen();
            }
        }

        private void FullscreenSwitch_Unchecked(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                if (mainWindow.IsFullscreen)
                    mainWindow.ToggleFullscreen();
            }
        }


    }
}
