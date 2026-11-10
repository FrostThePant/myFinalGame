# Cat Tide — Kiến trúc kỹ thuật

> Tài liệu mô tả kiến trúc mã nguồn **như hiện tại** của dự án Unity `myFinalGame` (tên game: *Cat Tide*), các rủi ro kỹ thuật đã biết và hướng cải tiến.
> Phạm vi: toàn bộ script trong `Assets/Game/Script/`, 2 scene trong `Assets/Game/Scenes/`, dữ liệu ScriptableObject trong `Assets/Game/`.
> Cập nhật: 11/2026. Tài liệu thiết kế game đi kèm: [GAME_DESIGN.md](GAME_DESIGN.md).

---

## 1. Tổng quan nhanh

| Hạng mục | Giá trị |
|---|---|
| Engine | Unity **6000.3.20f1** (phiên bản được commit trong `ProjectSettings/ProjectVersion.txt`) |
| Render pipeline | URP 17.3.0 — 2D Renderer, `Global Light 2D` + `Light2D` cho hiệu ứng highlight |
| Input | Input System 1.19.0 (`InputSystem_Actions.inputactions` + class sinh tự động) và đọc trực tiếp `Keyboard.current` |
| UI | uGUI 2.0 + TextMeshPro (font `LiberationSans SDF`, có hỗ trợ tiếng Việt) |
| Vật lý | Physics2D, chỉ dùng **trigger** (không có va chạm vật lý thật) |
| Lưu trữ | `PlayerPrefs` (không có file save riêng) |
| Độ phân giải thiết kế | 1920×1080 ngang (Canvas Scaler *Scale With Screen Size*) |
| Nền tảng mục tiêu | PC (Steam) theo GDD |
| Package bên thứ ba | `com.coplaydev.unity-mcp` (công cụ Editor, chưa commit; không dùng trong runtime) |

Game có **2 scene** trong Build Settings:

1. `ShopScene` — quán cà phê (hub): đi lại, xem thoại mở đầu, mở Shop ở quầy thu ngân, mở bảng chọn màn ở cửa.
2. `GameScene` — màn chơi: người chơi đứng cố định, mèo lao tới theo 5 hướng, xoay găng để bắt.

---

## 2. Cấu trúc thư mục

```
Assets/
├── Game/
│   ├── Scenes/            ShopScene.unity, GameScene.unity
│   ├── Script/            Code gameplay (21 file, ~6.400 dòng + 1 wrapper Input sinh tự động; chưa có namespace/asmdef)
│   ├── Prefabs/
│   │   ├── Cats/          CatPrefab (1 prefab dùng chung cho mọi loại mèo)
│   │   ├── Player/        Player
│   │   └── Objects/       Board, Desk, Door, ReceiptTable, Table, Window
│   ├── art for my game/   Sprite, nền, UI (tên file dạng UUID, chưa phân loại)
│   ├── OrangeCatData.asset, RubberCatData.asset   (CatData)
│   └── LeatherGlove.asset                          (GloveData)
├── IDK/                   CatBase, OrangeCat, Weapon, Glove1 — code cũ, KHÔNG được dùng
├── InputSystem_Actions.inputactions   (wrapper sinh vào Assets/Game/Script/)
└── Settings/ ...          URP assets
```

---

## 3. Luồng scene và vòng đời một lượt chơi

```mermaid
flowchart LR
    A[Khởi động<br/>ShopScene] --> B{Đã xem thoại<br/>mở đầu?}
    B -- Chưa --> C[Dialog: 8 câu thoại<br/>camera lia tới Quầy / Cửa]
    B -- Rồi --> D[Tự do đi lại A/D]
    C --> D
    D -- Đứng ở quầy + E --> E[ShopCanvas<br/>mua Cà phê / nâng Mũ / nâng Găng]
    E -- Back / ESC --> D
    D -- Đứng ở cửa + E --> F[LevelSelectPanel<br/>DAY 1-3]
    F -- ESC --> D
    F -- Chọn màn đủ điều kiện --> G[GameScene]
    G --> H{Kết quả}
    H -- Thắng --> I[EndGamePopup: sao + 100% lông]
    H -- Thua --> J[EndGamePopup: 25% lông]
    I -- Về Shop --> A
    J -- Về Shop --> A
    I -- Chơi tiếp / Chơi lại --> G
    J -- Chơi lại --> G
```

