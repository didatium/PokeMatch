### Lộ trình triển khai 5 giai đoạn: Deadline December 12, 2026

#### Giai đoạn 1: Chuẩn bị kiến trúc & Thiết lập nền tảng

- **Thành viên 4 (Lead):**
  - [x]  Khởi tạo dự án WPF (.NET 8/9), thiết lập cấu trúc thư mục MVVM chuẩn.
  - [x]  Cấu hình Git Repository, tạo quy chuẩn commit, quy tắc bảo vệ nhánh `main`/`develop` và checklist review code.
  - [x]  Tích hợp font Pixel (ví dụ: *Press Start 2P*) và bộ sprite quái vật 32x32px vào thư mục Assets dạng Resource.
- **Thành viên 1:**
  - [x]  Dựng khung sườn `MainWindow` sử dụng `ContentControl` làm vùng chứa để hoán đổi giữa các View.
  - [x]  Viết các Style pixel cơ bản trong `App.xaml`: Button viền pixel, Label retro, hiệu ứng hover đơn giản.
- **Thành viên 2:**
  - [x]  Thử nghiệm cơ chế chia layout màn hình gameplay bằng WPF `Grid`: Cột/Hàng HUD bên góc trái, vùng chứa bàn cờ 70% ở giữa.
  - [x]  Tạo UserControl `TileView` thử nghiệm việc render sprite pixel với thuộc tính `BitmapScalingMode="NearestNeighbor"`.
- **Thành viên 3:**
  - [x]  Xây dựng cấu trúc dữ liệu nền tảng: `TileModel` (X, Y, ID, State) và `BoardModel` (mảng 2 chiều).
  - [x]  Viết các hàm Unit Test đơn giản cho ma trận kiểm thử thuật toán trước khi gắn vào UI.

#### Giai đoạn 2: Phát triển module độc lập theo vai trò 

- **Thành viên 1 (Frontend Menu):**
  - [x]  Hoàn thiện `MainMenuView.xaml`: Title pixel khối 3D, danh sách 4 nút thẳng hàng theo thiết kế.
  - [x]  Tạo popup hoặc tab `SettingView` (điều chỉnh âm lượng, bật/tắt fullscreen) và popup `PauseMenu`.
  - [x]  Viết hiệu ứng con trỏ tam giác pixel (▶) chạy tới vị trí nút đang được focus.
- **Thành viên 2 (Frontend Gameplay):**
  - [x]  Hoàn thiện `GamePlayView.xaml`:
    - [x]  HUD bên trái/trên: Bộ đếm thời gian dạng số retro, 3 trái tim sinh mệnh, điểm số.
    - [x]  Bảng cờ: Sử dụng `ItemsControl` với `UniformGrid` tự động dàn trang thẻ bài, căn giữa màn hình và giới hạn diện tích 70%.
  - [x]  Thêm các nút thao tác nhanh ở góc dưới: Pause và Restart.
- **Thành viên 3 (Logic & Thuật toán):**
  - [x]  Xây dựng thuật toán tìm đường bẻ góc $\le 2$:
    - Đường thẳng (I-path)
    - Một góc vuông (L-path)
    - Hai góc vuông (Z-path hoặc U-path qua các ô trống hoặc vùng đệm ngoài biên)
  - [x]  Viết hàm `GenerateBoard()`: Sinh số cặp chia hết cho 2, trộn vị trí ngẫu nhiên.
  - [x]  Viết hàm `CheckAvailableMoves()`: Quét toàn bộ bàn cờ để xác định còn đường ăn hợp lệ hay không.
- **Thành viên 4 (Lead, Effects & Audio):**
  - [x]  Code review các Pull Request từ Giai đoạn 1 và các module đang viết của 3 thành viên.
  - [x]  Xây dựng `AudioService` sử dụng `System.Windows.Media.MediaPlayer` để phát nhạc nền lặp và sound pool cho SFX.
  - [x]  Xây dựng `ConnectorOverlayCanvas`: Lớp Canvas trong suốt phủ đè lên bảng cờ, nhận danh sách các điểm `List<Point>` từ thuật toán để vẽ đường tia sét đa giác (`Polyline`) phát sáng.
  - [x]  Viết hiệu ứng nổ tan biến (fade-out/scale/particle) cho thẻ bài khi triệt tiêu.

#### Giai đoạn 3: Tích hợp hệ thống & Đồng bộ hóa

