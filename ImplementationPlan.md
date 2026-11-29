### Lộ trình triển khai 4 giai đoạn: Deadline December 12, 2026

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
  - [ ]  Điều phối tích hợp, xử lý xung đột Git, merge nhánh `feature` của 3 thành viên vào nhánh tích hợp.
  - [ ]  Viết logic lưu trữ trạng thái ván chơi dạng JSON (phục vụ nút **Continue** ở Main Menu).
- **Thành viên 1 & Thành viên 2 (Kết nối UI với ViewModel):**
  - [ ]  Ráp nối `MenuViewModel` và `GamePlayViewModel` vào View bằng Data Binding.
  - [ ]  Thành viên 1 kết nối các sự kiện chuyển màn: Click *New Game* mở bàn chơi mới; Click *Quit* thoát ứng dụng; Click *Continue* khôi phục file save.
  - [ ]  Thành viên 2 xử lý sự kiện tương tác chuột trên bàn cờ: Click ô 1 (đổi màu viền chọn), Click ô 2 (gửi cặp điểm sang ViewModel).
- **Thành viên 3 & Thành viên 4 (Logic Game Loop & Hiệu ứng tương tác):**
  - [ ]  Khi người chơi chọn 2 ô:
    - Thành viên 3 gọi hàm kiểm tra logic đường nối.
    - Nếu hợp lệ: Trả về danh sách tọa độ uốn khúc ⇒ Thành viên 4 kích hoạt âm thanh Match + vẽ đường nối tia sét lên Canvas ⇒ Sau 250ms xóa 2 ô + kích hoạt hiệu ứng nổ ⇒ Thành viên 3 cập nhật điểm số.
    - Nếu không hợp lệ: Thành viên 4 kích hoạt âm thanh Fail + hiệu ứng lắc nhẹ ô cờ.
  - [ ]  Khởi chạy `DispatcherTimer` quản lý thời gian đếm ngược của HUD; trừ tim khi hết giờ hoặc hết đường đi.
  - [ ]  Xử lý trường hợp bế tắc: Nếu `CheckAvailableMoves()` trả về false $\rightarrow$ Kích hoạt `AutoShuffle()` và hiển thị thông báo "SHUFFLE!".

#### Giai đoạn 4: Tinh chỉnh, Kiểm thử & Đóng gói sản phẩm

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