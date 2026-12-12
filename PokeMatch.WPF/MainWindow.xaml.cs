using System;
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
        if (e.Key != Key.Escape)
            return;

        if (DataContext is not MainViewModel mainViewModel)
            return;

        // Ưu tiên đóng Settings nếu đang mở.
        if (mainViewModel.IsSettingsOpen)
        {
            mainViewModel.CloseSettings();
            e.Handled = true;
            return;
        }

        // Đóng màn hình chọn độ khó.
        if (mainViewModel.IsDifficultyMenuOpen)
        {
            mainViewModel.CloseDifficultyMenuByEscape();
            e.Handled = true;
        }
    }
    protected override void OnClosed(EventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
        {
            viewModel.Dispose();
        }

        base.OnClosed(e);
    }
}