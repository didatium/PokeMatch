using System;
using System.Collections.Generic;
using PokeMatch.WPF.Core;
using PokeMatch.WPF.Models;
using PokeMatch.WPF.Services;
using PokeMatch.WPF.ViewModels;
using Xunit;

namespace PokeMatch.Tests
{
    public class HintShuffleAutoClearTests
    {
        private static (GamePlayViewModel vm, FakeClock clock, QueueScheduler scheduler) Create(BoardModel? customBoard = null)
        {
            var clock = new FakeClock();
            var scheduler = new QueueScheduler();
            var options = new GamePlayOptions { Rows = 2, Columns = 4, TypeCount = 2, MaxLevel = 2, TimeLimitSeconds = 60, Lives = 3 };
            var vm = new GamePlayViewModel(options, clock, scheduler, new Random(7));
            if (customBoard != null)
            {
                vm.LoadBoard(customBoard);
            }
            return (vm, clock, scheduler);
        }

        [Fact]
        public void HintCommand_EmitsHintShown_AndDisablesWhenZeroRemaining()
        {
            var (vm, _, scheduler) = Create();
            using var _ = vm;

            TileViewModel? hintedA = null;
            TileViewModel? hintedB = null;
            vm.HintShown += (a, b) =>
            {
                hintedA = a;
                hintedB = b;
            };

            for (int expected = 2; expected >= 0; expected--)
            {
                Assert.True(vm.HintCommand.CanExecute(null));
                vm.HintCommand.Execute(null);
                Assert.NotNull(hintedA);
                Assert.NotNull(hintedB);
                Assert.True(PathFinder.CanConnect(vm.Board, hintedA!.Model, hintedB!.Model));
                Assert.Equal(expected, vm.RemainingHints);

                // While hint is active, repeated clicks do not consume extra hints
                vm.HintCommand.Execute(null);
                Assert.Equal(expected, vm.RemainingHints);

                // Advance hint duration
                scheduler.RunAll();
            }

            Assert.Equal(0, vm.RemainingHints);
            Assert.False(vm.HintCommand.CanExecute(null));
        }

        [Fact]
        public void ShuffleCommand_FiresStartingThenShuffled_AndDisablesWhenZeroRemaining()
        {
            var (vm, _, scheduler) = Create();
            using var _ = vm;

            int startingCount = 0;
            int shuffledCount = 0;
            vm.BoardShuffleStarting += () => startingCount++;
            vm.BoardShuffled += () => shuffledCount++;

            for (int expected = 2; expected >= 0; expected--)
            {
                Assert.True(vm.ShuffleCommand.CanExecute(null));
                vm.ShuffleCommand.Execute(null);

                Assert.Equal(3 - expected, startingCount);
                Assert.Equal(3 - expected - 1, shuffledCount);
                Assert.Equal(expected, vm.RemainingShuffles);

                // Run the 200ms shuffle callback
                scheduler.RunAll();
                Assert.Equal(3 - expected, shuffledCount);
                Assert.True(PathFinder.CheckAvailableMoves(vm.Board));
            }

            Assert.Equal(0, vm.RemainingShuffles);
            Assert.False(vm.ShuffleCommand.CanExecute(null));
        }

        [Fact]
        public void AutoClearCommand_ClearsBoardAndCompletesLevel()
        {
            var (vm, _, scheduler) = Create(BoardModel.FromLayout("1212", "2121"));
            using var _ = vm;

            int clearedLevel = 0;
            vm.LevelCleared += level => clearedLevel = level;

            vm.AutoClearCommand.Execute(null);

            Assert.True(vm.Board.IsCleared);
            Assert.Equal(1, clearedLevel);
            Assert.True(vm.Score > 0);

            scheduler.RunAll();
            Assert.Equal(2, vm.Level);
        }

        private sealed class FakeClock : IGameClock
        {
            public event Action? Tick { add { } remove { } }
            public bool IsRunning { get; private set; }
            public void Start() => IsRunning = true;
            public void Stop() => IsRunning = false;
            public void Dispose() => Stop();
        }

        private sealed class QueueScheduler : IDelayScheduler
        {
            private readonly List<ScheduledItem> _items = new();

            public IDisposable Schedule(TimeSpan delay, Action action)
            {
                var item = new ScheduledItem(action);
                _items.Add(item);
                return item;
            }

            public void RunAll()
            {
                var snapshot = _items.ToArray();
                _items.Clear();
                foreach (var item in snapshot)
                {
                    item.Run();
                }
            }

            private sealed class ScheduledItem : IDisposable
            {
                private readonly Action _action;
                private bool _cancelled;
                public ScheduledItem(Action action) => _action = action;
                public void Run()
                {
                    if (_cancelled) return;
                    _cancelled = true;
                    _action();
                }
                public void Dispose() => _cancelled = true;
            }
        }
    }
}

