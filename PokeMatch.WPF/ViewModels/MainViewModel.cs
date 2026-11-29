using CommunityToolkit.Mvvm.ComponentModel;

namespace PokeMatch.WPF.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        [ObservableProperty]
        private ObservableObject _currentView = null!;

        public MainViewModel()
        {
            ShowMainMenu();
        }

        // Hiển thị Main Menu.
        private void ShowMainMenu()
        {
            DetachCurrentView();

            var menuViewModel = new MenuViewModel();

            // Khi nhấn NEW GAME, chuyển sang Gameplay.
            menuViewModel.NewGameRequested += OpenGamePlay;

            CurrentView = menuViewModel;
        }

        // Mở Gameplay.
        private void OpenGamePlay()
        {
            DetachCurrentView();

            var gamePlayViewModel = new GamePlayViewModel();

            // Khi nhấn MAIN MENU, quay lại Menu.
            gamePlayViewModel.MainMenuRequested += ShowMainMenu;

            CurrentView = gamePlayViewModel;
        }

        private void DetachCurrentView()
        {
            if (CurrentView is MenuViewModel oldMenu)
            {
                oldMenu.NewGameRequested -= OpenGamePlay;
            }
            else if (CurrentView is GamePlayViewModel oldGamePlay)
            {
                oldGamePlay.MainMenuRequested -= ShowMainMenu;
                oldGamePlay.Dispose();
            }
        }
    }
}
