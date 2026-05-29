# 守龍門 Smart Goalkeeper（ONLY GLOVE VER）- Game Design Document

## 1. 專案概述

**專案名稱：** 守龍門 / Smart Goalkeeper  
**版本方向：** ONLY GLOVE VER（純 3D 虛擬守門員手套版）  
**遊戲類型：** Kinect v2 體感互動足球守門遊戲  
**目標平台：** Unity Windows Standalone 互動裝置 / 展場街機體驗  
**核心體驗：** 玩家站在螢幕前方，舉起雙手啟動遊戲；系統將玩家左右手映射為畫面中的一對虛擬守門員手套。足球從球場深處高速飛向鏡頭，玩家必須揮動雙手擋下足球，在時間內取得最高分並挑戰排行榜。

本版本不使用真人影像去背，也不以混合實境影像作為核心呈現。畫面為完整 3D 足球場景，玩家只會以「虛擬手套」的形式出現在畫面中。

---

## 2. 設計目標

1. **直覺啟動**：玩家看到提示後自然舉起雙手即可開始。
2. **清楚映射**：玩家雙手動作即時反映為畫面上的守門員手套。
3. **大螢幕友善**：透過靈敏度乘數放大手部移動，讓玩家不需要大幅奔跑即可覆蓋寬螢幕防守範圍。
4. **強烈回饋**：成功擋球有火花、星星粒子、音效、加分 UI 與 Combo 回饋。
5. **街機循環**：待機吸引、快速遊玩、結算輸名、排行榜展示，適合展場多人輪流體驗。

---

## 3. 系統架構前提

### 3.1 硬體配置

- **感測器：** Kinect v2。
- **安裝位置：** 約 3.5m 高處。
- **安裝角度：** 向下傾斜俯拍玩家區域。
- **玩家站位：** 距離螢幕約 1.8m - 2.0m。
- **追蹤目標：** 主要追蹤玩家的 `HandLeft` 與 `HandRight`。

### 3.2 視覺呈現前提

- 不顯示真人攝影機影像。
- 不做真人影像去背。
- 畫面為純 3D 足球場景。
- 玩家以一對「虛擬守門員手套」呈現。
- 手套位置由 Kinect v2 骨架座標驅動。

### 3.3 有效玩家區域

- 系統只掃描符合虛擬結界條件的玩家。
- 建議條件：`Z < 2.5m`。
- 若場域中偵測到多位玩家，選擇最靠近 Kinect / 鏡頭的玩家作為候選者。
- 啟動後鎖定該玩家的 `TrackingID`，避免中途被其他路人干擾。

---

## 4. 核心玩法摘要

玩家在待機畫面看到「舉起雙手開始防守」提示，將左右手舉到畫面中虛擬手套的高度並維持 1.5 秒後，遊戲開始。進入 Playing 後，足球從球場深處隨機位置生成，朝玩家/攝影機方向飛來。玩家移動雙手控制虛擬手套，碰撞足球即可成功防守並得分。如果足球穿過手套後方的失球判定區，則判定 Miss / Goal，Combo 歸零。

遊戲結束後，若玩家分數進入 Top 10，進入四字母名稱輸入畫面。玩家使用手套游標 Hover-to-Click 選擇 A-Z 字母；若 10 秒倒數結束則自動儲存目前輸入，空白時預設為 `AAAA`。最後顯示 Top 10 排行榜並回到待機循環。

---

## 5. 遊戲狀態流程

```text
Attract / Ready
    ↓ 雙手舉起並維持 1.5 秒
Playing
    ↓ 遊戲時間結束
Score Check
    ├─ 未進入 Top 10 → ResultShow
    └─ 進入 Top 10 → NameInput → ResultShow
    ↓ 展示完成 / Timeout
Attract / Ready
```

---

## 6. State A：Attract & Ready（待機與啟動）

### 6.1 目的

吸引玩家靠近並引導玩家用雙手完成啟動確認。

### 6.2 畫面內容

- 3D 足球場 / 龍門視角背景。
- 畫面上方顯示大型倒數計時器區域與目前分數區域。
- 中央提示文字：

```text
Hold your hands up to block
舉起雙手開始防守
```

