using PokeMatch.WPF.Core;
using PokeMatch.WPF.Models;
using PokeMatch.WPF.Services;
using PokeMatch.WPF.ViewModels;
using System.Diagnostics;
using Xunit;

namespace PokeMatch.Tests
{
    public class GamePlayViewModelTests
    {
        // ---------- Đồ giả: đồng hồ và bộ hẹn giờ chạy bằng tay ----------

        private sealed class FakeClock : IGameClock
        {
            public event Action? Tick;
            public bool IsRunning { get; private set; }
            public bool IsDisposed { get; private set; }

            public void Start() => IsRunning = true;
            public void Stop() => IsRunning = false;

            public void Dispose()
            {
                IsDisposed = true;
                IsRunning = false;
            }

            public void Advance(int seconds)
            {
                for (int i = 0; i < seconds; i++)
                {
                    if (IsRunning) Tick?.Invoke();
                }
            }
        }

        private sealed class FakeScheduler : IDelayScheduler
        {
            private sealed class Entry : IDisposable
            {
                public TimeSpan Delay { get; }
                public Action Action { get; }
                public bool Cancelled { get; private set; }
                public bool Done { get; set; }

                public Entry(TimeSpan delay, Action action)
                {
                    Delay = delay;
                    Action = action;
                }

                public void Dispose() => Cancelled = true;
            }

            private readonly List<Entry> _entries = new();

            public List<TimeSpan> Delays { get; } = new();

            public int PendingCount => _entries.Count(e => !e.Cancelled && !e.Done);

            public IDisposable Schedule(TimeSpan delay, Action action)
            {
                var entry = new Entry(delay, action);
                _entries.Add(entry);
                Delays.Add(delay);
                return entry;
            }

            /// <summary>Chạy hẹn giờ đang chờ sớm nhất. False nếu không còn cái nào.</summary>
            public bool RunNext()
            {
                var entry = _entries.FirstOrDefault(e => !e.Cancelled && !e.Done);
                if (entry == null) return false;
                entry.Done = true;
                entry.Action();
                return true;
            }

            public bool RunNextWithDelay(TimeSpan delay)
            {
                var entry = _entries.FirstOrDefault(e => !e.Cancelled && !e.Done && e.Delay == delay);
                if (entry == null) return false;
                entry.Done = true;
                entry.Action();
                return true;
            }

            public void RunAll()
            {
                while (RunNext()) { }
            }
        }

        private static (GamePlayViewModel Vm, FakeClock Clock, FakeScheduler Scheduler) Create(
            BoardModel? board = null, GamePlayOptions? options = null, int seed = 1)
        {
            var clock = new FakeClock();
            var scheduler = new FakeScheduler();
            var vm = new GamePlayViewModel(options, clock, scheduler, new Random(seed));
            if (board != null) vm.LoadBoard(board);
            return (vm, clock, scheduler);
        }

        /// <summary>Dọn sạch level hiện tại bằng bàn 1x2 rồi chạy hết hẹn giờ (qua cả màn chuyển level).</summary>
        private static void ClearCurrentLevel(GamePlayViewModel vm, FakeScheduler scheduler)
        {
            vm.LoadBoard(BoardModel.FromLayout("11"));
            vm.SelectTileCommand.Execute(vm.GetTile(0, 0));
            vm.SelectTileCommand.Execute(vm.GetTile(0, 1));
            scheduler.RunAll();
        }

        private static (TileViewModel A, TileViewModel B) ConnectablePair(GamePlayViewModel vm)
        {
            var move = PathFinder.FindAvailableMove(vm.Board);
            Assert.NotNull(move);
            return (vm.GetTile(move!.First.Y, move.First.X), vm.GetTile(move.Second.Y, move.Second.X));
        }

        // ---------- Khởi tạo ----------

        [Fact]
        public void NewGame_BuildsFullBoardAndHud()
        {
            var (vm, clock, _) = Create();

            Assert.Equal(6, vm.BoardRows);
            Assert.Equal(8, vm.BoardColumns);
            Assert.Equal(48, vm.Tiles.Count);
            Assert.Equal(0, vm.Score);
            Assert.Equal(3, vm.Lives);
            Assert.Equal("02:00", vm.TimerText);
            Assert.Equal(GameState.Playing, vm.State);
            Assert.Equal(1, vm.Level);
            Assert.Equal("LEVEL 1/3", vm.LevelText);
            Assert.Equal(LevelRule.Static, vm.CurrentRule);
            Assert.False(vm.IsStatusVisible);
            Assert.True(clock.IsRunning);
            Assert.True(PathFinder.CheckAvailableMoves(vm.Board));
        }

