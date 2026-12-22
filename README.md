# PokeMatch

Game ghép cặp Pokemon phong cách **Pixel Art** (dựa trên luật chơi Pikachu / Onet cổ điển), được xây dựng trên nền tảng **WPF / .NET 8** theo kiến trúc **MVVM**.

---

## 1. Thông tin đồ án

- **Tên đồ án:** PokeMatch — Game ghép cặp Pokemon (Match-2)
- **Môn học:** IT008 (`[Điền tên môn học / Lớp]`)
- **Giảng viên hướng dẫn:** `[Điền tên giảng viên]`
- **Loại ứng dụng:** Windows Desktop (WPF)
- **Công nghệ & Thư viện:**
  - `.NET 8` (`net8.0-windows`) & **WPF**
  - **CommunityToolkit.Mvvm** `8.4.2` (mô hình MVVM, `ObservableObject`, `RelayCommand`)
  - **NAudio** `2.2.1` (mix & cache hiệu ứng âm thanh SFX độ trễ thấp)
  - **MediaPlayer** (nhạc nền BGM lặp, hỗ trợ fade-in / fade-out)
  - **xUnit** `2.9.2` (`222 / 222` unit test & stress test PASS)
- **Thời gian hoàn thiện:** Tháng 12/2026

### Tính năng nổi bật
- **4 chế độ độ khó** phân biệt theo số loại Pokemon, kích thước bàn cờ và thời gian:
  | Chế độ | Kích thước | Số loại Pokemon | Thời gian / màn | Luật màn chơi |
  | :--- | :---: | :---: | :---: | :--- |
  | **Easy** | `6 x 12` | `12` | `3 phút` (180s) | 3 màn (`Static` → `GravityDown` → `GravityUp`) |
  | **Medium** | `9 x 16` | `36` | `5 phút` (300s) | 3 màn |
  | **Hard** | `10 x 16` | `60` | `7 phút` (420s) | 3 màn |
  | **Asian Mode** | `10 x 20` | `80` | `10 phút` (600s) | **Vô tận (`LEVEL n/∞`)** |
- **Thuật toán tìm đường & sinh bàn cờ:** Hỗ trợ đường nối ≤ 2 góc rẽ (`I`, `L`, `Z`, `U`) qua vùng đệm viền ảo 4 cạnh; bàn cờ sinh bằng mô phỏng ngược đảm bảo luôn giải được kể cả khi có dồn thẻ, kết hợp **DSATUR** và **Simulated Annealing** để hạn chế cặp kề nhau.
- **Hỗ trợ người chơi:** `Hint` (gợi ý phát sáng 4 giây + âm ping), `Shuffle` (hiệu ứng fade-out/in `0.2s`), `AutoShuffle` khi bế tắc, nút `Auto Clear` (ẩn/hiện bằng phím `D` để kiểm thử/demo).
- **Hiệu ứng & Âm thanh:** Tia sét đa giác nối cặp, hạt nổ pixel, lắc ô khi chọn sai, trượt rơi khi dồn thẻ; nhạc nền riêng cho Menu và từng độ khó kèm fade-in 3s đầu và fade-out 3s cuối.
- **Lưu trữ cục bộ an toàn:** `savegame.json` (hỗ trợ nút **Continue**, ghi atomic và kiểm tra toàn vẹn) & `settings.json` (âm lượng BGM/SFX, độ sáng, chế độ Fullscreen).
- **Hiển thị ổn định:** Khóa tỉ lệ **16:9** (`WM_SIZING` + `Viewbox`), ô cờ luôn giữ tỉ lệ vuông **1:1**, render pixel sắc nét (`NearestNeighbor`).

---

## 2. Giới thiệu nhóm

