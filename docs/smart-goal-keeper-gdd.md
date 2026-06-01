---
title: The Smart Goal Keeper — ONLY GLOVE VER GDD
date: 2026-06-01
tags: [GDD, Interactive-Installation, Kinect, Unity, ONLY-GLOVE]
---

> ## 🔄 UPDATE LOG（最新在最上）
>
> ### 2026-06-01 — 依客戶「Game Flow Table」整合 9 段流程（ONLY GLOVE 為唯一標準）
>
> 本次更新將客戶提供的 9 段（66 秒）流程表正式定為遊戲節奏標準。**本專案只做 ONLY GLOVE VER**：
> 畫面只渲染 3D 守門手套（不渲染玩家全身、不做綠幕/混合實境），玩家用身體/手部動作驅動手套擋球。
> 其他變體（全身渲染、AR camera passthrough、綠幕合成）一律不在本版本範圍內。
>
> 主要改動：
> 1. 狀態機新增 `Calibrating`（校準確認）與 `Countdown`（3-2-1 開場倒數）兩個前置狀態。
> 2. `Playing`（49 秒遊玩窗，對應流程表 11–60s）內部切成 5 個難度階段：
>    `Tutorial → BasicRally → Advanced → SpecialBalls → FinalRush`。
> 3. 整體一輪節奏由「單一 60 秒倒數」改為「66 秒、9 段體驗」（含待機、校準、倒數、結算慶祝）。
> 4. 難度由 `playClock`（遊玩內部時鐘 0→49s）驅動，而非直接用倒數計時。
> 5. 結算畫面 `ResultShow` 加入角色慶祝動畫 + 評級（Rating）顯示。
>
> ⚠️ 文件修復備註：本檔先前損毀（只殘留第 5 節並夾雜 merge 衝突標記），本次已重建為完整版本。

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

## 3. 核心機制 (Core Mechanics)

### 3.1 手套控制（ONLY GLOVE 輸入映射）

- 透過 `HandFollow.cs` 讀取 `PoseReceiver` 的正規化手腕座標，映射到龍門空間。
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
| 1 | 0–5s | 待機吸睛 / 入位提示 | 卡通球場背景、龍門置中、角色向玩家招手，顯示「站到守門位置」 | 偵測玩家進入指定範圍，準備開始 |
| 2 | 5–8s | 校準確認 | 發光站位框亮起，角色做守門預備姿勢，提示玩家張開雙手 | sensor 確認玩家已站好位置 |
| 3 | 8–11s | 倒數開始 | 畫面中央出現 3、2、1，配合球場燈光閃動 | 玩家保持準備姿勢 |
| 4 | 11–16s | 教學示範球 | 第一球慢速由正中飛來，讓玩家即時明白玩法 | 玩家舉手/用身體碰到球，完成第一次接球 |
| 5 | 16–30s | 基本守門回合 | 球從左、中、右飛來，速度中等，建立節奏 | 玩家左右移動、舉手擋波 |
| 6 | 30–42s | 進階變化球 | 加入高球、低球、斜線球，難度稍升 | 玩家更大幅度移動、蹲低或伸高接球 |
| 7 | 42–50s | 特別球回合 | 出現金色加分球 / 特別球，畫面效果更誇張 | 玩家命中特別球可加分，增加驚喜感 |
| 8 | 50–60s | 最後 10 秒高潮 | 畫面出現「Final 10 Seconds!」，多方向快速來球 | 玩家高頻撲救，形成最精彩體感畫面 |
| 9 | 60–66s | 結算畫面 | 顯示總分、成功接球數、評級，角色跳出來慶祝 | 遊戲已完結，玩家可停留看結果 |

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
ResultShow（Part 9：60-66s 結算 + 角色慶祝，約 6 秒）
    ↓ 展示完成 / Timeout
AttractReady
```

### 5.1 分段時鐘設計（取代單一 60 秒 round timer）

實作建議：`Playing` 狀態使用一個 `playClock`（從 0 累加到 49s，對應流程表 11-60s），由 `playClock` 決定目前難度階段與 spawn 參數，而不再用倒數 `timeRemaining` 直接驅動難度。各階段對應如下：

| 階段 | playClock | 流程表時間 | 球種 / 行為 |
|------|-----------|-----------|-------------|
| Tutorial | 0–5s | 11–16s | 教學示範球，慢速正中，單球 |
| BasicRally | 5–19s | 16–30s | 左 / 中 / 右，中速，建立節奏 |
| Advanced | 19–31s | 30–42s | 高球 / 低球 / 斜線變化球 |
| SpecialBalls | 31–39s | 42–50s | 金球 / 特別球高峰，誇張特效 |
| FinalRush | 39–49s | 50–60s | 「Final 10 Seconds」多方向快速來球 |

### 5.2 各狀態時長對照

| 狀態 | 約略時長 | 對應 Part |
|------|---------|-----------|
| AttractReady | 待機（不限），偵測到玩家後 0–5s | 1 |
| Calibrating | 約 3s（5–8s） | 2 |
| Countdown | 約 3s（8–11s，3-2-1） | 3 |
| Playing | 49s（11–60s，內含 5 階段） | 4–8 |
| ScoreCheck → (NameInput) → ResultShow | 約 6s（60–66s） | 9 |

## 6. 結算與排行榜 (Result & Leaderboard)

- `ScoreCheck`：判定本局分數是否進入 Top 10。
- `NameInput`：若進榜，hover-to-click 四字母輸入（1.5s dwell），10 秒 timeout 後 fallback 為 `AAAA`。
- `ResultShow`：顯示總分、成功接球數 (saves)、最佳 Combo、評級 (Rating)，角色跳出慶祝；展示約 6 秒後回 `AttractReady`。

## 7. 範圍界定 (Scope — ONLY GLOVE)

**包含：**

- 3D 手套渲染與動作映射
- 9 段 66 秒體驗流程
- 接球 / 漏球 / 計分 / Combo
- 校準、倒數、結算慶祝
- Top 10 排行榜與留名

**不包含（本版本明確排除）：**

- 玩家全身渲染 / 相機 passthrough
- 綠幕合成（GreenScreen）
- 非手套變體玩法

## 8. 技術現況 (Implementation Status)

詳細進度與待辦見 `docs/only-glove-todo.md`。重點：

- 核心循環（attract → play → score → result → attract）原型已存在。
- 手套跟隨、球生成、計分、HUD、基本 FX 已具備。
- 待補：Kinect v2 正式輸入、校準/倒數狀態落地、5 階段難度時鐘、漏球專用平面、排行榜與留名。

## 9. 相關檔案 (File References)

- `Assets/Scripts/GameManager.cs` — 狀態機、計分、ready/calibration 邏輯
- `Assets/HandFollow.cs` — 手套跟隨
- `Assets/Scripts/PoseReceiver.cs` — UDP pose 輸入（原型）
- `Assets/BallShooter.cs` — 球生成與難度
- `Assets/Scripts/Ball.cs` — 球-手套碰撞計分
- `Assets/Scripts/ScoreUI.cs` — HUD
- `Assets/Scripts/SaveFX.cs` — 擋球特效回饋
- `pose_server.py` — 原型 pose 伺服器