        [Fact]
        public void Tiles_AreRowMajorAndMatchBoard()
        {
            var (vm, _, _) = Create();

            for (int r = 0; r < vm.BoardRows; r++)
                for (int c = 0; c < vm.BoardColumns; c++)
                {
                    var tile = vm.GetTile(r, c);
                    Assert.Same(vm.Board[r, c], tile.Model);
                    Assert.Equal(r, tile.Row);
                    Assert.Equal(c, tile.Column);
                }
        }

        [Fact]
        public void LoadBoard_RebuildsTiles()
        {
            var (vm, _, _) = Create(BoardModel.FromLayout("123", "321"));

            Assert.Equal(2, vm.BoardRows);
            Assert.Equal(3, vm.BoardColumns);
            Assert.Equal(6, vm.Tiles.Count);
        }

        // ---------- Chọn 2 ô: hợp lệ ----------

        [Fact]
        public void ValidPair_RaisesPairMatchedWithPath_ThenRemovesAfterDelay()
        {
            var (vm, _, scheduler) = Create();
            var (a, b) = ConnectablePair(vm);

            PairMatchedEventArgs? matched = null;
            TileViewModel? removedA = null;
            vm.PairMatched += e => matched = e;
            vm.PairRemoved += (x, _) => removedA = x;

            vm.SelectTileCommand.Execute(a);
            vm.SelectTileCommand.Execute(b);

            // Ngay lúc nối: có đường nối, ô chưa bị xoá, chưa cộng điểm.
            Assert.NotNull(matched);
            Assert.Same(a, matched!.First);
            Assert.Same(b, matched.Second);
            Assert.InRange(matched.Path.Turns, 0, PathFinder.MaxTurns);
            Assert.Equal(new GridPoint(a.Row, a.Column), matched.Path.Points[0]);
            Assert.Equal(new GridPoint(b.Row, b.Column), matched.Path.Points[^1]);
            Assert.Equal(TimeSpan.FromMilliseconds(250), scheduler.Delays[0]);
            Assert.False(a.Model.IsDeleted);
            Assert.Equal(0, vm.Score);

            // Sau 250ms: xoá 2 ô, nổ, cộng điểm (+10).
            scheduler.RunNext();

            Assert.True(a.Model.IsDeleted);
            Assert.True(b.Model.IsDeleted);
            Assert.True(a.IsExploding);
            Assert.False(a.IsEmpty); // đang nổ thì vẫn hiện
            Assert.NotNull(removedA);
            Assert.Equal(10, vm.Score);

            // Hết hiệu ứng nổ: ẩn ô.
            scheduler.RunNext();

            Assert.False(a.IsExploding);
            Assert.True(a.IsEmpty);
            Assert.True(b.IsEmpty);
        }

        [Fact]
        public void ValidPair_ScoreAccumulatesAcrossMatches()
        {
            var (vm, _, scheduler) = Create();

            for (int i = 0; i < 3; i++)
            {
                var (a, b) = ConnectablePair(vm);
                vm.SelectTileCommand.Execute(a);
                vm.SelectTileCommand.Execute(b);
                scheduler.RunAll();
            }

            Assert.Equal(30, vm.Score);
            Assert.Equal(42, vm.Board.RemainingCount);
        }

        [Fact]
        public void InputIsIgnoredWhileMatchIsResolving()
        {
            var (vm, _, scheduler) = Create();
            var (a, b) = ConnectablePair(vm);
            vm.SelectTileCommand.Execute(a);
            vm.SelectTileCommand.Execute(b);

            var other = vm.Tiles.First(t => t != a && t != b);
            vm.SelectTileCommand.Execute(other);

            Assert.False(other.IsSelected);

            scheduler.RunNext(); // xong lượt thì chọn lại được
            vm.SelectTileCommand.Execute(other);
            Assert.True(other.IsSelected);
        }

        // ---------- Chọn 2 ô: không hợp lệ ----------

        [Fact]
        public void InvalidPair_RaisesPairRejected_AndDeselectsBoth()
        {
            var (vm, _, scheduler) = Create();
            var a = vm.Tiles[0];
            var b = vm.Tiles.First(t => t.TileId != a.TileId);

            (TileViewModel, TileViewModel)? rejected = null;
            bool matchedRaised = false;
            vm.PairRejected += (x, y) => rejected = (x, y);
            vm.PairMatched += _ => matchedRaised = true;

            vm.SelectTileCommand.Execute(a);
            Assert.True(a.IsSelected);
            vm.SelectTileCommand.Execute(b);

            Assert.NotNull(rejected);
            Assert.Same(a, rejected!.Value.Item1);
            Assert.Same(b, rejected.Value.Item2);
            Assert.False(matchedRaised);
            Assert.False(a.IsSelected);
            Assert.False(b.IsSelected);
            Assert.Equal(0, vm.Score);
            Assert.Equal(0, scheduler.PendingCount);
            Assert.Equal(48, vm.Board.RemainingCount);
        }

