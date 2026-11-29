using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using PokeMatch.WPF.ViewModels;

namespace PokeMatch.WPF.Views
{
    public partial class GamePlayView : UserControl
    {
        private Window? _hostWindow;

        public GamePlayView()
        {
            InitializeComponent();

            Loaded += GamePlayView_Loaded;
            Unloaded += GamePlayView_Unloaded;
        }

        private void GamePlayView_Loaded(object sender, RoutedEventArgs e)
        {
            AttachWindowKeyHandler();
            Focus();
        }

        private void GamePlayView_Unloaded(object sender, RoutedEventArgs e)
        {
            DetachWindowKeyHandler();
        }

        private void PauseMenuOverlay_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // Khôi phục focus về GamePlayView khi đóng PauseMenu để phím tắt/điều hướng tiếp tục hoạt động
            if (IsLoaded && e.NewValue is false)
            {
                Focus();
            }
        }

        private void AttachWindowKeyHandler()
        {
            var window = Window.GetWindow(this);
            if (window == null || ReferenceEquals(_hostWindow, window))
            {
                return;
            }

            DetachWindowKeyHandler();
            _hostWindow = window;
            _hostWindow.PreviewKeyDown += HostWindow_PreviewKeyDown;
        }

        private void DetachWindowKeyHandler()
        {
            if (_hostWindow != null)
            {
                _hostWindow.PreviewKeyDown -= HostWindow_PreviewKeyDown;
                _hostWindow = null;
            }
        }

        private void HostWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (!e.Handled &&
                e.Key == Key.Escape &&
                DataContext is GamePlayViewModel viewModel &&
                viewModel.TogglePauseCommand.CanExecute(null))
            {
                viewModel.TogglePauseCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}
