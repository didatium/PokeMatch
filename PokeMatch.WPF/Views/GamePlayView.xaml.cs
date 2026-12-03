using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PokeMatch.WPF.Services;
using PokeMatch.WPF.ViewModels;
using PokeMatch.WPF.Views.controls;

namespace PokeMatch.WPF.Views
{
    public partial class GamePlayView : UserControl
    {
        /// <summary>Đường dẫn SFX tương đối trong Assets/Audio. File chưa có thì AudioService bỏ qua an toàn.</summary>
        private static class GameSfx
        {
            public const string Match = "SFX/match.wav";
            public const string Fail = "SFX/fail.wav";
            public const string Explosion = "SFX/explosion.wav";
            public const string Shuffle = "SFX/shuffle.wav";
            public const string LevelClear = "SFX/level_clear.wav";
            public const string Win = "SFX/win.wav";
            public const string Lose = "SFX/lose.wav";
        }

        private Window? _hostWindow;
        private GamePlayViewModel? _viewModel;
        private AudioService? _audio;

        public GamePlayView()
        {
            InitializeComponent();

            Loaded += GamePlayView_Loaded;
            Unloaded += GamePlayView_Unloaded;
            DataContextChanged += GamePlayView_DataContextChanged;
        }

        private void GamePlayView_Loaded(object sender, RoutedEventArgs e)
        {
            _audio ??= new AudioService();
            AttachViewModel(DataContext as GamePlayViewModel);

            AttachWindowKeyHandler();
            Focus();
        }

        private void GamePlayView_Unloaded(object sender, RoutedEventArgs e)
        {
            DetachViewModel();
            ConnectorCanvas.ClearEffects();

            _audio?.Dispose();
            _audio = null;

            DetachWindowKeyHandler();
        }

        private void GamePlayView_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if (IsLoaded)
            {
                AttachViewModel(e.NewValue as GamePlayViewModel);
            }
        }

