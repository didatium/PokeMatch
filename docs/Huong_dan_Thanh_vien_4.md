# Hướng dẫn cho Thành viên 4: gắn hiệu ứng & âm thanh vào game loop

Tài liệu này dành cho **Thành viên 4 (Effects & Audio)**. Logic game (chọn ô, đường nối, điểm, dồn thẻ, timer, tim, shuffle, đổi level) đã xong trong `GamePlayViewModel`. Bạn **không cần sửa logic**, chỉ cần lắng nghe các event của ViewModel rồi phát âm thanh / hiệu ứng.

> Nguyên tắc: ViewModel chỉ **báo** điều gì vừa xảy ra, View (code-behind) **làm** hiệu ứng. Không sửa `Board`, `Tiles`, `Score`... từ View.

---

## 1. Luật 3 level đầu (đã quyết định)

| Level | Luật dồn thẻ (`LevelRule`) | Hành vi sau khi ăn một cặp |
|---|---|---|
| 1 | `Static` | Thẻ đứng yên, để lại ô trống |
| 2 | `GravityDown` | Thẻ phía trên rơi xuống đáy cột lấp ô trống |
| 3 | `GravityUp` | Thẻ phía dưới đẩy lên đỉnh cột |

- Mỗi level có đồng hồ riêng (mặc định 120 giây). **Hết giờ** mà bàn chưa sạch thì mất 1 tim và **chơi lại level hiện tại** (bàn mới, điểm của level đó bị huỷ). Hết 3 tim là Game Over.
- Dọn sạch bàn thì cộng điểm thưởng theo số giây còn dư, hiện `LEVEL n CLEAR!`, nghỉ 1,5 giây rồi sang level kế. Xong level 3 là thắng (`YOU WIN!`).
- **Bế tắc**: sau khi đã dồn thẻ, nếu còn thẻ nhưng không có cặp nào nối được thì game tự đảo Id các thẻ còn lại và hiện `SHUFFLE!` (không mất tim).
- Điểm: +10 mỗi cặp.

---

## 2. Dòng thời gian của một nước đi

```
t = 0 ms      Người chơi bấm ô thứ 2 (cùng loại, nối được ≤ 2 góc)
              -> event PairMatched(First, Second, Path)       [bạn: âm Match + vẽ tia sét]
              -> input bị khoá
t = 250 ms    Cặp ô bị xoá khỏi bàn, cộng điểm
              -> event PairRemoved(First, Second)              [bạn: âm nổ + hạt nổ]
              -> TileItemControl tự chạy hiệu ứng nổ (IsExploding = true)

  Level 1 (Static):     input mở khoá ngay, kiểm tra thắng/bế tắc ngay.
  Level 2, 3 (Gravity): chờ ô nổ xong (thêm 250 ms) rồi mới dồn thẻ
t = 500 ms    -> event TilesShifted(moves)                      [bạn: hiệu ứng rơi/trượt, mục 5]
              -> input mở khoá, kiểm tra thắng/bế tắc SAU khi đã dồn
                 -> hết thẻ:  event LevelCleared(level)         [bạn: âm qua màn]
                 -> bế tắc:   event BoardShuffled               [bạn: âm shuffle]

Nối sai (khác loại hoặc không có đường):
              -> event PairRejected(First, Second)             [bạn: âm Fail + lắc ô]
```

Thời gian `250 ms` nằm trong `GamePlayOptions` (`RemoveDelay`, `ExplosionDuration`). Nếu muốn tia sét lâu hơn, đổi cả `DrawLightningPath(points, durationMs)` lẫn `RemoveDelay` cho khớp nhau.

---

## 3. Các event của `GamePlayViewModel`

Tất cả event đều phát trên UI thread. Đã đăng ký/huỷ đăng ký sẵn trong `Views/GamePlayView.xaml.cs` (hàm `AttachViewModel` / `DetachViewModel`).

| Event | Khi nào | Tham số | Trạng thái |
|---|---|---|---|
| `PairMatched` | Nối đúng | `First`, `Second`, `Path.Points` (danh sách `GridPoint` uốn khúc) | Đã nối: âm Match + tia sét |
| `PairRejected` | Nối sai | hai `TileViewModel` | Đã nối: âm Fail + lắc ô |
| `PairRemoved` | 250 ms sau khi nối đúng | hai `TileViewModel` | Đã nối: âm nổ + hạt nổ |
| `TilesShifted` | Sau khi dồn thẻ (level 2, 3) | `IReadOnlyList<TileMove>` (`From`, `To`) | **Việc của bạn** (mục 5) |
| `BoardShuffled` | Vừa tự đảo bài | không | Đã nối: âm Shuffle |
| `LifeLost` | Mất 1 tim (hết giờ) | không | Đã nối: dùng âm Fail |
| `LevelCleared` | Dọn sạch một level | số level | Đã nối: âm `level_clear` |
| `LevelStarted` | Bắt đầu level (cả khi chơi lại level) | số level | Chưa dùng |
| `GameFinished` | Thắng hoặc thua | `true` = thắng | Đã nối: âm win / lose |

