# SƯỜN BÁO CÁO ĐỒ ÁN POKEMATCH (CHUẨN HÓA THEO YÊU CẦU GIẢNG VIÊN)

> Tài liệu này tổng hợp đầy đủ khung mục lục 7 chương, sửa lại toàn bộ các chi tiết từng lệch với codebase, và bổ sung sẵn các sơ đồ Mermaid minh họa để nhóm đưa trực tiếp vào báo cáo (Word / LaTeX / PDF / Markdown).

---

## CHƯƠNG 1. GIỚI THIỆU, MỤC ĐÍCH & PHÂN TÍCH BÀI TOÁN

### 1.1. Giới thiệu đề tài
- Bối cảnh game Pikachu / Onet (match-2) cổ điển.
- Ý tưởng xây dựng **PokeMatch**: trò chơi ghép cặp Pokemon phong cách **Pixel Art** trên nền tảng Windows Desktop (WPF / .NET 8).

### 1.2. Mục đích & Mục tiêu
- Làm chủ kiến trúc **MVVM**, Data Binding, WPF Animation (`Storyboard`), và quản lý tài nguyên đồ họa/âm thanh.
- Thiết kế và hiện thực các thuật toán cốt lõi: tìm đường nối ≤ 2 góc rẽ có viền ảo, sinh bàn cờ luôn giải được kể cả khi có luật dồn thẻ, tối ưu hạn chế cặp đứng kề nhau.
- Đóng gói sản phẩm thành 1 tệp thực thi `.exe` độc lập (Single-file Self-contained), dễ triển khai trên máy Windows bất kỳ.

### 1.3. Phát biểu bài toán
- **Luật chơi cơ bản:** Chọn 2 thẻ Pokemon giống nhau sao cho tồn tại đường nối đi qua ô trống/viền ảo ngoài bàn cờ với số lần bẻ góc ≤ 2 (`I-path`, `L-path`, `Z/U-path`).
- **Hệ thống 4 độ khó:**

| Chế độ         |  Kích thước lưới  | Số loại Pokemon (`TypeCount`) | Thời gian mỗi màn | Luật màn chơi                                 |
| :------------- | :---------------: | :---------------------------: | :---------------: | :-------------------------------------------- |
| **Easy**       |  `6 x 12` (72 ô)  |             `12`              |  `180s` (3 phút)  | 3 màn (Static → GravityDown → GravityUp)      |
| **Medium**     | `9 x 16` (144 ô)  |             `36`              |  `300s` (5 phút)  | 3 màn                                         |
| **Hard**       | `10 x 16` (160 ô) |             `60`              |  `420s` (7 phút)  | 3 màn                                         |
| **Asian Mode** | `10 x 20` (200 ô) |             `80`              | `600s` (10 phút)  | **Vô tận (`IsInfinite = true`, `LEVEL n/∞`)** |
- **Tính năng hỗ trợ:** Gợi ý (`Hint`, 3 lượt), Xáo bài thủ công (`Shuffle`, 3 lượt), Tự động xáo khi bế tắc (`AutoShuffle`), Nút kiểm thử (`Auto Clear`, bật/tắt bằng phím `D`), Lưu/Tiếp tục ván chơi (`Continue`), Cài đặt âm thanh/độ sáng/toàn màn hình (`Settings`).

### 1.4. Yêu cầu chức năng & Phi chức năng
- **Chức năng:** Chọn độ khó, chơi theo level, tính điểm (+10/cặp + thưởng giây dư), đếm ngược, Hint/Shuffle, Pause/Resume/Restart, Save/Load JSON, phát BGM/SFX & tùy chỉnh Settings.
- **Phi chức năng:**
  - Giao diện giữ tỉ lệ **16:9** (`WM_SIZING` + `Viewbox`), ô Pokemon luôn vuông **1:1**
  - Hình ảnh pixel sắc nét (`BitmapScalingMode="NearestNeighbor"`).
  - Tốc độ quét nước đi & sinh bàn mượt trên bàn lớn (`10x20`).
  - Không crash khi file JSON save/settings hỏng hoặc rỗng; phòng chống race condition và rò rỉ bộ nhớ (memory leak).

