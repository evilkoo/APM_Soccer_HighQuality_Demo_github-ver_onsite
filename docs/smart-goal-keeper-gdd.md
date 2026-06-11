title: The Smart Goal Keeper — ONLY GLOVE VER GDD & GAMEPLAN
date: 2026-06-01
tags: [GDD, Interactive-Installation, Kinect, Unity, ONLY-GLOVE, GamePlan]
---

# ⚠️ AI 核心開發與協作守則 (CLINE & COPLAY 必須嚴格遵守)

> ### 1. 單一真相來源 (Single Source of Truth)
> 本檔案是本專案的唯一設計標準與開發進度表。每次動工前，AI 必須完整閱讀本文件。
>
> ### 2. 絕對禁止功能回滾 (Anti-Rollback Rule)
> 嚴禁為了修復編譯錯誤 (Compile Errors) 或 Bug，而將其他 AI 寫好且登記在日誌中的新功能（例如：Adapter, Calibration 等）整個刪除、註解或退回舊版本。
>
> ### 3. 修復高於剷除 (Fix, Do Not Delete)
> 如果發現新加入的代碼報錯，你的任務是「修復它並保持相容」，而不是直接「消滅」該功能。
>
> ### 4. 變更登記制 (Mandatory Logging)
> 任何 AI 修改代碼、修復 Bug、完成 UI 或美術調整後，**【必須】**：
> 1. 更新本文件第 8 節的 **[開發進度清單]** 狀態（將 `[ ]` 改為 `[x]`）。
> 2. 在本文件最底部的 **[10. 變更日誌]** 區塊最上方，用一句話記錄修改內容與原因。

---

# The Smart Goal Keeper — ONLY GLOVE VER

## 1. 高階遊戲概念 (High-Level Context)

- **類型**：實體裝置體感互動遊戲（商場活動 / 展覽級別），單局約 66 秒。
- **核心玩法**：玩家扮演守門員，用身體動作（左右移動、舉手、蹲低、伸高）驅動畫面中的 3D 守門手套，擋下迎面飛來的足球。
- **版本定義（ONLY GLOVE）**：畫面只渲染一對 3D 守門手套，**不渲染玩家全身、不做相機 passthrough、不做綠幕合成**。
- **感測硬體**：Kinect for Windows v2（目標生產輸入）。原型期暫以 `pose_server.py` + UDP（`PoseReceiver`）提供 MediaPipe 風格的手腕/手肘資料。
- **顯示假設**：大型直立螢幕 / 拼接屏，卡通風足球場背景 + 置中龍門。

## 2. 視覺與畫面參考 (Visual References)

- **背景**：卡通風 3D 足球場（白日天晴），龍門置中。
- **守門手套**：一對發光感強的守門手套，跟隨玩家動作即時移動。
- **入位框**：地面/畫面上的發光「站位框」，提示玩家站到守門位置。
- **HUD**：頂部計時、分數 / 成功接球數、Combo；中央狀態提示（READY / 倒數 / FINAL 10 SECONDS）。
- **特效**：擋球時的同心圓波紋 (Block FX)、金球特別球的誇張光效、結算的角色慶祝跳躍。

### 2.1 Agency Art Integration（客戶 AI 美術整合規格）

- **主設計檔**：`Assets/agenecy desgin/game graphic_v3_apm.ai`
- **Unity 匯出素材路徑**：`Assets/agenecy desgin/AgencyArtExported/`
- **LED / Canvas 基準比例**：現場 LED 為 `6m x 3.5m = 12:7`，Unity 介面與美術輸出一律以 `2400 x 1400` 為主，不再以 16:9 作基準。
- **Full layout 背景圖**：
  - `agency_01_start_2400x1400.png`
  - `agency_02_countdown_2400x1400.png`
  - `agency_03_gameplay_2400x1400.png`
  - `agency_04_result_2400x1400.png`
- **透明 layer / 前景素材**：
  - `Layers/agency_logo_apm.png`
  - `Layers/agency_game_start_title.png`
  - `Layers/agency_countdown_badge.png`
  - `Layers/agency_goal_frame_2400x1400.png`
  - `Layers/agency_side_characters_2400x1400.png`
  - `Layers/agency_side_footballplayground.2400x1400.png`
  - `Layers/agency_result_trophy.png`
  - `Layers/agency_result_winner_badge.png`
  - `Layers/agency_confetti_2400x1400.png.png`（檔名有重複副檔名，Unity 整合時先忽略或後續清理）
