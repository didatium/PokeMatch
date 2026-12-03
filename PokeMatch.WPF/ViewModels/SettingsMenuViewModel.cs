
using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace PokeMatch.WPF.ViewModels
{
    public partial class SettingsMenuViewModel : ObservableObject
    {
        [ObservableProperty]
        private double _musicVolume = 70;

        [ObservableProperty]
        private double _soundEffectsVolume = 70;

        [ObservableProperty]
        private double _brightness = 100;

        // Yêu cầu quay lại màn hình trước đó.
        public event Action? BackRequested;

        [RelayCommand]
        private void Back()
        {
            BackRequested?.Invoke();
        }
    }
}
