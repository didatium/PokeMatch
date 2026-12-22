using System;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace PokeMatch.WPF.ViewModels
{
    public partial class MenuViewModel : ObservableObject
    {
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ContinueCommand))]
        private bool _canContinue;

        public event Action? NewGameRequested;
        public event Action? ContinueRequested;
        public event Action? SettingsRequested;

        public MenuViewModel(bool canContinue = false)
        {
            _canContinue = canContinue;
        }

        [RelayCommand]
        private void Settings()
        {
            SettingsRequested?.Invoke();
        }

        [RelayCommand]
        private void NewGame()
        {
            NewGameRequested?.Invoke();
        }

        [RelayCommand(CanExecute = nameof(CanContinue))]
        private void Continue()
        {
            ContinueRequested?.Invoke();
        }

        [RelayCommand]
        private void Quit()
        {
            Application.Current?.Shutdown();
        }
    }
}