### 1.5. Công cụ, công nghệ & Tổ chức nhóm
- **Công nghệ:** .NET 8 (`net8.0-windows`), WPF, `CommunityToolkit.Mvvm` 8.4.2, `NAudio` 2.2.1, `xUnit` 2.9.2, Git/GitHub.
- **Quy trình nhóm:** 4 thành viên, chia 5 giai đoạn (`ImplementationPlan.md`), làm việc theo mô hình `feature/*` → Pull Request → Review → `develop` → `main`.

---

## CHƯƠNG 2. KIẾN TRÚC TỔNG THỂ HỆ THỐNG

### 2.1. Sơ đồ kiến trúc 3 lớp kết hợp MVVM

```mermaid
flowchart TD
    subgraph Presentation["Tầng Giao diện (Presentation - Views)"]
        MW["MainWindow (16:9 + Fullscreen)"]
        APP["App.xaml (Styles + DataTemplates)"]
        MMV["MainMenuView"]
        DMV["DifficultyMenuView"]
        GPV["GamePlayView"]
        PMV["PauseMenuView"]
        SMV["SettingsMenuView"]
        TIC["TileItemControl"]
        COC["ConnectorOverlayCanvas"]
    end

    subgraph Application["Tầng Điều phối (Application - ViewModels)"]
        MVM["MainViewModel"]
        MenuVM["MenuViewModel"]
        DiffVM["DifficultyMenuViewModel"]
        GPVM["GamePlayViewModel"]
        PauseVM["PauseMenuViewModel"]
        SetVM["SettingsMenuViewModel"]
        TileVM["TileViewModel (SpriteCache)"]
    end

    subgraph Domain["Tầng Nghiệp vụ & Dữ liệu (Models / Core / Services)"]
        Models["Models (BoardModel, TileModel, GameSaveData, SettingsData, GamePlayOptions, LevelRule)"]
        Core["Core (PathFinder, BoardGenerator, GravityEngine)"]
        Services["Services (AudioService, GameSaveService, SettingsService, GameClock)"]
    end

    subgraph External["Tài nguyên ngoài (External)"]
        FS["File System (%LocalAppData%/PokeMatch)"]
        Audio["Audio Devices (MediaPlayer + NAudio)"]
        Assets["Assets (386 Sprites, 5 Fonts, 5 BGM, 8 SFX)"]
    end

    Presentation --> Application
    Application --> Domain
    Services --> FS
    Services --> Audio
    TileVM --> Assets
    MMV --> Assets
```

### 2.2. Cấu trúc Solution & Thư mục

```text
PokeMatch/
├── PokeMatch.sln
├── ImplementationPlan.md
├── docs/
│   ├── Huong_dan_Thanh_vien_4.md
│   └── ReportOutline.md
├── PokeMatch.WPF/
│   ├── App.xaml / App.xaml.cs          # Styles pixel, Fonts, DataTemplates
│   ├── MainWindow.xaml / .xaml.cs      # Viewbox 16:9, WM_SIZING, Fullscreen, Brightness overlay
│   ├── Models/                         # TileModel, BoardModel, GameSaveData, GameDifficulty,
│   │                                   # GamePlayOptions (+ SpriteCatalog), LevelRule, SettingsData
│   ├── Core/                           # PathFinder, BoardGenerator, GravityEngine
│   ├── Services/                       # AudioService, GameSaveService, SettingsService, GameClock
│   ├── ViewModels/                     # Main, Menu, DifficultyMenu, GamePlay, PauseMenu, SettingsMenu, Tile
│   ├── Views/                          # MainMenu, DifficultyMenu, GamePlay, PauseMenu, SettingsMenu
│   ├── Views/controls/                 # TileItemControl, ConnectorOverlayCanvas
│   ├── Converters/                     # PercentageConverter (giới hạn bàn cờ 80%)
│   └── Assets/                         # Sprites (386 PNG), Fonts (5 TTF), Audio (5 BGM + 8 SFX)
└── PokeMatch.Tests/                    # 11 file unit test & stress test (222 tests PASS)
```

