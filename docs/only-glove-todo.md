# ONLY GLOVE VER - Current Progress and Todo

## Scope

This document only tracks the `ONLY GLOVE VER` defined in `docs/smart-goal-keeper-gdd.md`.
It does not cover mixed reality, full-body player rendering, or non-glove variants.

## Current Snapshot

The project already contains a playable prototype loop, but it is not yet aligned with the full GDD target.

Existing implementation found:

- `Assets/Scripts/GameManager.cs`
  - Has core game states: `AttractReady`, `Playing`, `ScoreCheck`, `NameInput`, `ResultShow`.
  - Has ready-pose hold logic, round timer, score/combo/saves/misses tracking.
  - `NameInput` and leaderboard are still placeholder-level.
- `Assets/HandFollow.cs`
  - Glove movement exists.
  - Uses `PoseReceiver` normalized wrist data.
  - Includes horizontal/vertical gain, smoothing, mirror mode, goal-space mapping, wrist roll.
  - This is closer to webcam / MediaPipe style input than Kinect v2 body tracking.
- `Assets/Scripts/PoseReceiver.cs`
  - Receives UDP pose data from `pose_server.py`.
  - Provides wrist and elbow positions, smoothing, visibility state.
  - No Kinect v2 player selection, no tracking ID lock.
- `Assets/BallShooter.cs`
  - Ball spawning and difficulty ramp already exist.
  - Supports shot variety, arc velocity, spin/gold ball variants.
- `Assets/Scripts/Ball.cs`
  - Ball-hand collision scoring exists.
  - Ball destruction currently also drives miss counting through `OnDestroy` if not blocked.
- `Assets/Scripts/ScoreUI.cs`
  - HUD exists for score, timer, combo, ready overlay, result overlay.
- `Assets/Scripts/SaveFX.cs`
  - Save flash, popup, combo feedback exist.

## Progress Assessment

### Already in place

- [x] 3D glove-based presentation exists.
- [x] Basic attract/ready to playing flow exists.
- [x] Hold-to-start logic exists.
- [x] Glove follow logic exists.
- [x] Sensitivity/gain tuning exists.
- [x] Ball spawning exists.
- [x] Save scoring exists.
- [x] Miss counting exists in prototype form.
- [x] Score / timer / combo UI exists.
- [x] Basic feedback VFX exists.

### Partially done or not aligned with GDD

- [ ] Input source is aligned to Kinect v2 tracking.
- [ ] Valid player zone logic (`Z < 2.5m`) is implemented.
- [ ] Nearest-player selection is implemented.
- [ ] Locked player `TrackingID` flow is implemented.
- [ ] Left/right glove mapping is verified against final hardware setup.
- [ ] Explicit miss plane at `Z = -1` is implemented as its own clear system.
- [ ] Name input is real hover-to-click UI instead of placeholder.
- [ ] Top 10 leaderboard storage and ranking logic are implemented.
- [ ] End-to-end arcade loop matches GDD.

## Gap Between Current Build and GDD

### 1. Tracking layer gap

GDD expects Kinect v2 player tracking with nearest-player filtering and tracking lock.
Current build uses UDP pose input from `pose_server.py` through `PoseReceiver`.

Impact:

- Ready detection works only at a prototype level.
- No concept of multi-player interference handling.
- No hardware-accurate `Z` filtering.

### 2. Gameplay loop gap

The prototype can already start, move gloves, shoot balls, score, and end rounds.
But the later GDD loop is still incomplete:

- `ScoreCheck` is minimal.
- `NameInput` is placeholder only.
- `ResultShow` is not a real ranking screen.

### 3. Miss logic gap

GDD specifies a dedicated miss trigger plane behind the gloves.
Current ball script counts a miss when an unblocked ball gets destroyed.

Impact:

- Miss timing may not exactly match the intended rule.
- It is harder to reason about miss conditions cleanly.

## Recommended Implementation Order

This is the recommended todo order for the next implementation phase.

### Phase 0 - Kinect SDK / Plugin Compile Fix

- [ ] Install Kinect for Windows v2 SDK on the target machine.
- [ ] Import the official Unity package from `Assets/KinectForWindows_UnityPro_2.0.1410/ReadMe.txt` instructions.
- [ ] Verify `Windows.Kinect` resolves correctly inside Unity.
- [ ] Keep Kinect sample scripts behind `KINECT_UNITY_PLUGIN` so the glove-only project can still compile when the plugin is absent.
- [ ] Clear all compile blockers before gameplay work resumes.

### Phase 1 - Core glove-only gameplay lock-in

- [ ] Verify and tune glove movement against final display space.
- [ ] Decide whether this version will stay on `PoseReceiver` or be migrated to real Kinect v2 input after compile is unblocked.
- [ ] If staying on current input temporarily, document it clearly as prototype input mode.
- [ ] Add a dedicated miss trigger plane instead of relying on ball destruction side effects.
- [ ] Verify that all hand colliders are tagged and sized correctly for stable blocking.
- [ ] Tune ball speed, interval, and hit reliability for fair gameplay.

### Phase 2 - GDD alignment for start logic

- [ ] Implement valid player zone rules.
- [ ] Implement nearest-player selection.
- [ ] Implement player lock / release lifecycle.
- [ ] Replace current generic ready pose check with the final activation logic required by hardware setup.

### Phase 3 - End-of-round systems

- [ ] Implement real `ScoreCheck` ranking decision.
- [ ] Implement Top 10 persistent leaderboard.
- [ ] Implement four-letter player name input.
- [ ] Implement hover-to-click with 1.5 second dwell.
- [ ] Implement 10-second timeout and default `AAAA` fallback.

### Phase 4 - Polish and operations

- [ ] Add clearer save / miss audio feedback.
- [ ] Add more obvious ready-state glove guidance.
- [ ] Add operator-facing tuning values for sensitivity, clamp, and ball difficulty.
- [ ] Add recovery logic for tracking loss.
- [ ] Test full idle -> play -> result -> attract loop.

## Practical Current Status

If the goal is to ship the next useful step quickly, the project should not branch into leaderboard or UI polish first.
The highest-priority work is now:

1. Unblock Unity compile by resolving the Kinect SDK / Unity package dependency.
2. Confirm the glove movement and blocking feel correct.
3. Clean up miss detection into an explicit gameplay rule.
4. Decide the final tracking source: `PoseReceiver prototype` vs `Kinect v2 production`.

Without compile stability, later gameplay work will keep stalling on toolchain errors instead of real glove iteration.

## Suggested Next Action

Recommended immediate implementation target:

- First finish the Kinect compile unblock pass:
  - guard sample scripts so missing plugin does not break the glove-only build
  - verify Unity console is clean enough to continue gameplay work
  - import the official Kinect Unity package later when moving from prototype input to production hardware input
- Then build a clean glove-only MVP pass that focuses only on:
  - ready start
  - glove mapping
  - ball spawn
  - save / miss
  - score / combo / timer

Defer these until after that pass is stable:

- leaderboard
- name input
- final result screen polish
- advanced shot polish

## File References Reviewed

- `docs/smart-goal-keeper-gdd.md`
- `Assets/HandFollow.cs`
- `Assets/Scripts/PoseReceiver.cs`
- `Assets/Scripts/GameManager.cs`
- `Assets/BallShooter.cs`
- `Assets/Scripts/Ball.cs`
- `Assets/Scripts/ScoreUI.cs`
- `Assets/Scripts/SaveFX.cs`
