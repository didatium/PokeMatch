
using CommunityToolkit.Mvvm.ComponentModel;

namespace PokeMatch.WPF.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        [ObservableProperty]
        private ObservableObject _currentView = null!;

        private SettingsMenuViewModel? _settingsMenu;

        public SettingsMenuViewModel? SettingsMenu
        {
            get => _settingsMenu;
            set => SetProperty(ref _settingsMenu, value);
        }

        private bool _isSettingsOpen;

        public bool IsSettingsOpen
        {
            get => _isSettingsOpen;
            set => SetProperty(ref _isSettingsOpen, value);
        }

        public MainViewModel()
        {
            ShowMainMenu();
        }

        // Hiển thị Main Menu.
        private void ShowMainMenu()
        {
            CloseSettings();
            DetachCurrentView(disposeGamePlay: true);

            var menuViewModel = new MenuViewModel();

            menuViewModel.NewGameRequested += OpenGamePlay;
            menuViewModel.SettingsRequested += OpenSettings;

            CurrentView = menuViewModel;
        }

        // Mở Gameplay.
        private void OpenGamePlay()
        {
            DetachCurrentView();

            var gamePlayViewModel = new GamePlayViewModel();

            gamePlayViewModel.MainMenuRequested += ShowMainMenu;
            gamePlayViewModel.SettingsRequested += OpenSettings;

            CurrentView = gamePlayViewModel;
        }

        // Mở Settings dưới dạng Popup.
        private void OpenSettings()
        {
            if (IsSettingsOpen)
                return;

            SettingsMenu = new SettingsMenuViewModel();

            SettingsMenu.BackRequested += CloseSettings;

            IsSettingsOpen = true;
        }

        // Đóng Settings Popup.
        private void CloseSettings()
        {
            if (SettingsMenu != null)
            {
                SettingsMenu.BackRequested -= CloseSettings;
            }

            SettingsMenu = null;
            IsSettingsOpen = false;
        }

        // Hủy đăng ký sự kiện màn hình hiện tại.
        private void DetachCurrentView(bool disposeGamePlay = false)
        {
            if (CurrentView is MenuViewModel menuViewModel)
            {
                menuViewModel.NewGameRequested -= OpenGamePlay;
                menuViewModel.SettingsRequested -= OpenSettings;
            }
            else if (CurrentView is GamePlayViewModel gamePlayViewModel)
            {
                gamePlayViewModel.MainMenuRequested -= ShowMainMenu;
                gamePlayViewModel.SettingsRequested -= OpenSettings;

                if (disposeGamePlay)
                {
                    gamePlayViewModel.Dispose();
                }
            }
        }
    }
}