Chuyển scene dùng `SceneManager.LoadScene(...)` trực tiếp (không có loading screen, không có additive scene). Dữ liệu truyền giữa 2 scene **chỉ qua PlayerPrefs** (`SelectedLevelIndex`, ví tiền, cấp nâng cấp).

---

## 4. Sơ đồ module

```mermaid
flowchart TB
    subgraph Meta["Meta / Persistence (static)"]
        CM[CurrencyManager<br/>static, ví Lông]
        SUD[ShopUpgradeData<br/>static, giá & cấp]
        PP[(PlayerPrefs)]
        CM --> PP
        SUD --> PP
    end

    subgraph Shop["ShopScene"]
        PC[PlayerControl]
        DLG[Dialog]
        RT[ReceiptTableTrigger] --> SUI[ShopUIManager]
        SD[ShopDoor] --> LSM[LevelSelectManager]
        DLG -.khóa/mở.-> PC
        SUI -.khóa/mở.-> PC
        LSM -.khóa/mở.-> PC
    end

    subgraph Game["GameScene"]
        GM[GameManager<br/>singleton]
        GR[GrassManager]
        ST[StaminaManager]
        SP[CatSpawner]
        CC[CatController x N]
        HB[CatHeadHitbox]
        GC[GloveController<br/>singleton]
        HM[HitboxManager<br/>singleton, ExecuteAlways]
        LH[LaneHitbox x5]
        EGP[EndGamePopup]
        CB[CoffeeBoosterUI]

        SP -- Instantiate + ApplyData --> CC
        SP -- SetTotalCats --> GM
        CC --> HB
        GC -- HandleLaneInput --> HM --> LH
        LH -- OnEnter/Exit/HitSuccess/MultiTapHit --> CC
        GC -- TryInteractWithGlove / OnDirectionHold --> CC
        CC -- RegisterCatCaptured / Escaped --> GM
        CC -- DeductGrass --> GR
        GR -- OnGameOver --> GM
        GC -- TryConsume / Refund --> ST
        CB -- RestoreStamina --> ST
        GM -- ShowVictory/ShowDefeat --> EGP
    end

    SUI --> CM
    SUI --> SUD
    GM --> CM
    GR -- đọc GrassHatLevel --> PP
    ST -- đọc GloveLevel --> PP
    LSM -- SelectedLevelIndex --> PP
    EGP -- Stars / Unlocked --> PP
```

### 4.1 Danh sách script

