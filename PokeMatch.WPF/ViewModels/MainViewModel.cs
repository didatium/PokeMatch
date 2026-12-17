using System;
using CommunityToolkit.Mvvm.ComponentModel;
using PokeMatch.WPF.Models;
using PokeMatch.WPF.Services;

namespace PokeMatch.WPF.ViewModels
{
    public partial class MainViewModel : ObservableObject, IDisposable
    {
        private string _currentGameplayBgmPath = "BGM/VioletCity.m4a";
        private bool _isFirstBgmPlayback = true;
        private readonly IGameSaveService _saveService;
        private readonly AudioService _audioService;
        public AudioService AudioService => _audioService;
        public event Action<bool>? FullscreenChanged;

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
            _audioService.PreloadMusicPreview("BGM/music_preview.wav");

            // Giữ một instance SettingsMenuViewModel để không bị reset âm lượng/độ sáng khi đóng mở lại
            var settingsService = new SettingsService();

            _settingsMenu = new SettingsMenuViewModel(
                _audioService,
                settingsService
            );
            _settingsMenu.FullscreenChanged += value =>
            {
                FullscreenChanged?.Invoke(value);
            };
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
            _audioService.PlayBgm("BGM/Surf.m4a", fadeIn: _isFirstBgmPlayback);
            _isFirstBgmPlayback = false;
        }

        //Tạo nhạc theo độ khó
        private void PlayBgmForDifficulty(GameDifficulty difficulty)
        {
            _currentGameplayBgmPath = difficulty switch
            {
                GameDifficulty.Easy => "BGM/LittlerootTown.m4a",
                GameDifficulty.Medium => "BGM/VioletCity.m4a",
                GameDifficulty.Hard => "BGM/DewfordTown.m4a",
                GameDifficulty.AsianMode => "BGM/BrainManiac.m4a",
                _ => "BGM/VioletCity.m4a"
            };

            _audioService.PlayBgm(_currentGameplayBgmPath);
        }

        // Bắt đầu game theo độ khó được chọn.
        private void StartGameWithDifficulty(GameDifficulty difficulty)
        {
            CloseDifficultyMenu();
            PlayBgmForDifficulty(difficulty);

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
            PlayBgmForDifficulty(difficulty);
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
            gamePlayViewModel.GameRestarted += OnGameplayRestarted;

            gamePlayViewModel.LevelStarted += OnGameplayLevelStarted;
            gamePlayViewModel.MusicFadeOutRequested += OnMusicFadeOutRequested;
            gamePlayViewModel.MusicFadePauseRequested += OnMusicFadePauseRequested;
            gamePlayViewModel.MusicFadeResumeRequested += OnMusicFadeResumeRequested;

            CurrentView = gamePlayViewModel;

            // Khôi phục âm lượng khi bắt đầu hoặc tiếp tục màn chơi.
            _audioService.ResetBgmFade();

            // Nếu Continue còn dưới 3 giây thì bắt đầu fade ngay.
            gamePlayViewModel.SyncMusicFadeToRemainingTime();
        }


        //Thêm các hàm liên quan đến âm nhạc khi chơi game
        private void OnGameplayLevelStarted(int level)
        {
            _audioService.ResetBgmFade();
            
        }
        private void OnGameplayRestarted()
        {
            _audioService.PlayBgm(_currentGameplayBgmPath);
        }

        private void OnMusicFadeOutRequested(TimeSpan duration)
        {
            _audioService.StartBgmFadeOut(duration);
        }

        private void OnMusicFadePauseRequested()
        {
            _audioService.PauseBgmFade();
        }

        private void OnMusicFadeResumeRequested()
        {
            _audioService.ResumeBgmFade();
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
                gamePlayViewModel.GameRestarted -= OnGameplayRestarted;

                gamePlayViewModel.LevelStarted -= OnGameplayLevelStarted;
                gamePlayViewModel.MusicFadeOutRequested -= OnMusicFadeOutRequested;
                gamePlayViewModel.MusicFadePauseRequested -= OnMusicFadePauseRequested;
                gamePlayViewModel.MusicFadeResumeRequested -= OnMusicFadeResumeRequested;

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
