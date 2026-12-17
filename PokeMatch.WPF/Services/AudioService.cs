
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace PokeMatch.WPF.Services
{
    public sealed class AudioService : IDisposable
    {
        private const int SfxSampleRate = 44100;
        private const int SfxChannels = 2;

        private readonly MediaPlayer _bgmPlayer;

        // Quản lý giảm âm lượng BGM trong 3 giây cuối.
        private readonly DispatcherTimer _bgmFadeTimer;
        private Stopwatch? _bgmFadeStopwatch;
        private TimeSpan _bgmFadeDuration;
        private double _bgmFadeMultiplier = 1.0;

        // Quản lý tăng âm lượng BGM khi mở game.
        private readonly DispatcherTimer _bgmFadeInTimer;
        private Stopwatch? _bgmFadeInStopwatch;
        private double _bgmFadeInMultiplier = 1.0;
        private bool _pendingBgmFadeIn;
        private static readonly TimeSpan BgmFadeInDuration =
            TimeSpan.FromSeconds(3);

        private readonly Dictionary<string, CachedSound> _sfxCache =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly object _sfxCacheLock = new();

        private readonly string _audioBaseDirectory;

        // Bộ trộn SFX dùng chung
        private readonly MixingSampleProvider _sfxMixer;
        private readonly VolumeSampleProvider _sfxVolumeProvider;

        // Bộ trộn Music Preview riêng
        private readonly MixingSampleProvider _musicPreviewMixer;
        private readonly VolumeSampleProvider _musicPreviewVolumeProvider;

        // Cache Music Preview
        private CachedSound? _musicPreviewSound;

        // Thiết bị phát SFX dùng chung
        private WaveOutEvent? _sfxOutput;
        private WaveOutEvent? _musicPreviewOutput;

        private double _musicVolume = 0.7;
        private double _sfxVolume = 0.7;

        private bool _isMuted;
        private bool _isBgmLooping = true;
        private bool _bgmReady;
        private bool _pendingBgmPlay;
        private bool _disposed;

        private string? _currentBgmPath;

        public double MusicVolume
        {
            get => _musicVolume;
            set
            {
                _musicVolume = Math.Clamp(value, 0.0, 1.0);
                UpdateBgmVolume();
                UpdateMusicPreviewVolume();
            }
        }

        public double SfxVolume
        {
            get => _sfxVolume;
            set
            {
                _sfxVolume = Math.Clamp(value, 0.0, 1.0);
                UpdateAllSfxVolumes();
            }
        }

        public bool IsMuted
        {
            get => _isMuted;
            set
            {
                _isMuted = value;
                UpdateBgmVolume();
                UpdateMusicPreviewVolume();
                UpdateAllSfxVolumes();
            }
        }

        public AudioService(string? audioBaseDirectory = null)
        {
            _audioBaseDirectory = audioBaseDirectory
                ?? Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Assets",
                    "Audio"
                );

            // Khởi tạo bộ phát nhạc nền
            _bgmPlayer = new MediaPlayer();
            _bgmFadeTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(30)
            };

            _bgmFadeTimer.Tick += OnBgmFadeTimerTick;

            _bgmFadeInTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(30)
            };

            _bgmFadeInTimer.Tick += OnBgmFadeInTimerTick;

            _bgmPlayer.MediaEnded += OnBgmMediaEnded;
            _bgmPlayer.MediaOpened += OnBgmMediaOpened;
            _bgmPlayer.MediaFailed += OnMediaFailed;

            UpdateBgmVolume();

            // Khởi tạo bộ trộn SFX
            var sfxFormat = WaveFormat.CreateIeeeFloatWaveFormat(
                SfxSampleRate,
                SfxChannels
            );

            _sfxMixer = new MixingSampleProvider(sfxFormat)
            {
                ReadFully = true
            };

            _sfxVolumeProvider = new VolumeSampleProvider(_sfxMixer)
            {
                Volume = (float)GetEffectiveSfxVolume()
            };

            // Khởi tạo bộ trộn Music Preview
            _musicPreviewMixer = new MixingSampleProvider(sfxFormat)
            {
                ReadFully = true
            };

            _musicPreviewVolumeProvider = new VolumeSampleProvider(_musicPreviewMixer)
            {
                Volume = (float)GetEffectiveMusicVolume()
            };

            // Giữ thiết bị phát SFX hoạt động liên tục
            InitializeSfxOutput();
            InitializeMusicPreviewOutput();
        }

        private void InitializeSfxOutput()
        {
            try
            {
                _sfxOutput = new WaveOutEvent
                {
                    DesiredLatency = 100,
                    NumberOfBuffers = 3
                };

                _sfxOutput.Init(_sfxVolumeProvider);
                _sfxOutput.Play();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[AudioService] SFX output initialization failed: {ex.Message}"
                );

                _sfxOutput?.Dispose();
                _sfxOutput = null;
            }
        }
        private void InitializeMusicPreviewOutput()
        {
            try
            {
                _musicPreviewOutput = new WaveOutEvent
                {
                    DesiredLatency = 100,
                    NumberOfBuffers = 3
                };

                _musicPreviewOutput.Init(_musicPreviewVolumeProvider);
                _musicPreviewOutput.Play();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[AudioService] Music preview initialization failed: {ex.Message}"
                );

                _musicPreviewOutput?.Dispose();
                _musicPreviewOutput = null;
            }
        }

        public void SetMusicVolumePercent(double percent)
        {
            MusicVolume = percent / 100.0;
        }

        public void SetSfxVolumePercent(double percent)
        {
            SfxVolume = percent / 100.0;
        }

        // =========================
        // BGM
        // =========================

        public void PlayBgm(string filePath, bool loop = true, bool fadeIn = false)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (string.IsNullOrWhiteSpace(filePath))
                return;

            string? resolvedPath = ResolveAudioPath(filePath);

            if (resolvedPath == null)
                return;

            RunOnUiThread(() =>
            {
                if (_disposed)
                    return;

                ResetBgmFadeCore();
                ResetBgmFadeInCore();

                _isBgmLooping = loop;

                if (fadeIn)
                {
                    _bgmFadeInMultiplier = 0.0;
                    _pendingBgmFadeIn = true;
                }

                if (string.Equals(
                    _currentBgmPath,
                    resolvedPath,
                    StringComparison.OrdinalIgnoreCase))
                {
                    if (_bgmReady)
                    {
                        _bgmPlayer.Position = TimeSpan.Zero;
                        UpdateBgmVolumeCore();
                        _bgmPlayer.Play();

                        if (_pendingBgmFadeIn)
                        {
                            _pendingBgmFadeIn = false;
                            StartBgmFadeInCore();
                        }
                    }
                    else
                    {
                        _pendingBgmPlay = true;
                    }

                    return;
                }

                _bgmPlayer.Stop();
                _bgmPlayer.Close();

                _currentBgmPath = resolvedPath;
                _bgmReady = false;
                _pendingBgmPlay = true;

                _bgmPlayer.Open(
                    new Uri(resolvedPath, UriKind.Absolute)
                );



                UpdateBgmVolume();
            });
        }

        public void PauseBgm()
        {
            if (_disposed)
                return;

            RunOnUiThread(() =>
            {
                if (!_disposed)
                    _bgmPlayer.Pause();
            });
        }

        public void ResumeBgm()
        {
            if (_disposed || _currentBgmPath == null)
                return;

            RunOnUiThread(() =>
            {
                if (!_disposed && _bgmReady)
                    _bgmPlayer.Play();
            });
        }

        public void StopBgm()
        {
            if (_disposed)
                return;

            RunOnUiThread(() =>
            {
                if (!_disposed)
                {
                    _bgmPlayer.Stop();
                    _bgmPlayer.Position = TimeSpan.Zero;
                }
            });
        }

        private void OnBgmMediaOpened(object? sender, EventArgs e)
        {
            _bgmReady = true;

            if (_pendingBgmPlay && !_disposed)
            {
                _pendingBgmPlay = false;
                UpdateBgmVolume();
                _bgmPlayer.Play();

                if (_pendingBgmFadeIn)
                {
                    _pendingBgmFadeIn = false;
                    StartBgmFadeInCore();
                }
            }
        }

        private void OnBgmMediaEnded(object? sender, EventArgs e)
        {
            if (_disposed || !_isBgmLooping)
                return;

            _bgmPlayer.Position = TimeSpan.Zero;
            _bgmPlayer.Play();
        }

        public void StartBgmFadeOut(TimeSpan duration)
        {
            RunOnUiThread(() =>
            {
                if (_disposed)
                    return;

                _bgmFadeTimer.Stop();

                _bgmFadeDuration = duration;
                _bgmFadeStopwatch = Stopwatch.StartNew();
                _bgmFadeMultiplier = 1.0;

                if (duration <= TimeSpan.Zero)
                {
                    _bgmFadeMultiplier = 0.0;
                    UpdateBgmVolumeCore();
                    return;
                }

                _bgmFadeTimer.Start();
                UpdateBgmVolumeCore();
            });
        }

        public void ResetBgmFade()
        {
            RunOnUiThread(ResetBgmFadeCore);
        }

        private void ResetBgmFadeCore()
        {
            _bgmFadeTimer.Stop();
            _bgmFadeStopwatch?.Stop();
            _bgmFadeStopwatch = null;

            _bgmFadeMultiplier = 1.0;

            UpdateBgmVolumeCore();
        }

        public void PauseBgmFade()
        {
            RunOnUiThread(() =>
            {
                _bgmFadeTimer.Stop();
                _bgmFadeStopwatch?.Stop();
            });
        }

        public void ResumeBgmFade()
        {
            RunOnUiThread(() =>
            {
                if (_disposed ||
                    _bgmFadeStopwatch == null ||
                    _bgmFadeMultiplier <= 0.0)
                {
                    return;
                }

                _bgmFadeStopwatch.Start();
                _bgmFadeTimer.Start();
            });
        }

        private void OnBgmFadeTimerTick(object? sender, EventArgs e)
        {
            if (_disposed || _bgmFadeStopwatch == null)
                return;

            double progress =
                _bgmFadeStopwatch.Elapsed.TotalMilliseconds /
                _bgmFadeDuration.TotalMilliseconds;

            _bgmFadeMultiplier = Math.Clamp(1.0 - progress, 0.0, 1.0);

            UpdateBgmVolumeCore();

            if (_bgmFadeMultiplier <= 0.0)
            {
                _bgmFadeTimer.Stop();
                _bgmFadeStopwatch.Stop();
            }
        }
        private void UpdateBgmVolume()
        {
            RunOnUiThread(UpdateBgmVolumeCore);
        }

        private void UpdateBgmVolumeCore()
        {
            if (_disposed)
                return;

            _bgmPlayer.Volume = _isMuted
                ? 0.0
                : _musicVolume * _bgmFadeMultiplier * _bgmFadeInMultiplier;
        }

        // =========================
        // BGM FADE-IN
        // =========================

        private void StartBgmFadeInCore()
        {
            _bgmFadeInTimer.Stop();
            _bgmFadeInStopwatch?.Stop();

            _bgmFadeInMultiplier = 0.0;
            _bgmFadeInStopwatch = Stopwatch.StartNew();

            UpdateBgmVolumeCore();
            _bgmFadeInTimer.Start();
        }

        private void ResetBgmFadeInCore()
        {
            _bgmFadeInTimer.Stop();
            _bgmFadeInStopwatch?.Stop();
            _bgmFadeInStopwatch = null;

            _pendingBgmFadeIn = false;
            _bgmFadeInMultiplier = 1.0;

            UpdateBgmVolumeCore();
        }

        private void OnBgmFadeInTimerTick(object? sender, EventArgs e)
        {
            if (_disposed || _bgmFadeInStopwatch == null)
                return;

            double progress =
                _bgmFadeInStopwatch.Elapsed.TotalMilliseconds /
                BgmFadeInDuration.TotalMilliseconds;

            _bgmFadeInMultiplier = Math.Clamp(progress, 0.0, 1.0);

            UpdateBgmVolumeCore();

            if (_bgmFadeInMultiplier >= 1.0)
            {
                _bgmFadeInTimer.Stop();
                _bgmFadeInStopwatch.Stop();
                _bgmFadeInStopwatch = null;
            }
        }

        // =========================
        // MUSIC PREVIEW
        // =========================

        public void PreloadMusicPreview(string filePath)
        {
            if (_disposed || string.IsNullOrWhiteSpace(filePath))
                return;

            string? resolvedPath = ResolveAudioPath(filePath);

            if (resolvedPath == null)
                return;

            try
            {
                _musicPreviewSound = LoadCachedSound(resolvedPath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"[AudioService] Music preview preload failed: {ex.Message}"
                );
            }
        }

        public void PreviewMusic()
        {
            if (_disposed || _isMuted || _musicVolume <= 0.0)
                return;

            if (_musicPreviewSound == null)
                return;

            var voice = new CachedSoundSampleProvider(_musicPreviewSound);

            _musicPreviewMixer.AddMixerInput(voice);
        }

        private double GetEffectiveMusicVolume()
        {
            return _isMuted ? 0.0 : _musicVolume;
        }

        private void UpdateMusicPreviewVolume()
        {
            _musicPreviewVolumeProvider.Volume =
                (float)GetEffectiveMusicVolume();
        }

        // =========================
        // SFX
        // =========================

        public void PreloadSfx(
            string key,
            string filePath,
            int poolSize = 4)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (string.IsNullOrWhiteSpace(key) ||
                string.IsNullOrWhiteSpace(filePath))
                return;

            string? resolvedPath = ResolveAudioPath(filePath);

            if (resolvedPath == null)
                return;

            lock (_sfxCacheLock)
            {
                if (_sfxCache.ContainsKey(key))
                    return;

                try
                {
                    _sfxCache[key] = LoadCachedSound(resolvedPath);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine(
                        $"[AudioService] Preload failed ({key}): {ex.Message}"
                    );
                }
            }
        }

        public void PlaySfx(string keyOrFilePath)
        {
            if (_disposed ||
                string.IsNullOrWhiteSpace(keyOrFilePath))
                return;

            if (_isMuted || _sfxVolume <= 0.0)
                return;

            if (_sfxOutput == null)
                InitializeSfxOutput();

            if (_sfxOutput == null)
                return;

            CachedSound? sound;

            lock (_sfxCacheLock)
            {
                if (!_sfxCache.TryGetValue(
                    keyOrFilePath,
                    out sound))
                {
                    string? resolvedPath =
                        ResolveAudioPath(keyOrFilePath);

                    if (resolvedPath == null)
                        return;

                    try
                    {
                        sound = LoadCachedSound(resolvedPath);
                        _sfxCache[keyOrFilePath] = sound;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine(
                            $"[AudioService] Load SFX failed: {ex.Message}"
                        );

                        return;
                    }
                }
            }

            if (sound == null)
                return;

            // Mỗi lần phát tạo một luồng riêng.
            // Vì vậy nhiều SFX có thể phát chồng lên nhau.
            var voice = new CachedSoundSampleProvider(sound);

            _sfxMixer.AddMixerInput(voice);
        }

        private CachedSound LoadCachedSound(string filePath)
        {
            using var reader = new AudioFileReader(filePath);

            ISampleProvider provider = reader;

            // Chuyển âm thanh mono thành stereo
            if (provider.WaveFormat.Channels == 1)
            {
                provider = new MonoToStereoSampleProvider(provider);
            }
            else if (provider.WaveFormat.Channels != 2)
            {
                throw new NotSupportedException(
                    "SFX chỉ hỗ trợ file âm thanh mono hoặc stereo."
                );
            }

            // Đưa tất cả âm thanh về cùng sample rate
            if (provider.WaveFormat.SampleRate != SfxSampleRate)
            {
                provider = new WdlResamplingSampleProvider(
                    provider,
                    SfxSampleRate
                );
            }

            var samples = new List<float>();
            var buffer = new float[4096];

            int read;

            while ((read = provider.Read(
                buffer,
                0,
                buffer.Length)) > 0)
            {
                for (int i = 0; i < read; i++)
                {
                    samples.Add(buffer[i]);
                }
            }

            return new CachedSound(
                samples.ToArray(),
                WaveFormat.CreateIeeeFloatWaveFormat(
                    SfxSampleRate,
                    SfxChannels
                )
            );
        }

        private double GetEffectiveSfxVolume()
        {
            return _isMuted ? 0.0 : _sfxVolume;
        }

        private void UpdateAllSfxVolumes()
        {
            _sfxVolumeProvider.Volume =
                (float)GetEffectiveSfxVolume();
        }

        // =========================
        // AUDIO PATH
        // =========================

        private string? ResolveAudioPath(string filePath)
        {
            if (Path.IsPathRooted(filePath))
            {
                return File.Exists(filePath)
                    ? filePath
                    : null;
            }

            string candidate = Path.Combine(
                _audioBaseDirectory,
                filePath
            );

            if (File.Exists(candidate))
                return candidate;

            string baseRelative = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                filePath
            );

            return File.Exists(baseRelative)
                ? baseRelative
                : null;
        }

        private static void RunOnUiThread(Action action)
        {
            var dispatcher = Application.Current?.Dispatcher;

            if (dispatcher == null || dispatcher.CheckAccess())
                action();
            else
                dispatcher.Invoke(action);
        }

        private static void OnMediaFailed(
            object? sender,
            ExceptionEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[AudioService] MediaFailed: {e.ErrorException?.Message}"
            );
        }

        // =========================
        // DISPOSE
        // =========================

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            void Cleanup()
            {
                _bgmFadeTimer.Stop();
                _bgmFadeTimer.Tick -= OnBgmFadeTimerTick;

                _bgmFadeStopwatch?.Stop();
                _bgmFadeStopwatch = null;

                _bgmFadeInTimer.Stop();
                _bgmFadeInTimer.Tick -= OnBgmFadeInTimerTick;

                _bgmFadeInStopwatch?.Stop();
                _bgmFadeInStopwatch = null;

                _musicPreviewOutput?.Stop();
                _musicPreviewOutput?.Dispose();
                _musicPreviewOutput = null;

                _musicPreviewSound = null;

                _bgmPlayer.MediaOpened -= OnBgmMediaOpened;
                _bgmPlayer.MediaEnded -= OnBgmMediaEnded;
                _bgmPlayer.MediaFailed -= OnMediaFailed;

                _bgmPlayer.Stop();
                _bgmPlayer.Close();

                _sfxOutput?.Stop();
                _sfxOutput?.Dispose();
                _sfxOutput = null;

                lock (_sfxCacheLock)
                {
                    _sfxCache.Clear();
                }
            }

            var dispatcher = Application.Current?.Dispatcher;

            if (dispatcher == null || dispatcher.CheckAccess())
                Cleanup();
            else
                dispatcher.Invoke(Cleanup);
        }

        // =========================
        // CACHED SOUND
        // =========================

        private sealed class CachedSound
        {
            public float[] AudioData { get; }
            public WaveFormat WaveFormat { get; }

            public CachedSound(
                float[] audioData,
                WaveFormat waveFormat)
            {
                AudioData = audioData;
                WaveFormat = waveFormat;
            }
        }

        private sealed class CachedSoundSampleProvider : ISampleProvider
        {
            private readonly CachedSound _sound;
            private long _position;

            public WaveFormat WaveFormat => _sound.WaveFormat;

            public CachedSoundSampleProvider(CachedSound sound)
            {
                _sound = sound;
                _position = 0;
            }

            public int Read(
                float[] buffer,
                int offset,
                int count)
            {
                long available =
                    _sound.AudioData.Length - _position;

                if (available <= 0)
                    return 0;

                int samplesToCopy = (int)Math.Min(
                    available,
                    count
                );

                Array.Copy(
                    _sound.AudioData,
                    _position,
                    buffer,
                    offset,
                    samplesToCopy
                );

                _position += samplesToCopy;

                return samplesToCopy;
            }
        }
    }
}