        [Fact]
        public void ClickingSameTileTwice_Deselects()
        {
            var (vm, _, _) = Create();
            var tile = vm.Tiles[0];

            vm.SelectTileCommand.Execute(tile);
            Assert.True(tile.IsSelected);

            vm.SelectTileCommand.Execute(tile);
            Assert.False(tile.IsSelected);
        }

        [Fact]
        public void ClickingEmptyTile_IsIgnored()
        {
            var (vm, _, scheduler) = Create();
            var (a, b) = ConnectablePair(vm);
            vm.SelectTileCommand.Execute(a);
            vm.SelectTileCommand.Execute(b);
            scheduler.RunAll();

            vm.SelectTileCommand.Execute(a); // ô đã ăn

            Assert.False(a.IsSelected);
        }

        [Fact]
        public void SelectTile_NullIsIgnored()
        {
            var (vm, _, _) = Create();

            vm.SelectTileCommand.Execute(null);

            Assert.Equal(48, vm.Board.RemainingCount);
        }

        // ---------- Pause ----------

        [Fact]
        public void WhilePaused_ClicksAndTicksAreIgnored()
        {
            var (vm, clock, _) = Create();
            vm.PauseCommand.Execute(null);

            vm.SelectTileCommand.Execute(vm.Tiles[0]);
            clock.Advance(10);

            Assert.False(vm.Tiles[0].IsSelected);
            Assert.Equal("02:00", vm.TimerText);

            vm.ResumeCommand.Execute(null);
            clock.Advance(1);
            Assert.Equal("01:59", vm.TimerText);
        }

        // ---------- Đếm ngược & tim ----------

        [Fact]
        public void Timer_CountsDownEverySecond()
        {
            var (vm, clock, _) = Create();

            clock.Advance(5);

            Assert.Equal(115, vm.RemainingSeconds);
            Assert.Equal("01:55", vm.TimerText);
        }

        [Fact]
        public void Timeout_LosesOneHeart_AndReplaysTheCurrentLevel()
        {
            var (vm, clock, _) = Create(options: new GamePlayOptions { TimeLimitSeconds = 3 });
            var oldBoard = vm.Board;
            int lifeLost = 0;
            int started = 0;
            vm.LifeLost += () => lifeLost++;
            vm.LevelStarted += _ => started++;

            clock.Advance(3);

            Assert.Equal(2, vm.Lives);
            Assert.Equal(3, vm.RemainingSeconds);
            Assert.Equal(GameState.Playing, vm.State);
            Assert.Equal(1, vm.Level);
            Assert.Equal(1, lifeLost);
            Assert.Equal(1, started);
            Assert.NotSame(oldBoard, vm.Board); // bàn mới cho level đang chơi
            Assert.Equal(48, vm.Board.RemainingCount);
            Assert.Equal("TIME UP!", vm.StatusMessage);
        }

        [Fact]
        public void Timeout_DiscardsPointsEarnedInThisLevel_ButKeepsEarlierLevels()
        {
            var options = new GamePlayOptions { TimeLimitSeconds = 10 };
            var (vm, clock, scheduler) = Create(options: options);

            ClearCurrentLevel(vm, scheduler);            // qua level 1
            Assert.Equal(2, vm.Level);
            int scoreAfterLevel1 = vm.Score;
            Assert.True(scoreAfterLevel1 > 0);

            var (a, b) = ConnectablePair(vm);            // ăn thêm 1 cặp ở level 2
            vm.SelectTileCommand.Execute(a);
            vm.SelectTileCommand.Execute(b);
            scheduler.RunAll();
            Assert.Equal(scoreAfterLevel1 + options.ScorePerMatch, vm.Score);

            clock.Advance(10);                           // hết giờ level 2

            Assert.Equal(2, vm.Level);
            Assert.Equal(2, vm.Lives);
            Assert.Equal(scoreAfterLevel1, vm.Score);
        }

        [Fact]
        public void ThreeTimeouts_EndTheGame()
        {
            var (vm, clock, _) = Create(options: new GamePlayOptions { TimeLimitSeconds = 3 });
            bool? finished = null;
            vm.GameFinished += won => finished = won;

            clock.Advance(9);

            Assert.Equal(0, vm.Lives);
            Assert.Equal(GameState.GameOver, vm.State);
            Assert.False(clock.IsRunning);
            Assert.Equal(false, finished);
            Assert.True(vm.IsStatusVisible);
            Assert.Equal("GAME OVER", vm.StatusMessage);

            // Sau khi thua không chọn được ô nữa.
            vm.SelectTileCommand.Execute(vm.Tiles[0]);
            Assert.False(vm.Tiles[0].IsSelected);
        }