- **Thành viên 4 (Lead):**
  - [x]  Điều phối tích hợp, xử lý xung đột Git, merge nhánh `feature` của 3 thành viên vào nhánh tích hợp.
  - [x]  Viết logic lưu trữ trạng thái ván chơi dạng JSON (phục vụ nút **Continue** ở Main Menu).
- **Thành viên 1 & Thành viên 2 (Kết nối UI với ViewModel):**
  - [x]  Ráp nối `MenuViewModel` và `GamePlayViewModel` vào View bằng Data Binding.
  - [x]  Thành viên 1 kết nối các sự kiện chuyển màn: Click *New Game* mở bàn chơi mới; Click *Quit* thoát ứng dụng; Click *Continue* khôi phục file save.
  - [x]  Thành viên 2 xử lý sự kiện tương tác chuột trên bàn cờ: Click ô 1 (đổi màu viền chọn), Click ô 2 (gửi cặp điểm sang ViewModel).
- **Thành viên 3 & Thành viên 4 (Logic Game Loop & Hiệu ứng tương tác):**
  - [x]  Khi người chơi chọn 2 ô:
    - Thành viên 3 gọi hàm kiểm tra logic đường nối.
    - Nếu hợp lệ: Trả về danh sách tọa độ uốn khúc ⇒ Thành viên 4 kích hoạt âm thanh Match + vẽ đường nối tia sét lên Canvas ⇒ Sau 250ms xóa 2 ô + kích hoạt hiệu ứng nổ ⇒ Thành viên 3 cập nhật điểm số.
    - Nếu không hợp lệ: Thành viên 4 kích hoạt âm thanh Fail + hiệu ứng lắc nhẹ ô cờ.
  - [x]  Khởi chạy `DispatcherTimer` quản lý thời gian đếm ngược của HUD; trừ tim khi hết giờ hoặc hết đường đi.
  - [x]  Xử lý trường hợp bế tắc: Nếu `CheckAvailableMoves()` trả về false $\rightarrow$ Kích hoạt `AutoShuffle()` và hiển thị thông báo "SHUFFLE!".

#### Giai đoạn 4: Mở rộng Gameplay, Độ khó & Tính năng nâng cao

- **Thành viên 1 (Frontend Menu, Chọn độ khó & Settings):**
  - [x]  Tạo màn hình/popup chọn độ khó (*Easy*, *Medium*, *Hard*, *Asian Mode*) khi bấm **New Game** trước khi vào màn chơi.
  - [x]  Giữ tỉ lệ khung hình **Aspect Ratio 16:9** cho toàn màn hình (`MainWindow` / vùng nội dung chính) khi resize hoặc chuyển chế độ hiển thị.
  - [ ]  Nâng cấp Settings: Khi kéo thanh `Music Volume` hoặc `Sound Effects Volume`, phát âm thanh mẫu để người dùng nghe thử mức âm lượng; lưu trữ cấu hình Settings hiện tại (JSON) để khôi phục khi mở lại game. *(Còn TV1 sửa phần nhạc nền BGM & âm mẫu Music).*
- **Thành viên 2 (Frontend Gameplay — `GamePlayView.xaml`):**
  - [x]  Xóa bỏ thẻ hiển thị trái tim sinh mệnh (`Heart1`, `Heart2`, `Heart3`) khỏi HUD trên `GamePlayView.xaml`.
  - [x]  Cập nhật bộ nút thao tác trên `GamePlayView.xaml`:
    - Thay nút **Back** (góc trên phải) thành nút **Pause** (`PauseCommand`).
    - Thay nút **Pause** (cụm dưới) thành nút **Hint** (`HintCommand`) và nút **Restart** thành nút **Shuffle** (`ShuffleCommand`).
  - [x]  Bind số lượt còn lại (`RemainingHints`, `RemainingShuffles`) lên giao diện 2 nút Hint/Shuffle và thiết lập XAML Trigger: khi đếm về `0`, nút tự động chuyển `IsEnabled="False"` (mờ đi và không thể click).
  - [x]  Thêm nút **Auto Clear** trên màn chơi, mặc định ẩn và cho phép bật/tắt (toggle hiển thị) khi nhấn phím **`D`** trên bàn phím.
