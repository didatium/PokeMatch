using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PokeMatch.WPF.Views.controls
{
    /// <summary>
    /// Interaction logic for TileItemControl.xaml
    /// </summary>
    public partial class TileItemControl : UserControl
    {
        public static readonly DependencyProperty IsSelectedProperty =
            DependencyProperty.Register("IsSelected", typeof(bool), typeof(TileItemControl),
                new PropertyMetadata(false, OnIsSelectedChanged));

        public static readonly DependencyProperty AssetSourceProperty =
            DependencyProperty.Register("AssetSource", typeof(ImageSource), typeof(TileItemControl),
                new PropertyMetadata((ImageSource?)null));

        public static readonly DependencyProperty TileIdProperty =
            DependencyProperty.Register("TileId", typeof(int), typeof(TileItemControl),
                new PropertyMetadata(0));

        public static readonly DependencyProperty IsExplodingProperty =
            DependencyProperty.Register("IsExploding", typeof(bool), typeof(TileItemControl),
                new PropertyMetadata(false, OnIsExplodingChanged));

        public bool IsSelected
        {
            get => (bool)GetValue(IsSelectedProperty);
            set => SetValue(IsSelectedProperty, value);
        }

        public ImageSource? AssetSource
        {
            get => GetValue(AssetSourceProperty) as ImageSource;
            set => SetValue(AssetSourceProperty, value);
        }

        public int TileId
        {
            get => (int)GetValue(TileIdProperty);
            set => SetValue(TileIdProperty, value);
        }

        public bool IsExploding
        {
            get => (bool)GetValue(IsExplodingProperty);
            set => SetValue(IsExplodingProperty, value);
        }

        private static readonly Brush SelectedBorderBrush = CreateFrozenBrush(Color.FromRgb(0x00, 0xC8, 0x53));
        private static readonly Brush SelectedBackgroundBrush = CreateFrozenBrush(Color.FromRgb(0xC8, 0xFA, 0xD6));
        private static readonly Brush NormalBackgroundBrush = Brushes.LightGray;

        private Storyboard? _hintStoryboard;
        private EventHandler? _hintCompletedHandler;

        public TileItemControl()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Chạy hiệu ứng nổ tan biến (phóng nhẹ -> thu nhỏ + mờ dần) khi thẻ bài bị triệt tiêu.
        /// </summary>
        public Task PlayExplodeAnimationAsync(int durationMs = 250)
        {
            StopHintAnimation();
            if (TileBorder == null || TileScale == null)
                return Task.CompletedTask;

            var tcs = new TaskCompletionSource<bool>();
            int popMs = Math.Max(40, durationMs / 3);
            int shrinkMs = Math.Max(60, durationMs - popMs);

            var scaleXAnim = new DoubleAnimationUsingKeyFrames();
            scaleXAnim.KeyFrames.Add(new EasingDoubleKeyFrame(1.22, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(popMs))));
            scaleXAnim.KeyFrames.Add(new EasingDoubleKeyFrame(0.15, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(popMs + shrinkMs)))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            });

            var scaleYAnim = new DoubleAnimationUsingKeyFrames();
            scaleYAnim.KeyFrames.Add(new EasingDoubleKeyFrame(1.22, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(popMs))));
            scaleYAnim.KeyFrames.Add(new EasingDoubleKeyFrame(0.15, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(popMs + shrinkMs)))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            });

            var opacityAnim = new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(popMs + shrinkMs))
            {
                BeginTime = TimeSpan.FromMilliseconds(popMs / 2)
            };

            void OnCompleted(object? s, EventArgs e)
            {
                opacityAnim.Completed -= OnCompleted;
                tcs.TrySetResult(true);
            }

            opacityAnim.Completed += OnCompleted;
            TileScale.BeginAnimation(ScaleTransform.ScaleXProperty, scaleXAnim);
            TileScale.BeginAnimation(ScaleTransform.ScaleYProperty, scaleYAnim);
            TileBorder.BeginAnimation(OpacityProperty, opacityAnim);

            return tcs.Task;
        }

        /// <summary>
        /// Hiệu ứng lắc nhẹ theo chiều ngang khi người chơi chọn sai cặp ô.
        /// </summary>
        public void PlayShakeAnimation()
        {
            if (TileTranslate == null) return;

            var shake = new DoubleAnimationUsingKeyFrames();
            shake.KeyFrames.Add(new LinearDoubleKeyFrame(-5, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(40))));
            shake.KeyFrames.Add(new LinearDoubleKeyFrame(5, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(90))));
            shake.KeyFrames.Add(new LinearDoubleKeyFrame(-4, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(140))));
            shake.KeyFrames.Add(new LinearDoubleKeyFrame(4, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(190))));
            shake.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(230))));

            TileTranslate.BeginAnimation(TranslateTransform.XProperty, shake);
        }

        /// <summary>
        /// Trượt thẻ từ độ lệch ban đầu <paramref name="fromOffsetY"/> (pixel) về vị trí hiện tại (Level 2/3).
        /// </summary>
        public void PlayFallAnimation(double fromOffsetY, int durationMs = 220)
        {
            if (TileTranslate == null || Math.Abs(fromOffsetY) < 0.5) return;

            var anim = new DoubleAnimation(fromOffsetY, 0, TimeSpan.FromMilliseconds(durationMs))
            {
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
            };
            TileTranslate.BeginAnimation(TranslateTransform.YProperty, anim);
        }

        public void PlayShuffleFadeOut(int durationMs = 200)
        {
            if (TileBorder == null) return;
            TileBorder.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, 0.0, TimeSpan.FromMilliseconds(durationMs)));
        }

        public void PlayShuffleFadeIn(int durationMs = 200)
        {
            if (TileBorder == null) return;
            TileBorder.BeginAnimation(OpacityProperty, null);
            TileBorder.Opacity = 0;
            TileBorder.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, 1.0, TimeSpan.FromMilliseconds(durationMs)));
        }

        /// <summary>
        /// Chạy hiệu ứng Storyboard làm viền và nền ô cờ nhấp nháy phát sáng + phóng nhẹ liên tục trong ~4 giây khi gợi ý.
        /// </summary>
        public void PlayHintAnimation(double durationSeconds = 4.0)
        {
            if (HintGlowBorder == null || TileScale == null) return;

            StopHintAnimation();
            SetContainerZIndex(50);

            var repeat = new RepeatBehavior(TimeSpan.FromSeconds(Math.Max(0.5, durationSeconds)));
            var halfCycle = TimeSpan.FromMilliseconds(280);
            var ease = new SineEase { EasingMode = EasingMode.EaseInOut };

            var pulseOpacity = new DoubleAnimation(0.2, 1.0, halfCycle)
            {
                AutoReverse = true,
                RepeatBehavior = repeat,
                EasingFunction = ease,
                FillBehavior = FillBehavior.Stop
            };
            var pulseScaleX = new DoubleAnimation(1.0, 1.12, halfCycle)
            {
                AutoReverse = true,
                RepeatBehavior = repeat,
                EasingFunction = ease,
                FillBehavior = FillBehavior.Stop
            };
            var pulseScaleY = new DoubleAnimation(1.0, 1.12, halfCycle)
            {
                AutoReverse = true,
                RepeatBehavior = repeat,
                EasingFunction = ease,
                FillBehavior = FillBehavior.Stop
            };

            Storyboard.SetTarget(pulseOpacity, HintGlowBorder);
            Storyboard.SetTargetProperty(pulseOpacity, new PropertyPath(OpacityProperty));

            Storyboard.SetTarget(pulseScaleX, TileScale);
            Storyboard.SetTargetProperty(pulseScaleX, new PropertyPath(ScaleTransform.ScaleXProperty));

            Storyboard.SetTarget(pulseScaleY, TileScale);
            Storyboard.SetTargetProperty(pulseScaleY, new PropertyPath(ScaleTransform.ScaleYProperty));

            var storyboard = new Storyboard();
            storyboard.Children.Add(pulseOpacity);
            storyboard.Children.Add(pulseScaleX);
            storyboard.Children.Add(pulseScaleY);

            _hintCompletedHandler = (_, _) => StopHintAnimation();
            storyboard.Completed += _hintCompletedHandler;

            _hintStoryboard = storyboard;
            HintGlowBorder.Opacity = 1.0;
            storyboard.Begin(this, isControllable: true);
        }

        /// <summary>Dừng hiệu ứng phát sáng gợi ý nếu đang chạy.</summary>
        public void StopHintAnimation()
        {
            if (_hintStoryboard != null)
            {
                if (_hintCompletedHandler != null)
                {
                    _hintStoryboard.Completed -= _hintCompletedHandler;
                    _hintCompletedHandler = null;
                }
                _hintStoryboard.Stop(this);
                _hintStoryboard = null;
            }

            if (HintGlowBorder != null)
            {
                HintGlowBorder.BeginAnimation(OpacityProperty, null);
                HintGlowBorder.Opacity = 0.0;
            }

            if (!IsExploding)
            {
                ApplySelectionScale(IsSelected);
                SetContainerZIndex(IsSelected ? 20 : 0);
            }
        }

        /// <summary>
        /// Khôi phục trạng thái hiển thị ban đầu (dùng khi tái sử dụng ô lúc Restart hoặc Shuffle).
        /// </summary>
        public void ResetVisualState()
        {
            StopHintAnimation();
            SetContainerZIndex(0);
            if (TileBorder != null)
            {
                TileBorder.BeginAnimation(OpacityProperty, null);
                TileBorder.Opacity = 1.0;
            }
            if (TileScale != null)
            {
                TileScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
                TileScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
                TileScale.ScaleX = 1.0;
                TileScale.ScaleY = 1.0;
            }
            if (TileTranslate != null)
            {
                TileTranslate.BeginAnimation(TranslateTransform.XProperty, null);
                TileTranslate.BeginAnimation(TranslateTransform.YProperty, null);
                TileTranslate.X = 0.0;
                TileTranslate.Y = 0.0;
            }
        }

        private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (TileItemControl)d;
            bool isSelected = (bool)e.NewValue;

            if (control.TileBorder != null)
            {
                control.TileBorder.BorderBrush = isSelected
                    ? SelectedBorderBrush
                    : Brushes.Transparent;
                control.TileBorder.Background = isSelected
                    ? SelectedBackgroundBrush
                    : NormalBackgroundBrush;
            }

            if (control.SelectionBorder != null)
            {
                control.SelectionBorder.Opacity = isSelected ? 1.0 : 0.0;
            }

            if (!control.IsExploding && control._hintStoryboard == null)
            {
                control.ApplySelectionScale(isSelected);
                control.SetContainerZIndex(isSelected ? 20 : 0);
            }
        }

        private void ApplySelectionScale(bool isSelected)
        {
            if (TileScale == null) return;
            TileScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            TileScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            double targetScale = isSelected ? 1.07 : 1.0;
            TileScale.ScaleX = targetScale;
            TileScale.ScaleY = targetScale;
        }

        private void SetContainerZIndex(int zIndex)
        {
            if (VisualTreeHelper.GetParent(this) is UIElement container)
            {
                Panel.SetZIndex(container, zIndex);
            }
        }

        private static SolidColorBrush CreateFrozenBrush(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        private static void OnIsExplodingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (TileItemControl)d;
            if ((bool)e.NewValue)
            {
                _ = control.PlayExplodeAnimationAsync();
            }
            else
            {
                control.ResetVisualState();
            }
        }
    }
}
