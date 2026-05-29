---
title: APM Gatekeeper 互動遊戲 GDD
date: 2026-05-28
tags: [GDD, Interactive-Installation, AR, Unity]
---

# APM Gatekeeper - AI Vibe Coding GDD

## 1. 高階遊戲概念 (High-Level Context)
- **類型**：實體裝置互動遊戲 (商場活動/展覽級別)。
- **核心玩法**：玩家扮演龍門，透過實體動作（揮手/觸控）擋截迎面飛來嘅足球。
- **視角**：第一人稱 AR 鏡頭視角（玩家喺畫面見到自己）。
- **硬體假設**：直立式多螢幕拼接（3 塊直屏）、Webcam/Kinect 鏡頭捕捉玩家動作。

## 2. 畫面參考拆解 (Ref Stills Breakdown)

### State A: Title Screen (待機畫面)
- **環境**：3D 足球場背景（白日天晴），前景有實體感嘅 3D 龍門框。
- **UI**：畫面正中置入大型 Logo "The Smart Goal Keeper" (帶有足球同草地圖案)。
- **背景**：底層顯示實時 Camera 畫面，透視玩家企位。

### State B: Ready Screen (準備狀態)
- **UI (Top)**：左上角圓形時鐘 + 倒數計時器（預設 `01'21''50` 等格式）；右上角足球 Icon + 分數（預設 `0/100`）。
- **UI (Center)**：大型橘紅色 "READY?" 字眼。

### State C: Gameplay (遊戲進行中)
- **機制**：足球由畫面深處（Z 軸）向鏡頭（玩家方向）飛出。
- **互動**：當玩家觸碰/擋截足球時，觸發藍色同心圓波紋特效（Hit/Block Effect）。
- **進度**：計時器持續倒數，每擋一球右上角分數 +1。

### State D: Result & Leaderboard (結算與排行榜)
- **UI (Center)**：出現巨型 "FINISHED!" 字眼。計時器歸零 `00'00''00`。
- **UI (Bottom)**：彈出紫色 Banner "Break the record and be the best keeper!"。顯示最高分紀錄 "The Best Keeper: Koko - 86"。
- **輸入介面**：如果破紀錄，畫面底部切換成文字輸入提示 "You are the Best Keeper! Enter your Name:" 讓玩家留名。

---

## 3. Vibe Coding 逐步開發 Prompt 建議 (Piece by Piece)

根據教學，唔好一次過叫 Claude 寫晒，請按以下順序餵 Prompt：

**Step 1: 基礎環境與鏡頭 (Base Setup)**
> "I am building an AR interactive installation game in Unity. First, read the GDD above. Let's build the environment. Put a simple 3D soccer goal frame in the foreground, a stadium background, and set up a WebCamTexture to render the real-time camera feed as the background layer so the player can see themselves."

**Step 2: 核心 UI (Core UI)**
> "Now, let's implement the UI canvas. Add a Timer at the top left (format: MM'SS''MS) and a Score counter at the top right (format: 0/100). Create a 'READY?' text in the center and a 'FINISHED!' text that are currently hidden."

**Step 3: 生成系統與互動 (Spawner & Interaction)**
> "Next, let's build the core loop. Create a BallSpawner that shoots 3D soccer balls from the center of the screen towards the camera (Z-axis). Implement a simple Raycast or 2D collider mechanic where clicking/touching the screen destroys the ball, increases the score, and spawns a ripple effect particle."

**Step 4: 遊戲狀態機 (Game Flow/State Machine)**
> "Finally, connect everything with a Game Manager. Implement 4 states: Title -> Ready (3 sec countdown) -> Play (60 sec timer) -> Finished. At 'Finished', check if the score is a high score and show a prompt to enter a name."