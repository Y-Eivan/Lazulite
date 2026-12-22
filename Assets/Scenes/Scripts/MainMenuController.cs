using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class MainMenuController : MonoBehaviour
{
    [SerializeField] string explorationScene = GameSession.MapScene; // first scene of a new run
    [SerializeField] Button continueButton;
    [SerializeField] Button newGameButton;
    [SerializeField] Button exitButton;
    [Tooltip("Opens the Settings page. Set by Lazulite > Add Settings Page to Main Menu.")]
    [SerializeField] Button settingsButton;
    [Tooltip("The same Settings page as the pause screen (Prefabs/SettingsPage.prefab), placed in this scene.")]
    [SerializeField] SettingsPageUI settingsPage;
    [SerializeField] TMP_Text statusText;
    [SerializeField] LoadingScreenUI loadingScreenPrefab;
    CanvasGroup menuButtons; // off while Settings is open, so arrow keys can't reach the buttons behind it
    bool starting;

    bool SettingsOpen => settingsPage != null && settingsPage.IsOpen;

    void Start()
    {
        if (continueButton == null)
        {
            GameObject found = GameObject.Find("ContinueButton");
            if (found != null) continueButton = found.GetComponent<Button>();
        }
        if (continueButton != null)
        {
            continueButton.onClick.AddListener(ContinueGame);
            continueButton.interactable = SaveSystem.HasSave;
        }

        // SETTINGS works once the page is in the scene (Lazulite > Add Settings Page to Main Menu).
        if (settingsButton != null && settingsPage != null)
        {
            settingsPage.gameObject.SetActive(false);
            Transform buttonRow = settingsButton.transform.parent;
            if (!buttonRow.TryGetComponent(out menuButtons)) menuButtons = buttonRow.gameObject.AddComponent<CanvasGroup>();
            settingsPage.Closed += () => menuButtons.interactable = true;
            settingsButton.onClick.AddListener(OpenSettings);
            settingsButton.interactable = true;
        }
        else if (settingsButton != null) settingsButton.interactable = false;
    }

    void Update()
    {
        // Esc closes an open dropdown first, then the Settings page (as on the pause screen).
        if (SettingsOpen && PressedBack()) settingsPage.Back();
    }

    public void OpenSettings()
    {
        if (starting || settingsPage == null) return;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        if (menuButtons != null) menuButtons.interactable = false;
        settingsPage.Open();
    }

    static bool PressedBack()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    // Loads the save file and resumes the run (on the map, or at a fight reward that was waiting).
    public void ContinueGame()
    {
        if (starting) return;
        RunSave save = SaveSystem.Load();
        if (save == null)
        {
            statusText.text = "The save file could not be read.";
            return;
        }
        if (loadingScreenPrefab == null)
        {
            statusText.text = "Assign the LoadingCanvas prefab first.";
            return;
        }
        SetStarting("Loading save...");
        GameSession.PendingLoad = save; // the run's GameSession is rebuilt from this in the next scene
        if (!LoadingScreenUI.TryLoadScene(loadingScreenPrefab, save.ResumeScene,
            resetSession: true, onFailure: RestoreMenu))
        {
            GameSession.PendingLoad = null;
            RestoreMenu("Loading could not start. Please try again.");
        }
    }

    void SetStarting(string message)
    {
        starting = true;
        newGameButton.interactable = false;
        exitButton.interactable = false;
        if (continueButton != null) continueButton.interactable = false;
        if (settingsButton != null) settingsButton.interactable = false;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        statusText.text = message;
    }

    public void NewGame()
    {
        if (starting) return;
        if (!Application.CanStreamedLevelBeLoaded(explorationScene))
        {
            statusText.text = "The map scene is missing from the build scene list.";
            Debug.LogError(statusText.text);
            return;
        }
        if (loadingScreenPrefab == null)
        {
            statusText.text = "Assign the LoadingCanvas prefab first.";
            return;
        }
        SetStarting("Starting...");
        GameSession.PendingLoad = null;
        if (!LoadingScreenUI.TryLoadScene(loadingScreenPrefab, explorationScene,
            resetSession: true, onFailure: RestoreMenu))
            RestoreMenu("Loading could not start. Please try again.");
    }

    void RestoreMenu(string message)
    {
        if (this == null) return;
        starting = false;
        GameSession.PendingLoad = null;
        newGameButton.interactable = true;
        exitButton.interactable = true;
        if (continueButton != null) continueButton.interactable = SaveSystem.HasSave;
        if (settingsButton != null) settingsButton.interactable = settingsPage != null;
        statusText.text = message;
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        statusText.text = "Exit closes the game in a build. Use Unity's Play button to stop this preview.";
#else
        Application.Quit();
#endif
    }
}
