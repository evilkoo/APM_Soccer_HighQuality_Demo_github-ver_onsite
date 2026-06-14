# Glove Tuner — 統一手部追蹤調校

## Objective
建立**單一 component `GloveTuner`** 喺一個 GameObject 上，集中所有左右手套追蹤 / 映射 / mirror 參數，自動 push 去兩隻 HandFollow。**用家只調一處，兩隻手套即時同步**，解決「右手完全唔對 + 兩手分開調太煩」嘅死症。

## Root Cause（睇完 code 後確診）
1. `AutoBootstrap.SetupHand` 對每隻手套 `if (!hf.autoConfigured)` → 一旦 user tuned 過就**永遠唔再 sync**。所以你 L 同 R 嘅 HandFollow Inspector **可能根本唔同值**。
2. PoseReceiver 有 `mirrorKinectHorizontal` + `swapKinectHands`；HandFollow 每隻又有自己 `mirrorX` → **3 層 mirror 互疊**，極難 debug。
3. HandFollow 有 30+ 個 tuning fields，其中 `useOnsiteCalibration` / `useGoalBoundingBox` / `zToYCompensation` / `mirrorX` / `boundingBoxFlipX/Y` 等核心 6-8 個先真正影響現場感應。

## Changes
- `Assets/Scripts/GloveTuner.cs` — (create) 新單一控制中心
- `Assets/Scripts/HandFollow.cs` — 唔改邏輯，淨係加 1 個 public method `ApplyTuning(...)`（safe broadcast 用）
- `Assets/Scripts/AutoBootstrap.cs` — 加一行喺 `Boot()` 尾，自動 ensure `_GloveTuner` GameObject 存在
- HandFollow / PoseReceiver 唔需要 disable，全部 keep 原狀

## Relevant Assets and Quirks
- HandFollow 已有完整 onsite 補償系統（`useOnsiteCalibration`、`useGoalBoundingBox`、`zToYCompensation`、`onsiteVerticalReachScale`），用 GloveTuner 統一 push 落去就夠
- `autoConfigured` lock 仍然保留 — GloveTuner 嘅 push 行喺 LateUpdate，每 frame 都 override，不受 lock 影響
- 兩隻 glove GameObject：`Markus B. Glove Rig.001_20` (Left) + `Markus B. Glove Rig.002_35` (Right)
- 場景中文件路徑：HandFollow 喺 `Assets/HandFollow.cs`，PoseReceiver 喺 `Assets/Scripts/PoseReceiver.cs`

## GloveTuner.cs（精華 — 用家只睇呢 8 個掣）
```csharp
[Header("● Mirror / Swap (一鍵搞掂)")]
public bool mirrorX = true;              // push 去兩隻手套 + PoseReceiver
public bool swapHands = false;           // push 去 PoseReceiver.swapKinectHands

[Header("● 龍門框直接映射")]
public bool useGoalBoundingBox = true;
public bool flipY = true;                // 上下倒轉
public bool flipX = false;               // 左右倒轉 (rare，mirrorX 通常已夠)

[Header("● 高炒補償")]
public bool useOnsiteCalibration = true;
[Range(0f, 5f)] public float zToYCompensation = 2.5f;
[Range(0.5f, 5f)] public float verticalReachScale = 1.5f;
[Range(1f, 30f)] public float trackingSmoothing = 15f;

[Header("● 右手獨立微調 (醫左高右低)")]
public Vector2 rightHandOffset01 = Vector2.zero;   // ±0.05 微調
```

每 LateUpdate：
```csharp
foreach (var hf in HandFollow.ActiveHands) {
    hf.mirrorX = mirrorX;
    hf.useGoalBoundingBox = useGoalBoundingBox;
    hf.boundingBoxFlipY = flipY;
    hf.boundingBoxFlipX = flipX;
    hf.useOnsiteCalibration = useOnsiteCalibration;
    // ... 透過新加嘅 ApplyTuning() 推 private fields
}
PoseReceiver.Instance.swapKinectHands = swapHands;
PoseReceiver.Instance.mirrorKinectHorizontal = mirrorX;
```

`rightHandOffset01` 醫你「左手高右低」：只加去 Side.Right 嘅 normalized output，唔影響左手。

## Steps
- [ ] 1. 喺 `Assets/HandFollow.cs` 加 public method `ApplyTuning(float zToY, float vReach, float smooth, Vector2? rightOffsetForThisSide)` — 將 `zToYCompensation`/`onsiteVerticalReachScale`/`trackingSmoothing` 私有欄位提升或加 public setter；右手 offset 喺 `Update()` 入面 ApplyOnsiteCompensation 之後加上去 [depends: none]
- [ ] 2. 建立 `Assets/Scripts/GloveTuner.cs` — 上面精華嘅完整 MonoBehaviour，含 LateUpdate 廣播 + `[ContextMenu]` 「Reset to onsite defaults」 [depends: 1]
- [ ] 3. 喺 `AutoBootstrap.Boot()` 尾加 1 行：`FindOrCreate("_GloveTuner")` + `EnsureComp<GloveTuner>()` [depends: 2]
- [ ] 4. 用戶 Play → Hierarchy 揀 `_GloveTuner` → Inspector 8 個掣調校（兩隻手即時同步）[depends: 3]
- [ ] 5. 用戶現場順序試：① `mirrorX` ② `flipY` ③ `zToYCompensation`(2.5→3.5) ④ `rightHandOffset01`(0, +0.05 升高右手) [depends: 4]

## Verify
- Console 應該見到 1 次 `[GloveTuner] Broadcasting to 2 HandFollow components` log
- Inspector 改 `mirrorX` → 兩隻手套即刻同時翻轉（唔再要逐隻改）
- 改 `rightHandOffset01.y = +0.05` → 淨係右手套向上少少（測試左高右低修正）
- 改 `flipY` → 兩手套上下同時翻轉
- 改 `zToYCompensation` → 兩手套舉高範圍同步擴大
- Stop Play 後值會記住（serialize 在 GloveTuner 上，唔受 HandFollow 嘅 autoConfigured lock 影響）

## 回退（10 秒）
Hierarchy 揀 `_GloveTuner` → Inspector 右上 ⋮ → Remove Component。HandFollow 同 PoseReceiver 即刻變返自己嘅原值。
