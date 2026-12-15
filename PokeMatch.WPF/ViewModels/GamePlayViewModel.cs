using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PokeMatch.WPF.Core;
using PokeMatch.WPF.Models;
using PokeMatch.WPF.Services;

namespace PokeMatch.WPF.ViewModels
{
    public enum GameState
    {
        Playing,
        Won,
        GameOver
    }

    /// <summary>Hai ô vừa được nối hợp lệ cùng đường nối (danh sách toạ độ uốn khúc) để View vẽ tia sét.</summary>
    public sealed record PairMatchedEventArgs(TileViewModel First, TileViewModel Second, PathResult Path);

    /// <summary>
    /// Game loop của màn chơi: chọn ô, kiểm tra đường nối, tính điểm, dồn thẻ theo level, đếm ngược, trừ tim,
    /// tự xáo khi bế tắc, chuyển level.
    /// ViewModel không chạm UI/âm thanh; các hiệu ứng được View gắn vào qua các event bên dưới.
    /// </summary>
    public partial class GamePlayViewModel : ObservableObject, IDisposable
    {
        private readonly GamePlayOptions _options;
        private readonly IGameClock _clock;
        private readonly IDelayScheduler _scheduler;
        private readonly Random _random;
        private readonly IGameSaveService? _saveService;
        private readonly List<IDisposable> _pending = new();
        private bool _finalMusicFadeTriggered;
        private IDisposable? _statusTimer;
        private TileViewModel? _firstSelected;
        private LevelRule _rule = LevelRule.Static;
        private int _levelStartScore;
        private bool _isResolving;
        private bool _isTransitioning;
        private bool _isDisposed;
        private bool _isHintActive;
        private TileViewModel? _hintedFirst;
        private TileViewModel? _hintedSecond;
        private int _hintGeneration;
        private bool _manualShufflePending;

        [ObservableProperty]
        private bool _isPaused;

        [ObservableProperty]
        private PauseMenuViewModel _pauseMenu = null!;