### 2.3. Chi tiết trách nhiệm từng module chính
- **Models:** `TileModel`, `BoardModel`, `GameSaveData`, `GameDifficulty`, `GamePlayOptions` (kèm `SpriteCatalog` 1..386), `LevelRule`, `SettingsData`.
- **Core:** `PathFinder` (tìm đường ≤ 2 góc), `BoardGenerator` (reverse simulation + `ReduceAdjacentMatches`), `GravityEngine` (dồn thẻ theo level).
- **Services:** `AudioService` (`MediaPlayer` BGM + `NAudio` SFX), `GameSaveService` (atomic JSON save/load), `SettingsService` (JSON settings), `GameClock` (`IGameClock`, `IDelayScheduler`).
- **ViewModels:** `MainViewModel`, `MenuViewModel`, `DifficultyMenuViewModel`, `GamePlayViewModel`, `PauseMenuViewModel`, `SettingsMenuViewModel`, `TileViewModel`.
- **Views & Controls:** `MainWindow`, `App.xaml`, `MainMenuView`, `DifficultyMenuView`, `GamePlayView`, `PauseMenuView`, `SettingsMenuView`, `TileItemControl`, `ConnectorOverlayCanvas`, `PercentageConverter` (**dùng để giới hạn khung bàn cờ bằng 80% vùng chứa trong `GamePlayView.xaml`**).

### 2.4. Design Patterns & Nguyên lý kỹ thuật
- **MVVM** (`CommunityToolkit.Mvvm`: `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`, `CanExecute`).
- **Dependency Injection qua interface:** `IGameSaveService`, `IGameClock`, `IDelayScheduler` giúp tách biệt WPF Dispatcher để viết unit test độc lập.
- **Event-driven UI:** ViewModel phát sự kiện (`PairMatched`, `PairRejected`, `PairRemoved`, `TilesShifted`, `HintShown`, `BoardShuffleStarting`, `BoardShuffled`, `LevelCleared`, `GameFinished`), View lắng nghe để chạy hiệu ứng và âm thanh.
- **Immutable Records:** `GridPoint`, `PathResult`, `Move`, `SolutionStep`, `TileMove`, `PairMatchedEventArgs`.
- **Caching & Freezing:** `TileViewModel.SpriteCache` (`BitmapImage.Freeze()`), frozen `SolidColorBrush` và `DropShadowEffect`.
- **Resource Safety:** `IDisposable`, gỡ event `-=`, `HwndSource.RemoveHook`, `Atomic Write`.

---

## CHƯƠNG 3. THIẾT KẾ CƠ SỞ DỮ LIỆU & LƯU TRỮ DỮ LIỆU

### 3.1. Lựa chọn giải pháp lưu trữ
- PokeMatch là game desktop offline single-player → lựa chọn **lưu trữ cục bộ dạng tệp JSON** trong `%LocalAppData%\PokeMatch\` thay vì hệ quản trị CSDL (SQL Server/SQLite) để giảm phụ thuộc, đảm bảo khởi động nhanh và an toàn khi đóng gói single-file `.exe`.

### 3.2. Cấu trúc dữ liệu trong bộ nhớ (In-Memory)

```mermaid
classDiagram
    class BoardModel {
        +int Rows
        +int Columns
        +Array2D~TileModel~ _tiles
        +int RemainingCount
        +bool IsCleared
        +IsInside(row, col) bool
        +IsInsideExtended(row, col) bool
        +IsFree(row, col) bool
        +RemovePair(a, b) bool
        +ToMatrix() Array2D~int~
        +FromMatrix(ids) BoardModel
    }

    class TileModel {
        +int X
        +int Y
        +int Id
        +TileState State
        +bool IsSelected
        +bool IsDeleted
        +Select()
        +Deselect()
        +Delete()
    }

    class TileState {
        <<enumeration>>
        Normal
        Selected
        Deleted
    }

    class GameSaveData {
        +int Version
        +string Difficulty
        +int Rows
        +int Columns
        +int Score
        +int Level
        +int LevelStartScore
        +int RemainingSeconds
        +int Lives
        +int RemainingHints
        +int RemainingShuffles
        +int[][] BoardMatrix
        +DateTime SavedAtUtc
        +FromBoard(...) GameSaveData
        +TryToBoardModel(out board) bool
        +IsResumable(out board) bool
    }

    class SettingsData {
        +double MusicVolume
        +double SoundEffectsVolume
        +double Brightness
        +bool IsFullscreen
    }

    BoardModel "1" *-- "*" TileModel
    TileModel --> TileState
    GameSaveData ..> BoardModel : serializes / restores