| Nhóm | Script | Vai trò | Ghi chú kỹ thuật |
|---|---|---|---|
| **Core trận đấu** | `GameManager` | Singleton; đếm mèo còn lại, cộng Lông, phán Thắng/Thua, mở `EndGamePopup`, tự sinh HUD nếu thiếu | Tự tạo `HUD_Canvas`, 4 Text, `CoffeeBooster` khi không tìm thấy |
| | `GrassManager` | "Máu" của người chơi = Cỏ mèo. `maxGrass = 3 + (GrassHatLevel − 1)` | Event `OnGrassChanged`, `OnGrassLost`, `OnGameOver` |
| | `StaminaManager` | Thể lực: `max = 100 + 10 × (GloveLevel − 1)`, hồi 15/s khi không giữ phím | Có watchdog tự nhả trạng thái giữ sau 0.08s |
| **Mèo** | `CatSpawner` | Mỗi `spawnInterval` (4s) bốc ngẫu nhiên 1 loại mèo còn quota, chọn 1 trong 5 điểm spawn | Cấu hình mèo nằm trực tiếp trong Inspector của scene |
| | `CatController` | State machine của 1 con mèo, xử lý 3 kiểu tương tác | Xem §5 |
| | `CatHeadHitbox` | Hitbox riêng cho đầu mèo kiểu Hold (mèo dài) | Chỉ tạo khi `InteractionType == Hold` |
| | `CatData` (SO) | Chỉ số loài mèo | `GrassRequire`, `GrowsWhileDashing`, `MaxGrowthScale` **chưa được dùng** |
| **Găng & Hitbox** | `GloveController` | Đọc phím A/Q/W/E/D, xoay găng, input buffer 0.15s, giữ phím cho mèo Hold, stun 0.5s khi bị phá thủ | Singleton, `Tip` là collider đầu găng |
| | `HitboxManager` | Tạo/đặt 5 `LaneHitbox` theo preset góc quạt, đồng bộ điểm spawn và góc găng | `[ExecuteAlways]` — chạy cả trong Editor |
| | `LaneHitbox` | Ô "đánh đúng nhịp" trên mỗi làn; giữ danh sách mèo đang trong ô | Đổi màu phản hồi (normal/active/hit) |
| | `GloveData` (SO) | CA, chi phí thể lực | Chỉ có 1 asset: `LeatherGlove` |
| **UI trận** | `EndGamePopup` | Popup thắng/thua, tính sao, lưu sao & màn đã mở | Tự dựng UI nếu thiếu |
| | `CoffeeBoosterUI` | Nút cà phê (SPACE): +20 thể lực, hồi chiêu 2s, trừ 1 cốc | Phím debug F6/C cộng 3 cốc |
| **Hub (ShopScene)** | `PlayerControl` | Đi ngang A/D (Input Actions `Player.Move`) | `SetCanMove` cho các UI khóa di chuyển |
| | `Dialog` (file `Dialogue.cs`) | Thoại mở đầu, lia camera + vòng sáng tới Quầy/Cửa | Cờ `HasSeenIntroDialog`; có nút "Reset Thoại" (debug) |
| | `ReceiptTableTrigger` | Lại gần quầy + E → mở Shop | Trigger + fallback theo khoảng cách 5m |
| | `ShopDoor` | Lại gần cửa + E → mở chọn màn | |
| | `ShopUIManager` + `ShopUpgradeData` | Mua cà phê (50), nâng Mũ / Găng (100→200→350→500, tối đa Lv.5), popup "SALE" | Phím debug F5 (+500 Lông), F7 (reset nâng cấp) |
| | `LevelSelectManager` | Carousel 3 thẻ DAY, kiểm tra điều kiện mở khóa, hiện sao | Day N cần Mũ Lv.N **và** Găng Lv.N |
| **Tiền tệ** | `CurrencyManager` | Static, cache + PlayerPrefs `TotalFurBalls`, event `OnFurChanged` | Nguồn dữ liệu duy nhất cho Lông |
| **Khác** | `LevelData` (SO) | Định nghĩa màn (số, tên, tổng mèo, nhịp spawn) | **Chưa có asset nào**; `LevelSelectManager` tự tạo dữ liệu tạm |
| | `InputSystem_Actions` | Wrapper sinh tự động | Không sửa tay |
| | `Assets/IDK/*` | `CatBase`, `OrangeCat`, `Weapon`, `Glove1` | Code nháp cũ, không tham chiếu — nên xoá |

---

## 5. Cơ chế cốt lõi: mèo, ô hitbox và găng

### 5.1 Bố cục không gian (GameScene)

```
                 W (0°)
        Q (35°)   │    E (-35°)
   A (70°) ╲      │      ╱ D (-70°)
            ╲  [Hitbox] ╱          ← LaneHitbox: cách Player 8.5u, kích thước 2.5 × 2.0u
             ╲    │    ╱
              ╲ [Tip] ╱             ← đầu găng, cách Player ≈ 5.4u, collider 1.5 × 0.6u
                Player              ← trigger 1.32 × 2.62u
   Điểm spawn: cách Player 20u trên cùng 5 tia
```

