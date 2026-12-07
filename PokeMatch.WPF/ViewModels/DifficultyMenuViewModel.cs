
using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PokeMatch.WPF.Models;

namespace PokeMatch.WPF.ViewModels
{
    public partial class DifficultyMenuViewModel : ObservableObject
    {
        private GameDifficulty _selectedDifficulty = GameDifficulty.Medium;

        public GameDifficulty SelectedDifficulty
        {
            get => _selectedDifficulty;
            set => SetProperty(ref _selectedDifficulty, value);
        }

        public event Action<GameDifficulty>? DifficultyConfirmed;
        public event Action? BackRequested;

        [RelayCommand]
        private void SelectDifficulty(GameDifficulty difficulty)
        {
            SelectedDifficulty = difficulty;
            DifficultyConfirmed?.Invoke(SelectedDifficulty);
        }
        [RelayCommand]
        private void StartGame()
        {
            DifficultyConfirmed?.Invoke(SelectedDifficulty);
        }

        [RelayCommand]
        private void Back()
        {
            BackRequested?.Invoke();
        }
    }
}