```

### 3.3. Lược đồ tệp `savegame.json` (`GameSaveData`)
- Ghi chú đủ các trường JSON:
  - `Version` (int — phiên bản schema, hiện tại = `1`)
  - `Difficulty` (string — `EASY` / `MEDIUM` / `HARD` / `ASIAN MODE`)
  - `Rows`, `Columns` (int — kích thước bàn cờ)
  - `Score` (int), `Level` (int), `LevelStartScore` (int — điểm gốc đầu màn để hoàn khi hết giờ)
  - `RemainingSeconds` (int), `Lives` (int)
  - `RemainingHints` (int), `RemainingShuffles` (int)
  - `BoardMatrix` (`int[][]` — jagged array tương thích `System.Text.Json`, `0` là ô trống/đã ăn)
  - `SavedAtUtc` (DateTime)

### 3.4. Lược đồ tệp `settings.json` (`SettingsData`)
- `MusicVolume` (`0..100`, mặc định `70`)
- `SoundEffectsVolume` (`0..100`, mặc định `70`)
- `Brightness` (`30..100`, mặc định `100` — quy đổi ra độ mờ lớp phủ đen toàn cửa sổ)
- `IsFullscreen` (`bool`, mặc định `false`)

### 3.5. Cơ chế toàn vẹn & An toàn dữ liệu
- **Atomic Write (`GameSaveService.Save`):** Ghi dữ liệu ra tệp tạm `.tmp` rồi gọi `File.Move(..., overwrite: true)` để không hỏng tệp chính khi tắt đột ngột.
- **Validation khi Load:** Kiểm tra tồn tại, kích thước ≤ 5 MB, JSON hợp lệ, đúng `Version`, kích thước ma trận khớp `Rows x Columns`, không có `Id` âm, **mọi loại Pokemon còn lại luôn chẵn cặp**, và còn thời gian/lượt chơi (`IsResumable`).
- **Thời điểm Save / Delete:** Tự động `SaveProgress()` sau mỗi lượt ăn hợp lệ, dùng `Hint`, hoàn tất `Shuffle`, qua màn, hết giờ, bấm `Pause`, hoặc quay về `Main Menu`. Tự động `DeleteSave()` khi Thắng, Thua, `Restart` hoặc bắt đầu `New Game`.
- **Fallback `SettingsService`:** Nếu tệp `settings.json` thiếu, rỗng hoặc sai cú pháp, trả về `new SettingsData()` mặc định (không gây crash).

---

## CHƯƠNG 4. SƠ ĐỒ MÀN HÌNH & THIẾT KẾ GIAO DIỆN

### 4.1. Sơ đồ chuyển màn hình (Screen Flow / State Diagram)

```mermaid
stateDiagram-v2
    [*] --> MainMenu
    MainMenu --> DifficultyMenu : "New Game (Overlay)"
    DifficultyMenu --> MainMenu : "Back / ESC"
    DifficultyMenu --> GamePlay : "Chọn độ khó"
    MainMenu --> GamePlay : "Continue (HasValidSave = true)"
    MainMenu --> SettingsMenu : "Settings (Overlay)"
    SettingsMenu --> MainMenu : "Back / ESC"

    GamePlay --> PauseMenu : "Pause / ESC (Overlay)"
    PauseMenu --> GamePlay : "Resume / ESC"
    PauseMenu --> GamePlay : "Restart"
    PauseMenu --> SettingsMenu : "Settings (Overlay)"
    SettingsMenu --> PauseMenu : "Back / ESC"
    PauseMenu --> MainMenu : "Main Menu (Auto Save)"

    GamePlay --> GameEnd : "YOU WIN / GAME OVER"
    GameEnd --> PauseMenu : "Pause / ESC"
    MainMenu --> [*] : "Quit"
