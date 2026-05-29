# APM 守龍門 Unity Demo — 執行說明

## 架構
- **Python MediaPipe** 讀 webcam → 傳 UDP 到 `127.0.0.1:5005`
- **Unity PoseReceiver** 收包 → 暴露 `leftWrist01` / `rightWrist01`
- **HandFollow** 把 Hand_L / Hand_R 放到手腕對應 screen position
- **BallShooter** 每 3 秒發球 → `Ball.cs` 偵測與 Hand 碰撞 → `GameManager` 計分
- **ScoreUI** (IMGUI) 畫分數/時間/結算
- **AutoBootstrap** Play 後自動掛載 GameManager / ScoreUI / PoseReceiver，無需 Inspector 手動拖

## 執行步驟

### 1. 開 Python pose server
```bash
cd D:/unity/APM_Soccer_HighQuality_Demo
pip install mediapipe opencv-python  # 若未裝
python pose_server.py --show         # --show 會開個 debug window 畫 landmark
```
server 成功會印 `Streaming to 127.0.0.1:5005`。

### 2. Unity 按 Play
- 場景：`Assets/Scenes/FOOTBALL GUARD INTERACTIVE.unity`
- 無 webcam / 無 pose 時會自動 fallback 去滑鼠控制 Hand_R
- 按 **SPACE** 開局；60 秒結束後再按 SPACE 再玩
- 左上三格 chip 顯示：分數 / 擋到 / 剩餘時間
- 右下顯示 `● Pose Detected` 代表 UDP 收得到包

## 評級
| 分數 | 評級 |
|---|---|
| ≥ 400 | MVP |
| ≥ 250 | GOLD |
| ≥ 120 | SILVER |
| > 0   | BRONZE |

## Troubleshooting
- **Hand 無反應**：確認 Hand_L / Hand_R tag 已設為 `Hand` (AutoBootstrap 會嘗試自動設定)
- **波冇撞到**：確認 ballPrefab 有 Ball.cs + Rigidbody + Collider (isTrigger OK)
- **Port 5005 被佔**：改 `pose_server.py --port 5006` 並改 PoseReceiver.port 同步
- **Pose detection 飄**：加大 PoseReceiver.smoothing (0~1)

## 文件
- Scripts: `Assets/Scripts/{PoseReceiver, GameManager, Ball, ScoreUI, AutoBootstrap}.cs`
- HandFollow: `Assets/HandFollow.cs`
- Pose server: `pose_server.py`
