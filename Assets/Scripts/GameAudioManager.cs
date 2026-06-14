using UnityEngine;

/// <summary>
/// 統一音效管理器 — APM Goal Keeper
/// 
/// 音效對應：
///   待機 (AttractReady)  : bgMusic 正常音量 loop
///   開始遊戲 (Countdown) : bgMusic 半音量 loop + 一聲哨子
///   撲波 (Save)          : sfxSave
///   撲空 (Miss)          : sfxMiss
///   時間夠 (RoundEnd)    : sfxFullTime（三聲哨子）
///   出 Score (Result)    : bgMusic 半音量 loop + sfxCheer
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class GameAudioManager : MonoBehaviour
{
    public static GameAudioManager Instance { get; private set; }

    [Header("BGM")]
    public AudioClip bgMusic;
    [Range(0f, 1f)] public float bgMusicFullVolume  = 1.0f;
    [Range(0f, 1f)] public float bgMusicHalfVolume  = 0.5f;

    [Header("SFX")]
    public AudioClip sfxWhistleStart;   // 01 開波吹哨
    public AudioClip sfxKick;           // 02 踢波
    public AudioClip sfxSave;           // 03 撲到波
    public AudioClip sfxMiss;           // 04 撲空
    public AudioClip sfxFullTime;       // 05 完場吹哨
    public AudioClip sfxCheer;          // 06 歡呼聲

    // ── 內部 AudioSource ──────────────────────────────────────────
    AudioSource _bgSource;   // loop BGM
    AudioSource _sfxSource;  // one-shot SFX

    GameManager.State _prevState = GameManager.State.AttractReady;

    // ─────────────────────────────────────────────────────────────
    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // 第一個 AudioSource 做 BGM loop
        _bgSource = GetComponent<AudioSource>();
        _bgSource.loop         = true;
        _bgSource.playOnAwake  = false;
        _bgSource.spatialBlend = 0f;   // 強制 2D
        _bgSource.volume       = bgMusicFullVolume;

        // 第二個做 SFX one-shot（動態加，確保唔會撞到 Inspector 上的 AudioSource）
        // 先搵有冇多餘的 AudioSource 可以重用
        var allSrc = GetComponents<AudioSource>();
        _sfxSource = allSrc.Length >= 2 ? allSrc[1] : gameObject.AddComponent<AudioSource>();
        _sfxSource.loop         = false;
        _sfxSource.playOnAwake  = false;
        _sfxSource.spatialBlend = 0f;   // 強制 2D
        _sfxSource.clip         = null;
    }

    void Start()
    {
        // 待機：BGM 正常音量（直接播，唔等 GameManager）
        if (bgMusic != null)
        {
            _bgSource.clip         = bgMusic;
            _bgSource.volume       = bgMusicFullVolume;
            _bgSource.loop         = true;
            _bgSource.spatialBlend = 0f;
            _bgSource.Play();
            Debug.Log($"[GameAudio] BGM Play() called. isPlaying={_bgSource.isPlaying}, volume={_bgSource.volume}, clip={bgMusic.name}, AudioListener.volume={AudioListener.volume}, AudioListener.pause={AudioListener.pause}");
        }
        else
        {
            Debug.LogError("[GameAudio] bgMusic is NULL — clip not assigned!");
        }
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null) return;

        if (gm.state == _prevState) return;
        var prev = _prevState;
        _prevState = gm.state;

        switch (gm.state)
        {
            case GameManager.State.AttractReady:
                // 返回待機：BGM 正常音量
                PlayBGM(bgMusicFullVolume);
                break;

            case GameManager.State.Calibrating:
                // 校準期間：BGM 半音量（靜靜等）
                SetBGMVolume(bgMusicHalfVolume);
                break;

            case GameManager.State.Countdown:
                // 開始遊戲：BGM 半音量 + 一聲哨子
                SetBGMVolume(bgMusicHalfVolume);
                PlaySFX(sfxWhistleStart);
                break;

            case GameManager.State.Playing:
                // 遊戲中：BGM 半音量（已在 Countdown 設好，保持）
                SetBGMVolume(bgMusicHalfVolume);
                break;

            case GameManager.State.ScoreCheck:
                // 時間夠：三聲哨子，BGM 暫停
                StopBGM();
                PlaySFX(sfxFullTime);
                break;

            case GameManager.State.ResultShow:
                // 出 Score：BGM 半音量 + 歡呼聲
                PlayBGM(bgMusicHalfVolume);
                PlaySFX(sfxCheer);
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Public API（供 Ball.cs / SaveFX.cs 呼叫）
    // ─────────────────────────────────────────────────────────────

    /// <summary>撲到波時呼叫</summary>
    public void OnSave()  => PlaySFX(sfxSave);

    /// <summary>撲空時呼叫</summary>
    public void OnMiss()  => PlaySFX(sfxMiss);

    /// <summary>踢波時呼叫（BallShooter 可選用）</summary>
    public void OnKick()  => PlaySFX(sfxKick);

    // ─────────────────────────────────────────────────────────────
    // 內部 helpers
    // ─────────────────────────────────────────────────────────────
    void PlayBGM(float volume)
    {
        if (bgMusic == null) return;
        _bgSource.clip   = bgMusic;
        _bgSource.volume = volume;
        if (!_bgSource.isPlaying) _bgSource.Play();
        else _bgSource.volume = volume;
    }

    void SetBGMVolume(float volume)
    {
        _bgSource.volume = volume;
        if (bgMusic != null && !_bgSource.isPlaying)
        {
            _bgSource.clip = bgMusic;
            _bgSource.Play();
        }
    }

    void StopBGM()
    {
        _bgSource.Stop();
    }

    void PlaySFX(AudioClip clip)
    {
        if (clip == null) return;
        _sfxSource.PlayOneShot(clip);
    }
}
