using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Controls the official Figma Settings screen opened from the top-left gear icon
/// on the Pause screen. Applies Audio (Master / Music / SFX) and Video
/// (Fullscreen / Resolution / VSync) settings immediately and saves them to PlayerPrefs.
/// </summary>
public class BattleSettingsUI : MonoBehaviour
{
    private const string PREF_MASTER = "Lazulite_MasterVol";
    private const string PREF_MUSIC = "Lazulite_MusicVol";
    private const string PREF_SFX = "Lazulite_SfxVol";
    private const string PREF_VSYNC = "Lazulite_VSync";

    [Header("Navigation")]
    public Button btnClose;
    public BattleManager battleManager;

    [Header("Audio Sliders")]
    public Slider masterSlider;
    public Slider musicSlider;
    public Slider sfxSlider;
    public TextMeshProUGUI masterValueText;
    public TextMeshProUGUI musicValueText;
    public TextMeshProUGUI sfxValueText;

    [Header("Video Controls")]
    public Button btnFullscreenCycle;
    public TextMeshProUGUI fullscreenValueText;
    public Button btnResolutionCycle;
    public TextMeshProUGUI resolutionValueText;
    public Button btnVsyncCycle;
    public TextMeshProUGUI vsyncValueText;

    private static readonly FullScreenMode[] ScreenModes =
    {
        FullScreenMode.ExclusiveFullScreen,
        FullScreenMode.FullScreenWindow,
        FullScreenMode.Windowed
    };
    private static readonly string[] ScreenModeLabels = { "FULLSCREEN", "BORDERLESS", "WINDOWED" };
    private static readonly Vector2Int[] StandardResolutions =
    {
        new Vector2Int(1920, 1080),
        new Vector2Int(1600, 900),
        new Vector2Int(1280, 720)
    };

    private int currentModeIdx = 1;
    private int currentResIdx = 0;
    private bool vsyncOn = true;
    private bool listenersWired = false;
    private Action onClosedCallback;

    public bool IsOpen => gameObject.activeSelf;

    void Awake()
    {
        if (battleManager == null) battleManager = FindFirstObjectByType<BattleManager>();
        LoadSavedSettings();
        WireListeners();
    }

    void LoadSavedSettings()
    {
        float master = PlayerPrefs.GetFloat(PREF_MASTER, 1f);
        float music = PlayerPrefs.GetFloat(PREF_MUSIC, 0.8f);
        float sfx = PlayerPrefs.GetFloat(PREF_SFX, 0.85f);
        vsyncOn = PlayerPrefs.GetInt(PREF_VSYNC, 1) == 1;

        AudioListener.volume = master;
        if (battleManager != null && battleManager.sfxController != null)
            battleManager.sfxController.masterVolume = sfx;
        QualitySettings.vSyncCount = vsyncOn ? 1 : 0;

        if (masterSlider != null) masterSlider.SetValueWithoutNotify(Mathf.Round(master * 100f));
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(Mathf.Round(music * 100f));
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(Mathf.Round(sfx * 100f));

        // Match current screen mode
        currentModeIdx = 1;
        for (int i = 0; i < ScreenModes.Length; i++)
        {
            if (Screen.fullScreenMode == ScreenModes[i]) { currentModeIdx = i; break; }
        }
    }

    void WireListeners()
    {
        if (listenersWired) return;
        listenersWired = true;

        if (btnClose != null)
            btnClose.onClick.AddListener(Close);

        if (masterSlider != null)
            masterSlider.onValueChanged.AddListener(OnMasterChanged);
        if (musicSlider != null)
            musicSlider.onValueChanged.AddListener(OnMusicChanged);
        if (sfxSlider != null)
            sfxSlider.onValueChanged.AddListener(OnSfxChanged);

        if (btnFullscreenCycle != null)
            btnFullscreenCycle.onClick.AddListener(CycleFullscreen);
        if (btnResolutionCycle != null)
            btnResolutionCycle.onClick.AddListener(CycleResolution);
        if (btnVsyncCycle != null)
            btnVsyncCycle.onClick.AddListener(ToggleVsync);
    }

    public void Open(Action onClosed)
    {
        onClosedCallback = onClosed;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        WireListeners();
        LoadSavedSettings();
        RefreshLabels();
    }

    public void Close()
    {
        if (!gameObject.activeSelf) return;
        PlayBackSFX();
        PlayerPrefs.Save();
        gameObject.SetActive(false);
        onClosedCallback?.Invoke();
    }

    public void CloseImmediate()
    {
        gameObject.SetActive(false);
    }

    void OnMasterChanged(float val)
    {
        float norm = Mathf.Clamp01(val / 100f);
        AudioListener.volume = norm;
        PlayerPrefs.SetFloat(PREF_MASTER, norm);
        RefreshLabels();
    }

    void OnMusicChanged(float val)
    {
        float norm = Mathf.Clamp01(val / 100f);
        PlayerPrefs.SetFloat(PREF_MUSIC, norm);
        RefreshLabels();
    }

    void OnSfxChanged(float val)
    {
        float norm = Mathf.Clamp01(val / 100f);
        PlayerPrefs.SetFloat(PREF_SFX, norm);
        if (battleManager == null) battleManager = FindFirstObjectByType<BattleManager>();
        if (battleManager != null && battleManager.sfxController != null)
            battleManager.sfxController.masterVolume = norm;
        RefreshLabels();
    }

    void CycleFullscreen()
    {
        currentModeIdx = (currentModeIdx + 1) % ScreenModes.Length;
        Screen.fullScreenMode = ScreenModes[currentModeIdx];
        PlayMoveSFX();
        RefreshLabels();
    }

    void CycleResolution()
    {
        currentResIdx = (currentResIdx + 1) % StandardResolutions.Length;
        Vector2Int res = StandardResolutions[currentResIdx];
        Screen.SetResolution(res.x, res.y, ScreenModes[currentModeIdx]);
        PlayMoveSFX();
        RefreshLabels();
    }

    void ToggleVsync()
    {
        vsyncOn = !vsyncOn;
        QualitySettings.vSyncCount = vsyncOn ? 1 : 0;
        PlayerPrefs.SetInt(PREF_VSYNC, vsyncOn ? 1 : 0);
        PlayMoveSFX();
        RefreshLabels();
    }

    void RefreshLabels()
    {
        if (masterValueText != null && masterSlider != null)
            masterValueText.text = $"{Mathf.RoundToInt(masterSlider.value)}%";
        if (musicValueText != null && musicSlider != null)
            musicValueText.text = $"{Mathf.RoundToInt(musicSlider.value)}%";
        if (sfxValueText != null && sfxSlider != null)
            sfxValueText.text = $"{Mathf.RoundToInt(sfxSlider.value)}%";

        if (fullscreenValueText != null)
            fullscreenValueText.text = ScreenModeLabels[currentModeIdx];
        if (resolutionValueText != null)
        {
            Vector2Int res = StandardResolutions[currentResIdx];
            resolutionValueText.text = $"{res.x} x {res.y}";
        }
        if (vsyncValueText != null)
            vsyncValueText.text = vsyncOn ? "ON" : "OFF";
    }

    void PlayMoveSFX()
    {
        if (battleManager != null && battleManager.sfxController != null)
            battleManager.sfxController.PlayUIMove();
    }

    void PlayBackSFX()
    {
        if (battleManager != null && battleManager.sfxController != null)
            battleManager.sfxController.PlayUIBack();
    }
}
