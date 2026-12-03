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
        [NotifyPropertyChangedFor(nameof(BrightnessOverlayOpacity))]
        private double _brightness = 100;

        /// <summary>Độ mờ lớp phủ đen (0.0 ở 100% sáng, tối đa 0.7 ở 30% sáng).</summary>
        public double BrightnessOverlayOpacity => (100.0 - Math.Clamp(Brightness, 30.0, 100.0)) / 100.0;

        // Yêu cầu quay lại màn hình trước đó.
        public event Action? BackRequested;

        [RelayCommand]
        private void Back()
        {
            BackRequested?.Invoke();
        }
    }
}