- 畫面中出現一對發光的虛擬守門員手套，作為玩家舉手高度與位置的引導。

### 6.3 啟動條件

1. Kinect 偵測有效區域內玩家：`Z < 2.5m`。
2. 選取最靠近鏡頭的玩家作為候選者。
3. 候選者的 `HandLeft` 與 `HandRight` 同時舉起。
4. 左右手高度需匹配畫面上的虛擬手套啟動高度。
5. 條件持續滿 **1.5 秒**。
6. 系統鎖定該玩家的 `TrackingID`。
7. 進入 Playing 狀態。

### 6.4 互動回饋

- 當玩家雙手接近啟動位置時，虛擬手套發光或放大。
- 顯示圓形進度條或 1.5 秒啟動倒數。
- 啟動成功時播放 Ready / Start 音效。

---

## 7. State B：Playing（遊戲進行）

### 7.1 主視角

- 鏡頭位於龍門內側，朝球場深處觀看。
- 玩家看到一對懸浮在畫面前方的虛擬手套。
- 足球從遠方朝鏡頭飛來。
- 足球可帶有軌跡特效、瞄準提示或速度線，強化來球方向可讀性。

### 7.2 遊戲 UI

- 右上角：
  - `SCORE`
  - `COMBO`
- 上方或左上角：
  - 遊戲倒數計時器。
- 擋球時：
  - 接觸位置彈出 `+100` 或 Combo 分數。
- 失球時：
  - 顯示紅色 `MISS` / `GOAL`。

### 7.3 手套動作映射

系統讀取鎖定玩家的左右手座標：

- `HandLeft` → 左守門員手套。
- `HandRight` → 右守門員手套。

#### 關鍵要求：Sensitivity Multiplier

由於真實玩家揮手範圍約 1.5m，但遊戲螢幕寬度可能達 6m，必須加入靈敏度乘數放大移動。

建議映射公式概念：

```text
virtualGloveX = centerX + (handX - bodyCenterX) * horizontalSensitivity
virtualGloveY = baseY   + (handY - shoulderBaseY) * verticalSensitivity
```

建議初始參數：

| 參數 | 建議值 | 說明 |
| --- | ---: | --- |
| horizontalSensitivity | 2.5 - 4.0 | 放大左右揮手範圍 |
| verticalSensitivity | 2.0 - 3.5 | 放大上下伸手範圍 |
| smoothing | 0.08 - 0.15 sec | 避免手套抖動 |
| clampX | 依龍門寬度 | 防止手套飛出可玩範圍 |
| clampY | 依龍門高度 | 防止手套過高或過低 |

### 7.4 手套物理設定

每隻虛擬手套建議包含：

- 3D Glove Model。
- `SphereCollider` 或 `BoxCollider`。
- 可選擇 `Rigidbody`（Kinematic）。
- Trail / Glow 特效。
- 左右手套需分別可被辨識，以便統計左右手擋球資料。

---

## 8. Ball Spawner（發球機）

### 8.1 生成位置

足球從球場深處生成：

```text
Z = 15
```

X / Y 位置在龍門範圍內隨機。

### 8.2 運動方向

足球朝向攝影機 / 玩家方向移動：

```text
目標方向：Z = 0
```

可使用下列方式之一：

1. 對 Rigidbody 施加朝向目標點的物理推力。
2. 使用固定速度沿軌跡移動。
3. 使用曲線 / Tween 控制飛行路徑。

### 8.3 發球節奏

建議初始設定：

| 項目 | 建議值 |
| --- | ---: |
| 初始發球間隔 | 1.2 - 1.6 秒 |
| 最短發球間隔 | 0.6 - 0.8 秒 |
| 初始球速 | 8 - 12 m/s |
| 後期球速 | 14 - 20 m/s |
| 同時存在球數 | 1 - 3 顆 |

### 8.4 難度曲線

可依遊戲時間或分數調整：

- 發球間隔縮短。
- 球速增加。
- 目標位置更偏向邊角。
- 增加假動作軌跡或弧線球（Polish 階段）。

---

## 9. Mechanic：Block Success（防守成功）

### 9.1 判定條件