- **Fake 3D Stadium 分層素材**：`Assets/agenecy desgin/AgencyArtExported/Layers/football background layer/`
  - `skybackground.png`
  - `clould11400.png`
  - `clould21400.png`
  - `Bleachers .png`
  - `Bleacherwall.png`
  - `glass1400.png`
- **Fake 3D 整合策略**：Gameplay 不再把完整 artboard 以前景 overlay 方式壓住 3D 手套，而是把球場背景拆成 world-space 2.5D 場景。核心原則為：
  - `Sky` 放最遠層，預設 `Z = 40`
  - `Bleachers` 放中後層，預設 `Z = 25`
  - `Grass` 放前層，預設 `Z = 10`
  - 所有背景 layer 保持面向主鏡頭，依深度自動放大以填滿畫面，形成 fake 3D 景深錯覺
  - 3D 手套、足球、BallSpawner 保持在背景 layer 前方，避免被 artboard 遮擋
  - `agency_goal_frame_2400x1400.png`、`agency_side_characters_2400x1400.png`、`agency_side_footballplayground.2400x1400.png` 只作透明前景 / 中景裝飾，不可再用整張不透明圖蓋住守門區中央
- **字體規格**：客戶指定字體為 `Assets/agenecy desgin/game graphic_v3_Folder/game graphic_v3_Folder/Fonts/good timing bd.otf`（Good Timing）。後續正式 UI 的英文、數字、倒數、分數、Result title 一律優先使用此字體；中文若字型缺字，保留 fallback font。
- **整合策略**：短期先以 `AgencyArtFlowUI` 控制各狀態 panel 顯示，保留現有 `ScoreUI` 作實用 HUD / debug 資訊；等流程走順之後，再逐步把 HUD 轉成正式 Canvas 版 Agency UI。

### 2.2 Agency UI Layer FX / Importer 規格

| PNG | 套入位置 | 出現狀態 | 建議效果 |
|---|---|---|---|
| `agency_game_start_title.png` | StartPanel 中央 | AttractReady | 彈入、overshoot、呼吸發光 |
| `agency_logo_apm.png` | Start / Result 上方或角落 | AttractReady / ResultShow | fade in、低幅度 breathing |
| `agency_countdown_badge.png` | CountdownPanel 中央 | Countdown | 每秒 pop scale、pulse glow |
| `agency_goal_frame_2400x1400.png` | Gameplay 透明 overlay / 或 world-space frame | Playing | 入場 quick flash，之後低透明 shimmer |
| `agency_side_characters_2400x1400.png` | Gameplay 左右側 | Playing | 左右/上下輕微 float，避開中央手套區 |
| `agency_side_footballplayground.2400x1400.png` | Gameplay 中後景裝飾 | Playing | fade in，低速 parallax / float |
| `agency_result_trophy.png` | ResultPanel 中央 | ResultShow | pop in、bounce、閃亮 |
| `agency_result_winner_badge.png` | ResultPanel 標題/分數附近 | ResultShow | pop in、pulse glow |
| `agency_confetti_2400x1400.png.png` | ResultPanel 全屏透明 overlay | ResultShow | fade in、輕微漂移/旋轉 |

- **Texture Importer（UI-friendly）**：
  - UI / transparent layers 預設關閉 mipmap，保留 alpha transparency，避免縮圖時邊緣髒掉。
  - 給 `Canvas Image` / `SpriteRenderer` 使用的 PNG，`Texture Type` 優先設為 `Sprite (2D and UI)`。
  - 給 `RawImage` 使用的 PNG 可保留 `Default`，但必須確認 alpha 正常、無黑邊。
  - 如透明邊緣出現黑邊 / 壓縮糊化，需開啟 `Alpha Is Transparency`，並視情況降低 compression 或提高 max texture size。
  - `football background layer` 的 Fake 3D 背景素材優先用 Sprite import，方便直接拖入 `Fake3DStadiumBuilder.cs`。

## 3. 核心機制 (Core Mechanics)

### 3.1 手套控制（ONLY GLOVE 輸入映射）

- 透過 `@HandFollow.cs` 讀取 `@PoseReceiver.cs` 的正規化手腕座標，映射到龍門空間。
- 支援水平/垂直增益、平滑、鏡像模式、手腕翻轉，使手套在龍門範圍內自然移動。
- 左右手套分別對應玩家左右手。

### 3.2 接球 / 擋球判定

- 足球由 NPC 射手 (`BallShooter` + `NpcFootballer`) 以拋物線朝龍門飛出。
- 手套碰到球 = 成功接球（Save），觸發 Block FX、加分、Combo +1。
- 球穿過手套抵達「Miss 平面」(`MissZone`, 預設 `Z = -6`) = 漏球（Miss），Combo 歸零。