```

### 4.2. Đặc tả chi tiết từng màn hình (chèn ảnh chụp thực tế khi viết báo cáo)
- `MainMenuView`: Tiêu đề pixel, 2 sprite trang trí, nền polygon pixel, 4 nút `NEW GAME`, `CONTINUE` (tự khóa nếu không có save hợp lệ), `SETTINGS`, `QUIT`.
- `DifficultyMenuView`: Popup chọn 4 chế độ (`EASY`, `MEDIUM`, `HARD`, `ASIAN MODE`) + `BACK`.
- `GamePlayView`:
  - **Top HUD:** Độ khó, `LEVEL n/3` hoặc `LEVEL n/∞`, Điểm, Đồng hồ `mm:ss`, nút `PAUSE`. *(Lưu ý minh bạch trong báo cáo: Ở Giai đoạn 4, 3 biểu tượng trái tim sinh mệnh đã được gỡ khỏi HUD để giao diện tối giản hơn, trong khi logic `Lives` ở `GamePlayViewModel` vẫn được giữ để xử lý trừ tim và chơi lại màn khi hết giờ).*
  - **Vùng bàn cờ:** `ItemsControl` + `UniformGrid` bọc trong `<Viewbox Stretch="Uniform">` giới hạn 80% kích thước `BoardContainer`, phủ `ConnectorOverlayCanvas` và `StatusBanner`.
  - **Bottom Actions:** `HINT(n)`, `SHUFFLE(n)` (tự vô hiệu khi về `0` bằng cả `DataTrigger` lẫn `CanExecute`), và `AUTO CLEAR` (mặc định ẩn, bật/tắt bằng phím `D`).
- `PauseMenuView`: Overlay gồm `RESUME`, `RESTART`, `SETTINGS`, `MAIN MENU`.
- `SettingsMenuView`: Overlay gồm `MUSIC VOLUME`, `SOUND EFFECTS VOLUME`, `BRIGHTNESS`, switch `FULLSCREEN` (`ON/OFF`), nút `BACK`.

### 4.3. Giải pháp hiển thị đa độ phân giải & Phong cách Pixel Art
- **Khóa tỉ lệ 16:9 ở hai tầng:** Win32 `WM_SIZING` trong `MainWindow.xaml.cs` (giữ tỉ lệ khi kéo viền/góc, giới hạn tối thiểu `640x360`) + `<Viewbox Stretch="Uniform">` bọc khung cố định `1280x720` (tự thêm viền đen letterbox khi bật Fullscreen trên màn không phải 16:9).
- **Render Pixel Art sắc nét:** `BitmapScalingMode="NearestNeighbor"` toàn cục trong `App.xaml`, tích hợp font `Press Start 2P` (tiếng Anh) và `Pixelify Sans` (tiếng Việt).
- **Hiệu ứng trên `TileItemControl`:**
  - Chọn ô (`IsSelected`): nền xanh mint `#C8FAD6`, viền neon `#00E676` dày `3.5px`, scale `1.07x`, nâng `ZIndex = 20`.
  - Chọn sai: lắc ngang (`PlayShakeAnimation`).
  - Triệt tiêu: phóng nhẹ → thu nhỏ + mờ dần (`PlayExplodeAnimationAsync`) + hạt nổ pixel trên `ConnectorOverlayCanvas`.
  - Dồn thẻ (Level 2/3): trượt dọc (`PlayFallAnimation`).
  - Xáo bài: fade-out `0.2s` → xáo data → fade-in `0.2s`.
  - Gợi ý (`Hint`): `Storyboard` nhấp nháy viền vàng `4.5px` + nền vàng bán trong suốt + scale `1.0 ↔ 1.12` trong **`4.0 giây`** (`ZIndex = 50`).

---

## CHƯƠNG 5. SƠ ĐỒ GIẢI THUẬT, LUỒNG DỮ LIỆU & GIẢI PHÁP CÁC TÍNH NĂNG CHÍNH

### 5.1. Giải thuật tìm đường nối (`PathFinder`)

```mermaid
flowchart TD
    Start(["Bắt đầu: FindPath(board, a, b)"]) --> CheckSame{"Khác ô, chưa xóa, cùng Id?"}
    CheckSame -- "Không" --> RetNull(["Trả về null"])
    CheckSame -- "Có" --> TryI{"I-path: IsLineClear(start, end)?"}
    TryI -- "Đúng" --> RetI(["Trả về Path (0 góc)"])
    TryI -- "Sai" --> TryL{"L-path: Thử 2 góc (r1,c2) và (r2,c1)"}
    TryL -- "Hợp lệ" --> RetL(["Trả về Path (1 góc)"])
    TryL -- "Không" --> TryZ["Z/U-path: Duyệt mọi col in [-1..Cols] và row in [-1..Rows] (gồm viền ảo)"]
    TryZ --> PickBest{"Có đường start->c1->c2->end hợp lệ?"}
    PickBest -- "Có" --> RetZ(["Chọn đường ngắn nhất (2 góc)"])
    PickBest -- "Không" --> RetNull
```

