using System;
using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using PokeMatch.WPF.Models;

namespace PokeMatch.WPF.ViewModels
{
    /// <summary>
    /// Bọc một <see cref="TileModel"/> để bind vào TileItemControl
    /// (IsSelected, AssetSource, TileId, IsExploding, IsEmpty).
    /// </summary>
    public partial class TileViewModel : ObservableObject
    {
        private static readonly Dictionary<int, ImageSource?> SpriteCache = new();

        public TileModel Model { get; }

        public int Row => Model.Y;
        public int Column => Model.X;

        public int TileId => Model.Id;

        public bool IsSelected => Model.IsSelected;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsEmpty))]
        private bool _isExploding;

        /// <summary>Ô đã bị ăn và hiệu ứng nổ đã xong: ẩn ô nhưng vẫn giữ chỗ trong UniformGrid.</summary>
        public bool IsEmpty => Model.IsDeleted && !IsExploding;

        public ImageSource? AssetSource => LoadSprite(Model.Id);

        public TileViewModel(TileModel model)
        {
            ArgumentNullException.ThrowIfNull(model);
            Model = model;
        }

        public void SetSelected(bool selected)
        {
            if (selected) Model.Select();
            else Model.Deselect();
            OnPropertyChanged(nameof(IsSelected));
        }

        /// <summary>Gọi sau khi <see cref="Model"/> đã bị xoá để bắt đầu hiệu ứng nổ.</summary>
        public void BeginExplosion()
        {
            IsExploding = true;
            OnPropertyChanged(nameof(IsSelected));
        }

        public void EndExplosion() => IsExploding = false;

        /// <summary>Báo UI đọc lại mọi thuộc tính (sau khi xáo bàn làm đổi Id/State).</summary>
        public void Refresh()
        {
            OnPropertyChanged(nameof(TileId));
            OnPropertyChanged(nameof(AssetSource));
            OnPropertyChanged(nameof(IsSelected));
            OnPropertyChanged(nameof(IsEmpty));
        }

        private static ImageSource? LoadSprite(int id)
        {
            if (id <= TileModel.EmptyId) return null;
            if (SpriteCache.TryGetValue(id, out var cached)) return cached;

            ImageSource? image = null;
            try
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri($"pack://application:,,,/Assets/Sprites/{id}.png", UriKind.Absolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();
                bitmap.Freeze();
                image = bitmap;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[TileViewModel] Không nạp được sprite {id}: {ex.Message}");
            }

            SpriteCache[id] = image;
            return image;
        }
    }
}