        // ---------- Bế tắc ----------

        // Sau khi ăn cặp '3' ở cột 2, còn lại "12/21" là bàn bí.
        private static BoardModel StalemateAfterOneMove() => BoardModel.FromLayout("123", "213");

        [Fact]
        public void Stalemate_AutoShuffles_ShowsMessage_WithoutCostingAHeart()
        {
            var (vm, _, scheduler) = Create(StalemateAfterOneMove());
            int shuffled = 0;
            vm.BoardShuffled += () => shuffled++;

            vm.SelectTileCommand.Execute(vm.GetTile(0, 2));
            vm.SelectTileCommand.Execute(vm.GetTile(1, 2));
            scheduler.RunNext();

            Assert.Equal(1, shuffled);
            Assert.True(vm.IsStatusVisible);
            Assert.Equal("SHUFFLE!", vm.StatusMessage);
            Assert.Equal(3, vm.Lives);
            Assert.Equal(GameState.Playing, vm.State);

            // Bàn sau khi xáo giải được, ô đã ăn giữ nguyên, các Id còn lại không đổi.
            Assert.True(PathFinder.CheckAvailableMoves(vm.Board));
            Assert.True(vm.Board[0, 2].IsDeleted);
            Assert.True(vm.Board[1, 2].IsDeleted);
            var ids = vm.Board.GetRemainingTiles().Select(t => t.Id).OrderBy(i => i).ToArray();
            Assert.Equal(new[] { 1, 1, 2, 2 }, ids);
        }

        [Fact]
        public void Stalemate_MessageHidesAfterItsDuration()
        {
            var (vm, _, scheduler) = Create(StalemateAfterOneMove());
            vm.SelectTileCommand.Execute(vm.GetTile(0, 2));
            vm.SelectTileCommand.Execute(vm.GetTile(1, 2));
            scheduler.RunNext();
            Assert.True(vm.IsStatusVisible);

            scheduler.RunAll();

            Assert.False(vm.IsStatusVisible);
            Assert.Equal(string.Empty, vm.StatusMessage);
            Assert.Contains(TimeSpan.FromMilliseconds(1200), scheduler.Delays);
        }

        [Fact]
        public void Stalemate_WhenHeartCostEnabled_LosesAHeartAndStillShuffles()
        {
            var (vm, _, scheduler) = Create(StalemateAfterOneMove(),
                new GamePlayOptions { StalemateCostsHeart = true });

            vm.SelectTileCommand.Execute(vm.GetTile(0, 2));
            vm.SelectTileCommand.Execute(vm.GetTile(1, 2));
            scheduler.RunNext();

            Assert.Equal(2, vm.Lives);
            Assert.Equal("SHUFFLE!", vm.StatusMessage);
        }

        [Fact]
        public void Stalemate_WithHeartCost_OnLastHeart_EndsGameInsteadOfShuffling()
        {
            var (vm, _, scheduler) = Create(StalemateAfterOneMove(),
                new GamePlayOptions { Lives = 1, StalemateCostsHeart = true });
            int shuffled = 0;
            vm.BoardShuffled += () => shuffled++;

            vm.SelectTileCommand.Execute(vm.GetTile(0, 2));
            vm.SelectTileCommand.Execute(vm.GetTile(1, 2));
            scheduler.RunNext();

            Assert.Equal(0, shuffled);
            Assert.Equal(0, vm.Lives);
            Assert.Equal(GameState.GameOver, vm.State);
        }

        [Fact]
        public void AutoShuffle_CanBeCalledDirectly_AndKeepsBoardSolvable()
        {
            var (vm, _, _) = Create();
            vm.SelectTileCommand.Execute(vm.Tiles[0]);

            vm.AutoShuffle();

            Assert.Equal("SHUFFLE!", vm.StatusMessage);
            Assert.False(vm.Tiles[0].IsSelected);
            Assert.Equal(48, vm.Board.RemainingCount);
            Assert.True(PathFinder.CheckAvailableMoves(vm.Board));
        }

        // ---------- Thắng ----------

