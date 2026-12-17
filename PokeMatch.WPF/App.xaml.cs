using System.Configuration;
using System.Data;
using System.Windows;

namespace PokeMatch.WPF;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private void PixelMenuButton_MouseLeftButtonUp(
    object sender,
    System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button button)
            return;

        // Cập nhật lại trạng thái hover sau khi thả chuột.
        button.InvalidateVisual();
    }
}