- Preset góc mặc định `NeatFan_140` (±70°, ±35°, 0°). Có thêm `WideFan_160`, `FlatSemiCircle_180` (khớp GDD: ±90°, ±45°) và `Custom`.
- `HitboxManager` đồng bộ cùng lúc 3 thứ theo bộ góc: vị trí 5 ô hitbox, 5 điểm spawn trong `SpawnerGroup`, và góc xoay của găng.
- Găng xoay từ hướng này sang hướng kế bên trong 0.05s (`rotateSpeed = 45 / stepTransitionTime` = 900°/s).

### 5.2 Ba kiểu tương tác

| Kiểu | Điều kiện bắt | Luồng code |
|---|---|---|
| **Instant** | Bấm đúng phím khi mèo ở trong ô hitbox (*timing hit*), **hoặc** găng đang che đúng làn (*guard stance*, sai lệch ≤ 20°) khi mèo chạm `Tip` | `GloveController.OnTriggerEnter2D` → `TryInteractWithGlove` → `Capture` nếu `CA ≥ CR` |
| **MultiTap** | Mỗi lần bấm đúng phím khi mèo ở trong ô → trừ 1 tap, mèo bị đẩy lùi `pushBackDis` trong 0.28s rồi lao lại nhanh hơn 50%. Hết tap → bắt | `LaneHitbox.ProcessHitInput` / buffer → `CatController.OnMultiTapHit` → `SmoothPushbackRoutine` |
| **Hold** | Giữ phím đúng hướng khi đầu mèo chạm găng, duy trì `HoldDuration` giây (thân mèo co dần, tiêu thể lực/giây) | `CatHeadHitbox` / `GloveController.UpdateHoldState` → `OnDirectionHold` mỗi frame |

Nếu `CA < CR` → mèo chuyển `Breached`, găng bị choáng 0.5s, mèo lao thẳng vào người chơi.

### 5.3 State machine của `CatController`

```mermaid
stateDiagram-v2
    [*] --> Moving : Instantiate + ApplyData + SetMoveDirection
    Moving --> Moving : vào/ra ô hitbox (cờ isInHitbox, isHitboxHitSuccess)
    Moving --> Moving : SetMissed() khi đi qua ô mà không bấm<br/>(mèo đỏ mờ, không bắt được nữa)
    Moving --> Interacting : MultiTap trúng (đẩy lùi) / Hold bắt đầu giữ
    Interacting --> Moving : hết đẩy lùi (lao lại, x1.5 tốc độ) / nhả phím Hold
    Moving --> Captured : Instant thành công / hết tap / giữ đủ thời gian
    Interacting --> Captured
    Moving --> Breached : CA < CR
    Moving --> Escaped : chạm Player (trừ 1 Cỏ)
    Breached --> Escaped : chạm Player
    Captured --> [*] : co nhỏ 0.15s rồi Destroy (đã tắt collider)
    Escaped --> [*] : Destroy
```

Kiểm tra an toàn trong `FixedUpdate`: nếu mèo đã vào sâu hơn 6.8u mà chưa được bấm trúng thì bị đánh dấu *Missed*.

### 5.4 Thể lực

| Hành động | Chi phí (găng Da) |
|---|---|
| Mỗi lần bấm đổi hướng | 15 |
| Giữ phím (mèo Hold) | 5 / giây |
| Hồi tự nhiên | +15 / giây (dừng khi đang giữ phím) |
| Bắt đúng nhịp (timing hit) | Hoàn lại `staminaSpentOnCurrentCat` |
| Cà phê | +20, hồi chiêu 2s |

---

## 6. Dữ liệu

### 6.1 ScriptableObject hiện có

| Asset | Loại | CR | Thưởng | Tốc độ | Size | Tap | Đẩy lùi | Giữ | Ghi chú |
|---|---|---|---|---|---|---|---|---|---|
| `OrangeCatData` (Mèo Cam) | MultiTap | 3 | 3 Lông | 15 | 2 | 2 | 5.5u | – | `growWhileDashing = true` nhưng chưa có code |
| `RubberCatData` (Mèo Cao Su) | Hold | 4 | 4 Lông | 12 | 1 (thân ×3) | – | – | 0.25s | |
| `LeatherGlove` (Găng Da) | Găng | CA 4 | – | – | – | – | – | – | 15 TL/lần bấm, 5 TL/giây giữ |