        [Fact]
        public void ClearingTheLastLevel_Wins_AndAddsTimeBonus()
        {
            var options = new GamePlayOptions { MaxLevel = 1 };
            var (vm, clock, scheduler) = Create(BoardModel.FromLayout("11"), options);
            bool? finished = null;
            vm.GameFinished += won => finished = won;

            clock.Advance(20);
            vm.SelectTileCommand.Execute(vm.GetTile(0, 0));
            vm.SelectTileCommand.Execute(vm.GetTile(0, 1));
            scheduler.RunNext();

            int expected = options.ScorePerMatch + (options.TimeLimitSeconds - 20) * options.TimeBonusPerSecond;
            Assert.Equal(expected, vm.Score);
            Assert.Equal(GameState.Won, vm.State);
            Assert.Equal(true, finished);
            Assert.Equal("YOU WIN!", vm.StatusMessage);
            Assert.False(clock.IsRunning);
        }

        // ---------- Restart / Dispose ----------

        [Fact]
        public void Restart_ResetsScoreLivesTimerAndBoard()
        {
            var (vm, clock, scheduler) = Create(options: new GamePlayOptions { TimeLimitSeconds = 30 });
            clock.Advance(30); // mất 1 tim, chơi lại level
            var (a, b) = ConnectablePair(vm);
            vm.SelectTileCommand.Execute(a);
            vm.SelectTileCommand.Execute(b);
            scheduler.RunAll();
            clock.Advance(5);
            Assert.Equal(10, vm.Score);
            Assert.Equal(2, vm.Lives);

            vm.RestartCommand.Execute(null);

            Assert.Equal(0, vm.Score);
            Assert.Equal(3, vm.Lives);
            Assert.Equal(1, vm.Level);
            Assert.Equal("00:30", vm.TimerText);
            Assert.Equal(GameState.Playing, vm.State);
            Assert.Equal(48, vm.Board.RemainingCount);
            Assert.Equal(48, vm.Tiles.Count);
            Assert.Equal(3, vm.RemainingHints);
            Assert.Equal(3, vm.RemainingShuffles);
            Assert.True(clock.IsRunning);
        }

        [Fact]
        public void HintCommand_DebitsOnlyOnceWhileHintIsVisible()
        {
            var (vm, _, scheduler) = Create(BoardModel.FromLayout("11"));
            int shown = 0;
            vm.HintShown += (_, _) => shown++;

            vm.HintCommand.Execute(null);
            vm.HintCommand.Execute(null);
            vm.HintCommand.Execute(null);

            Assert.Equal(2, vm.RemainingHints);
            Assert.Equal(1, shown);
            scheduler.RunNext();
            vm.HintCommand.Execute(null);
            Assert.Equal(1, vm.RemainingHints);
            Assert.Equal(2, shown);
        }

        [Fact]
        public void ShuffleCommand_WaitsForFadeOutBeforeChangingBoard()
        {
            var (vm, _, scheduler) = Create(BoardModel.FromLayout("12", "21"));
            bool started = false;
            bool shuffled = false;
            vm.BoardShuffleStarting += () => started = true;
            vm.BoardShuffled += () => shuffled = true;

            vm.ShuffleCommand.Execute(null);

            Assert.True(started);
            Assert.False(shuffled);
            Assert.Equal(2, vm.RemainingShuffles);
            Assert.Equal(new[] { 1, 2, 2, 1 }, vm.Board.ToMatrix().Cast<int>().ToArray());
            scheduler.RunNext();
            scheduler.RunNext();
            Assert.True(shuffled);
            Assert.True(PathFinder.CheckAvailableMoves(vm.Board));
        }

        [Fact]
        public void Continue_RestoresRemainingBoardActions()
        {
            var save = GameSaveData.FromBoard(BoardModel.FromLayout("11"), 0, 90, 3,
                remainingHints: 1, remainingShuffles: 2);
            var vm = new GamePlayViewModel(clock: new FakeClock(), scheduler: new FakeScheduler(), initialSave: save);

            Assert.Equal(1, vm.RemainingHints);
            Assert.Equal(2, vm.RemainingShuffles);
        }

        [Fact]
        public void DifficultyOptions_UseDifferentTypeCounts_AndAsianModeIsInfinite()
        {
            Assert.Equal(10, GamePlayOptions.CreateForDifficulty(GameDifficulty.Easy).TypeCount);
            Assert.Equal(16, GamePlayOptions.CreateForDifficulty(GameDifficulty.Medium).TypeCount);
            Assert.Equal(22, GamePlayOptions.CreateForDifficulty(GameDifficulty.Hard).TypeCount);

            var asian = GamePlayOptions.CreateForDifficulty(GameDifficulty.AsianMode);
            Assert.Equal(36, asian.TypeCount);
            Assert.True(asian.IsInfinite);
        }

