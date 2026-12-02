
using System;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace PokeMatch.WPF.ViewModels
{
    public partial class MenuViewModel : ObservableObject
    {
        public event Action? NewGameRequested;
        public event Action? ContinueRequested;
        public event Action? SettingsRequested;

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

        [RelayCommand]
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
