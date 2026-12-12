using System;
using CommunityToolkit.Mvvm.ComponentModel;
using PokeMatch.WPF.Models;
using PokeMatch.WPF.Services;

namespace PokeMatch.WPF.ViewModels
{
    public partial class MainViewModel : ObservableObject, IDisposable
    {
        private readonly IGameSaveService _saveService;
        private readonly AudioService _audioService;
        public AudioService AudioService => _audioService;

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

        private DifficultyMenuViewModel _difficultyMenu;

        public DifficultyMenuViewModel DifficultyMenu
        {
            get => _difficultyMenu;
            private set => SetProperty(ref _difficultyMenu, value);
        }

        private bool _isDifficultyMenuOpen;

        public bool IsDifficultyMenuOpen
        {
            get => _isDifficultyMenuOpen;
            set => SetProperty(ref _isDifficultyMenuOpen, value);
        }

        public MainViewModel() : this(null)
        {
        }

        private void OpenDifficultyMenu()
        {
            IsDifficultyMenuOpen = true;
        }

        private void CloseDifficultyMenu()
        {
            IsDifficultyMenuOpen = false;
        }

        public MainViewModel(IGameSaveService? saveService)
        {
            _saveService = saveService ?? new GameSaveService();
            _audioService = new AudioService();
            AudioService.PreloadMusicPreview("BGM/match.wav");

            // Giữ một instance SettingsMenuViewModel để không bị reset âm lượng/độ sáng khi đóng mở lại
            var settingsService = new SettingsService();

            _settingsMenu = new SettingsMenuViewModel(
                _audioService,
                settingsService
            );
            _settingsMenu.BackRequested += CloseSettings;
            _difficultyMenu = new DifficultyMenuViewModel();
            _difficultyMenu.DifficultyConfirmed += StartGameWithDifficulty;
            _difficultyMenu.BackRequested += CloseDifficultyMenu;
            ShowMainMenu();
        }

        // Hiển thị Main Menu.
        private void ShowMainMenu()
        {
            CloseSettings();
            CloseDifficultyMenu();

            DetachCurrentView(disposeGamePlay: true);

            var menuViewModel = new MenuViewModel(_saveService.HasValidSave());

            menuViewModel.NewGameRequested += OpenDifficultyMenu;
            menuViewModel.ContinueRequested += ContinueGamePlay;
            menuViewModel.SettingsRequested += OpenSettings;

            CurrentView = menuViewModel;
        }

        // Bắt đầu game theo độ khó được chọn.
        private void StartGameWithDifficulty(GameDifficulty difficulty)
        {
            CloseDifficultyMenu();

            DetachCurrentView(disposeGamePlay: true);
            _saveService.DeleteSave();

            var options = GamePlayOptions.CreateForDifficulty(difficulty);

            var gamePlayViewModel = new GamePlayViewModel(
                options: options,
                saveService: _saveService
            );

            string difficultyName = difficulty switch
            {
                GameDifficulty.AsianMode => "ASIAN MODE",
                _ => difficulty.ToString().ToUpper()
            };

            gamePlayViewModel.DifficultyText = $"DIFFICULTY: {difficultyName}";

            AttachGamePlayViewModel(gamePlayViewModel);
        }

        // Khôi phục ván chơi từ file save JSON.
        private void ContinueGamePlay()
        {
            CloseSettings();
            CloseDifficultyMenu();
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

            var savedDifficulty = saveData.Difficulty.Replace(" ", "").Trim();

            if (!Enum.TryParse<GameDifficulty>(savedDifficulty, ignoreCase: true, out var difficulty))
            {
                difficulty = GameDifficulty.Easy;
            }

            var options = GamePlayOptions.CreateForDifficulty(
                difficulty,
                saveData.Rows,
                saveData.Columns);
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

        // Đóng màn hình chọn độ khó khi nhấn ESC.
        public void CloseDifficultyMenuByEscape()
        {
            if (IsDifficultyMenuOpen)
            {
                CloseDifficultyMenu();
            }
        }

        // Hủy đăng ký sự kiện màn hình hiện tại.
        private void DetachCurrentView(bool disposeGamePlay = false)
        {
            if (CurrentView is MenuViewModel menuViewModel)
            {
                menuViewModel.NewGameRequested -= OpenDifficultyMenu;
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
        public void Dispose()
        {
            DetachCurrentView(disposeGamePlay: true);
            _audioService.Dispose();
        }
    }
}