        [Fact]
        public void AsianMode_ContinuesPastLevelThree()
        {
            var options = new GamePlayOptions
            {
                Rows = 2,
                Columns = 2,
                TypeCount = 1,
                IsInfinite = true,
                MaxLevel = int.MaxValue,
                LevelTransitionDelay = TimeSpan.FromMilliseconds(1)
            };
            var (vm, _, scheduler) = Create(options: options);

            ClearCurrentLevel(vm, scheduler);
            ClearCurrentLevel(vm, scheduler);
            ClearCurrentLevel(vm, scheduler);

            Assert.Equal(4, vm.Level);
            Assert.Equal(GameState.Playing, vm.State);
            Assert.Equal("LEVEL 4/∞", vm.LevelText);
        }

        [Fact]
        public void HintCommand_AllowsNewHintWhenHintedPairIsRemovedEarly()
        {
            var (vm, _, scheduler) = Create(BoardModel.FromLayout("1122"));
            int hintsShown = 0;
            TileViewModel? hintedFirst = null;
            TileViewModel? hintedSecond = null;
            vm.HintShown += (first, second) =>
            {
                hintsShown++;
                hintedFirst = first;
                hintedSecond = second;
            };

            vm.HintCommand.Execute(null);
            vm.SelectTileCommand.Execute(hintedFirst);
            vm.SelectTileCommand.Execute(hintedSecond);
            Assert.True(scheduler.RunNextWithDelay(TimeSpan.FromMilliseconds(250)));

            vm.HintCommand.Execute(null);

            Assert.Equal(2, hintsShown);
            Assert.Equal(1, vm.RemainingHints);
        }

        [Fact]
        public void ManualShuffle_DoesNotRunWhilePausedAndResumesAfterUnpause()
        {
            var (vm, _, scheduler) = Create(BoardModel.FromLayout("12", "21"));
            int shuffled = 0;
            vm.BoardShuffled += () => shuffled++;

            vm.ShuffleCommand.Execute(null);
            vm.PauseCommand.Execute(null);
            Assert.True(scheduler.RunNextWithDelay(TimeSpan.FromMilliseconds(200)));
            Assert.Equal(0, shuffled);

            vm.ResumeCommand.Execute(null);
            Assert.True(scheduler.RunNextWithDelay(TimeSpan.FromMilliseconds(200)));
            Assert.Equal(1, shuffled);
        }

        [Fact]
        public void ShuffleAndAutoClear_CompleteOnHardBoardWithinPerformanceBudget()
        {
            var board = BoardGenerator.GenerateBoard(15, 20, 12, new Random(42), LevelRule.GravityDown);
            var timer = Stopwatch.StartNew();
            BoardGenerator.ShuffleRemaining(board, new Random(43), LevelRule.GravityDown);
            timer.Stop();
            Assert.True(timer.Elapsed < TimeSpan.FromSeconds(10), $"ShuffleRemaining took {timer.Elapsed} on a 15x20 board.");

            var vm = new GamePlayViewModel(new GamePlayOptions { Rows = 15, Columns = 20, MaxLevel = 1, TypeCount = 12 },
                new FakeClock(), new FakeScheduler(), new Random(44));
            timer.Restart();
            vm.AutoClearCommand.Execute(null);
            timer.Stop();
            Assert.True(timer.Elapsed < TimeSpan.FromSeconds(10), $"AutoClear took {timer.Elapsed} on a 15x20 board.");
            Assert.Equal(GameState.Won, vm.State);
        }

        [Fact]
        public void Restart_AfterGameOver_RestartsTheClock()
        {
            var (vm, clock, _) = Create(options: new GamePlayOptions { TimeLimitSeconds = 1, Lives = 1 });
            clock.Advance(1);
            Assert.Equal(GameState.GameOver, vm.State);
            Assert.False(clock.IsRunning);

            vm.RestartCommand.Execute(null);

            Assert.Equal(GameState.Playing, vm.State);
            Assert.True(clock.IsRunning);
            Assert.False(vm.IsStatusVisible);
        }

        [Fact]
        public void PauseMenu_Restart_RestartsGameAndClosesPause()
        {
            var (vm, _, _) = Create();
            vm.SelectTileCommand.Execute(vm.Tiles[0]);
            vm.PauseCommand.Execute(null);
            Assert.True(vm.IsPaused);

            vm.PauseMenu.RestartCommand.Execute(null);

            Assert.False(vm.IsPaused);
            Assert.False(vm.Tiles[0].IsSelected);
        }

        [Fact]
        public void Dispose_StopsClock_AndCancelsPendingRemoval()
        {
            var (vm, clock, scheduler) = Create();
            var (a, b) = ConnectablePair(vm);
            vm.SelectTileCommand.Execute(a);
            vm.SelectTileCommand.Execute(b);

            vm.Dispose();
            scheduler.RunAll();

            Assert.True(clock.IsDisposed);
            Assert.False(clock.IsRunning);
            Assert.False(a.Model.IsDeleted);
            Assert.Equal(0, vm.Score);
        }

