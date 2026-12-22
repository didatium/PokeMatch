using System;
using System.Collections.Generic;
using System.IO;
using PokeMatch.WPF.Core;
using PokeMatch.WPF.Models;
using PokeMatch.WPF.Services;
using PokeMatch.WPF.ViewModels;
using Xunit;

namespace PokeMatch.Tests
{
    public sealed class ContinueAndSettingsTests : IDisposable
    {
        private readonly string _tempDir;
        private readonly GameSaveService _saveService;

        public ContinueAndSettingsTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), $"PokeMatchContinueTests_{Guid.NewGuid():N}");
            _saveService = new GameSaveService(Path.Combine(_tempDir, "savegame.json"));
        }

        public void Dispose()
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }

        [Fact]
        public void MenuViewModel_CanContinue_ReflectsSaveAvailability()
        {
            var mainVmNoSave = new MainViewModel(_saveService);
            var menuNoSave = Assert.IsType<MenuViewModel>(mainVmNoSave.CurrentView);
            Assert.False(menuNoSave.CanContinue);
            Assert.False(menuNoSave.ContinueCommand.CanExecute(null));

            var board = BoardModel.FromLayout("11", "22");
            Assert.True(_saveService.Save(board, score: 120, remainingSeconds: 65, lives: 2, difficulty: "EASY", level: 2, levelStartScore: 80));

            var mainVmWithSave = new MainViewModel(_saveService);
            var menuWithSave = Assert.IsType<MenuViewModel>(mainVmWithSave.CurrentView);
            Assert.True(menuWithSave.CanContinue);
            Assert.True(menuWithSave.ContinueCommand.CanExecute(null));
        }

        [Fact]
        public void MainViewModel_ContinueCommand_RestoresSavedLevelScoreLivesAndBoard()
        {
            var board = BoardModel.FromLayout(
                "1..1",
                "2..2");
            Assert.True(_saveService.Save(board, score: 240, remainingSeconds: 55, lives: 2, difficulty: "HARD", level: 2, levelStartScore: 180));

            var mainVm = new MainViewModel(_saveService);
            var menu = Assert.IsType<MenuViewModel>(mainVm.CurrentView);

            menu.ContinueCommand.Execute(null);

            var gamePlay = Assert.IsType<GamePlayViewModel>(mainVm.CurrentView);
            try
            {
                Assert.Equal(2, gamePlay.Level);
                Assert.Equal(LevelRule.GravityDown, gamePlay.CurrentRule);
                Assert.Equal(240, gamePlay.Score);
                Assert.Equal(55, gamePlay.RemainingSeconds);
                Assert.Equal(2, gamePlay.Lives);
                Assert.Equal("DIFFICULTY: HARD", gamePlay.DifficultyText);
                Assert.Equal(board.ToMatrix(), gamePlay.Board.ToMatrix());
            }
            finally
            {
                gamePlay.Dispose();
            }
        }

        [Fact]
        public void GamePlayViewModel_PauseAndBack_PersistsProgressForContinue()
        {
            var clock = new FakeClock();
            var scheduler = new ImmediateScheduler();
            var options = new GamePlayOptions { Rows = 2, Columns = 2, TypeCount = 1, TimeLimitSeconds = 90, Lives = 3 };

            using (var vm = new GamePlayViewModel(options, clock, scheduler, new Random(1), _saveService))
            {
                clock.Step(10);
                vm.PauseCommand.Execute(null);
            }

            Assert.True(_saveService.TryLoad(out var loaded, out _));
            Assert.NotNull(loaded);
            Assert.Equal(80, loaded!.RemainingSeconds);
            Assert.Equal(1, loaded.Level);
        }

        [Fact]
        public void GamePlayViewModel_GameOverOrWin_DeletesSave()
        {
            var clock = new FakeClock();
            var scheduler = new ImmediateScheduler();
            var options = new GamePlayOptions { Rows = 2, Columns = 2, TypeCount = 1, MaxLevel = 1, TimeLimitSeconds = 5, Lives = 1 };

            using var vm = new GamePlayViewModel(options, clock, scheduler, new Random(1), _saveService);
            vm.PauseCommand.Execute(null);
            Assert.True(_saveService.HasValidSave());
            vm.PauseMenu.ResumeCommand.Execute(null);

            // Match both pairs to win level 1 (MaxLevel = 1)
            vm.SelectTile(vm.GetTile(0, 0));
            vm.SelectTile(vm.GetTile(0, 1));
            vm.SelectTile(vm.GetTile(1, 0));
            vm.SelectTile(vm.GetTile(1, 1));

            Assert.Equal(GameState.Won, vm.State);
            Assert.False(_saveService.HasValidSave());
        }

        [Fact]
        public void GamePlayViewModel_GameOverOnTimeUp_DeletesSave()
        {
            var clock = new FakeClock();
            var scheduler = new ImmediateScheduler();
            var options = new GamePlayOptions { Rows = 2, Columns = 2, TypeCount = 1, MaxLevel = 1, TimeLimitSeconds = 5, Lives = 1 };

            using var vm = new GamePlayViewModel(options, clock, scheduler, new Random(1), _saveService);
            vm.PauseCommand.Execute(null);
            Assert.True(_saveService.HasValidSave());
            vm.PauseMenu.ResumeCommand.Execute(null);

            clock.Step(5);

            Assert.Equal(GameState.GameOver, vm.State);
            Assert.False(_saveService.HasValidSave());
        }

        [Fact]
        public void MainViewModel_SettingsValuesPersistAcrossOpenAndClose()
        {
            var mainVm = new MainViewModel(_saveService);
            var menu = Assert.IsType<MenuViewModel>(mainVm.CurrentView);

            menu.SettingsCommand.Execute(null);
            Assert.True(mainVm.IsSettingsOpen);
            mainVm.SettingsMenu.MusicVolume = 35;
            mainVm.SettingsMenu.SoundEffectsVolume = 85;
            mainVm.SettingsMenu.Brightness = 60;
            Assert.Equal(0.4, mainVm.SettingsMenu.BrightnessOverlayOpacity, precision: 3);

            mainVm.SettingsMenu.BackCommand.Execute(null);
            Assert.False(mainVm.IsSettingsOpen);

            menu.SettingsCommand.Execute(null);
            Assert.Equal(35, mainVm.SettingsMenu.MusicVolume);
            Assert.Equal(85, mainVm.SettingsMenu.SoundEffectsVolume);
            Assert.Equal(60, mainVm.SettingsMenu.Brightness);
        }

        private sealed class FakeClock : IGameClock
        {
            public event Action? Tick;
            public bool IsRunning { get; private set; }
            public void Start() => IsRunning = true;
            public void Stop() => IsRunning = false;
            public void Step(int seconds)
            {
                for (int i = 0; i < seconds; i++) Tick?.Invoke();
            }
            public void Dispose() => Stop();
        }

        private sealed class ImmediateScheduler : IDelayScheduler
        {
            public IDisposable Schedule(TimeSpan delay, Action action)
            {
                action();
                return new DummyDisposable();
            }

            private sealed class DummyDisposable : IDisposable
            {
                public void Dispose() { }
            }
        }
    }
}