### 3.3 計分

- 普通球：`pointsNormal = 10`
- 旋轉/斜線球：`pointsSpin = 20`
- 金球 / 特別球：`pointsGold = 50`
- Combo 連擋提供額外正向回饋（視覺 / 音效），並記錄 `maxCombo`。

## 4. 客戶 Game Flow Table（9 段 / 66 秒）

| Part | 時間 | 段落名稱 | 畫面內容 | 玩家互動 / sensor |
|------|------|----------|----------|------------------|
| 1 | 0–5s | 待機吸睛 / 入位提示 | 使用 `agency_01_start_2400x1400.png`，可疊 `agency_game_start_title.png` / `agency_logo_apm.png` | 偵測玩家進入指定範圍，準備開始 |
| 2 | 5–8s | 校準確認 | 沿用 Start 視覺基底，加入站位 / calibration 提示 | sensor 確認玩家已站好位置 |
| 3 | 8–11s | 倒數開始 | 使用 `agency_02_countdown_2400x1400.png`，中央疊 `agency_countdown_badge.png` 做 3-2-1 倒數 | 玩家保持準備姿勢 |
| 4 | 11–16s | 教學示範球 | 切到 `agency_03_gameplay_2400x1400.png`，保留 gameplay 場景框架 | 玩家舉手/用身體碰到球，完成第一次接球 |
| 5 | 16–30s | 基本守門回合 | 使用 `agency_03_gameplay_2400x1400.png`，可疊 `agency_goal_frame_2400x1400.png` / `agency_side_characters_2400x1400.png` | 玩家左右移動、舉手擋波 |
| 6 | 30–42s | 進階變化球 | 同 gameplay layout，HUD / phase banner 依狀態加字 | 玩家更大幅度移動、蹲低或伸高接球 |
| 7 | 42–50s | 特別球回合 | 同 gameplay layout，配合特別球特效加強視覺高潮 | 玩家命中特別球可加分，增加驚喜感 |
| 8 | 50–60s | 最後 10 秒高潮 | 同 gameplay layout，上層顯示 FINAL 10 SECONDS 動態提示 | 玩家高頻撲救，形成最精彩體感畫面 |
| 9 | 60–66s | 結算畫面 | 使用 `agency_04_result_2400x1400.png`，可疊 `agency_result_trophy.png` / `agency_result_winner_badge.png` / confetti | 遊戲已完結，玩家可停留看結果 |

### 4.1 Gameplay 畫面層級原則（避免 UI 蓋住 3D 手套）

- Gameplay 階段採用 `Background World Layers -> 3D Gameplay Objects -> Transparent UI Overlay` 三層結構。
- `football background layer` 內的天空 / 看台 / 草地屬於 world-space 背景佈景板，不能再作 screen-space 滿版前景圖使用。
- `agency_03_gameplay_2400x1400.png` 若保留，只可作設計參考或拆件來源，不應再直接 full overlay 壓在 3D gameplay 最前面。
- 任何會覆蓋守門區中央實色區域的 PNG，都必須移到手套與足球的後方，或者拆成透明 layer 後才放前景。
- countdown、result、logo、badge、confetti 這類資訊型素材才維持於最前景 UI overlay。

## 5. 遊戲狀態流程 (State Machine)

依客戶 9 段流程表，正式狀態機新增 `Calibrating` 與 `Countdown` 兩個前置狀態，並把 `Playing` 內部切成 5 個難度階段。

```text
AttractReady（Part 1：0-5s 待機吸睛 / 入位提示）
    ↓ 偵測玩家進入指定範圍 + 雙手舉起並維持 1.5 秒
Calibrating（Part 2：5-8s 校準確認，sensor 確認站位）
    ↓ 校準完成（或 timeout fallback）
Countdown（Part 3：8-11s 3-2-1 開場倒數）
    ↓ 倒數結束
Playing（Part 4-8：11-60s，49 秒遊玩窗）
    Tutorial / BasicRally / Advanced / SpecialBalls / FinalRush
    ↓ 遊玩時鐘結束
ScoreCheck（Part 9 前段）
    ├─ 未進入 Top 10 → ResultShow
    └─ 進入 Top 10 → NameInput → ResultShow
ResultShow（Part 9：60-66s 結算 + 角色慶祝，約 6 秒後自動 Reset 回 AttractReady）
```

5.1 分段時鐘設計（取代單一 60 秒 round timer）

