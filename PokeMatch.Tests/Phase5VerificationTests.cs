using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using PokeMatch.WPF.Core;
using PokeMatch.WPF.Models;
using PokeMatch.WPF.Services;
using PokeMatch.WPF.ViewModels;
using Xunit;

namespace PokeMatch.Tests
{
    public class Phase5VerificationTests
    {
        // ---------- 1. Stress test 4 cạnh viền ảo & góc chữ U phức tạp ----------

        [Fact]
        public void PathFinder_FourVirtualBorders_AllSidesAllowUTurns()
        {
            // Trên (row = -1), Dưới (row = 3), Trái (col = -1), Phải (col = 3) đều phải nối được
            var topBoard = BoardModel.FromLayout(
                "121",
                "345",
                "678");
            var topPath = PathFinder.FindPath(topBoard, topBoard[0, 0], topBoard[0, 2]);
            Assert.NotNull(topPath);
            Assert.Equal(-1, topPath!.Points[1].Row);

            var bottomBoard = BoardModel.FromLayout(
                "345",
                "678",
                "121");
            var bottomPath = PathFinder.FindPath(bottomBoard, bottomBoard[2, 0], bottomBoard[2, 2]);
            Assert.NotNull(bottomPath);
            Assert.Equal(3, bottomPath!.Points[1].Row);

            var leftBoard = BoardModel.FromLayout(
                "134",
                "256",
                "178");
            var leftPath = PathFinder.FindPath(leftBoard, leftBoard[0, 0], leftBoard[2, 0]);
            Assert.NotNull(leftPath);
            Assert.Equal(-1, leftPath!.Points[1].Col);

            var rightBoard = BoardModel.FromLayout(
                "341",
                "562",
                "781");
            var rightPath = PathFinder.FindPath(rightBoard, rightBoard[0, 2], rightBoard[2, 2]);
            Assert.NotNull(rightPath);
            Assert.Equal(3, rightPath!.Points[1].Col);
        }

        [Fact]
        public void PathFinder_ComplexUPathAroundMultiRowBarrier_Succeeds()
        {
            var board = BoardModel.FromLayout(
                ".....",
                ".121.",
                ".345.",
                ".678.",
                ".....");

            var path = PathFinder.FindPath(board, board[1, 1], board[1, 3]);

            Assert.NotNull(path);
            Assert.Equal(2, path!.Turns);
            Assert.Equal(0, path.Points[1].Row);
            Assert.Equal(0, path.Points[2].Row);
        }

        // ---------- 2. Stress test hiệu năng sinh bàn cờ, xáo trộn & tìm đường ở mọi độ khó ----------

        [Theory]
        [InlineData(GameDifficulty.Easy)]
        [InlineData(GameDifficulty.Medium)]
        [InlineData(GameDifficulty.Hard)]
        [InlineData(GameDifficulty.AsianMode)]
        public void AllDifficulties_GenerateShuffleAndScan_AreFastAndValid(GameDifficulty difficulty)
        {
            var options = GamePlayOptions.CreateForDifficulty(difficulty);
            var typeIds = SpriteCatalog.AllIds.Take(options.TypeCount).ToList();
            var sw = Stopwatch.StartNew();

            foreach (var rule in new[] { LevelRule.Static, LevelRule.GravityDown, LevelRule.GravityUp })
            {
                var generated = BoardGenerator.GenerateBoardWithSolution(
                    options.Rows, options.Columns, typeIds, new Random(100 + (int)rule), rule);

                Assert.True(BoardGenerator.IsValidSolution(generated.Board, generated.Solution, rule));
                Assert.True(PathFinder.CheckAvailableMoves(generated.Board));

                var shuffleSolution = BoardGenerator.ShuffleRemaining(generated.Board, new Random(200), rule);
                Assert.True(BoardGenerator.IsValidSolution(generated.Board, shuffleSolution, rule));
                Assert.True(PathFinder.CheckAvailableMoves(generated.Board));
            }

            sw.Stop();
            // 3 level rules * (generate + validate + shuffle + validate) must complete quickly without UI lag
            Assert.True(sw.ElapsedMilliseconds < 5000,
                $"{difficulty} ({options.Rows}x{options.Columns}) took {sw.ElapsedMilliseconds}ms");
        }

