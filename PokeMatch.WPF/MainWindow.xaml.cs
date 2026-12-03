using System.Windows;
using System.Windows.Input;
using PokeMatch.WPF.ViewModels;

namespace PokeMatch.WPF;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        PreviewKeyDown += MainWindow_PreviewKeyDown;
    }

    private void MainWindow_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape &&
            DataContext is MainViewModel { IsSettingsOpen: true } mainViewModel)
        {
            mainViewModel.CloseSettings();
            e.Handled = true;
        }
    }
}