Playing 狀態使用一個 playClock（從 0 累加到 49s，對應流程表 11-60s），由 playClock 決定目前難度階段與 spawn
參數，而不再用倒數 timeRemaining 直接驅動難度。各階段對應如下：

| 階段           | playClock | 流程表時間  | 球種 / 行為                   |
| ------------ | --------- | ------ | ------------------------- |
| Tutorial     | 0–5s      | 11–16s | 教學示範球，慢速正中，單球             |
| BasicRally   | 5–19s     | 16–30s | 左 / 中 / 右，中速，建立節奏         |
| Advanced     | 19–31s    | 30–42s | 高球 / 低球 / 斜線變化球           |
| SpecialBalls | 31–39s    | 42–50s | 金球 / 特別球高峰，誇張特效           |
| FinalRush    | 39–49s    | 50–60s | 「Final 10 Seconds」多方向快速來球 |

5.2 各狀態時長對照

| 狀態                                    | 約略時長                | 對應 Part |
| ------------------------------------- | ------------------- | ------- |
| AttractReady                          | 待機（不限），偵測到玩家後 0–5s  | 1       |
| Calibrating                           | 約 3s（5–8s）          | 2       |
| Countdown                             | 約 3s（8–11s，3-2-1）   | 3       |
| Playing                               | 49s（11–60s，內含 5 階段） | 4–8     |
| ScoreCheck → (NameInput) → ResultShow | 約 6s（60–66s）        | 9       |

6. 結算與排行榜 (Result & Leaderboard)

  - ScoreCheck：判定本局分數是否進入 Top 10。
  - NameInput：若進榜，hover-to-click 四字母輸入（1.5s dwell），10 秒 timeout 後 fallback 為
    AAAA。
  - ResultShow：顯示總分、成功接球數 (saves)、最佳 Combo、評級 (Rating)，角色跳出慶祝；展示約 6 秒後回
    AttractReady。

7. 範圍界定 (Scope — ONLY GLOVE)

包含（必須完成）：

  - 3D 手套渲染與動作映射、消除抖動。
  - 9 段 66 秒體驗流程。
  - 接球 / 漏球 / 計分 / Combo。
  - 校準、倒數、結算慶祝、排行榜與留名。

不包含（明確排除）：

  - 玩家全身渲染 / 相機 passthrough / 綠幕合成（GreenScreen）。

## 8. 專案開發進度清單 (Art, UI, Flow Checklist)

以下為直到專案完工前的核心待辦清單，AI 進行開發時需對照此表：

🛠️ 8.1 核心流程與程式 (Core Flow & Logic)

- [ ] 實作 5 階段難度時鐘 (playClock 0s -> 49s 驅動 BallShooter 參數變更)。
- [ ] 完善 Calibrating 狀態：發光站位框亮起，等待 Sensor 判定。
- [ ] 完善 Countdown 狀態：3-2-1 倒數動畫與球場燈光閃動。
- [ ] 實作「漏球專用平面 (Z = -6)」的 Miss 判定。
- [ ] 實作 Top 10 排行榜系統（本機 Save/Load）與 NameInput（10秒 Timeout 預設 AAAA）。
- [x] 解決「雙手放低時，球在中間一生成即觸發判定得分」的 Instant Trigger Bug。
- [x] 調整手套 X 映射：雙手自然放下時，畫面手套應保持接近身體左右距離，而非貼到龍門左右邊界。
- [x] 修正「第一球成功得分後，後續擋球不再加分」問題（Ball.cs scoring flow、save 判定 arming 修復）。

🎨 8.2 美術與特效 (Art & VFX)

- [ ] 手套動態平滑：解決雙手靠近時的抖動 (Jitter) 與移動遲緩，加強跟隨速度。
- [ ] Block FX：成功擋球時觸發同心圓波紋特效。
- [ ] 金球特效：金色特別球專屬的誇張軌跡與爆炸光效。
- [ ] 慶祝動畫：ResultShow 狀態下角色跳出慶祝的動畫觸發。
- [x] Save burst FX：擋球時在球的碰撞點觸發 8 射線放射爆發（DrawBursts in ScoreUI）。
- [x] Combo popup 出現在球被擋住的世界座標位置（TriggerComboPopup + DrawFloatingCombos in ScoreUI）。
- [x] 裝飾球 (NpcKickerSprite deco ball) 修正世界空間追蹤，不再依賴父物件。

📱 8.3 使用者介面 (UI / HUD)