### 5.2. Giải thuật sinh bàn cờ luôn giải được (`BoardGenerator`)

```mermaid
flowchart TD
    Start(["Bắt đầu: GenerateBoard(rows, cols, typeIds, rule)"]) --> Init["Tạo bàn nháp đầy ô cùng Id=1 và ma trận tọa độ gốc origin"]
    Init --> Loop{"Còn ô trên bàn nháp?"}
    Loop -- "Có" --> ShuffleLive["Xáo trộn thứ tự ô còn lại"]
    ShuffleLive --> Pair{"Tìm 2 ô nối được theo PathFinder (ưu tiên không kề nhau)?"}
    Pair -- "Bị kẹt" --> Retry["Thử lại từ đầu (tối đa 50 lần)"]
    Retry --> Init
    Pair -- "Tìm thấy" --> Record["Lưu cặp vào PairingStep theo tọa độ origin"]
    Record --> ApplyG["Xóa 2 ô + GravityEngine.Apply(rule) + cập nhật origin"]
    ApplyG --> Loop
    Loop -- "Hết ô" --> Assign["Chia vòng tròn pairIds cho các cặp"]
    Assign --> DSATUR["ReduceAdjacentMatches: Tô màu đồ thị DSATUR (giới hạn 20.000 nút)"]
    DSATUR --> ZeroAdj{"Tìm được nghiệm 0 cặp kề nhau?"}
    ZeroAdj -- "Có" --> Build["Gán Id theo origin -> BoardModel"]
    ZeroAdj -- "Không" --> SA["Fallback: Simulated Annealing với delta-score O(deg)"]
    SA --> Build
    Build --> Done(["Trả về GeneratedBoard (Board + Solution)"])
```

### 5.3. Giải thuật dồn thẻ (`GravityEngine`)
- `LevelRule.Static`: giữ nguyên vị trí, để lại ô trống.
- `LevelRule.GravityDown`: gom các thẻ còn sống theo từng cột từ dưới lên đáy, ghi đè lại từ đáy lên và trả danh sách `TileMove(From, To)`.
- `LevelRule.GravityUp`: tương tự theo chiều ngược lại (lên đỉnh cột).

### 5.4. Luồng dữ liệu chọn 2 ô & Game Loop (`Sequence Diagram`)

```mermaid
sequenceDiagram
    actor User as Người chơi
    participant View as GamePlayView
    participant VM as GamePlayViewModel
    participant PF as PathFinder
    participant GE as GravityEngine
    participant Canvas as ConnectorOverlayCanvas
    participant Audio as AudioService
    participant Save as GameSaveService

    User->>View: Click ô 1 rồi Click ô 2
    View->>VM: SelectTileCommand(tile)
    VM->>PF: FindPath(Board, first, second)
    alt Không nối được
        PF-->>VM: null
        VM-->>View: PairRejected(first, second)
        View->>Audio: PlaySfx("SFX/fail.wav")
        View->>View: PlayShakeAnimation()
    else Nối hợp lệ
        PF-->>VM: PathResult(Points)
        VM->>VM: _isResolving = true (khóa input)
        VM-->>View: PairMatched(first, second, Path)
        View->>Audio: PlaySfx("SFX/match.wav")
        View->>Canvas: DrawLightningPath(points, 250ms)
        Note over VM: Chờ RemoveDelay (250ms)
        VM->>VM: RemovePair + Score += 10
        VM-->>View: PairRemoved(first, second)
        View->>Audio: PlaySfx("SFX/explosion.wav")
        View->>Canvas: SpawnExplosion(center)
        Note over VM: Level 2/3 chờ ExplosionDuration (250ms)
        VM->>GE: Apply(Board, rule)
        GE-->>VM: List<TileMove>
        VM-->>View: TilesShifted(moves)
        View->>View: PlayFallAnimation()
        VM->>PF: CheckAvailableMoves(Board)
        alt Hết ô
            VM->>VM: CompleteLevel()
        else Bế tắc
            VM->>VM: HandleStalemate() / AutoShuffle()
        else Đang chơi
            VM->>Save: SaveProgress() (Atomic JSON)
        end
    end
```

