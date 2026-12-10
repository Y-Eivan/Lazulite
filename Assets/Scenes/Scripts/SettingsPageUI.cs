using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Full-screen Settings page (Prefabs/SettingsPage.prefab). Opened from the pause screen; can also be
// placed in the main menu later. Every change is applied and saved immediately through GameSettings.
public class SettingsPageUI : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] Slider masterSlider;
    [SerializeField] Slider musicSlider;
    [SerializeField] Slider sfxSlider;
    [SerializeField] TMP_Text masterValue;
    [SerializeField] TMP_Text musicValue;
    [SerializeField] TMP_Text sfxValue;

    [Header("Video")]
    [SerializeField] TMP_Dropdown fullscreenDropdown;
    [SerializeField] TMP_Dropdown resolutionDropdown;
    [SerializeField] TMP_Dropdown vsyncDropdown;

    [Header("Page")]
    [SerializeField] ScrollRect scroll;

    static readonly FullScreenMode[] Modes =
        { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };
    static readonly string[] ModeNames = { "FULLSCREEN", "BORDERLESS", "WINDOWED" };

    readonly List<Vector2Int> resolutions = new List<Vector2Int>();
    bool listening;

    public bool IsOpen => gameObject.activeSelf;
    public event System.Action Closed;

    void Awake()
    {
        Listen();
    }

    void Listen()
    {
        if (listening) return;
        listening = true;
        masterSlider.onValueChanged.AddListener(v => { GameSettings.MasterVolume = v / 100f; RefreshLabels(); });
        musicSlider.onValueChanged.AddListener(v => { GameSettings.MusicVolume = v / 100f; RefreshLabels(); });
        sfxSlider.onValueChanged.AddListener(v => { GameSettings.SfxVolume = v / 100f; RefreshLabels(); });
        fullscreenDropdown.onValueChanged.AddListener(SetFullscreen);
        resolutionDropdown.onValueChanged.AddListener(SetResolution);
        vsyncDropdown.onValueChanged.AddListener(i => GameSettings.VSync = i == 0);
    }

    public void Open()
    {
        gameObject.SetActive(true);
        Listen();
        Refresh();
        if (scroll != null) scroll.verticalNormalizedPosition = 1f;
    }

    public void Close()
    {
        if (!IsOpen) return;
        HideDropdowns();
        GameSettings.Save();
        gameObject.SetActive(false);
        Closed?.Invoke();
    }

    // Esc/Back: close an open dropdown list first, then the page.
    public void Back()
    {
        if (HideDropdowns()) return;
        Close();
    }

    bool HideDropdowns()
    {
        bool any = false;
        foreach (TMP_Dropdown dropdown in new[] { fullscreenDropdown, resolutionDropdown, vsyncDropdown })
        {
            if (dropdown == null || !dropdown.IsExpanded) continue;
            dropdown.Hide();
            any = true;
        }
        return any;
    }

    void Refresh()
    {
        masterSlider.SetValueWithoutNotify(Mathf.Round(GameSettings.MasterVolume * 100f));
        musicSlider.SetValueWithoutNotify(Mathf.Round(GameSettings.MusicVolume * 100f));
        sfxSlider.SetValueWithoutNotify(Mathf.Round(GameSettings.SfxVolume * 100f));
        RefreshLabels();

        fullscreenDropdown.ClearOptions();
        fullscreenDropdown.AddOptions(new List<string>(ModeNames));
        int mode = System.Array.IndexOf(Modes, Screen.fullScreenMode);
        fullscreenDropdown.SetValueWithoutNotify(mode < 0 ? 2 : mode);

        resolutions.Clear();
        var names = new List<string>();
        foreach (Resolution r in Screen.resolutions)
        {
            var size = new Vector2Int(r.width, r.height);
            if (resolutions.Contains(size)) continue;
            resolutions.Add(size);
        }
        var current = new Vector2Int(Screen.width, Screen.height);
        if (!resolutions.Contains(current)) resolutions.Add(current);
        resolutions.Sort((a, b) => b.x != a.x ? b.x.CompareTo(a.x) : b.y.CompareTo(a.y));
        foreach (Vector2Int size in resolutions) names.Add(size.x + "X" + size.y);
        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(names);
        resolutionDropdown.SetValueWithoutNotify(resolutions.IndexOf(current));

        vsyncDropdown.ClearOptions();
        vsyncDropdown.AddOptions(new List<string> { "ON", "OFF" });
        vsyncDropdown.SetValueWithoutNotify(GameSettings.VSync ? 0 : 1);
    }

    void RefreshLabels()
    {
        masterValue.text = Mathf.RoundToInt(masterSlider.value).ToString("000");
        musicValue.text = Mathf.RoundToInt(musicSlider.value).ToString("000");
        sfxValue.text = Mathf.RoundToInt(sfxSlider.value).ToString("000");
    }

    // Window mode and resolution only change in a built game, not in the Unity editor.
    void SetFullscreen(int index)
    {
        Screen.fullScreenMode = Modes[Mathf.Clamp(index, 0, Modes.Length - 1)];
    }

    void SetResolution(int index)
    {
        if (index < 0 || index >= resolutions.Count) return;
        Screen.SetResolution(resolutions[index].x, resolutions[index].y, Screen.fullScreenMode);
    }

    void OnDisable() { GameSettings.Save(); }
}