Cấu hình màn hiện tại (`CatSpawner` trong `GameScene`): **6 Mèo Cam + 4 Mèo Cao Su**, 4s/con, dùng chung cho cả DAY 1, 2, 3.

### 6.2 Khóa PlayerPrefs (save game)

| Khóa | Kiểu | Mặc định | Ghi bởi | Đọc bởi |
|---|---|---|---|---|
| `TotalFurBalls` | int | 0 | `CurrencyManager` | Shop, GameManager |
| `GrassHatLevel` | int | 1 | `ShopUIManager` | `GrassManager`, `LevelSelectManager` |
| `GloveLevel` | int | 1 | `ShopUIManager` | `StaminaManager`, `LevelSelectManager` |
| `OwnedCoffeeCount` | int | 2 | Shop, `CoffeeBoosterUI` | `CoffeeBoosterUI` |
| `HasSeenIntroDialog` | int (0/1) | 0 | `Dialog` | `Dialog` |
| `SelectedLevelIndex` | int | 0 | `LevelSelectManager`, `EndGamePopup` | `LevelSelectManager`, `EndGamePopup` |
| `UnlockedLevelIndex` | int | 0 | `EndGamePopup` | (chưa ai đọc) |
| `Level_{n}_Stars` | int 0–3 | 0 | `EndGamePopup` | `LevelSelectManager` |

Hai hằng số `ShopUpgradeData.PREFS_*` và `CoffeeBoosterUI.COFFEE_PREFS_KEY` trùng giá trị nhưng khai báo ở 2 nơi; `GrassManager`/`StaminaManager`/`LevelSelectManager` dùng chuỗi cứng `"GrassHatLevel"`, `"GloveLevel"`.

---

## 7. Giao tiếp giữa các hệ thống

| Cơ chế | Dùng ở đâu |
|---|---|
| **Singleton** `Instance` | `GameManager`, `GloveController`, `HitboxManager` |
| **Static class + event** | `CurrencyManager.OnFurChanged`, `CoffeeBoosterUI.OnCoffeeCountChanged` |
| **C# event** | `GrassManager.OnGameOver/OnGrassChanged`, `StaminaManager.OnStaminaChanged`, `CatController.OnCaptured/OnReachedPlayer`, `GameManager.OnMatchVictory/OnMatchDefeat` |
| **Tìm kiếm runtime** | `FindFirstObjectByType`, `GameObject.Find("HUD_Canvas")`, `FindGameObjectWithTag("Player")` — dùng rất nhiều để tự nối tham chiếu |
| **Gọi trực tiếp** | Mèo gọi thẳng `GameManager.Instance.Register...`, `GrassManager.DeductGrass` |

**Mẫu "tự dựng UI" (Ensure…)**: nhiều script (`GameManager.EnsureRuntimeHUD`, `EndGamePopup.EnsureUI`, `ShopUIManager.EnsureWalletUI/EnsureShopNotice`, `CoffeeBoosterUI.EnsureUI`, `LevelSelectManager.EnsureNoticeUI`, `Dialog.EnsureResetButton`) tự tạo GameObject/Text/Sprite bằng code khi không có sẵn trong scene. Giúp scene "không bao giờ trống", nhưng làm khó chỉnh layout bằng Editor và dễ sinh lỗi thứ tự khởi tạo (xem §9).

---

## 8. Input

| Ngữ cảnh | Phím | Xử lý |
|---|---|---|
| ShopScene | A / D (hoặc ←/→) | `PlayerControl` qua Input Actions `Player.Move` |
| ShopScene | E | Mở Shop (quầy) hoặc chọn màn (cửa) — đọc `Keyboard.current` |
| ShopScene | ESC | Đóng Shop / bảng chọn màn |
| ShopScene | Space / Click | Qua câu thoại |
| GameScene | A Q W E D | 5 hướng găng — `GloveController` đọc `Keyboard.current` |
| GameScene | Space | Uống cà phê |
| Debug | F5, F7, F6/C, nút "Reset Thoại" | +500 Lông, reset nâng cấp, +3 cà phê, phát lại thoại |