- [ ] 主 HUD：頂部倒數計時、分數、目前 Combo 數。
- [ ] 提示 UI：中央 Ready、GO、FINAL 10 SECONDS 的動態文字。
- [ ] 結算 UI：展示總分、Saves 數、Max Combo、Rating（評級）以及 Leaderboard。
- [x] `ScoreUI.cs` 已加入 Agency Start / Countdown / Result layer 的 Texture2D 欄位與 OnGUI 顯示入口。
- [ ] 還原並確認 `ScoreUI` / Result UI：PlayMode 需穩定顯示分數、Saves、Combo、Result card、Ranking placeholder。
- [x] ScoreUI 加入 AudioClip / AudioSource 欄位，Awake() 自動建立 AudioSource；Save 音效 / Combo 音效欄已接入 Inspector（需手動拖入 wav 檔案至 ScoreUI Inspector "Save FX - Audio" 欄位）。

🖼️ 8.4 Agency 美術整合 (Agency Art Integration)

- [x] 確認客戶匯出的 4 張 full layout 已進入 `Assets/agenecy desgin/AgencyArtExported/`。
- [x] 確認倒數、開始、結果用前景素材已可供整合（包括更新後的 `agency_countdown_badge.png`）。
- [x] 建立 `AgencyArtCanvas` / 狀態 panel 初版架構（Start / Countdown / Gameplay / Result / Fallback）。
- [x] 實作 `AgencyArtFlowUI.cs` 初版，按 `GameManager.State` / `CurrentPhase()` 切換畫面。
- [ ] 將 Countdown badge、Result trophy / winner badge、confetti 接入 `ScoreUI` / `GameManager.State` 流程，而非 AgencyArtCanvas panel 主控。
- [x] 暫時停用 `AgencyArtCanvas` 的 Canvas 顯示，避免 Screen Space Overlay artboard 擋住 3D 手套。
- [ ] Gameplay 階段禁止使用 full artboard；只可逐步接透明 overlay layer，例如 goal frame。
- [x] 建立 `Fake3DStadiumBuilder.cs`，用 `Sky / Bleachers / Grass` 自動生成 Z-depth 背景層。(已取消，改為人手搭建 Image Plane)
- [x] 不再做 fake 3D depth，自此保留現有 scene layout / image plane 排位作為 base。
- [ ] 為 `football background layer` 六張素材定義最終用途、現有 scene 排位規則與透明前後景規則。
- [ ] 套用客戶 `Good Timing` 字體到正式 UI 數字 / 英文標題，並定義中文字 fallback。
- [x] 建立 `AgencyArtLayerFX.cs`，集中處理 pop / pulse / shimmer / float / confetti drift 等效果。
- [ ] 統一 Agency layer 的 Texture Importer 設定（mipmap / alpha / sprite type / compression）。
- [ ] 規劃將現有 `ScoreUI` 由 debug HUD 過渡成正式 Agency HUD。

## 9. 相關檔案 (File References)

  - Assets/Scripts/GameManager.cs — 狀態機、計分、ready/calibration 邏輯
  - Assets/HandFollow.cs — 手套跟隨與平滑度
  - Assets/Scripts/PoseReceiver.cs — UDP pose 輸入（原型）
  - Assets/BallShooter.cs — 球生成與難度分段
  - Assets/Scripts/Ball.cs — 球-手套碰撞、得分與 Miss 平面判定
  - Assets/Scripts/ScoreUI.cs — HUD 與結算 UI 顯示；含 Save burst FX、Combo popup、Audio 欄位
  - Assets/Scripts/AgencyArtFlowUI.cs — Agency full layout / panel 狀態切換
  - Assets/Scripts/Fake3DStadiumBuilder.cs — Fake 3D Stadium 背景分層生成器（已取消自動 depth 方案，保留作參考）
  - Assets/Editor/SetupAgencyArtScene.cs — 初版 Agency Canvas / panel 自動建立工具
  - Assets/Scripts/SaveFX.cs — 擋球特效回饋
  - pose_server.py — 原型 pose 伺服器（MediaPipe + UDP）

