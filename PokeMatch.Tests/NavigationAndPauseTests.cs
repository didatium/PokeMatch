using PokeMatch.WPF.ViewModels;
using Xunit;

namespace PokeMatch.Tests
{
    public class NavigationAndPauseTests
    {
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
            var mainVm = new MainViewModel();
            var firstMenu = Assert.IsType<MenuViewModel>(mainVm.CurrentView);

            firstMenu.NewGameCommand.Execute(null);
            var firstGamePlay = Assert.IsType<GamePlayViewModel>(mainVm.CurrentView);

            firstGamePlay.BackCommand.Execute(null);
            var secondMenu = Assert.IsType<MenuViewModel>(mainVm.CurrentView);
            Assert.NotSame(firstMenu, secondMenu);

            // Executing commands on old ViewModels should no longer mutate MainViewModel.CurrentView
            firstMenu.NewGameCommand.Execute(null);
            Assert.Same(secondMenu, mainVm.CurrentView);

            secondMenu.NewGameCommand.Execute(null);
            var secondGamePlay = Assert.IsType<GamePlayViewModel>(mainVm.CurrentView);
            Assert.NotSame(firstGamePlay, secondGamePlay);

            firstGamePlay.BackCommand.Execute(null);
            Assert.Same(secondGamePlay, mainVm.CurrentView);
        }
    }
}

