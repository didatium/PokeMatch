using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace PokeMatch.WPF.ViewModels
{
    public partial class GamePlayViewModel : ObservableObject, IDisposable
    {
        private bool _isDisposed;

        [ObservableProperty]
        private bool _isPaused;

        [ObservableProperty]
        private PauseMenuViewModel _pauseMenu = null!;

        // Thông báo cho MainViewModel khi cần quay về Menu.
        public event Action? MainMenuRequested;

        public GamePlayViewModel()
        {
            PauseMenu = new PauseMenuViewModel();

            PauseMenu.ResumeRequested += Resume;

            // Nhận yêu cầu quay về Main Menu.
            PauseMenu.MainMenuRequested += ReturnToMainMenu;
        }

        [RelayCommand]
        private void Pause()
        {
            IsPaused = true;
        }

        [RelayCommand]
        private void Resume()
        {
            IsPaused = false;
        }

        [RelayCommand]
        public void TogglePause()
        {
            IsPaused = !IsPaused;
        }

        [RelayCommand]
        private void Back()
        {
            ReturnToMainMenu();
        }

        private void ReturnToMainMenu()
        {
            MainMenuRequested?.Invoke();
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            PauseMenu.ResumeRequested -= Resume;
            PauseMenu.MainMenuRequested -= ReturnToMainMenu;
        }
    }
}