## 10. 變更日誌 (Changelog)

  - [2026-06-11e] — 修引導校準 playmode OFF + bounding box 左右翻轉 toggle
      - Bug：guided calibration 之前綁死喺 Kinect-only 嘅 `ShouldRunStartupCalibration()`（`#if KINECT_UNITY_PLUGIN` 未定義時 return false），令 `calibStep` 永遠 Idle、校準唔啟動。`GameManager.StartRound()` 解耦：只要 `enableGuidedVerticalCalibration` + `PoseReceiver` 存在就行 guided 序列，唔再依賴 body-bounds 校準。
      - `HandFollow.cs` bounding box 加 `boundingBoxFlipX`(預設true，修正左右調轉) / `boundingBoxFlipY` toggle，現場一鍵反軸。

  - [2026-06-11d] — ONSITE 龍門 Bounding Box 直接映射（解決太高/太低/太左右 + 唔夠 smooth）

      - 根因：onsite 算完 normalized 後仲再經 viewport 射線 → ×reachScale → ×trackingRangeMultiplier → clamp，層層相乘令手套飛出龍門界限、又難控制。
      - `HandFollow.cs` 新增 `useGoalBoundingBox`、`goalBoundsWidth`(6)、`goalBoundsHeight`(3.5)、`clampToGoalBounds`(預設關，唔 lock 死)。開咗就 `world = goalCenter + (norm-0.5)*W/H`，直接對應龍門框，跳過 viewport/reachScale/trackingRangeMultiplier，照行 `Vector3.Lerp(trackingSmoothing)` 平滑 → 更穩定。
      - 各人尺寸自動適配照舊：X 用 `useBodyRelativeXMapping`（觀測兩手 span）、Y 用兩點校準（垂手=底/舉手=頂）。Inspector W=6/H=3.5 對齊 LED 龍門，按實際龍門 mesh 微調。
      - 現場開機：兩隻手套剔 `Use Onsite Calibration` + `Use Goal Bounding Box`，set W/H；smooth 用 `trackingSmoothing`(10~18)。守則合規：純新增、零回滾。

  - [2026-06-11c] — 引導式兩點垂直校準（解決手動調參數永遠唔平衡）

      - 根因：autoRange 只錄最高點、最低點寫死 0.5(肩膊)，高炒下低位被壓，整條映射斜率永遠錯 → 手動 slider 修頂崩底、修底崩頂。
      - 解法：玩家做兩個極端動作，系統錄真實低/高錨點，運行時 `InverseLerp(low, high)`，頭尾鎖死、中間線性，數學保證平衡，大人細路各自量程。
      - `GameManager.cs`：新增 `enableGuidedVerticalCalibration`、`calibLowAnchorDuration`(預設2s)、`calibHighAnchorDuration`(預設2s)、`calibDoneFlashDuration`，公開 `calibStep / calibStepProgress01 / calibStepTimeLeft`。`UpdateGuidedVerticalCalibration()` 跑 STEP1 垂手→STEP2 舉手→Done→Countdown，每幀餵 `HandFollow.CaptureCalibrationSample()`，完成 `LockCalibration()`。
      - `HandFollow.cs`：新增 `ActiveHands` 註冊、`CaptureCalibrationSample()`、`LockCalibration()`、`ResetCalibration()`、`calibAnchorMargin`(頂底 buffer)、hotkey `C` 重新校準。鎖定後 `ApplyOnsiteCompensation` 改用 `InverseLerp(_calibLowAnchor,_calibHighAnchor)`；未鎖定 fallback 返 autoRange。保留 `onsiteVerticalReachScale / verticalCenterShift` 做校準後微調。
      - `ScoreUI.cs`：`DrawGuidedCalibrationOverlay()` 引導畫面 — STEP 大字中英指示（垂手藍 / 舉手金 / 完成綠脈動）+ 對位進度 bar + 秒數倒數 + 全屏 dim。
      - 時長共 4 秒（2+2），Inspector 可調；只 Kinect 模式生效，滑鼠/UDP 自動 bypass。守則合規：全部新增、零回滾。

  - [2026-06-11b] — ONSITE 垂直活動範圍 (Y-Range) 撐開（現場：左右完美、上下被壓窄）

      - `HandFollow.cs` ONSITE 區塊新增 `onsiteVerticalReachScale`(0.5~5, 預設 1.5) 同 `verticalCenterShift`(-2~2, 預設 0)。
      - `ApplyOnsiteCompensation()`：喺 autoRange 算出 0~1 之後，以 0.5(肩膊)為中心撐開 `finalY = ((finalY-0.5)*onsiteVerticalReachScale)+0.5+verticalCenterShift`，令玩家舉手更易到龍門頂、放低更易到地面；最後維持 `Clamp01` 防飛出天花板。
      - 唔影響平滑度（只改目標值，`Vector3.Lerp(trackingSmoothing)` 照行）；命名用 `onsiteVerticalReachScale` 避開既有 `verticalReachScale`。現場調法：撐唔夠 → 調大 `onsiteVerticalReachScale`(2.0~2.5)，整體偏低 → `verticalCenterShift` +0.1~0.2。

  - [2026-06-11] — ONSITE 高炒(45°)畸變補償 + 大人細路自動適配系統（現場救火）

      - 問題：現場 Kinect 高炒安裝（高度差 >3m、約 45° 向下拍 2.19m 處玩家），玩家舉手嘅 Y 軸變化被壓成 Z 軸（向鏡頭靠近），導致手套舉唔到龍門頂。
      - `PoseReceiver.cs`：**純新增**唯讀欄位 `leftWristZ / rightWristZ / leftWristRawY / rightWristRawY / shoulderRawY / hasOnsiteRawJoints`（camera-space raw 關節）。喺現有 Kinect 解析段順手填入，唔郁原有 `wrist01` / 校準 / 穩定化邏輯。UDP/MediaPipe 路徑會 set `hasOnsiteRawJoints=false`，令滑鼠/UDP 測試自動 bypass。
      - `HandFollow.cs`：**純新增** ONSITE 區塊：`useOnsiteCalibration`(總開關)、`onsiteMultiplierX/Y`、`zToYCompensation`、`onsiteOffsetX/Y`、`trackingSmoothing`、`autoRange`、`autoRangeMinReach`、`autoRangeExpandLerp`。
      - 新增 `ApplyOnsiteCompensation()`：`compensatedY = (wristY - shoulderY) + (wristZ * zToYCompensation)`，把向前伸手深度偷返畀舉高高度；身體相對（手腕減肩膊）令大人細路通用；`autoRange` 把玩家「舉到最高」歸一化為龍門頂(1.0)、肩膊為龍門中(0.5)，量程持續擴張。最終座標用 `Vector3.Lerp(trackingSmoothing)` 平滑濾噪。
      - 守則合規：全部新增、零回滾；ONSITE 係疊加層，一個掣可開可關，只在 Kinect 模式生效，唔影響已調好嘅 `useBodyRelativeXMapping` / `smoothing` / velocity tilt / wrist roll。
      - 補登記（之前未記）：各頁面絕對排版解綁 + 場景大導播工具（`VisualStateManager`）。

  - [2026-06-10] — Combo FX、Save burst FX、Scoring fix、GDD 移機指南

      - `ScoreUI.cs`：加入 `TriggerComboPopup()`（Combo 數字浮現在球的碰撞世界座標）、`DrawBursts()`（8 射線爆發）、`DrawFloatingCombos()`、`showFixedComboDisplay` toggle、AudioClip/AudioSource 欄位及 Awake() 自動建立 AudioSource。
      - `Ball.cs`：在 `TriggerScorePopup()` 之後補加 `scoreUI.TriggerComboPopup(contactPt, gm.combo)`。
      - `NpcKickerSprite.cs`：修正裝飾球世界空間追蹤（no parent）。
      - Scoring flow 修復：解決「第一球得分後後續不加分」問題。
      - SFX 生成超時，音效 wav 需手動拖到 ScoreUI Inspector「Save FX - Audio」欄位。
      - 新增 Section 11 移機指南（新電腦快速部署步驟）。

  - [2026-06-07] — ScoreUI-first integration status + current scene-base decision
      - 確認 `AgencyArtCanvas` 會遮住 3D 手套，已暫時停用 Canvas 顯示；`ScoreUI.cs` 已加入 Agency Start / Countdown / Result layer 欄位與 OnGUI 顯示入口。Gameplay 不再採用 fake 3D depth，保留目前 scene layout / image plane 排位作為 base；目前需優先修正「第一球得分後，後續擋球不再加分」與 `ScoreUI` / Result 顯示穩定性。

  - [2026-06-06] — 移除 `Fake3DStadiumBuilder.cs` 及相關物件，改由人手搭建背景 Image Plane，解決 Collider 阻擋球及 SendMessage 警告問題。
      - 整合客戶 9 段 66 秒流程、ONLY GLOVE 規格，並寫入 AI 協作守則、美術/UI/流程
        Checklist，正式作為專案唯一真相文件。