        // ---------- Level & dồn thẻ ----------

        [Fact]
        public void ClearingLevel_ShowsMessage_PausesClock_ThenStartsNextLevel()
        {
            var options = new GamePlayOptions();
            var (vm, clock, scheduler) = Create(BoardModel.FromLayout("11"), options);
            var cleared = new List<int>();
            var started = new List<int>();
            vm.LevelCleared += l => cleared.Add(l);
            vm.LevelStarted += l => started.Add(l);

            clock.Advance(20);
            vm.SelectTileCommand.Execute(vm.GetTile(0, 0));
            vm.SelectTileCommand.Execute(vm.GetTile(0, 1));
            scheduler.RunNext(); // xoá cặp cuối cùng

            // Đang nghỉ giữa 2 level.
            Assert.Equal(new[] { 1 }, cleared);
            Assert.Equal(GameState.Playing, vm.State);
            Assert.Equal("LEVEL 1 CLEAR!", vm.StatusMessage);
            Assert.Equal(options.ScorePerMatch + (options.TimeLimitSeconds - 20) * options.TimeBonusPerSecond, vm.Score);

            // Đồng hồ và input bị khoá trong lúc nghỉ.
            int seconds = vm.RemainingSeconds;
            clock.Advance(5);
            Assert.Equal(seconds, vm.RemainingSeconds);
            Assert.Equal(1, vm.Level);

            scheduler.RunAll();

            Assert.Equal(new[] { 2 }, started);
            Assert.Equal(2, vm.Level);
            Assert.Equal("LEVEL 2/3", vm.LevelText);
            Assert.Equal(LevelRule.GravityDown, vm.CurrentRule);
            Assert.Equal(options.TimeLimitSeconds, vm.RemainingSeconds);
            Assert.Equal(48, vm.Board.RemainingCount);
            Assert.False(vm.IsStatusVisible);
            Assert.Equal(3, vm.Lives);
        }

        [Fact]
        public void Levels_UseStaticThenGravityDownThenGravityUp_ThenWin()
        {
            var (vm, clock, scheduler) = Create();
            bool? finished = null;
            vm.GameFinished += won => finished = won;

            Assert.Equal(LevelRule.Static, vm.CurrentRule);
            ClearCurrentLevel(vm, scheduler);
            Assert.Equal(LevelRule.GravityDown, vm.CurrentRule);
            ClearCurrentLevel(vm, scheduler);
            Assert.Equal(LevelRule.GravityUp, vm.CurrentRule);
            Assert.Equal(3, vm.Level);
            Assert.Null(finished);

            ClearCurrentLevel(vm, scheduler); // level cuối

            Assert.Equal(GameState.Won, vm.State);
            Assert.Equal(true, finished);
            Assert.Equal("YOU WIN!", vm.StatusMessage);
            Assert.False(clock.IsRunning);
        }

        [Fact]
        public void GravityDown_AfterExplosion_TilesFallAndEventReportsMoves()
        {
            var (vm, _, scheduler) = Create();
            ClearCurrentLevel(vm, scheduler); // sang level 2 (dồn xuống)
            Assert.Equal(LevelRule.GravityDown, vm.CurrentRule);

            vm.LoadBoard(BoardModel.FromLayout("12", "12", "33"));
            IReadOnlyList<TileMove>? moves = null;
            vm.TilesShifted += m => moves = m;

            vm.SelectTileCommand.Execute(vm.GetTile(2, 0));
            vm.SelectTileCommand.Execute(vm.GetTile(2, 1));
            scheduler.RunNext(); // xoá cặp '3' và bắt đầu nổ

            // Chưa dồn: ô nổ vẫn chiếm chỗ, input vẫn khoá.
            Assert.Null(moves);
            vm.SelectTileCommand.Execute(vm.GetTile(0, 0));
            Assert.False(vm.GetTile(0, 0).IsSelected);

            scheduler.RunNext(); // nổ xong -> dồn thẻ

            Assert.NotNull(moves);
            Assert.Equal(4, moves!.Count);
            Assert.Contains(new TileMove(new GridPoint(1, 0), new GridPoint(2, 0)), moves);
            Assert.Contains(new TileMove(new GridPoint(0, 0), new GridPoint(1, 0)), moves);
            Assert.Equal(new[] { 0, 0, 1, 2, 1, 2 }, vm.Board.ToMatrix().Cast<int>().ToArray());
            Assert.True(vm.GetTile(0, 0).IsEmpty);
            Assert.False(vm.GetTile(2, 0).IsEmpty);
            Assert.Equal(1, vm.GetTile(2, 0).TileId);
            Assert.Equal(2, vm.GetTile(2, 1).TileId);

            // Dồn xong thì chọn tiếp được.
            vm.SelectTileCommand.Execute(vm.GetTile(1, 0));
            Assert.True(vm.GetTile(1, 0).IsSelected);
        }

