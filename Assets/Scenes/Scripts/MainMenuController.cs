using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] string explorationScene = GameSession.MapScene; // first scene of a new run
    [SerializeField] Button newGameButton;
    [SerializeField] Button exitButton;
    [SerializeField] TMP_Text statusText;
    [SerializeField] LoadingScreenUI loadingScreenPrefab;
    bool starting;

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
        starting = true;
        newGameButton.interactable = false;
        exitButton.interactable = false;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
        statusText.text = "Starting...";
        if (!LoadingScreenUI.TryLoadScene(loadingScreenPrefab, explorationScene,
            resetSession: true, onFailure: RestoreMenu))
            RestoreMenu("Loading could not start. Please try again.");
    }

    void RestoreMenu(string message)
    {
        if (this == null) return;
        starting = false;
        newGameButton.interactable = true;
        exitButton.interactable = true;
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