---

## 11. 新電腦移機指南 (New Computer Migration & Setup Guide)

> 本節記錄將本專案從舊電腦搬到新電腦的完整步驟，確保任何環境都可快速重現可執行狀態。

### 11.1 系統與軟體需求

| 項目 | 版本 / 規格 |
|------|------------|
| OS | Windows 10 / 11（64-bit）|
| Unity Editor | **2022.3.62f1**（必須完全一致，通過 Unity Hub 安裝）|
| Unity Hub | 最新版 |
| Git | 2.x 或以上 |
| Python | 3.9 – 3.11（MediaPipe 原型模式用）|
| Kinect SDK | Kinect for Windows SDK 2.0（生產模式用）|
| 顯示卡 | DirectX 11 支援（DX11，Unity 項目設定已鎖定）|

### 11.2 步驟一：安裝 Unity Hub 與 Unity Editor

1. 下載並安裝 Unity Hub：https://unity.com/download
2. 登入 Unity 帳號
3. 在 Unity Hub → **Installs** → **Add** → 選 **2022.3.62f1**
   - 必選模組：**Windows Build Support (IL2CPP)**、**Windows Build Support (Mono)**
4. 等待安裝完成

### 11.3 步驟二：Clone Git Repo

```bash
git clone https://github.com/evilkoo/APM_Soccer_HighQuality_Demo_github-ver.git
cd APM_Soccer_HighQuality_Demo_github-ver
```