- **Thành viên 3 (Game Logic — Độ khó, Hint, Shuffle & Auto Clear):**
  - [x]  Xây dựng cấu hình độ khó dựa trên số loại thẻ Pokemon, kích thước bàn cờ và thời gian:
    - **Easy:** Bàn `6x12`, thời gian `3 phút` (180s), `12` loại thẻ.
    - **Medium:** Bàn `9x16`, thời gian `5 phút` (300s), `36` loại thẻ.
    - **Hard (Khó):** Bàn `10x16`, thời gian `7 phút` (420s), `60` loại thẻ.
    - **Asian Mode:** Chế độ vô tận màn chơi (`10x20`, `10 phút` / 600s, `80` loại thẻ).
  - [x]  Viết hàm `GetHint()`: Tái sử dụng `PathFinder.FindAvailableMove()` để trả về tọa độ 2 ô `(p1, p2)` của cặp hợp lệ đầu tiên tìm thấy và trừ 1 lượt Hint (`RemainingHints`).
  - [x]  Viết hàm `ManualShuffle()`: Gọi lại cơ chế xáo bài đảm bảo giải được (`ShuffleRemaining()`), trừ 1 lượt Shuffle (`RemainingShuffles`) và chắc chắn còn ít nhất 1 cặp ăn được sau khi xáo.
  - [x]  Cài đặt logic `AutoClearCommand` phục vụ nút **Auto Clear** (tự động ăn hết các cặp còn lại hoặc dọn sạch bàn để kiểm tra qua màn).
- **Thành viên 4 (Lead — Hiệu ứng Hint/Shuffle, Âm thanh & Rà soát ViewModel):**
  - [x]  **Hiệu ứng Gợi ý (Hint Animation):** Nhận tọa độ 2 ô từ `GetHint()`, chạy WPF `Storyboard` làm viền & nền 2 ô cờ đó nhấp nháy phát sáng (glow + pulse scale) liên tục trong `4 giây`, kết hợp phát âm thanh ping gợi ý.
  - [x]  **Hiệu ứng Xáo bài (Shuffle Animation):** Khi kích hoạt Shuffle, chạy animation Fade Out toàn bộ bàn cờ (`Opacity` về `0` trong `0.2s`), xáo trộn dữ liệu bàn cờ, rồi Fade In trở lại (`Opacity` lên `1` trong `0.2s`) kèm âm thanh xáo bài.
  - [x]  **Rà soát `GamePlayViewModel.cs` & tích hợp:** Đảm bảo `HintCommand`, `ShuffleCommand`, `AutoClearCommand`, `RemainingHints`, `RemainingShuffles`, chọn độ khó / `Asian Mode` và lưu cấu hình Settings/Save hoạt động đồng bộ, đúng chuẩn `RelayCommand` của `CommunityToolkit.Mvvm`.

#### Giai đoạn 5: Tinh chỉnh, Kiểm thử & Đóng gói sản phẩm

- **Thành viên 1 & Thành viên 2:**
  - [ ]  Kiểm thử giao diện trên nhiều độ phân giải màn hình khác nhau (1366x768, 1920x1080, Fullscreen); đảm bảo bảng cờ 70% luôn giữ đúng tỉ lệ vuông, không bị tràn hay biến dạng.
  - [ ]  Rà soát lỗi hiển thị font pixel, căn chỉnh lề (margin/padding) chuẩn xác giữa HUD và Board.
- **Thành viên 3:**
  - [ ]  Kiểm thử chuyên sâu thuật toán (Stress test): Kiểm tra việc đi xuyên qua vùng đệm 4 cạnh ngoài bàn cờ, kiểm tra các nước đi góc chữ U phức tạp.
  - [ ]  Tối ưu hiệu năng thuật toán tìm đường để không gây giật lag khi kiểm tra toàn bộ bảng cờ.
- **Thành viên 4 (Lead):**
  - [ ]  Rà soát rò rỉ bộ nhớ (Memory Leak) từ việc phát lặp âm thanh hoặc chưa hủy `DispatcherTimer` khi thoát màn chơi.
  - [ ]  Đảm bảo tính toàn vẹn của file Save/Load JSON (không bị crash nếu file hỏng hoặc dữ liệu trống).
  - [ ]  Chạy cấu hình Publish: Đóng gói dự án thành một file `.exe` duy nhất (Single-file Self-contained) để game có thể chạy ngay trên mọi máy tính Windows mà không cần cài đặt thêm môi trường.