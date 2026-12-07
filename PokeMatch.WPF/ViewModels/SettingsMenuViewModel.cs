using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PokeMatch.WPF.Services;

namespace PokeMatch.WPF.ViewModels
{
    public partial class SettingsMenuViewModel : ObservableObject
    {
        private readonly AudioService _audioService;

        public SettingsMenuViewModel(AudioService audioService)
        {
            _audioService = audioService;

            // Đồng bộ âm lượng ban đầu từ AudioService sang Slider.
            _musicVolume = _audioService.MusicVolume * 100.0;
            _soundEffectsVolume = _audioService.SfxVolume * 100.0;
        }

        [ObservableProperty]
        private double _musicVolume = 70;

        partial void OnMusicVolumeChanged(double value)
        {
            _audioService.SetMusicVolumePercent(value);
        }

        [ObservableProperty]
        private double _soundEffectsVolume = 70;

        partial void OnSoundEffectsVolumeChanged(double value)
        {
            _audioService.SetSfxVolumePercent(value);
        }
        public void PreviewSoundEffect()
        {
            _audioService.PlaySfx("SFX/match.wav");
        }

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
