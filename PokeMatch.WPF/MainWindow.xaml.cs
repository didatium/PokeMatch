using PokeMatch.WPF.ViewModels;
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace PokeMatch.WPF;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private const double AspectRatio = 16.0 / 9.0;
    private const int MinClientWidth = 640;
    private const int MinClientHeight = 360;

    private const int WM_SIZING = 0x0214;

    private const int WMSZ_LEFT = 1;
    private const int WMSZ_RIGHT = 2;
    private const int WMSZ_TOP = 3;
    private const int WMSZ_TOPLEFT = 4;
    private const int WMSZ_TOPRIGHT = 5;
    private const int WMSZ_BOTTOM = 6;
    private const int WMSZ_BOTTOMLEFT = 7;
    private const int WMSZ_BOTTOMRIGHT = 8;
    private bool _isFullscreen;
    public bool IsFullscreen => _isFullscreen;

    private WindowStyle _previousWindowStyle;
    private ResizeMode _previousResizeMode;
    private WindowState _previousWindowState;
    private HwndSource? _hwndSource;
    public MainWindow()
    {
        InitializeComponent();

        SourceInitialized += MainWindow_SourceInitialized;
        PreviewKeyDown += MainWindow_PreviewKeyDown;

        Loaded += MainWindow_Loaded;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel)
            return;

        viewModel.FullscreenChanged += ApplyFullscreen;

        // Khôi phục trạng thái Fullscreen đã lưu.
        if (viewModel.SettingsMenu.IsFullscreen)
        {
            ApplyFullscreen(true);
        }
    }

    private void AdjustWindowTo16By9()
    {
        if (_isFullscreen)
            return;
        const double targetWidth = 1120;
        const double targetHeight = 630;

        IntPtr handle = new WindowInteropHelper(this).Handle;

        if (!GetWindowRect(handle, out RECT windowRect) ||
            !GetClientRect(handle, out RECT clientRect))
        {
            return;
        }

        // Kích thước phần viền cửa sổ theo pixel.
        double borderWidth =
            (windowRect.Right - windowRect.Left) -
            (clientRect.Right - clientRect.Left);

        double borderHeight =
            (windowRect.Bottom - windowRect.Top) -
            (clientRect.Bottom - clientRect.Top);

        // Quy đổi pixel sang DIP của WPF.
        DpiScale dpi = VisualTreeHelper.GetDpi(this);

        double borderWidthDip = borderWidth / dpi.DpiScaleX;
        double borderHeightDip = borderHeight / dpi.DpiScaleY;

        // Đặt vùng nội dung về đúng 1280x720.
        Width = targetWidth + borderWidthDip;
        Height = targetHeight + borderHeightDip;
    }

    // Đăng ký xử lý sự kiện kéo thay đổi kích thước cửa sổ.
    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        IntPtr handle = new WindowInteropHelper(this).Handle;

        _hwndSource = HwndSource.FromHwnd(handle);
        _hwndSource?.AddHook(WindowProc);

        // Đợi WPF hoàn tất khởi tạo giao diện rồi mới chỉnh kích thước.
        Dispatcher.BeginInvoke(
            new Action(AdjustWindowTo16By9),
            DispatcherPriority.Loaded);
    }

    // Giữ tỷ lệ 16:9 khi người dùng kéo cửa sổ.
    private IntPtr WindowProc(
        IntPtr hwnd,
        int msg,
        IntPtr wParam,
        IntPtr lParam,
        ref bool handled)
    {
        if (msg != WM_SIZING || _isFullscreen)
            return IntPtr.Zero;

        RECT rect = Marshal.PtrToStructure<RECT>(lParam);

        // Lấy kích thước phần viền và thanh tiêu đề của cửa sổ.
        if (!GetWindowRect(hwnd, out RECT windowRect) ||
            !GetClientRect(hwnd, out RECT clientRect))
        {
            return IntPtr.Zero;
        }

        int borderWidth =
            (windowRect.Right - windowRect.Left) -
            (clientRect.Right - clientRect.Left);

        int borderHeight =
            (windowRect.Bottom - windowRect.Top) -
            (clientRect.Bottom - clientRect.Top);

        int clientWidth = rect.Right - rect.Left - borderWidth;
        int clientHeight = rect.Bottom - rect.Top - borderHeight;

        if (clientWidth <= 0 || clientHeight <= 0)
            return IntPtr.Zero;

        int targetWidth;
        int targetHeight;

        int edge = wParam.ToInt32();

        // Kéo cạnh trái/phải: lấy chiều rộng làm chuẩn.
        if (edge == WMSZ_LEFT || edge == WMSZ_RIGHT)
        {
            targetWidth = Math.Max(MinClientWidth, clientWidth);
            targetHeight = (int)Math.Round(targetWidth / AspectRatio);
        }
        // Kéo cạnh trên/dưới: lấy chiều cao làm chuẩn.
        else if (edge == WMSZ_TOP || edge == WMSZ_BOTTOM)
        {
            targetHeight = Math.Max(MinClientHeight, clientHeight);
            targetWidth = (int)Math.Round(targetHeight * AspectRatio);
        }
        // Kéo góc: lấy chiều rộng làm chuẩn.
        else if (edge >= WMSZ_TOPLEFT && edge <= WMSZ_BOTTOMRIGHT)
        {
            targetWidth = Math.Max(MinClientWidth, clientWidth);
            targetHeight = (int)Math.Round(targetWidth / AspectRatio);
        }
        else
        {
            return IntPtr.Zero;
        }

        // Cộng lại kích thước thanh tiêu đề và viền cửa sổ.
        targetWidth += borderWidth;
        targetHeight += borderHeight;

        // Giữ nguyên cạnh đối diện khi kéo.
        switch (edge)
        {
            case WMSZ_LEFT:
                rect.Left = rect.Right - targetWidth;
                rect.Bottom = rect.Top + targetHeight;
                break;

            case WMSZ_RIGHT:
                rect.Right = rect.Left + targetWidth;
                rect.Bottom = rect.Top + targetHeight;
                break;

            case WMSZ_TOP:
                rect.Top = rect.Bottom - targetHeight;
                rect.Right = rect.Left + targetWidth;
                break;

            case WMSZ_BOTTOM:
                rect.Bottom = rect.Top + targetHeight;
                rect.Right = rect.Left + targetWidth;
                break;

            case WMSZ_TOPLEFT:
                rect.Left = rect.Right - targetWidth;
                rect.Top = rect.Bottom - targetHeight;
                break;

            case WMSZ_TOPRIGHT:
                rect.Right = rect.Left + targetWidth;
                rect.Top = rect.Bottom - targetHeight;
                break;

            case WMSZ_BOTTOMLEFT:
                rect.Left = rect.Right - targetWidth;
                rect.Bottom = rect.Top + targetHeight;
                break;

            case WMSZ_BOTTOMRIGHT:
                rect.Right = rect.Left + targetWidth;
                rect.Bottom = rect.Top + targetHeight;
                break;
        }

        Marshal.StructureToPtr(rect, lParam, false);
        handled = true;

        return IntPtr.Zero;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(
        IntPtr hWnd,
        out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(
        IntPtr hWnd,
        out RECT lpRect);


    public void ToggleFullscreen()
    {
        if (!_isFullscreen)
        {
            // Lưu trạng thái cửa sổ hiện tại.
            _previousWindowStyle = WindowStyle;
            _previousResizeMode = ResizeMode;
            _previousWindowState = WindowState;

            // Chuyển sang Fullscreen.
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;

            _isFullscreen = true;
        }
        else
        {
            // Thoát Fullscreen.
            WindowState = WindowState.Normal;

            // Khôi phục giao diện cửa sổ.
            WindowStyle = _previousWindowStyle;
            ResizeMode = _previousResizeMode;
            WindowState = _previousWindowState;

            _isFullscreen = false;

            // Đợi WPF hoàn tất cập nhật giao diện,
            // sau đó điều chỉnh lại tỷ lệ 16:9.
            Dispatcher.BeginInvoke(
                new Action(AdjustWindowTo16By9),
                DispatcherPriority.ApplicationIdle);
        }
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
        if (_hwndSource != null)
        {
            _hwndSource.RemoveHook(WindowProc);
            _hwndSource = null;
        }

        if (DataContext is MainViewModel viewModel)
        {
            viewModel.FullscreenChanged -= ApplyFullscreen;
            viewModel.Dispose();
        }

        base.OnClosed(e);
    }
    private void ApplyFullscreen(bool isFullscreen)
    {
        if (_isFullscreen == isFullscreen)
            return;

        ToggleFullscreen();
    }
}