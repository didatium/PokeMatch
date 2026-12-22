using System;
using System.IO;
using PokeMatch.WPF.Models;
using PokeMatch.WPF.Services;
using PokeMatch.WPF.ViewModels;
using Xunit;

namespace PokeMatch.Tests
{
    public sealed class NavigationAndPauseTests : IDisposable
    {
        private readonly string _tempDir;
        private readonly GameSaveService _saveService;

        public NavigationAndPauseTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), $"PokeMatchNavTests_{Guid.NewGuid():N}");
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
        public void GamePlayViewModel_BackCommand_RaisesMainMenuRequested()
        {
            using var vm = new GamePlayViewModel();
            bool raised = false;
            vm.MainMenuRequested += () => raised = true;

            vm.BackCommand.Execute(null);

            Assert.True(raised);
        }

        [Fact]
        public void GamePlayViewModel_TogglePauseCommand_TogglesIsPaused()
        {
            using var vm = new GamePlayViewModel();

            Assert.False(vm.IsPaused);

            vm.TogglePauseCommand.Execute(null);
            Assert.True(vm.IsPaused);

            vm.TogglePauseCommand.Execute(null);
            Assert.False(vm.IsPaused);
        }

        [Fact]
        public void GamePlayViewModel_Dispose_DetachesPauseMenuEvents()
        {
            var vm = new GamePlayViewModel();
            vm.PauseCommand.Execute(null);
            Assert.True(vm.IsPaused);

            bool mainMenuRaised = false;
            vm.MainMenuRequested += () => mainMenuRaised = true;

            vm.Dispose();

            vm.PauseMenu.ResumeCommand.Execute(null);
            vm.PauseMenu.MainMenuCommand.Execute(null);

            Assert.True(vm.IsPaused);
            Assert.False(mainMenuRaised);
        }

        [Fact]
        public void MainViewModel_Navigation_DetachesOldViewModelEvents()
        {
            var mainVm = new MainViewModel(_saveService);
            var firstMenu = Assert.IsType<MenuViewModel>(mainVm.CurrentView);

            firstMenu.NewGameCommand.Execute(null);
            Assert.True(mainVm.IsDifficultyMenuOpen);
            mainVm.DifficultyMenu.SelectDifficultyCommand.Execute(GameDifficulty.Easy);
            Assert.False(mainVm.IsDifficultyMenuOpen);
            var firstGamePlay = Assert.IsType<GamePlayViewModel>(mainVm.CurrentView);

            firstGamePlay.BackCommand.Execute(null);
            var secondMenu = Assert.IsType<MenuViewModel>(mainVm.CurrentView);
            Assert.NotSame(firstMenu, secondMenu);

            // Executing commands on old ViewModels should no longer mutate MainViewModel state
            firstMenu.NewGameCommand.Execute(null);
            Assert.False(mainVm.IsDifficultyMenuOpen);
            Assert.Same(secondMenu, mainVm.CurrentView);

            secondMenu.NewGameCommand.Execute(null);
            Assert.True(mainVm.IsDifficultyMenuOpen);
            mainVm.DifficultyMenu.SelectDifficultyCommand.Execute(GameDifficulty.Medium);
            Assert.False(mainVm.IsDifficultyMenuOpen);
            var secondGamePlay = Assert.IsType<GamePlayViewModel>(mainVm.CurrentView);
            Assert.NotSame(firstGamePlay, secondGamePlay);

            try
            {
                firstGamePlay.BackCommand.Execute(null);
                Assert.Same(secondGamePlay, mainVm.CurrentView);
            }
            finally
            {
                secondGamePlay.Dispose();
            }
        }
    }
}
