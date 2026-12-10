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
        /// Chạy hiệu ứng Storyboard làm viền ô cờ nhấp nháy phát sáng liên tục trong 2-3 giây khi gợi ý.
        /// </summary>
        public void PlayHintAnimation(double durationSeconds = 2.5)
        {
            if (HintGlowBorder == null) return;

            StopHintAnimation();

            var pulse = new DoubleAnimation(0.25, 1.0, TimeSpan.FromMilliseconds(250))
            {
                AutoReverse = true,
                RepeatBehavior = new RepeatBehavior(TimeSpan.FromSeconds(Math.Max(0.5, durationSeconds))),
                FillBehavior = FillBehavior.Stop
            };

            Storyboard.SetTarget(pulse, HintGlowBorder);
            Storyboard.SetTargetProperty(pulse, new PropertyPath(OpacityProperty));

            var storyboard = new Storyboard();
            storyboard.Children.Add(pulse);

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
        }

        /// <summary>
        /// Khôi phục trạng thái hiển thị ban đầu (dùng khi tái sử dụng ô lúc Restart hoặc Shuffle).
        /// </summary>
        public void ResetVisualState()
        {
            StopHintAnimation();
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
            if (control.TileBorder != null)
            {
                control.TileBorder.BorderBrush = (bool)e.NewValue
                    ? Brushes.Green
                    : Brushes.Transparent;
            }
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
