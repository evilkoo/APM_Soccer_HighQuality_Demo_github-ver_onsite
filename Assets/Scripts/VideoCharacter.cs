using UnityEngine;
using UnityEngine.Video;

/// <summary>
/// Alpha 影片公仔 — 掛上去自動變 Quad，播放含 Alpha 通道的 WebM 影片。
/// 
/// 用法：
///   1. 建立空 GameObject → 掛呢個 Script
///   2. 拖入 videoFile（WebM VP8/VP9 Alpha 格式）
///   3. 加入 VisualStateManager 管理 SetActive → 自動觸發播放 / 停止
/// 
/// 【禁止】：此 Script 不修改 transform.position（遵守場景物件位置規則）
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(VideoPlayer))]
public class VideoCharacter : MonoBehaviour
{
    [Header("影片設定")]
    [SerializeField] VideoClip videoFile;
    [SerializeField] bool isLoop = true;

    [Header("啟用控制")]
    [Tooltip("OnEnable 時自動播放（配合 VisualStateManager SetActive 使用）")]
    [SerializeField] bool playOnEnable = true;

    [Header("視覺")]
    [Tooltip("永遠面向 Main Camera（只改 rotation，不動 position）")]
    [SerializeField] bool billboard = true;

    MeshFilter _meshFilter;
    MeshRenderer _meshRenderer;
    VideoPlayer _videoPlayer;
    Camera _cam;

    // ──────────────────────────────────────────────────────────────
    // Editor Reset（首次掛上腳本時自動呼叫，設定預設組件）
    // ──────────────────────────────────────────────────────────────
    void Reset()
    {
        SetupComponents();
    }

    // ──────────────────────────────────────────────────────────────
    // Runtime 初始化
    // ──────────────────────────────────────────────────────────────
    void Awake()
    {
        SetupComponents();

        // 建立 runtime 透明 Material（不污染 Assets，只存在記憶體中）
        var mat = new Material(Shader.Find("Unlit/Transparent"));
        _meshRenderer.material = mat;

        // VideoPlayer 輸出到 Material 的 _MainTex
        _videoPlayer.renderMode = VideoRenderMode.MaterialOverride;
        _videoPlayer.targetMaterialRenderer = _meshRenderer;
        _videoPlayer.targetMaterialProperty = "_MainTex";
        _videoPlayer.isLooping = isLoop;
        _videoPlayer.playOnAwake = false;
        _videoPlayer.skipOnDrop = true;
        _videoPlayer.audioOutputMode = VideoAudioOutputMode.None;

        if (videoFile != null)
            _videoPlayer.clip = videoFile;

        _cam = Camera.main;
    }

    // ──────────────────────────────────────────────────────────────
    // 狀態同步：SetActive → OnEnable/OnDisable → Play/Stop
    // ──────────────────────────────────────────────────────────────
    void OnEnable()
    {
        if (playOnEnable && _videoPlayer != null)
            _videoPlayer.Play();
    }

    void OnDisable()
    {
        if (_videoPlayer != null)
            _videoPlayer.Stop();
    }

    // ──────────────────────────────────────────────────────────────
    // Billboard — 只改 rotation，絕對不動 position
    // ──────────────────────────────────────────────────────────────
    void LateUpdate()
    {
        if (!billboard || _cam == null) return;

        Vector3 dir = transform.position - _cam.transform.position;
        if (dir.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
    }

    // ──────────────────────────────────────────────────────────────
    // 公用 API — 可從其他 Script 呼叫
    // ──────────────────────────────────────────────────────────────
    public void SetClip(VideoClip clip)
    {
        videoFile = clip;
        if (_videoPlayer != null) _videoPlayer.clip = clip;
    }

    // ──────────────────────────────────────────────────────────────
    // 內部：抓/設定組件，Reset() 同 Awake() 共用
    // ──────────────────────────────────────────────────────────────
    void SetupComponents()
    {
        _meshFilter = GetComponent<MeshFilter>();
        _meshRenderer = GetComponent<MeshRenderer>();
        _videoPlayer = GetComponent<VideoPlayer>();

        // 設定 Quad mesh（利用 Unity 內建資源）
        if (_meshFilter != null && _meshFilter.sharedMesh == null)
        {
            _meshFilter.sharedMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        }
    }
}