        [Fact]
        public void AsianMode_200TileBoard_FullPathScanIsUnder50Ms()
        {
            var options = GamePlayOptions.CreateForDifficulty(GameDifficulty.AsianMode);
            var board = BoardGenerator.GenerateBoard(
                options.Rows, options.Columns, options.TypeCount, new Random(77));

            var sw = Stopwatch.StartNew();
            for (int i = 0; i < 20; i++)
            {
                Assert.True(PathFinder.CheckAvailableMoves(board));
            }
            sw.Stop();

            double averageMs = sw.Elapsed.TotalMilliseconds / 20.0;
            Assert.True(averageMs < 50.0, $"Average FindAvailableMove took {averageMs:F2}ms");
        }

        // ---------- 3. Rà soát rò rỉ tài nguyên & chu trình tạo/hủy nhiều lần ----------

        [Fact]
        public void GamePlayViewModel_RepeatedCreateAndDispose_CleansUpPendingTimers()
        {
            var options = new GamePlayOptions { Rows = 4, Columns = 4, TypeCount = 4, TimeLimitSeconds = 60 };
            int ticksAfterDispose = 0;
            var clock = new TrackingClock();
            var scheduler = new CountingScheduler();

            for (int i = 0; i < 20; i++)
            {
                var vm = new GamePlayViewModel(options, clock, scheduler, new Random(i));
                vm.HintCommand.Execute(null);
                vm.ShuffleCommand.Execute(null);
                Assert.True(scheduler.ActiveHandleCount > 0);

                vm.Dispose();
                Assert.Equal(0, scheduler.ActiveHandleCount);

                // Verify clock no longer drives disposed ViewModel
                int beforeScore = vm.Score;
                clock.FireTick();
                if (vm.Score != beforeScore) ticksAfterDispose++;
            }

            Assert.Equal(0, ticksAfterDispose);
            Assert.Equal(0, clock.SubscriberCount);
        }

        [Fact]
        public void SettingsService_CorruptedOrEmptyJson_FallsBackWithoutCrashing()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), $"PokeMatchSettingsTest_{Guid.NewGuid():N}");
            string path = Path.Combine(tempDir, "settings.json");

            try
            {
                Directory.CreateDirectory(tempDir);
                var service = new SettingsService(path);

                foreach (string badContent in new[] { "", "   ", "{ broken json", "null" })
                {
                    File.WriteAllText(path, badContent);
                    var loaded = service.Load();
                    Assert.NotNull(loaded);
                    Assert.Equal(70, loaded.MusicVolume);
                    Assert.Equal(70, loaded.SoundEffectsVolume);
                    Assert.Equal(100, loaded.Brightness);
                    Assert.False(loaded.IsFullscreen);
                }
            }
            finally
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
        }

        private sealed class TrackingClock : IGameClock
        {
            private event Action? _tick;
            public int SubscriberCount { get; private set; }
            public bool IsRunning { get; private set; }

            public event Action? Tick
            {
                add
                {
                    _tick += value;
                    if (value != null) SubscriberCount++;
                }
                remove
                {
                    _tick -= value;
                    if (value != null) SubscriberCount--;
                }
            }

            public void Start() => IsRunning = true;
            public void Stop() => IsRunning = false;
            public void FireTick() => _tick?.Invoke();
            public void Dispose() => Stop();
        }

        private sealed class CountingScheduler : IDelayScheduler
        {
            public int ActiveHandleCount { get; private set; }

            public IDisposable Schedule(TimeSpan delay, Action action)
            {
                ActiveHandleCount++;
                return new TrackedDisposable(() => ActiveHandleCount--);
            }

            private sealed class TrackedDisposable : IDisposable
            {
                private readonly Action _onDispose;
                private bool _disposed;
                public TrackedDisposable(Action onDispose) => _onDispose = onDispose;
                public void Dispose()
                {
                    if (_disposed) return;
                    _disposed = true;
                    _onDispose();
                }
            }
        }
    }
}