        private void PauseMenuOverlay_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            // Khôi phục focus về GamePlayView khi đóng PauseMenu để phím tắt/điều hướng tiếp tục hoạt động
            if (IsLoaded && e.NewValue is false)
            {
                Focus();
            }
        }

        // ---------- Chọn ô ----------

        private void TileItem_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement { DataContext: TileViewModel tile } &&
                DataContext is GamePlayViewModel viewModel)
            {
                viewModel.SelectTileCommand.Execute(tile);
                e.Handled = true;
            }
        }

        // ---------- Gắn hiệu ứng (âm thanh, tia sét, nổ, lắc) vào sự kiện của ViewModel ----------

        private void AttachViewModel(GamePlayViewModel? viewModel)
        {
            DetachViewModel();
            if (viewModel == null) return;

            _viewModel = viewModel;
            viewModel.PairMatched += OnPairMatched;
            viewModel.PairRejected += OnPairRejected;
            viewModel.PairRemoved += OnPairRemoved;
            viewModel.BoardShuffled += OnBoardShuffled;
            viewModel.TilesShifted += OnTilesShifted;
            viewModel.LevelCleared += OnLevelCleared;
            viewModel.LifeLost += OnLifeLost;
            viewModel.GameFinished += OnGameFinished;
        }

        private void DetachViewModel()
        {
            if (_viewModel == null) return;

            _viewModel.PairMatched -= OnPairMatched;
            _viewModel.PairRejected -= OnPairRejected;
            _viewModel.PairRemoved -= OnPairRemoved;
            _viewModel.BoardShuffled -= OnBoardShuffled;
            _viewModel.TilesShifted -= OnTilesShifted;
            _viewModel.LevelCleared -= OnLevelCleared;
            _viewModel.LifeLost -= OnLifeLost;
            _viewModel.GameFinished -= OnGameFinished;
            _viewModel = null;
        }

        // Nối đúng: âm thanh Match + vẽ tia sét theo danh sách toạ độ uốn khúc.
        private void OnPairMatched(PairMatchedEventArgs args)
        {
            _audio?.PlaySfx(GameSfx.Match);

            if (TryGetBoardMetrics(out double cellWidth, out double cellHeight, out Point origin))
            {
                var points = ConnectorOverlayCanvas.ToCanvasPoints(args.Path.Points, cellWidth, cellHeight, origin);
                ConnectorCanvas.DrawLightningPath(points, 250);
            }
        }

        // Nối sai: âm thanh Fail + lắc nhẹ hai ô.
        private void OnPairRejected(TileViewModel first, TileViewModel second)
        {
            _audio?.PlaySfx(GameSfx.Fail);
            FindTileControl(first)?.PlayShakeAnimation();
            FindTileControl(second)?.PlayShakeAnimation();
        }

        // Sau 250ms: ô đã bị xoá (hiệu ứng nổ của ô chạy qua IsExploding), thêm hạt nổ pixel trên Canvas.
        private void OnPairRemoved(TileViewModel first, TileViewModel second)
        {
            _audio?.PlaySfx(GameSfx.Explosion);

            if (TryGetBoardMetrics(out double cellWidth, out double cellHeight, out Point origin))
            {
                foreach (var tile in new[] { first, second })
                {
                    var center = new Point(
                        origin.X + (tile.Column + 0.5) * cellWidth,
                        origin.Y + (tile.Row + 0.5) * cellHeight);
                    ConnectorCanvas.SpawnExplosion(center);
                }
            }
        }

        private void OnBoardShuffled() => _audio?.PlaySfx(GameSfx.Shuffle);

        private void OnLevelCleared(int level) => _audio?.PlaySfx(GameSfx.LevelClear);

        // Level 2/3: các thẻ vừa được dồn. Dữ liệu và UI đã ở vị trí mới, thẻ chỉ "nhảy" tới chỗ mới.
        // TODO (Thành viên 4): chạy hiệu ứng rơi/trượt từ move.From về move.To, xem docs/Huong_dan_Thanh_vien_4.md mục 5.
        private void OnTilesShifted(System.Collections.Generic.IReadOnlyList<PokeMatch.WPF.Core.TileMove> moves)
        {
        }

        private void OnLifeLost() => _audio?.PlaySfx(GameSfx.Fail);

        private void OnGameFinished(bool won) => _audio?.PlaySfx(won ? GameSfx.Win : GameSfx.Lose);

        /// <summary>Kích thước một ô và vị trí góc trên trái của lưới ô so với ConnectorCanvas.</summary>
        private bool TryGetBoardMetrics(out double cellWidth, out double cellHeight, out Point origin)
        {
            cellWidth = 0;
            cellHeight = 0;
            origin = default;

            if (DataContext is not GamePlayViewModel viewModel ||
                viewModel.BoardColumns <= 0 || viewModel.BoardRows <= 0 ||
                TileItemsControl.ActualWidth <= 0 || TileItemsControl.ActualHeight <= 0)
            {
                return false;
            }

            cellWidth = TileItemsControl.ActualWidth / viewModel.BoardColumns;
            cellHeight = TileItemsControl.ActualHeight / viewModel.BoardRows;
            origin = TileItemsControl.TranslatePoint(new Point(0, 0), ConnectorCanvas);
            return true;
        }

        private TileItemControl? FindTileControl(TileViewModel tile)
        {
            var container = TileItemsControl.ItemContainerGenerator.ContainerFromItem(tile);
            return container == null ? null : FindVisualChild<TileItemControl>(container);
        }

        private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            int count = VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T match) return match;

                var nested = FindVisualChild<T>(child);
                if (nested != null) return nested;
            }
            return null;
        }

        // ---------- Phím tắt ----------

        private void AttachWindowKeyHandler()
        {
            var window = Window.GetWindow(this);
            if (window == null || ReferenceEquals(_hostWindow, window))
            {
                return;
            }

            DetachWindowKeyHandler();
            _hostWindow = window;
            _hostWindow.PreviewKeyDown += HostWindow_PreviewKeyDown;
        }

        private void DetachWindowKeyHandler()
        {
            if (_hostWindow != null)
            {
                _hostWindow.PreviewKeyDown -= HostWindow_PreviewKeyDown;
                _hostWindow = null;
            }
        }

        private void HostWindow_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (!e.Handled &&
                e.Key == Key.Escape &&
                DataContext is GamePlayViewModel viewModel &&
                viewModel.TogglePauseCommand.CanExecute(null))
            {
                viewModel.TogglePauseCommand.Execute(null);
                e.Handled = true;
            }
        }
    }
}
