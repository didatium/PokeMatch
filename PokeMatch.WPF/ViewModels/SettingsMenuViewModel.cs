
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PokeMatch.WPF.Models;
using PokeMatch.WPF.Services;
using System;

namespace PokeMatch.WPF.ViewModels
{
    public partial class SettingsMenuViewModel : ObservableObject
    {
        private readonly AudioService _audioService;
        private readonly SettingsService _settingsService;

        public SettingsMenuViewModel(
            AudioService audioService,
            SettingsService settingsService)
        {
            _audioService = audioService;
            _settingsService = settingsService;

            // Load saved settings
            SettingsData settings = _settingsService.Load();

            // Restore saved values
            _musicVolume = Math.Clamp(settings.MusicVolume, 0, 100);
            _soundEffectsVolume = Math.Clamp(
                settings.SoundEffectsVolume, 0, 100);
            _brightness = Math.Clamp(settings.Brightness, 30, 100);
            _isFullscreen = settings.IsFullscreen;

            // Apply saved audio settings
            _audioService.SetMusicVolumePercent(_musicVolume);
            _audioService.SetSfxVolumePercent(_soundEffectsVolume);

            // Create settings.json with default values on first launch
            SaveSettings();
        }

        [ObservableProperty]
        private double _musicVolume = 70;

        partial void OnMusicVolumeChanged(double value)
        {
            _audioService.SetMusicVolumePercent(value);
            SaveSettings();
        }

        [ObservableProperty]
        private double _soundEffectsVolume = 70;

        partial void OnSoundEffectsVolumeChanged(double value)
        {
            _audioService.SetSfxVolumePercent(value);
            SaveSettings();
        }
        public void PreviewMusic()
        {
            _audioService.PreviewMusic();
        }
        public void PreviewSoundEffect()
        {
            _audioService.PlaySfx("SFX/match.wav");
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(BrightnessOverlayOpacity))]
        private double _brightness = 100;

        public double BrightnessOverlayOpacity =>
            (100.0 - Math.Clamp(Brightness, 30.0, 100.0)) / 100.0;

        partial void OnBrightnessChanged(double value)
        {
            SaveSettings();
        }

        // Trạng thái Fullscreen đã lưu.
        private bool _isFullscreen;

        public bool IsFullscreen
        {
            get => _isFullscreen;
            set
            {
                if (SetProperty(ref _isFullscreen, value))
                {
                    SaveSettings();
                    FullscreenChanged?.Invoke(value);
                }
            }
        }

        // Thông báo cho MainWindow thay đổi chế độ hiển thị.
        public event Action<bool>? FullscreenChanged;

        // Save all settings to JSON
        private void SaveSettings()
        {
            _settingsService.Save(new SettingsData
            {
                MusicVolume = MusicVolume,
                SoundEffectsVolume = SoundEffectsVolume,
                Brightness = Brightness,
                IsFullscreen = IsFullscreen
            });
        }

        public event Action? BackRequested;

        [RelayCommand]
        private void Back()
        {
            BackRequested?.Invoke();
        }
    }
}