| STT | Vai trò | Họ và tên / MSSV | GitHub | Nhiệm vụ chính |
| :---: | :--- | :--- | :--- | :--- |
| 1 | **Thành viên 1** (Frontend Menu & Audio UI) | `Trần Gia Thịnh - 25521784` | [@thinhtg549](https://github.com/thinhtg549) | `MainMenuView`, `DifficultyMenuView`, `PauseMenuView`, `SettingsMenuView`, Fullscreen, khóa tỉ lệ 16:9, BGM fade-in/out & `settings.json` |
| 2 | **Thành viên 2** (Frontend Gameplay) | `Trần Thiên Bão - 25520165` | [@Miyachigo](https://github.com/Miyachigo) | `GamePlayView`, bố cục HUD & bàn cờ `Viewbox` 80%, nút `Hint`/`Shuffle`/`Auto Clear`, bo góc & căn chỉnh UI |
| 3 | **Thành viên 3** (Core Algorithms & Game Loop) | `Lê Ngọc Gia Bảo - 25520134` | [@bahaavaagra](https://github.com/bahaavaagra) | `PathFinder`, `BoardGenerator` (DSATUR + SA), `GravityEngine`, `GamePlayViewModel`, độ khó/`Asian Mode`, unit tests |
| 4 | **Thành viên 4** (Tech Lead — Effects, Save/Load & Integration) | `Lê Duy Đạt - 25520268` | [@didatium](https://github.com/didatium) | Kiến trúc & review PR, `AudioService`, `ConnectorOverlayCanvas`, hiệu ứng nổ/lắc/rơi/gợi ý/chọn ô, `GameSaveService` (JSON), kiểm thử GĐ5 & đóng gói `.exe` |

---

## 3. Link GitHub

- **Repository:** https://github.com/didatium/PokeMatch
- **Nhánh phát triển chính:** `develop`
- **Nhánh phát hành:** `main`
- **Clone dự án:**
  ```bash
  git clone https://github.com/didatium/PokeMatch.git
  cd PokeMatch
  git checkout develop
  git pull origin develop
  ```

---

## 4. Hướng dẫn cài đặt & chạy ứng dụng

### Yêu cầu hệ thống
- **Chạy file `.exe` đóng gói sẵn:** Windows 10/11 (64-bit) — **không cần cài .NET Runtime**.
- **Chạy / build từ mã nguồn:** Windows 10/11 (64-bit) và **.NET 8 SDK** (khuyến nghị Visual Studio 2022 hoặc `dotnet` CLI).

### Cách 1: Chạy trực tiếp bản đóng gói (khuyên dùng)
1. Tải tệp `PokeMatch.WPF.exe` (bản **Single-file Self-contained `win-x64`**, dung lượng `~87.88 MiB`) từ thư mục `publish/` hoặc mục **Releases** trên GitHub.
2. Nhấp đúp `PokeMatch.WPF.exe` để mở và chơi ngay (không cần thư mục `Assets` hay `.dll` đi kèm).

### Cách 2: Cài đặt & chạy từ mã nguồn
```bash
git clone https://github.com/didatium/PokeMatch.git
cd PokeMatch
dotnet restore
dotnet build PokeMatch.sln -c Release
dotnet run --project PokeMatch.WPF/PokeMatch.WPF.csproj
```

### Chạy kiểm thử tự động (`222 / 222` tests)
```bash
dotnet test -c Release
```

### Tự đóng gói file `.exe` duy nhất (Single-file Self-contained có nén)
```bash
dotnet publish PokeMatch.WPF/PokeMatch.WPF.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true -p:DebugType=none -p:DebugSymbols=false -o publish
```

### Phím tắt & Dữ liệu người dùng
- **`ESC`:** Đóng popup theo thứ tự ưu tiên `Settings` → `DifficultyMenu` → bật/tắt `Pause`.
- **`D`:** Ẩn/hiện nút **`AUTO CLEAR`** trong màn chơi (phục vụ kiểm thử/demo).
- **Vị trí lưu dữ liệu cục bộ:**
  - Tiến trình ván chơi: `%LocalAppData%\PokeMatch\savegame.json`
  - Cấu hình người dùng: `%LocalAppData%\PokeMatch\settings.json`

---

## 5. Cấu trúc thư mục dự án

```text
PokeMatch/
├── PokeMatch.sln
├── ImplementationPlan.md             # Kế hoạch 5 giai đoạn & phân công công việc
├── docs/
│   ├── Huong_dan_Thanh_vien_4.md     # Tài liệu tích hợp hiệu ứng & âm thanh
│   └── ReportOutline.md              # Sườn báo cáo đồ án + sơ đồ Mermaid
├── PokeMatch.WPF/
│   ├── App.xaml / App.xaml.cs        # Global pixel styles, Fonts, DataTemplates
│   ├── MainWindow.xaml / .xaml.cs    # Viewbox 16:9, WM_SIZING, Fullscreen, Brightness
│   ├── Assets/
│   │   ├── Fonts/                    # Press Start 2P, Pixelify Sans (5 TTF)
│   │   ├── Sprites/                  # 386 sprite Pokemon (PNG)
│   │   └── Audio/
│   │       ├── BGM/                  # 5 bài nhạc nền (.m4a)
│   │       └── SFX/                  # 8 hiệu ứng âm thanh (.wav)
│   ├── Models/                       # TileModel, BoardModel, GameSaveData, SettingsData,
│   │                                 # GameDifficulty, GamePlayOptions (+ SpriteCatalog), LevelRule
│   ├── Core/                         # PathFinder, BoardGenerator, GravityEngine
│   ├── Services/                     # AudioService, GameSaveService, SettingsService, GameClock
│   ├── ViewModels/                   # Main, Menu, DifficultyMenu, GamePlay,
│   │                                 # PauseMenu, SettingsMenu, TileViewModel
│   ├── Views/                        # MainMenu, DifficultyMenu, GamePlay, PauseMenu, SettingsMenu
│   │   └── controls/                 # TileItemControl, ConnectorOverlayCanvas
│   └── Converters/                   # PercentageConverter (giới hạn bàn cờ 80%)
└── PokeMatch.Tests/                  # 11 bộ unit test & stress test (xUnit)
```

---

## 6. Quy trình làm việc Git (Team Workflow)

- **Thành viên 1:** Làm việc trên nhánh `feature/ui-menu` (`MainMenuView`, `DifficultyMenuView`, `SettingsMenuView`, `PauseMenuView`, `MainWindow`, `AudioService`).
- **Thành viên 2:** Làm việc trên nhánh `feature/ui-gameplay` (`GamePlayView.xaml` và `TileItemControl`).
- **Thành viên 3:** Làm việc trên nhánh `feature/core-algorithm` (`Core/`, `Models/`, game loop trong `GamePlayViewModel`).
- **Thành viên 4 (Lead):** Review & merge PR, phụ trách hiệu ứng, `GameSaveService`, kiểm thử tổng thể và đóng gói phát hành.
- **Quy định Pull Request:** Tuyệt đối không push trực tiếp lên `main` hoặc `develop`; tạo nhánh `feature/*` / `fix/*`, đẩy code và mở PR trỏ vào `develop` để review trước khi merge.