> ⚠️ 如 repo 有 Git LFS（大型素材），需先安裝 Git LFS：
> ```bash
> git lfs install
> git lfs pull
> ```

### 11.4 步驟三：用 Unity Hub 打開專案

1. Unity Hub → **Projects** → **Add** → 選 clone 落嚟嘅資料夾
2. 確認 Editor 版本顯示為 **2022.3.62f1**，然後 **Open**
3. 首次開啟會自動 reimport，等待完成（可能需時 5–15 分鐘）
4. 若出現 "Safe Mode" 警告 → 選 **Ignore**，讓 Unity 嘗試正常開啟

### 11.5 步驟四：Package Manager 確認

開啟後在 Unity Editor → **Window → Package Manager** 確認以下 package 已安裝：

| Package | 版本 |
|---------|------|
| com.unity.render-pipelines.universal | 視 GraphicsSettings |
| com.unity.textmeshpro | 3.0.7 |
| com.unity.2d.sprite | 1.0.0 |
| com.atteneder.gltfast | 6.14.1 |
| com.ivanmurzak.unity.mcp | 0.65.0 |
| Coplay | git beta |

如有 package 紅色警告，在 Package Manager 按 **Reinstall** 或 **Update**。

### 11.6 步驟五：Python MediaPipe Pose Server（原型模式）

**只在沒有 Kinect 硬件時需要此步驟。**

```bash
# 建立 virtual environment（推薦）
python -m venv venv
venv\Scripts\activate      # Windows

# 安裝依賴
pip install mediapipe opencv-python

# 啟動 pose server
python pose_server.py --show
```

預設監聽 UDP port **5005**，Unity PoseReceiver 同樣指向 `127.0.0.1:5005`。
`--show` 參數會開啟 webcam 預覽視窗方便 debug。

### 11.7 步驟六：開啟場景與執行順序

1. 在 Unity Project 面板打開 `Assets/FOOTBALL GUARD INTERACTIVE.unity`
2. 確認 Hierarchy 中以下物件存在：
   - `GAME_MANAGER` → `GameManager.cs`
   - `Goalkeeper` → 左右手套
   - `BodySourceManager` → Kinect / PoseReceiver 輸入
   - `AgencyArtCanvas`（可暫時停用）
3. 按 **Play** 測試

### 11.8 步驟七：音效素材手動拖入（SFX）

由於音效 wav 未上傳至 git（容量問題），需手動：

1. 準備兩個 `.wav` 音效檔：`save_sfx.wav`、`combo_sfx.wav`
2. 拖入 `Assets/` 任意位置
3. 在 Hierarchy 選 `GAME_MANAGER` → Inspector → **ScoreUI (Script)** → **Save FX - Audio** 欄位 → 拖入對應 wav

### 11.9 常見問題 (Troubleshooting)

| 問題 | 解決 |
|------|------|
| 開啟後大量 compile error | 確認 Unity 版本完全一致（2022.3.62f1）；若仍有錯，刪除 `Library/` 資料夾後重新打開 |
| `NullReferenceException: PoseReceiver` | 確認 `pose_server.py` 已在 Run；或切換 Input Source 為 Kinect |
| Kinect 無法偵測 | 確認 Kinect SDK 2.0 已安裝；Device Manager 能看到 Kinect |
| 手套不跟隨 | 檢查 `HandFollow.cs` Inspector 中 `PoseReceiver` 欄位是否已 assign |
| 球生成後即得分 | 確認 `MissZone` Z 位置為 `-6`，`Ball.cs` 的 `armed` delay 正常 |
| AgencyArtCanvas 擋住 3D 場景 | 在 Hierarchy 停用 `AgencyArtCanvas` GameObject |

### 11.10 Git 常用指令（日常更新）

```bash
# 拉最新代碼
git pull origin main

# 提交修改
git add -A
git commit -m "描述你的修改"
git push origin main
```