Thuộc tính HUD đã bind sẵn trong XAML: `Score`, `TimerText`, `Lives` (3 trái tim đổi màu), `LevelText`, `StatusMessage` / `IsStatusVisible` (banner giữa bàn).

Các thông báo trong `StatusMessage`: `SHUFFLE!`, `TIME UP!`, `LEVEL n CLEAR!`, `YOU WIN!`, `GAME OVER`.

---

## 4. Việc đã làm sẵn và việc còn lại cho bạn

Đã nối sẵn bằng code của bạn (`ConnectorOverlayCanvas`, `TileItemControl`, `AudioService`):

- Vẽ tia sét qua các góc của `Path.Points`; hạt nổ tại tâm hai ô bị xoá.
- Lắc hai ô khi nối sai (`PlayShakeAnimation`).
- Hiệu ứng nổ của ô chạy tự động qua `IsExploding`.
- Phát SFX qua `AudioService.PlaySfx(...)`.

**Còn lại cho bạn:**

1. Hiệu ứng rơi/trượt khi dồn thẻ (mục 5), việc chính.
2. Thêm file âm thanh (mục 7). Hiện chưa có file nên game im lặng, không lỗi.
3. (Tuỳ chọn) làm banner `StatusBanner` nhấp nháy/phóng to cho đẹp.
4. Chạy checklist ở mục 9 trên máy thật.

---

## 5. Hiệu ứng rơi/trượt khi dồn thẻ (`TilesShifted`)

Khi event này phát, **dữ liệu và UI đã ở vị trí mới** (thẻ đã "nhảy" tới chỗ mới). Việc của bạn là cho thẻ trượt **từ chỗ cũ về chỗ mới** bằng cách đặt tạm thẻ lệch một đoạn rồi animate về 0.

Với mỗi `move` trong `moves`:

- Ô đích: `viewModel.GetTile(move.To.Row, move.To.Col)`.
- Độ lệch ban đầu theo chiều dọc: `(move.From.Row - move.To.Row) * cellHeight`.
  - Level 2 (rơi xuống): `From.Row < To.Row` nên lệch **âm** (bắt đầu phía trên).
  - Level 3 (đẩy lên): `From.Row > To.Row` nên lệch **dương** (bắt đầu phía dưới).

### Bước 1: thêm vào `TileItemControl.xaml.cs`

```csharp
/// <summary>Trượt từ lệch fromOffsetY (pixel) về vị trí hiện tại.</summary>
public void PlayFallAnimation(double fromOffsetY, int durationMs = 220)
{
    if (TileTranslate == null || Math.Abs(fromOffsetY) < 0.5) return;

    var anim = new DoubleAnimation(fromOffsetY, 0, TimeSpan.FromMilliseconds(durationMs))
    {
        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
    };
    TileTranslate.BeginAnimation(TranslateTransform.YProperty, anim);
}
```

Trong `ResetVisualState()` thêm hai dòng để dọn animation dọc:

```csharp
TileTranslate.BeginAnimation(TranslateTransform.YProperty, null);
TileTranslate.Y = 0.0;
```

### Bước 2: điền vào `OnTilesShifted` trong `Views/GamePlayView.xaml.cs`

Hàm này đang rỗng, có comment `TODO (Thành viên 4)`:

```csharp
private void OnTilesShifted(IReadOnlyList<TileMove> moves)
{
    if (_viewModel == null || !TryGetBoardMetrics(out _, out double cellHeight, out _)) return;

    foreach (var move in moves)
    {
        var tile = _viewModel.GetTile(move.To.Row, move.To.Col);
        FindTileControl(tile)?.PlayFallAnimation((move.From.Row - move.To.Row) * cellHeight);
    }
}
```

Nhớ có `using System.Collections.Generic;` và `using PokeMatch.WPF.Core;` ở đầu file.

Animation này **không chặn input**: ViewModel đã mở khoá khi event phát ra, và các thẻ rơi chỉ mất khoảng 0,2 giây.

---

## 6. Quy đổi toạ độ lưới sang pixel

`GridPoint(Row, Col)` có thể bằng **-1** hoặc **Rows / Columns**: đó là **viền ảo** quanh bàn, đường nối được phép đi vòng ngoài (chữ U). Vì vậy `ConnectorCanvas` phải `ClipToBounds = false` (đã đặt).

Công thức tâm ô (đã cài trong `ConnectorOverlayCanvas.ToCanvasPoints`):

```
x = origin.X + (Col + 0.5) * cellWidth
y = origin.Y + (Row + 0.5) * cellHeight
```

Với `cellWidth = TileItemsControl.ActualWidth / BoardColumns`, `cellHeight = TileItemsControl.ActualHeight / BoardRows`, và `origin = TileItemsControl.TranslatePoint(new Point(0,0), ConnectorCanvas)`. Hàm `TryGetBoardMetrics` trong `GamePlayView.xaml.cs` đã tính sẵn, hãy dùng lại.

---

## 7. Âm thanh

