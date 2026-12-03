using System;
using CommunityToolkit.Mvvm.ComponentModel;
using PokeMatch.WPF.Models;
using PokeMatch.WPF.Services;

namespace PokeMatch.WPF.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly IGameSaveService _saveService;

        [ObservableProperty]
        private ObservableObject _currentView = null!;

        private SettingsMenuViewModel _settingsMenu;

        public SettingsMenuViewModel SettingsMenu
        {
            get => _settingsMenu;
            private set => SetProperty(ref _settingsMenu, value);
        }

        private bool _isSettingsOpen;

        public bool IsSettingsOpen
        {
            get => _isSettingsOpen;
            set => SetProperty(ref _isSettingsOpen, value);
        }

        public MainViewModel() : this(null)
        {
        }

        public MainViewModel(IGameSaveService? saveService)
        {
            _saveService = saveService ?? new GameSaveService();

            // Giữ một instance SettingsMenuViewModel để không bị reset âm lượng/độ sáng khi đóng mở lại
            _settingsMenu = new SettingsMenuViewModel();
            _settingsMenu.BackRequested += CloseSettings;

            ShowMainMenu();
        }

        // Hiển thị Main Menu.
        private void ShowMainMenu()
        {
            CloseSettings();
            DetachCurrentView(disposeGamePlay: true);

            var menuViewModel = new MenuViewModel(_saveService.HasValidSave());

            menuViewModel.NewGameRequested += OpenGamePlay;
            menuViewModel.ContinueRequested += ContinueGamePlay;
            menuViewModel.SettingsRequested += OpenSettings;

            CurrentView = menuViewModel;
        }

        // Mở Gameplay mới.
        private void OpenGamePlay()
        {
            DetachCurrentView(disposeGamePlay: true);
            _saveService.DeleteSave();

            var gamePlayViewModel = new GamePlayViewModel(saveService: _saveService);
            AttachGamePlayViewModel(gamePlayViewModel);
        }

        // Khôi phục ván chơi từ file save JSON.
        private void ContinueGamePlay()
        {
            if (!_saveService.TryLoad(out var saveData, out var restoredBoard) ||
                saveData == null ||
                restoredBoard == null)
            {
                if (CurrentView is MenuViewModel menu)
                {
                    menu.CanContinue = false;
                }
                return;
            }

            DetachCurrentView(disposeGamePlay: true);

            var options = new GamePlayOptions
            {
                Rows = saveData.Rows,
                Columns = saveData.Columns
            };
            var gamePlayViewModel = new GamePlayViewModel(
                options: options,
                saveService: _saveService,
                initialSave: saveData);

            AttachGamePlayViewModel(gamePlayViewModel);
        }

        private void AttachGamePlayViewModel(GamePlayViewModel gamePlayViewModel)
        {
            gamePlayViewModel.MainMenuRequested += ShowMainMenu;
            gamePlayViewModel.SettingsRequested += OpenSettings;

            CurrentView = gamePlayViewModel;
        }

        // Mở Settings dưới dạng Popup.
        private void OpenSettings()
        {
            if (IsSettingsOpen)
                return;

            IsSettingsOpen = true;
        }

        // Đóng Settings Popup.
        public void CloseSettings()
        {
            IsSettingsOpen = false;
        }

        // Hủy đăng ký sự kiện màn hình hiện tại.
        private void DetachCurrentView(bool disposeGamePlay = false)
        {
            if (CurrentView is MenuViewModel menuViewModel)
            {
                menuViewModel.NewGameRequested -= OpenGamePlay;
                menuViewModel.ContinueRequested -= ContinueGamePlay;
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