- 虛擬手套掛載 `SphereCollider` 或 `BoxCollider`。
- 足球掛載 `Rigidbody` 與 `Collider`。
- 當足球與手套發生 `OnCollisionEnter` 或 `OnTriggerEnter` 時，判定防守成功。
- 每顆球只能計分一次，需有 `hasBeenBlocked` 防重複旗標。

### 9.2 成功回饋

成功擋球時觸發：

1. 分數增加：`+100`。
2. Combo 增加：`combo + 1`。
3. 接觸點生成火花 / 星星粒子特效。
4. 彈出動態加分 UI，例如：

```text
+100
NICE SAVE!
```

5. 播放擋球音效。
6. 足球反彈回場內，或直接 Destroy。

### 9.3 足球處理方式

MVP 建議：

- 擋到後立即播放粒子並 Destroy 足球，確保節奏清楚。

Polish 建議：

- 擋到後給予足球反彈力：

```text
bounceDirection = fromGloveToField + upwardBias
```

- 讓球飛回場內後延遲 Destroy。

---

## 10. Mechanic：Miss / Goal（防守失敗 / 失球）

### 10.1 判定區

在虛擬手套後方設置透明 Trigger Plane：

```text
Z = -1
```

此平面代表球已穿過守門員防線。

### 10.2 判定條件

- 足球尚未被手套擋下。
- 足球觸發 Z = -1 的透明 Trigger Plane。
- 判定為 Miss / Goal。

### 10.3 失敗回饋

失球時觸發：

1. Combo 歸零。
2. 顯示紅色 `MISS` 或 `GOAL` UI。
3. 螢幕邊緣閃爍紅光。
4. 播放失球音效。
5. Destroy 足球。

---

## 11. State C：Game Over / Score Check

### 11.1 進入條件

- 遊戲倒數計時結束。
- 或營運模式下由操作員強制結束。

### 11.2 結束處理

1. 停止 Ball Spawner。
2. 清除場上剩餘足球。
3. 保留玩家最後分數。
4. 判斷是否進入 Top 10。

### 11.3 排行榜判斷

- 若分數高於排行榜第 10 名，進入 `NameInput`。
- 若沒有進入 Top 10，直接進入 `ResultShow`。

---

## 12. State D：Name Input（輸入名稱）

### 12.1 目的

讓進榜玩家輸入最多四個英文字母，符合街機快速輸入需求。

### 12.2 畫面內容

- 中央大型虛擬鍵盤：`A-Z`。
- 上方顯示 10 秒倒數。
- 玩家虛擬手套仍顯示在畫面上，作為 UI 游標。
- 當手套移動到字母上方，該字母顯示圓形讀取進度條。

### 12.3 Hover-to-Click 邏輯

- 將手套 2D 座標映射到 Unity UI 系統。
- 使用 `GraphicRaycaster` 偵測目前 Hover 的 UI Button。
- 當同一按鈕被手套停留 **1.5 秒**，觸發該 Button 的 `onClick`。
- 點擊後輸入字母並重置 Hover 進度。

### 12.4 輸入規則

- 只允許英文字母 A-Z。
- 最多 4 個字母。
- 範例：`TOMI`、`ABCD`。
- 可提供 `DEL` 與 `OK` 按鈕，但 MVP 可省略。

### 12.5 Timeout 強制完成

- NameInput 狀態限時 10 秒。
- 時間到時無論輸入幾個字都強制儲存。
- 若完全空白，預設名稱為：

```text
AAAA
```

- 儲存後切換至排行榜畫面。

---

## 13. State E：ResultShow（排行榜結果）

### 13.1 畫面內容

- 大標題：

```text
TOP 10 RANKING
```

- 顯示前 10 名：

```text
01. TOMI  2500
02. AAAA  2100
03. KOKO  1800
...
```

- 若本次玩家進榜，該列可高亮顯示。
- 顯示提示：

```text
Raise both hands to play again
舉起雙手再玩一次
```

### 13.2 行為

- 展示固定秒數後回到 Attract & Ready。
- 若偵測到新玩家舉手，也可提前進入下一輪。

---

## 14. 分數與 Combo 系統

### 14.1 基本分數

| 事件 | 分數 |
| --- | ---: |
| 成功擋球 | +100 |
| 失球 | 0 |