        [Fact]
        public void GravityUp_AfterExplosion_TilesRiseToTheTop()
        {
            var (vm, _, scheduler) = Create();
            ClearCurrentLevel(vm, scheduler);
            ClearCurrentLevel(vm, scheduler); // sang level 3 (dồn lên)
            Assert.Equal(LevelRule.GravityUp, vm.CurrentRule);

            vm.LoadBoard(BoardModel.FromLayout("33", "12", "12"));
            vm.SelectTileCommand.Execute(vm.GetTile(0, 0));
            vm.SelectTileCommand.Execute(vm.GetTile(0, 1));
            scheduler.RunAll();

            Assert.Equal(new[] { 1, 2, 1, 2, 0, 0 }, vm.Board.ToMatrix().Cast<int>().ToArray());
            Assert.True(vm.GetTile(2, 0).IsEmpty);
        }

        [Fact]
        public void StaticLevel_DoesNotMoveTiles_AndUnlocksInputRightAfterRemoval()
        {
            var (vm, _, scheduler) = Create(BoardModel.FromLayout("12", "12", "33"));
            bool shifted = false;
            vm.TilesShifted += _ => shifted = true;

            vm.SelectTileCommand.Execute(vm.GetTile(2, 0));
            vm.SelectTileCommand.Execute(vm.GetTile(2, 1));
            scheduler.RunNext();

            Assert.False(shifted);
            Assert.Equal(new[] { 1, 2, 1, 2, 0, 0 }, vm.Board.ToMatrix().Cast<int>().ToArray());
            vm.SelectTileCommand.Execute(vm.GetTile(0, 0));
            Assert.True(vm.GetTile(0, 0).IsSelected);
        }

        [Fact]
        public void DeadlockCheck_RunsAfterGravity_NotBefore()
        {
            // Bàn 3x3 level 2 (dồn xuống). Sau khi ăn cặp '9' vẫn còn cặp '1' kề nhau (chưa bí),
            // nhưng sau khi dồn xuống các thẻ rơi thành thế chéo "21/12" và bí => phải xáo.
            var (vm, _, scheduler) = Create();
            ClearCurrentLevel(vm, scheduler);
            Assert.Equal(LevelRule.GravityDown, vm.CurrentRule);

            vm.LoadBoard(BoardModel.FromLayout(".29", ".11", "9.2"));
            int shuffled = 0;
            vm.BoardShuffled += () => shuffled++;

            vm.SelectTileCommand.Execute(vm.GetTile(0, 2));
            vm.SelectTileCommand.Execute(vm.GetTile(2, 0));
            scheduler.RunNext(); // xoá cặp '9'
            Assert.Equal(0, shuffled); // chưa dồn, chưa quét

            scheduler.RunNext(); // nổ xong -> dồn -> quét bế tắc

            Assert.Equal(1, shuffled);
            Assert.Equal("SHUFFLE!", vm.StatusMessage);
            Assert.True(PathFinder.CheckAvailableMoves(vm.Board));
            Assert.Equal(new[] { 1, 1, 2, 2 }, vm.Board.GetRemainingTiles().Select(t => t.Id).OrderBy(i => i).ToArray());
        }

        [Fact]
        public void Shuffle_OnGravityLevel_KeepsEmptyCellsAndLeavesAMove()
        {
            var (vm, _, scheduler) = Create();
            ClearCurrentLevel(vm, scheduler); // level 2
            var board = BoardModel.FromLayout("..", "12", "21"); // đã dồn xuống, thế bí
            vm.LoadBoard(board);
            Assert.False(PathFinder.CheckAvailableMoves(vm.Board));

            vm.AutoShuffle();

            Assert.True(vm.Board[0, 0].IsDeleted);
            Assert.True(vm.Board[0, 1].IsDeleted);
            Assert.True(PathFinder.CheckAvailableMoves(vm.Board));
            Assert.Equal("SHUFFLE!", vm.StatusMessage);
        }

        [Fact]
        public void Restart_FromLaterLevel_GoesBackToLevelOne()
        {
            var (vm, _, scheduler) = Create();
            ClearCurrentLevel(vm, scheduler);
            Assert.Equal(2, vm.Level);

            vm.RestartCommand.Execute(null);

            Assert.Equal(1, vm.Level);
            Assert.Equal(LevelRule.Static, vm.CurrentRule);
            Assert.Equal(0, vm.Score);
        }
    }
}