Input của trận đấu **không đi qua Input Actions** → chưa đổi phím được, chưa hỗ trợ tay cầm.

---

## 9. Rủi ro & nợ kỹ thuật

Mức độ: 🔴 cao (ảnh hưởng người chơi) · 🟠 trung bình · 🟢 thấp.

| # | Vấn đề | Mức | Hệ quả | Đề xuất |
|---|---|---|---|---|
| T1 | **Màn chơi không dữ liệu hoá**: `LevelData` không có asset, `GameScene` không đọc `SelectedLevelIndex`, `CatSpawner` cấu hình cứng | 🔴 | DAY 1/2/3 giống hệt nhau; không thể làm 50 màn như GDD | Tạo `LevelData` chứa danh sách wave (loại mèo, số lượng, làn, nhịp), `CatSpawner` đọc theo `SelectedLevelIndex` |
| T2 | **Cửa sổ hitbox phụ thuộc frame**: mèo nhanh (dash 22.5u/s) đi qua ô 2u trong ~0.18s; một lần khựng ≥ 0.2s là mèo xuyên qua mà không bấm kịp | 🟠 | Mất Cỏ oan trên máy yếu / khi load | Tính cửa sổ theo khoảng cách dọc làn thay vì trigger enter/exit; hoặc giới hạn `Time.maximumDeltaTime` |
| T3 | **Hoàn thể lực không theo từng con mèo**: `staminaSpentOnCurrentCat` là 1 biến chung; chỉ hoàn khi găng chạm mèo với timing hit; MultiTap bắt qua `LaneHitbox` thì không hoàn | 🟠 | Trụ cột "Hoàn Thể Lực" của GDD gần như không hoạt động | Lưu chi phí theo `CatController`; hoàn trong `Capture()` |
| T4 | **Thứ tự khởi tạo UI**: set `outlineWidth` cho TMP chưa `Awake` ném lỗi, làm hỏng cả `Awake/OnEnable` của Shop (đã sửa — xem §10) | 🟠 | Lặp lại mỗi khi thêm UI sinh bằng code | Dựng UI trong scene/prefab; nếu sinh bằng code thì tạo TMP bằng constructor và set style trong `Start` |
| T5 | **Lạm dụng `Find*` mỗi frame**: `CatController.FixedUpdate` gọi `FindGameObjectWithTag("Player")` cho từng con; `GloveController` gọi `FindObjectsByType<CatController>` mỗi frame khi giữ phím | 🟢 | Tốn CPU khi nhiều mèo | Cache Player; `CatSpawner` giữ danh sách mèo sống |
| T6 | **PlayerPrefs làm save** + chuỗi khóa rải rác | 🟢 | Khó migrate, dễ gõ sai khóa, không có slot save | Một lớp `SaveData` (JSON) + hằng số khóa tập trung |
| T7 | **Debug phím trong bản build** (F5 +500 Lông, F7, F6/C, nút Reset Thoại) | 🟠 | Người chơi có thể gian lận | Bọc trong `#if UNITY_EDITOR || DEVELOPMENT_BUILD` |
| T8 | **Không có namespace/asmdef, không có test** | 🟢 | Compile chậm dần, khó refactor an toàn | Thêm `Game.Runtime.asmdef`; EditMode test cho kinh tế, PlayMode test cho 3 kiểu bắt mèo |
| T9 | **Dialog chọn tiêu điểm camera bằng từ khóa** (`"quầy"`, `"cửa"`, `"màn"`, `"chọn"`…) khi `focusTarget = None` | 🟢 | Viết thoại mới dễ lia camera sai | Bắt buộc chọn `focusTarget` trong Inspector |
| T10 | **Popup thắng/thua có 2 đường gọi**: `GameManager.ShowEndGamePopup` gọi trực tiếp **và** `EndGamePopup` cũng đăng ký `OnMatchVictory/OnMatchDefeat` | 🟢 | Có thể chạy `ShowVictory` 2 lần (lưu sao 2 lần) | Giữ một đường (event) |
| T11 | Event không ai nghe: `OnExhausted`, `OnGrassLost`, `OnDefenseBreached`; field `GrassRequire`, `GrowsWhileDashing` không dùng | 🟢 | Thiếu phản hồi (rung, âm thanh, chớp đỏ) | Nối vào VFX/SFX; xoá field thừa hoặc hiện thực |
| T12 | Code chết trong `Assets/IDK/`, asset art đặt tên UUID | 🟢 | Rối dự án | Xoá `IDK/`, đổi tên & phân thư mục art |
| T13 | Phiên bản Editor lệch: project lưu bằng 6000.3.20f1, máy dev đang mở bằng 6000.3.7f1 | 🟠 | Cảnh báo "Missing types … UniversalRenderPipelineGlobalSettings", rủi ro hỏng asset | Thống nhất 6000.3.20f1 cho cả nhóm |