        [ObservableProperty]
        private int _score;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TimerText))]
        private int _remainingSeconds;

        [ObservableProperty]
        private int _lives;

        /// <summary>Level hiện tại, bắt đầu từ 1.</summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(LevelText))]
        private int _level = 1;

        [ObservableProperty]
        private GameState _state;

        /// <summary>Thông báo giữa bàn cờ: "SHUFFLE!", "TIME UP!", "LEVEL 1 CLEAR!", "YOU WIN!", "GAME OVER".</summary>
        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private bool _isStatusVisible;

        [ObservableProperty]
        private int _boardRows;

        [ObservableProperty]
        private int _boardColumns;

        [ObservableProperty]
        private string _difficultyText = "DIFFICULTY: EASY";

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HintButtonText))]
        [NotifyCanExecuteChangedFor(nameof(HintCommand))]
        private int _remainingHints = 3;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(ShuffleButtonText))]
        [NotifyCanExecuteChangedFor(nameof(ShuffleCommand))]
        private int _remainingShuffles = 3;

        [ObservableProperty]
        private bool _isAutoClearVisible = false;

        /// <summary>Dữ liệu bàn cờ hiện tại.</summary>
        public BoardModel Board { get; private set; } = null!;

        /// <summary>Danh sách ô theo thứ tự hàng (row-major) cho UniformGrid.</summary>
        public ObservableCollection<TileViewModel> Tiles { get; } = new();

        /// <summary>Đồng hồ HUD dạng mm:ss.</summary>
        public string TimerText => $"{RemainingSeconds / 60:00}:{RemainingSeconds % 60:00}";

        /// <summary>Nhãn level trên HUD, ví dụ "LEVEL 2/3".</summary>
        public string LevelText => _options.IsInfinite ? $"LEVEL {Level}/∞" : $"LEVEL {Level}/{_options.MaxLevel}";

        /// <summary>Nút Hint hiển thị số lượt còn lại.</summary>
        public string HintButtonText => $"HINT({RemainingHints})";

        /// <summary>Nút Shuffle hiển thị số lượt còn lại.</summary>
        public string ShuffleButtonText => $"SHUFFLE({RemainingShuffles})";

        /// <summary>Luật dồn thẻ của level hiện tại.</summary>
        public LevelRule CurrentRule => _rule;

        // ---------- Sự kiện cho View / hiệu ứng (luôn phát trên UI thread) ----------

        /// <summary>Nối đúng: phát âm thanh Match + vẽ tia sét theo <see cref="PairMatchedEventArgs.Path"/>.</summary>
        public event Action<PairMatchedEventArgs>? PairMatched;

        /// <summary>Nối sai: phát âm thanh Fail + lắc hai ô.</summary>
        public event Action<TileViewModel, TileViewModel>? PairRejected;

        /// <summary>Sau RemoveDelay: cặp ô đã bị xoá khỏi bàn, kích hoạt hiệu ứng nổ.</summary>
        public event Action<TileViewModel, TileViewModel>? PairRemoved;

        /// <summary>
        /// Các thẻ vừa được dồn (level 2, 3). Dữ liệu và UI đã ở vị trí MỚI; <see cref="TileMove.From"/> là chỗ cũ,
        /// dùng để chạy hiệu ứng rơi/trượt từ vị trí cũ về vị trí mới.
        /// </summary>
        public event Action<IReadOnlyList<TileMove>>? TilesShifted;

        /// <summary>Bàn cờ vừa được xáo trộn vì bế tắc (đã hiện "SHUFFLE!").</summary>
        public event Action? BoardShuffled;

        /// <summary>Начинает fade-out перед ручным перемешиванием.</summary>
        public event Action? BoardShuffleStarting;

        /// <summary>Gợi ý một cặp hợp lệ để View phát hiệu ứng nhấp nháy.</summary>
        public event Action<TileViewModel, TileViewModel>? HintShown;

        /// <summary>Vừa mất một tim (hết giờ, hoặc bế tắc nếu bật <see cref="GamePlayOptions.StalemateCostsHeart"/>).</summary>
        public event Action? LifeLost;

        /// <summary>Vừa dọn sạch một level (tham số: số level). Sắp chuyển level hoặc thắng cả ván.</summary>
        public event Action<int>? LevelCleared;

        /// <summary>Một level bắt đầu (kể cả khi chơi lại level sau khi hết giờ). Tham số: số level.</summary>
        public event Action<int>? LevelStarted;

        // Thông báo khi người chơi restart toàn bộ ván game.
        public event Action? GameRestarted;

        // Yêu cầu giảm âm lượng nhạc khi còn 3 giây.
        public event Action<TimeSpan>? MusicFadeOutRequested;

        // Yêu cầu tạm dừng quá trình fade khi game Pause.
        public event Action? MusicFadePauseRequested;

        // Yêu cầu tiếp tục fade khi game Resume.
        public event Action? MusicFadeResumeRequested;

        /// <summary>Ván kết thúc: true = thắng hết các level, false = thua.</summary>
        public event Action<bool>? GameFinished;

        // Thông báo cho MainViewModel khi cần quay về Menu.
        public event Action? MainMenuRequested;

        // Thông báo cho MainViewModel khi cần mở Settings.
        public event Action? SettingsRequested;

        public GamePlayViewModel(
            GamePlayOptions? options = null,
            IGameClock? clock = null,
            IDelayScheduler? scheduler = null,
            Random? random = null,
            IGameSaveService? saveService = null,
            GameSaveData? initialSave = null)
        {
            _options = options ?? new GamePlayOptions();
            _clock = clock ?? new DispatcherGameClock();
            _scheduler = scheduler ?? new DispatcherDelayScheduler();
            _random = random ?? Random.Shared;
            _saveService = saveService;

            PauseMenu = new PauseMenuViewModel();

            PauseMenu.ResumeRequested += Resume;
            PauseMenu.RestartRequested += Restart;

            // Nhận yêu cầu quay về Main Menu.
            PauseMenu.MainMenuRequested += ReturnToMainMenu;

            // Nhận yêu cầu mở Settings.
            PauseMenu.SettingsRequested += OpenSettings;

            _clock.Tick += OnClockTick;

            if (initialSave != null && initialSave.IsResumable(out var savedBoard) && savedBoard != null)
            {
                RestoreFromSave(initialSave, savedBoard);
            }
            else
            {
                StartNewGame();
            }
        }

        // ---------- Bắt đầu / tải ván ----------

        [RelayCommand]
        private void Restart()
        {
            if (_isDisposed) return;
            _saveService?.DeleteSave();
            GameRestarted?.Invoke();
            StartNewGame();
        }

        /// <summary>Ván mới: về level 1, điểm 0, đủ tim.</summary>
        private void StartNewGame()
        {
            CancelPending();
            HideStatus();

            Score = 0;
            Lives = _options.Lives;
            RemainingHints = 3;
            RemainingShuffles = 3;
            _isHintActive = false;
            _hintedFirst = _hintedSecond = null;
            State = GameState.Playing;
            IsPaused = false;

            StartLevel(1);
        }

        /// <summary>Khôi phục đầy đủ trạng thái ván chơi từ file save JSON (Continue).</summary>
        private void RestoreFromSave(GameSaveData save, BoardModel board)
        {
            CancelPending();
            HideStatus();

            Level = _options.IsInfinite ? Math.Max(1, save.Level) : Math.Clamp(save.Level, 1, _options.MaxLevel);
            _rule = LevelRules.ForLevel(Level);
            Score = save.Score;
            _levelStartScore = Math.Clamp(save.LevelStartScore, 0, save.Score);
            Lives = save.Lives;
            RemainingHints = Math.Max(0, save.RemainingHints);
            RemainingShuffles = Math.Max(0, save.RemainingShuffles);
            RemainingSeconds = save.RemainingSeconds;
            _finalMusicFadeTriggered = false;
            DifficultyText = $"DIFFICULTY: {save.Difficulty}";
            State = GameState.Playing;
            IsPaused = false;
            _isTransitioning = false;

            LoadBoardCore(board);

            if (!_clock.IsRunning && !_isDisposed) _clock.Start();
            LevelStarted?.Invoke(Level);

            if (!Board.IsCleared && !PathFinder.CheckAvailableMoves(Board))
            {
                HandleStalemate();
            }
        }

        /// <summary>Bắt đầu một level: bàn mới giải được theo luật dồn thẻ của level, đồng hồ đếm lại từ đầu.</summary>
        private void StartLevel(int level, bool persistSave = false)
        {
            CancelPending();
            HideStatus();

            Level = level;
            _rule = LevelRules.ForLevel(level);
            _levelStartScore = Score;
            _isTransitioning = false;
            _finalMusicFadeTriggered = false;
            RemainingSeconds = _options.TimeLimitSeconds;

            LoadBoardCore(BoardGenerator.GenerateBoard(
                _options.Rows, _options.Columns, PickSpriteIds(), _random, _rule));

            if (!_clock.IsRunning && !_isDisposed) _clock.Start();
            if (persistSave) SaveProgress();
            LevelStarted?.Invoke(level);
        }

        /// <summary>
        /// Nạp một bàn cờ có sẵn (dùng cho Continue từ file save hoặc test). Không đổi điểm/tim/thời gian/level.
        /// </summary>
        public void LoadBoard(BoardModel board)
        {
            ArgumentNullException.ThrowIfNull(board);
            CancelPending();
            LoadBoardCore(board);
        }

        private void LoadBoardCore(BoardModel board)
        {
            Board = board;
            BoardRows = board.Rows;
            BoardColumns = board.Columns;

            _firstSelected = null;
            _isResolving = false;

            Tiles.Clear();
            foreach (var tile in board.GetAllTiles())
            {
                Tiles.Add(new TileViewModel(tile));
            }
        }

        private List<int> PickSpriteIds()
        {
            int count = Math.Clamp(_options.TypeCount, 1, SpriteCatalog.AllIds.Count);
            return SpriteCatalog.AllIds.OrderBy(_ => _random.Next()).Take(count).ToList();
        }

        public TileViewModel GetTile(int row, int col) => Tiles[row * BoardColumns + col];

        // ---------- Chọn 2 ô ----------

        /// <summary>
        /// Người chơi bấm một ô. Ô thứ nhất: chọn. Bấm lại cùng ô: bỏ chọn.
        /// Ô thứ hai: kiểm tra đường nối bằng <see cref="PathFinder"/>.
        /// </summary>
        [RelayCommand]
        public void SelectTile(TileViewModel? tile)
        {
            if (tile == null || _isDisposed || IsPaused || _isResolving || State != GameState.Playing) return;
            if (tile.IsEmpty || tile.Model.IsDeleted) return;

            if (_firstSelected == null)
            {
                _firstSelected = tile;
                tile.SetSelected(true);
                return;
            }

            if (ReferenceEquals(_firstSelected, tile))
            {
                tile.SetSelected(false);
                _firstSelected = null;
                return;
            }

            var first = _firstSelected;
            _firstSelected = null;

            var path = PathFinder.FindPath(Board, first.Model, tile.Model);
            if (path == null)
            {
                first.SetSelected(false);
                tile.SetSelected(false);
                PairRejected?.Invoke(first, tile);
                return;
            }

            tile.SetSelected(true);
            _isResolving = true; // khoá input trong lúc tia sét chạy
            PairMatched?.Invoke(new PairMatchedEventArgs(first, tile, path));
            Schedule(_options.RemoveDelay, () => ResolveMatch(first, tile));
        }

        /// <summary>Sau RemoveDelay: xoá cặp, cộng điểm, nổ; rồi dồn thẻ, kiểm tra thắng và bế tắc.</summary>
        private void ResolveMatch(TileViewModel a, TileViewModel b)
        {
            if (_isDisposed || State != GameState.Playing)
            {
                _isResolving = false;
                return;
            }

            if (!Board.RemovePair(a.Model, b.Model))
            {
                a.SetSelected(false);
                b.SetSelected(false);
                _isResolving = false;
                return;
            }

            if (_isHintActive &&
                (ReferenceEquals(a, _hintedFirst) && ReferenceEquals(b, _hintedSecond) ||
                 ReferenceEquals(a, _hintedSecond) && ReferenceEquals(b, _hintedFirst)))
            {
                _isHintActive = false;
                _hintedFirst = _hintedSecond = null;
                _hintGeneration++;
            }

            a.BeginExplosion();
            b.BeginExplosion();
            Score += _options.ScorePerMatch;
            PairRemoved?.Invoke(a, b);

            if (_rule == LevelRule.Static)
            {
                // Không dồn thẻ: mở khoá input ngay, ô nổ xong thì ẩn.
                Schedule(_options.ExplosionDuration, () =>
                {
                    a.EndExplosion();
                    b.EndExplosion();
                });
                CompleteRemoval();
            }
            else
            {
                // Có dồn thẻ: đợi ô nổ xong rồi mới dồn, vì ô nổ đang chiếm chỗ trên lưới.
                // Input vẫn khoá (_isResolving) cho tới khi dồn xong.
                Schedule(_options.ExplosionDuration, () =>
                {
                    a.EndExplosion();
                    b.EndExplosion();
                    CompleteRemoval();
                });
            }
        }

        /// <summary>
        /// Hoàn tất một lượt ăn theo đúng thứ tự luật: dồn thẻ -> thắng level? -> quét bế tắc (sau khi đã dồn).
        /// </summary>
        private void CompleteRemoval()
        {
            _isResolving = false;
            if (_isDisposed || State != GameState.Playing) return;

            var moves = GravityEngine.Apply(Board, _rule);
            if (moves.Count > 0)
            {
                foreach (var tile in Tiles)
                {
                    tile.Refresh();
                }
                TilesShifted?.Invoke(moves);
            }

            if (Board.IsCleared)
            {
                CompleteLevel();
                return;
            }

            if (!PathFinder.CheckAvailableMoves(Board))
            {
                HandleStalemate();
            }

            if (State == GameState.Playing)
            {
                SaveProgress();
            }
        }

        // ---------- Qua level ----------

        private void CompleteLevel()
        {
            Score += RemainingSeconds * _options.TimeBonusPerSecond;
            LevelCleared?.Invoke(Level);

            if (!_options.IsInfinite && Level >= _options.MaxLevel)
            {
                EndGame(won: true);
                return;
            }

            // Nghỉ ngắn rồi sang level kế tiếp; đồng hồ tạm dừng, input bị khoá.
            int nextLevel = Level + 1;
            _isTransitioning = true;
            _isResolving = true;
            ShowStatus($"LEVEL {Level} CLEAR!", _options.LevelTransitionDelay);
            Schedule(_options.LevelTransitionDelay, () =>
            {
                if (_isDisposed || State != GameState.Playing) return;
                StartLevel(nextLevel, persistSave: true);
            });
        }

        // ---------- Bế tắc & xáo bàn ----------

        private void HandleStalemate()
        {
            if (_options.StalemateCostsHeart && LoseLife()) return; // hết tim: game over, không xáo nữa
            AutoShuffle();
        }

        /// <summary>
        /// Hoán đổi ngẫu nhiên loại của các thẻ còn lại cho tới khi có nước đi, rồi hiện "SHUFFLE!".
        /// Tự gọi khi <see cref="PathFinder.CheckAvailableMoves"/> trả về false.
        /// </summary>
        public void AutoShuffle()
        {
            if (_isDisposed || State != GameState.Playing) return;

            _firstSelected = null; // ShuffleRemaining đưa mọi thẻ còn lại về Normal
            BoardGenerator.ShuffleRemaining(Board, _random, _rule);
            foreach (var tile in Tiles)
            {
                tile.Refresh();
            }

            ShowStatus("SHUFFLE!", _options.StatusDuration);
            BoardShuffled?.Invoke();
        }

        // ---------- Đếm ngược & tim ----------

        private void OnClockTick()
        {
            if (_isDisposed || IsPaused || _isTransitioning || State != GameState.Playing) return;

            if (RemainingSeconds > 0) RemainingSeconds--;
            if (RemainingSeconds > 0)
            {
                SyncMusicFadeToRemainingTime();
                return;
            }

            OnTimeUp();
        }

        /// <summary>Hết giờ mà bàn chưa sạch: mất 1 tim và chơi lại level hiện tại (điểm của level này bị huỷ).</summary>
        private void OnTimeUp()
        {
            if (LoseLife()) return;

            Score = _levelStartScore;
            StartLevel(Level, persistSave: true);
            ShowStatus("TIME UP!", _options.StatusDuration);
        }

        /// <returns>True nếu hết tim và ván đã kết thúc.</returns>
        private bool LoseLife()
        {
            Lives = Math.Max(0, Lives - 1);
            LifeLost?.Invoke();

            if (Lives > 0) return false;

            EndGame(won: false);
            return true;
        }

        private void EndGame(bool won)
        {
            State = won ? GameState.Won : GameState.GameOver;
            _isTransitioning = false;
            _clock.Stop();
            _saveService?.DeleteSave();
            ShowStatus(won ? "YOU WIN!" : "GAME OVER", duration: null);
            GameFinished?.Invoke(won);
        }

        // ---------- Thông báo giữa bàn cờ ----------

        private void ShowStatus(string message, TimeSpan? duration)
        {
            _statusTimer?.Dispose();
            _statusTimer = null;

            StatusMessage = message;
            IsStatusVisible = true;

            if (duration.HasValue)
            {
                _statusTimer = _scheduler.Schedule(duration.Value, HideStatus);
            }
        }

        private void HideStatus()
        {
            _statusTimer?.Dispose();
            _statusTimer = null;

            IsStatusVisible = false;
            StatusMessage = string.Empty;
        }

        // ---------- Hẹn giờ một lần ----------

        private void Schedule(TimeSpan delay, Action action)
        {
            IDisposable? handle = null;
            handle = _scheduler.Schedule(delay, () =>
            {
                if (handle != null) _pending.Remove(handle);
                action();
            });
            _pending.Add(handle);
        }

        private void CancelPending()
        {
            foreach (var handle in _pending)
            {
                handle.Dispose();
            }
            _pending.Clear();
            _isResolving = false;
            _manualShufflePending = false;
            _hintGeneration++;
        }

        // ---------- Pause / điều hướng ----------

        [RelayCommand]
        private void Pause()
        {
            IsPaused = true;
            MusicFadePauseRequested?.Invoke();
            if (!_manualShufflePending) SaveProgress();
        }

        [RelayCommand]
        private void Resume()
        {
            IsPaused = false;
            MusicFadeResumeRequested?.Invoke();
            ContinuePendingManualShuffle();
        }

        [RelayCommand]
        public void TogglePause()
        {
            IsPaused = !IsPaused;
            if (IsPaused)
            {
                MusicFadePauseRequested?.Invoke();
                if (!_manualShufflePending) SaveProgress();
            }
            else
            {
                MusicFadeResumeRequested?.Invoke();
                ContinuePendingManualShuffle();
            }
        }

        [RelayCommand]
        private void Back()
        {
            ReturnToMainMenu();
        }

        private bool CanHint() => RemainingHints > 0;

        [RelayCommand(CanExecute = nameof(CanHint))]
        private void Hint()
        {
            if (!CanUseBoardAction() || _isHintActive || RemainingHints <= 0 || Board.IsCleared) return;

            var move = PathFinder.FindAvailableMove(Board);
            if (move == null) return;

            RemainingHints--;
            _isHintActive = true;
            int hintGeneration = ++_hintGeneration;
            _hintedFirst = GetTile(move.First.Y, move.First.X);
            _hintedSecond = GetTile(move.Second.Y, move.Second.X);
            HintShown?.Invoke(_hintedFirst, _hintedSecond);
            SaveProgress();
            Schedule(TimeSpan.FromSeconds(4.0), () =>
            {
                if (hintGeneration != _hintGeneration) return;
                _isHintActive = false;
                _hintedFirst = _hintedSecond = null;
            });
        }

        private bool CanShuffle() => RemainingShuffles > 0;

        [RelayCommand(CanExecute = nameof(CanShuffle))]
        private void Shuffle()
        {
            if (!CanUseBoardAction() || RemainingShuffles <= 0 || Board.IsCleared) return;

            _isResolving = true;
            _firstSelected?.SetSelected(false);
            _firstSelected = null;
            RemainingShuffles--;
            _manualShufflePending = true;
            ShowStatus("SHUFFLE!", _options.StatusDuration);
            BoardShuffleStarting?.Invoke();
            ScheduleManualShuffleCompletion();
        }

        private void ScheduleManualShuffleCompletion() =>
            Schedule(TimeSpan.FromMilliseconds(200), CompleteManualShuffle);

        private void ContinuePendingManualShuffle()
        {
            if (_manualShufflePending && !IsPaused) ScheduleManualShuffleCompletion();
        }

        private void CompleteManualShuffle()
        {
            if (!_manualShufflePending || IsPaused) return;
            if (_isDisposed || State != GameState.Playing)
            {
                _manualShufflePending = false;
                _isResolving = false;
                return;
            }

            _manualShufflePending = false;
            BoardGenerator.ShuffleRemaining(Board, _random, _rule);
            foreach (var tile in Tiles) tile.Refresh();
            _isResolving = false;
            BoardShuffled?.Invoke();
            SaveProgress();
        }

        [RelayCommand]
        private void AutoClear()
        {
            if (!CanUseBoardAction() || Board.IsCleared) return;

            _firstSelected?.SetSelected(false);
            _firstSelected = null;

            // ShuffleRemaining returns a valid move sequence for the current gravity rule.
            var solution = BoardGenerator.ShuffleRemaining(Board, _random, _rule);
            foreach (var step in solution)
            {
                var first = Board[step.First.Row, step.First.Col];
                var second = Board[step.Second.Row, step.Second.Col];
                if (!Board.RemovePair(first, second)) return;

                Score += _options.ScorePerMatch;
                GravityEngine.Apply(Board, _rule);
            }

            foreach (var tile in Tiles) tile.Refresh();
            CompleteLevel();
        }

        private bool CanUseBoardAction() =>
            !_isDisposed && State == GameState.Playing && !IsPaused && !_isResolving && !_isTransitioning;

        private void ReturnToMainMenu()
        {
            SaveProgress();
            MainMenuRequested?.Invoke();
        }

        private void SaveProgress()
        {
            if (_saveService == null ||
                _isDisposed ||
                State != GameState.Playing ||
                Board == null ||
                Board.IsCleared ||
                RemainingSeconds <= 0 ||
                Lives <= 0)
            {
                return;
            }

            string difficulty = DifficultyText.StartsWith("DIFFICULTY:", StringComparison.OrdinalIgnoreCase)
                ? DifficultyText["DIFFICULTY:".Length..].Trim()
                : DifficultyText;

            _saveService.Save(Board, Score, RemainingSeconds, Lives, difficulty, Level, _levelStartScore, RemainingHints, RemainingShuffles);
        }

        private void OpenSettings()
        {
            SettingsRequested?.Invoke();
        }
        public void SyncMusicFadeToRemainingTime()
        {
            if (_isDisposed ||
                State != GameState.Playing ||
                RemainingSeconds <= 0 ||
                RemainingSeconds > 3 ||
                _finalMusicFadeTriggered)
            {
                return;
            }

            _finalMusicFadeTriggered = true;

            MusicFadeOutRequested?.Invoke(
                TimeSpan.FromSeconds(RemainingSeconds)
            );
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;

            PauseMenu.ResumeRequested -= Resume;
            PauseMenu.RestartRequested -= Restart;
            PauseMenu.MainMenuRequested -= ReturnToMainMenu;
            PauseMenu.SettingsRequested -= OpenSettings;

            CancelPending();
            _statusTimer?.Dispose();
            _statusTimer = null;

            _clock.Tick -= OnClockTick;
            _clock.Dispose();
        }
    }
}