### 14.2 Combo

- 每次成功擋球：`combo + 1`。
- 每次失球：`combo = 0`。
- UI 顯示目前 Combo。

### 14.3 Combo Bonus（建議 Polish）

| Combo 條件 | 額外獎勵 |
| --- | ---: |
| 5 Combo | +50 |
| 10 Combo | +100 |
| 20 Combo | +300 |

MVP 可先只顯示 Combo，不計額外分數。

---

## 15. UI / UX 規格

### 15.1 UI 原則

- 大字體。
- 高對比。
- 適合遠距離觀看。
- 所有關鍵狀態需有中英或圖像提示。
- 避免小字與複雜操作。

### 15.2 主要 UI 元件

| 狀態 | UI 元件 |
| --- | --- |
| Attract & Ready | 啟動提示、手套引導、啟動進度條 |
| Playing | Timer、Score、Combo、+100、Miss/Goal |
| NameInput | 10 秒倒數、A-Z 鍵盤、Hover 進度圈 |
| ResultShow | Top 10 Ranking、本次分數、再玩提示 |

### 15.3 視覺風格

- 足球場第一人稱守門視角。
- 虛擬手套可帶發光邊緣，方便玩家辨識。
- 成功擋球使用亮色火花、星星、衝擊波。
- 失球使用紅色警告與螢幕邊緣閃爍。

---

## 16. 音效規格

建議音效：

- 待機環境音 / 球場觀眾聲。
- 舉手啟動倒數音。
- 遊戲開始哨音。
- 足球飛行 Whoosh。
- 擋球 Punch / Save 音效。
- Combo 上升音效。
- 失球警告音。
- 進榜慶祝音。
- 排行榜展示音樂。

---

## 17. Unity 技術實作規劃

### 17.1 建議場景結構

```text
Scene
├── GameManager
├── KinectManager
├── PlayerTrackingManager
├── GloveMappingManager
├── LeftGlove
├── RightGlove
├── BallSpawner
├── BallContainer
├── GoalMissTriggerPlane
├── EffectsManager
├── AudioManager
├── UIManager
├── LeaderboardManager
└── StadiumEnvironment
```

### 17.2 核心 Script 職責

#### GameManager

- 管理遊戲狀態：

```csharp
AttractReady,
Playing,
ScoreCheck,
NameInput,
ResultShow
```

- 控制狀態轉換。
- 重置分數、Combo、Timer。
- 開始 / 停止發球。
- 通知 UI 更新。

#### PlayerTrackingManager

- 取得 Kinect v2 Skeleton Data。
- 過濾 `Z < 2.5m` 的玩家。
- 選擇最近玩家。
- 處理雙手舉起 1.5 秒啟動判定。
- 鎖定與釋放 `TrackingID`。

#### GloveMappingManager

- 將 `HandLeft` / `HandRight` 映射到虛擬手套。
- 套用 Sensitivity Multiplier。
- 套用平滑與邊界 Clamp。
- 輸出手套世界座標與 UI 游標座標。

#### BallSpawner

- 在 Z=15 生成足球。
- 隨機 X / Y 目標。
- 控制發球間隔、球速與難度曲線。

#### BallController

- 控制足球飛行。
- 處理被擋、反彈、Destroy。
- 防止重複計分。

#### GloveHitDetector

- 接收手套與足球碰撞事件。
- 通知 GameManager 成功擋球。
- 產生接觸點資料給 EffectsManager。

#### GoalMissTrigger

- 位於 Z=-1。
- 偵測未被擋下的足球。
- 通知 GameManager Miss / Goal。

#### UIManager

- 切換各狀態 UI。
- 更新 Timer / Score / Combo。
- 顯示 +100、MISS、GOAL。
- 控制 NameInput 虛擬鍵盤與 Hover 進度。

#### LeaderboardManager

- 儲存 Top 10 名稱與分數。
- 判斷是否進榜。
- 新增排行榜紀錄。
- MVP 可使用 PlayerPrefs 或本地 JSON。

---

## 18. Kinect 座標映射需求

### 18.1 必要資料

每一幀需取得：