---

## 10. Nhật ký sửa lỗi gần nhất (11/2026)

Phát hiện khi chơi thử bằng bot tự động trong Editor:

| Lỗi | File | Cách sửa |
|---|---|---|
| Class `InputSystem_Actions` bị sinh 2 lần → không compile | `InputSystem_Actions.inputactions.meta` | Cố định `wrapperCodePath` về `Assets/Game/Script/` |
| Mèo đã bị bắt vẫn trôi vào Player → trừ Cỏ và trừ "mèo còn lại" 2 lần | `CatController` | `Capture()` dừng vận tốc + tắt collider; trigger bỏ qua mèo Captured/Escaped |
| Ví tiền trong Shop không cập nhật sau khi mua; thanh thông báo đen rỗng kẹt giữa màn | `ShopUIManager` | Tạo TMP đúng thứ tự, chỉ set outline khi TMP đã sẵn sàng, refresh thẻ trong `Start`, ẩn thông báo cũ khi mở Shop |
| Ví tiền đè tiêu đề thẻ "Cà phê" | `ShopUIManager` | Dời sang góc trái trên |
| Nút "Chơi Tiếp" bỏ qua điều kiện mở khóa màn | `EndGamePopup` | Kiểm tra `LevelSelectManager.IsLevelUnlocked`, nếu chưa đủ thì "Chơi Lại" |
| Emoji / `&bull;` hiện ô vuông | Nhiều file UI | Bỏ ký tự font không hỗ trợ |
| Lỗi đỏ `UI/Skin/Knob.psd` (sprite chỉ có trong Editor) | `CoffeeBoosterUI`, `ShopUIManager`, `LevelSelectManager` | Sprite tròn sinh bằng code, dùng chung qua `CoffeeBoosterUI.GetOrCreateCircleSprite()` |
| Cờ `isInHitbox` kẹt sau cú đấm MultiTap; `GameManager` lỗi khi thiếu `GrassManager` | `CatController`, `GameManager` | Reset cờ; kiểm tra null |

Kết quả kiểm thử sau sửa: thắng DAY 1 10/10 mèo; stress test 16/16 mèo (cả 2 loại, đủ 5 hướng) khi game chạy không giật.

---

## 11. Lộ trình kỹ thuật đề xuất

1. **Dữ liệu hoá màn chơi** (T1) — điều kiện tiên quyết để làm nội dung theo GDD.
2. **Sửa hệ thống thể lực** (T3) và **cửa sổ hitbox theo khoảng cách** (T2) — ảnh hưởng trực tiếp cảm giác chơi.
3. **Tách UI khỏi code**: dựng HUD, popup, shop thành prefab; bỏ dần các hàm `Ensure…` (T4).
4. **Âm thanh & phản hồi**: `AudioManager` + nối các event đang bỏ trống (T11).
5. **Save system** JSON + tách phím debug (T6, T7).
6. **asmdef + test tự động** cho 3 kiểu bắt mèo và kinh tế (T8).