### 5.5. Luồng Âm thanh, Input & Phím tắt
- **Audio (`AudioService`):**
  - **BGM (`MediaPlayer`):** Nhạc riêng cho Menu (`Surf.m4a`) và từng độ khó (`LittlerootTown.m4a`, `VioletCity.m4a`, `DewfordTown.m4a`, `BrainManiac.m4a`); **fade-in 3s** lúc mở game, **fade-out 3s cuối** đồng bộ Pause/Resume, qua màn không tua lại từ đầu (chỉ reset fade), chỉ phát lại khi Restart.
  - **SFX (`NAudio`):** `MixingSampleProvider` + `CachedSound` cho phép phát chồng nhiều hiệu ứng (match, fail, explosion, hint, shuffle, level_clear, win, lose) không trễ và không rò rỉ.
  - **Settings preview:** Chỉnh *Music Volume* đổi trực tiếp âm lượng BGM đang phát; chỉnh *Sound Effects Volume* phát thử `SFX/match.wav` tại sự kiện `MouseLeftButtonUp` (`handledEventsToo: true`).
- **Phím tắt:** `ESC` xử lý theo thứ tự ưu tiên **đóng `Settings` → đóng `DifficultyMenu` → `TogglePause`**; phím `D` bật/tắt nút `Auto Clear` (phục vụ demo/kiểm thử).

### 5.6. Giải pháp phòng chống lỗi kỹ thuật
- **Chống Race Condition:** Cờ `_isResolving`, `_isHintActive` + `_hintGeneration`, `_manualShufflePending` (nếu Pause trong lúc fade-out Shuffle `200ms` thì tạm dừng và hoàn tất khi Resume).
- **Chống Memory Leak:** Mọi `DispatcherTimer`, `MediaPlayer`, `WaveOutEvent`, `Storyboard`, `HwndSource` hook và event handler đều được dừng/gỡ bỏ trong `Dispose()` / `Unloaded` / `OnClosed`.

---

## CHƯƠNG 6. KIỂM THỬ, ĐÓNG GÓI & TRIỂN KHAI

### 6.1. Kiểm thử tự động (`PokeMatch.Tests` — `xUnit`)
- **Kết quả tổng thể (`dotnet test -c Release`):** **`222 / 222` PASS** (`0 Error`, `0 Warning`, thời gian chạy ~`4.4s`).
- **Các nhóm kiểm thử chính:**
  - `PathFinderTests`: kiểm thử I/L/Z/U-path, 4 cạnh viền ảo, chọn đường ngắn nhất, từ chối 3 góc / tự nối chính mình / khác Id.
  - `BoardGeneratorTests`: kiểm thử tính giải được qua mọi kích thước & luật dồn thẻ, `ShuffleRemaining`, `IsValidSolution`.
  - `BoardModelTests` & `TileModelTests`: kiểm thử biên ma trận, `Clone`, `ToMatrix`/`FromMatrix`, chuyển trạng thái ô.
  - `GravityEngineTests`: kiểm thử `Static`, `GravityDown`, `GravityUp`, danh sách `TileMove`.
  - `GamePlayViewModelTests`: kiểm thử game loop, đếm ngược, cộng điểm, `Asian Mode` vô tận (`LEVEL 4/∞`), `TypeCount` theo độ khó (`12/36/60/80`), hủy hint sớm, tạm dừng Shuffle khi Pause.
  - `GameSaveServiceTests` (12 ca JSON hỏng/rỗng/lẻ cặp/sai version), `ContinueAndSettingsTests`, `NavigationAndPauseTests`, `HintShuffleAutoClearTests`.
  - `Phase5VerificationTests`: stress test 4 cạnh viền ảo, góc chữ U phức tạp, đo thời gian toàn bộ 4 độ khó × 3 luật, kiểm tra giải phóng timer sau 20 chu trình tạo/hủy, kiểm tra `SettingsService` khi JSON lỗi.

### 6.2. Đánh giá hiệu năng thực tế (cấu hình Release)