`AudioService` đọc file từ `Assets/Audio/` (đường dẫn tương đối). File chưa tồn tại thì bị bỏ qua, không lỗi. Lưu ý: README ghi `Assets/SFX` nhưng `AudioService` và `.csproj` dùng **`Assets/Audio`**. Hãy đặt file theo `Assets/Audio` (nếu muốn đổi sang `Assets/SFX` thì sửa cả hai nơi).

Tên file mà `GamePlayView.xaml.cs` đang gọi (đổi hằng số trong class `GameSfx` nếu bạn dùng tên/đuôi khác):

| Hằng số | File |
|---|---|
| `Match` | `Assets/Audio/SFX/match.wav` |
| `Fail` | `Assets/Audio/SFX/fail.wav` |
| `Explosion` | `Assets/Audio/SFX/explosion.wav` |
| `Shuffle` | `Assets/Audio/SFX/shuffle.wav` |
| `LevelClear` | `Assets/Audio/SFX/level_clear.wav` |
| `Win` | `Assets/Audio/SFX/win.wav` |
| `Lose` | `Assets/Audio/SFX/lose.wav` |

`.csproj` đã có `<Content Include="Assets\Audio\**\*.*">` nên file thả vào sẽ được copy ra thư mục build.

`AudioService` được tạo khi `GamePlayView` load và `Dispose` khi unload, nên không bị rò rỉ khi thoát màn.

---

## 8. Banner giữa bàn cờ

`StatusBanner` (trong `GamePlayView.xaml`) hiện khi `IsStatusVisible = true`. Muốn nó có hiệu ứng, thêm `Storyboard` kích hoạt theo `IsStatusVisible` (fade-in/scale) hoặc chạy animation trong code-behind khi nhận `BoardShuffled`, `LevelCleared`. Chỉ cần nhớ `IsHitTestVisible="False"` để không chặn click vào ô.

---

## 9. Cách test tay nhanh

Mặc định bàn 6×8, 120 giây, nên khó test level 2, 3. Tạm sửa `MainViewModel.OpenGamePlay` (**không commit**):

```csharp
var gamePlayViewModel = new GamePlayViewModel(new GamePlayOptions
{
    Rows = 2, Columns = 4,        // bàn nhỏ, ăn 4 cặp là qua màn
    TimeLimitSeconds = 15,        // thử luôn hết giờ -> mất tim
});
```

Checklist:

- [ ] Level 1: nối đúng thì có tia sét + âm Match, 250 ms sau hai ô nổ rồi biến mất, ô trống đứng yên.
- [ ] Nối sai (khác loại): hai ô lắc nhẹ + âm Fail, bỏ chọn.
- [ ] Đường nối đi vòng ngoài viền bàn (chữ U) vẫn vẽ đúng, không bị cắt.
- [ ] Level 2: sau khi ô nổ xong, thẻ phía trên rơi xuống lấp chỗ trống (có hiệu ứng rơi).
- [ ] Level 3: thẻ phía dưới đẩy lên đỉnh cột.
- [ ] Hết bàn: hiện `LEVEL n CLEAR!`, sau 1,5 s sang level mới và đồng hồ chạy lại.
- [ ] Để hết giờ: mất 1 tim (trái tim đổi sang xám), hiện `TIME UP!`, bàn mới cùng level.
- [ ] Mất hết 3 tim: `GAME OVER`, không click được ô nữa.
- [ ] Ăn tới khi bàn bí: hiện `SHUFFLE!`, các ô trống giữ nguyên, ván vẫn chơi tiếp được.
- [ ] Bấm Pause: đồng hồ dừng; Resume thì chạy tiếp. Restart thì về level 1.
- [ ] Thoát về Menu rồi vào lại nhiều lần: âm thanh không bị chồng, không lỗi.

Chạy unit test logic: `dotnet test` (project `PokeMatch.Tests`, các file `GamePlayViewModelTests`, `GravityEngineTests`, `BoardGeneratorTests`, `PathFinderTests`).

---

## 10. Lưu ý để không dính lỗi

- **Không** sửa `Board` hay `TileViewModel` từ View. Mọi thay đổi dữ liệu do `GamePlayViewModel` làm.
- `IsExploding` giữ `true` trong lúc ô nổ, sau đó ViewModel tự đặt về `false`. Khi đó `TileItemControl.ResetVisualState()` chạy để ô trống/ô mới (do thẻ rơi vào) hiển thị lại bình thường. Đừng tự reset opacity ở chỗ khác.
- Ô đã ăn được **ẩn** (`Visibility=Hidden`) chứ không bị xoá, để `UniformGrid` giữ nguyên bố cục.
- Trong lúc có tia sét/nổ/dồn thẻ, ViewModel khoá input nên không cần tự chặn click.
- Event nhớ **huỷ đăng ký** khi View unload (đã làm trong `DetachViewModel`; thêm event mới thì thêm cả hai chiều).
- Nếu đổi thời gian hiệu ứng, sửa trong `GamePlayOptions` rồi mới sửa animation cho khớp.
- Chưa làm: Hint (gợi ý), nút Continue. `PathFinder.FindAvailableMove(board)` đã trả về cặp hợp lệ đầu tiên nếu sau này cần làm Hint nhấp nháy.