- TrackingID。
- Body position。
- `HandLeft` world/camera position。
- `HandRight` world/camera position。
- Hand tracking confidence / state（若可用）。

### 18.2 校正參數

建議所有參數可在 Inspector 調整：

```text
playerMaxZ = 2.5
activationHoldTime = 1.5
horizontalSensitivity = 3.0
verticalSensitivity = 2.5
xOffset = 0.0
yOffset = 0.0
smoothingTime = 0.1
gloveMinX / gloveMaxX
gloveMinY / gloveMaxY
```

### 18.3 穩定性需求

- Kinect 短暫失去手部座標時，手套可保持最後位置 0.2 - 0.5 秒。
- 若鎖定玩家離開有效區域超過指定時間，可結束遊戲或回到待機。
- 避免其他路人手部資料覆蓋目前玩家。

---

## 19. MVP 範圍

第一版可玩版本必須包含：

1. 純 3D 足球場景。
2. Kinect v2 玩家偵測。
3. `Z < 2.5m` 最近玩家選取。
4. 雙手舉起 1.5 秒啟動。
5. 鎖定玩家 `TrackingID`。
6. 左右手映射為虛擬手套。
7. Sensitivity Multiplier。
8. 足球從 Z=15 隨機生成並往 Z=0 飛行。
9. 手套 Collider 擋球判定。
10. 擋球 +100、粒子、音效。
11. Z=-1 Trigger Plane 失球判定。
12. Miss UI、紅色閃爍、Combo reset。
13. 遊戲 Timer。
14. Score / Combo UI。
15. Game Over 後排行榜判定。
16. Top 10 排行榜儲存。
17. 進榜時 A-Z 虛擬鍵盤輸入名稱。
18. Hover 1.5 秒 Click。
19. 10 秒 Timeout 自動儲存。
20. 回到待機循環。

---

## 20. Polish / 後續擴充

- 更細緻的手套模型與動畫。
- 手套拖尾與發光材質。
- 足球旋轉、弧線球、火焰球。
- 擋球慢動作瞬間。
- Combo 等級稱號：Good / Great / Perfect / Super Save。
- 多種球速與假動作。
- 更完整的排行榜動畫。
- 展場營運設定面板。
- 離線 JSON 排行榜備份。
- 遠端排行榜或活動 API。

---

## 21. 風險與注意事項

### 21.1 Kinect 俯拍角度

Kinect v2 由 3.5m 高處俯拍，可能造成手部深度與高度映射不同於一般正面安裝，需要實機校正。

### 21.2 大螢幕映射

若沒有靈敏度乘數，玩家手部移動範圍不足以覆蓋 6m 寬畫面，會造成遊戲過難。

### 21.3 多人干擾

展場環境可能同時出現多位觀眾，因此必須鎖定 TrackingID，且只接受有效區域內最近玩家。

### 21.4 UI Hover 誤觸

NameInput 使用手套 Hover-to-Click，需加入：

- 1.5 秒確認。
- 清楚進度圈。
- Hover 目標切換時重置。
- 手套座標平滑。

### 21.5 物理碰撞穩定性

高速足球可能穿透手套 Collider，需考慮：

- Rigidbody Collision Detection 設為 Continuous。
- 適當放大手套 Collider。
- 使用 Trigger + 距離判斷作為補強。

---

## 22. 驗收標準

本版本完成時應符合：

- 玩家站在指定位置可被 Kinect 偵測。
- 玩家雙手舉起並維持 1.5 秒後能啟動遊戲。
- 遊戲畫面為純 3D 場景，不顯示真人去背影像。
- 左右虛擬手套能穩定跟隨玩家左右手。
- 手套移動範圍經靈敏度放大後可覆蓋主要防守區。
- 足球能從遠方生成並朝玩家飛來。
- 手套碰到足球時可正確計分並播放特效。
- 足球漏過手套後可正確判定 Miss / Goal。
- Score、Combo、Timer 正確更新。
- 遊戲結束後能判斷是否進入 Top 10。
- 進榜玩家可透過手套 Hover-to-Click 輸入最多 4 個字母。
- 10 秒逾時後會自動儲存名稱並顯示排行榜。
- 排行榜展示後可回到待機狀態，準備下一位玩家。