| Kịch bản đo | Kích thước / Phạm vi | Thời gian thực thi |
| :--- | :--- | :---: |
| Sinh + validate + xáo × 3 luật (`Easy`) | `6 x 12` (72 ô, 12 loại) | **`126 ms`** |
| Sinh + validate + xáo × 3 luật (`Medium`) | `9 x 16` (144 ô, 36 loại) | **`102 ms`** |
| Sinh + validate + xáo × 3 luật (`Hard`) | `10 x 16` (160 ô, 60 loại) | **`205 ms`** |
| Sinh + validate + xáo × 3 luật (`Asian Mode`) | `10 x 20` (200 ô, 80 loại) | **`261 ms`** |
| Quét `CheckAvailableMoves` (`Asian Mode` 200 ô) | Trung bình 20 lần quét | **`~4.1 ms / lần`** |
| Kiểm tra 4 cạnh viền ảo | Trên/Dưới/Trái/Phải | **`< 1 ms`** |
| Tạo/hủy `GamePlayViewModel` liên tiếp | 20 chu trình (0 timer sót) | **`31 ms`** |

### 6.3. Đóng gói & Hướng dẫn sử dụng
- **Lệnh Publish (`win-x64`, Single-file Self-contained có nén):**
  ```bash
  dotnet publish PokeMatch.WPF/PokeMatch.WPF.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:IncludeAllContentForSelfExtract=true -p:DebugType=none -p:DebugSymbols=false -o publish
  ```
- **Kết quả đóng gói:** Duy nhất 1 tệp `publish/PokeMatch.WPF.exe` — dung lượng **`87.88 MiB`** (`92,147,808` bytes, giảm gần một nửa từ **`174.6 MiB`** khi chưa bật nén).
- **Thành phần bên trong:** .NET 8 Runtime + WPF + NAudio + `386` sprite (`0.27 MB`) + `5` font (`0.31 MB`) + `5` BGM (`18.81 MB`) + `8` SFX (`0.12 MB`); **0** file test/thư mục dư thừa.

---

## CHƯƠNG 7. TỔNG KẾT & TỰ ĐÁNH GIÁ

### 7.1. Bài toán & Vấn đề đã giải quyết
1. **Đảm bảo bàn cờ luôn giải được** kể cả sau khi dồn thẻ ở Level 2/3 (nhờ reverse simulation trong `BoardGenerator`).
2. **Kiểm soát độ khó thực chất** dựa trên số lượng loại Pokemon (`12 → 80`), kích thước bàn (`6x12 → 10x20`), chế độ vô tận `Asian Mode`, và thuật toán `ReduceAdjacentMatches` (DSATUR + Simulated Annealing delta-score).
3. **Kiến trúc MVVM sạch, dễ mở rộng & kiểm thử** (222/222 unit/stress test PASS, không phụ thuộc UI khi test core logic).
4. **Trải nghiệm hình ảnh & âm thanh mượt mà:** Khóa tỉ lệ `16:9` + ô vuông `1:1`, sprite pixel sắc nét, hiệu ứng Hint/Shuffle/Explode/Fall rõ ràng, BGM fade-in/out & SFX không giật/mất tiếng.
5. **Độ tin cậy & Đóng gói hoàn chỉnh:** Save/Load JSON atomic an toàn trước file lỗi, không rò rỉ timer/event/audio, đóng gói 1 tệp `.exe` chạy ngay trên Windows 64-bit.

### 7.2. Hạn chế còn tồn tại & Tự đánh giá
- Mới triển khai 3 luật dồn thẻ (`Static`, `GravityDown`, `GravityUp`); chưa bổ sung các luật dồn trái/phải/vào giữa/tách biên của bản Pikachu cổ điển.
- Trên HUD `GamePlayView.xaml` đã bỏ hiển thị 3 trái tim ở Giai đoạn 4, trong khi logic `Lives` ở tầng ViewModel vẫn chạy khi hết giờ.
- Chưa có bảng xếp hạng điểm cao (High Score / Leaderboard).
- Dung lượng file `.exe` còn `87.88 MiB` (chủ yếu do nhúng .NET 8 Desktop Runtime ~146 MB chưa nén và ~18.8 MB nhạc nền BGM).

### 7.3. Hướng phát triển tương lai
- Bổ sung các luật dồn thẻ ngang (trái, phải, dồn giữa, tách biên) và nhiều mức độ thử thách hơn.
- Thêm hệ thống High Score / Achievement lưu cục bộ hoặc đồng bộ đám mây.
- Thêm chế độ chơi đối kháng 2 người hoặc lựa chọn bộ sprite/nhạc nền tùy biến.
- Hiển thị lại trạng thái sinh mệnh/thử thách rõ ràng hơn trên HUD cho các chế độ khó.
