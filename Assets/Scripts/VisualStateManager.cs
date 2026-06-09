using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 場景指揮員（方案 C — 三層同步）
/// 
/// Layer 1 — Editor 預覽鏡像（唔污染場景檔）
///   Inspector 改 previewState → 物件即時反映，不寫入場景（不 mark dirty）
///   enablePreview 預設關閉，勾選先生效。
///
/// Layer 2 — Runtime Coroutine 暴力重啟
///   㩒 Play → Awake 強制全熄 → Start/Update 改 State → 協程「熄→等一幀→著」
///   確保 OnEnable / SpriteLoopDancer / VideoCharacter 100% 觸發。
///
/// Layer 3 — Stop 自動還原（場景乾淨）
///   偵測到 Playmode 結束 → 全部管理物件 SetActive(false)
///   㩒 Stop 後場景永遠回到「全熄」乾淨狀態。
///
/// ★ 正確工作流：只改 previewState dropdown，唔要手動撳 Hierarchy checkbox ★
/// </summary>
public class VisualStateManager : MonoBehaviour
{
    [System.Serializable]
    public struct ObjectTransformState
    {
        [Tooltip("要控制的 GameObject")]
        public GameObject targetObject;

        [Tooltip("SetActive 狀態")]
        public bool activeState;

        [Tooltip("localPosition（留 0,0,0 表示不移動）")]
        public Vector3 localPosition;

        [Tooltip("localScale（留 1,1,1 表示不縮放）")]
        public Vector3 localScale;
    }

    [System.Serializable]
    public struct GameStateVisuals
    {
        [Tooltip("觸發此組設定的 GameManager 狀態")]
        public GameManager.State triggerState;

        [Tooltip("該狀態下要套用的 GameObject 設定清單")]
        public ObjectTransformState[] transformSettings;
    }

    [Header("狀態視覺設定 (每個狀態可加多個物件)")]
    public GameStateVisuals[] stateVisualSettings;

#if UNITY_EDITOR
    [Header("Editor Preview — 只改呢個 dropdown，唔好手動郁 Hierarchy")]
    [Tooltip("勾選後，改 previewState 場景物件即時反映（不寫入場景檔）")]
    public bool enablePreview = false;

    [Tooltip("喺 Inspector 改呢個值，場景物件即時跟住動（只喺非 Play 模式生效）")]
    public GameManager.State previewState = GameManager.State.AttractReady;
#endif

    readonly HashSet<GameObject> _allManagedObjects = new HashSet<GameObject>();
    GameManager.State _prevState = (GameManager.State)(-1);
    Coroutine _applyCoroutine;

    // ──────────────────────────────────────────────────────────────
    // 建立全域物件清單
    // ──────────────────────────────────────────────────────────────
    void BuildManagedObjectsList()
    {
        _allManagedObjects.Clear();
        if (stateVisualSettings == null) return;
        foreach (var sv in stateVisualSettings)
        {
            if (sv.transformSettings == null) continue;
            foreach (var ts in sv.transformSettings)
                if (ts.targetObject != null)
                    _allManagedObjects.Add(ts.targetObject);
        }
    }

    // ──────────────────────────────────────────────────────────────
    // Layer 3：偵測 Stop → 全部熄滅
    // ──────────────────────────────────────────────────────────────
#if UNITY_EDITOR
    void OnEnable()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    void OnDisable()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
    }

    void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        // 離開 Playmode（Enter EditMode = Stop 後一刻）→ 全部熄滅
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            BuildManagedObjectsList();
            foreach (var go in _allManagedObjects)
                if (go != null) go.SetActive(false);
        }
    }
#endif

    void OnApplicationQuit()
    {
        // Build 版本退出時也清乾淨
        foreach (var go in _allManagedObjects)
            if (go != null) go.SetActive(false);
    }

    // ──────────────────────────────────────────────────────────────
    // Layer 2 Runtime：Awake 強制全熄，Start 再按 state 重啟
    // ──────────────────────────────────────────────────────────────
    void Awake()
    {
        BuildManagedObjectsList();
        // 強制全熄 — 無視 Editor 留低嘅任何 active 狀態
        foreach (var go in _allManagedObjects)
            if (go != null) go.SetActive(false);
    }

    void Start()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        _prevState = gm.state;
        TriggerApply(gm.state);
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;
        if (gm.state == _prevState) return;
        _prevState = gm.state;
        TriggerApply(gm.state);
    }

    void TriggerApply(GameManager.State state)
    {
        if (_applyCoroutine != null) StopCoroutine(_applyCoroutine);
        _applyCoroutine = StartCoroutine(ApplyWithReactivate(state));
    }

    /// <summary>
    /// 協程：先熄全場 → 等一幀 → 開指定物件。
    /// 一幀間隔確保 Unity 完成 Disable 生命週期，下一幀 Enable 時 OnEnable 必定重新執行。
    /// </summary>
    IEnumerator ApplyWithReactivate(GameManager.State state)
    {
        // Step 1：全部熄
        foreach (var go in _allManagedObjects)
            if (go != null) go.SetActive(false);

        // 等一幀
        yield return null;

        // Step 2：套當前 state
        if (stateVisualSettings == null) yield break;
        foreach (var sv in stateVisualSettings)
        {
            if (sv.triggerState != state) continue;
            if (sv.transformSettings == null) continue;
            foreach (var ts in sv.transformSettings)
            {
                if (ts.targetObject == null) continue;
                ts.targetObject.SetActive(ts.activeState);
                ts.targetObject.transform.localPosition = ts.localPosition;
                ts.targetObject.transform.localScale =
                    (ts.localScale == Vector3.zero) ? Vector3.one : ts.localScale;
            }
        }
    }

    // ──────────────────────────────────────────────────────────────
    // Layer 1 Editor 預覽鏡像（唔污染場景檔）
    // ──────────────────────────────────────────────────────────────
#if UNITY_EDITOR
    void OnValidate()
    {
        if (Application.isPlaying) return;

        EditorApplication.delayCall += () =>
        {
            if (this == null) return;
            if (!enablePreview)
            {
                // enablePreview 關閉時：清空所有預覽顯示（全部熄）
                BuildManagedObjectsList();
                foreach (var go in _allManagedObjects)
                    if (go != null) go.SetActive(false);
                return;
            }

            BuildManagedObjectsList();

            // 先熄全場
            foreach (var go in _allManagedObjects)
                if (go != null) go.SetActive(false);

            // 套 previewState（唔 mark dirty，純視覺預覽）
            if (stateVisualSettings == null) return;
            foreach (var sv in stateVisualSettings)
            {
                if (sv.triggerState != previewState) continue;
                if (sv.transformSettings == null) continue;
                foreach (var ts in sv.transformSettings)
                {
                    if (ts.targetObject == null) continue;
                    ts.targetObject.SetActive(ts.activeState);
                    ts.targetObject.transform.localPosition = ts.localPosition;
                    ts.targetObject.transform.localScale =
                        (ts.localScale == Vector3.zero) ? Vector3.one : ts.localScale;
                }
            }
        };
    }

    // 右掣 component → 一鍵清除所有預覽
    [ContextMenu("Clear Preview — 全部熄滅")]
    void ClearPreview()
    {
        enablePreview = false;
        BuildManagedObjectsList();
        foreach (var go in _allManagedObjects)
            if (go != null) go.SetActive(false);
        Debug.Log("[VisualStateManager] 預覽清除，所有管理物件已 SetActive(false)");
    }
#endif
}
