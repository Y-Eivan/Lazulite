using UnityEngine;
using UnityEngine.UI;

// The main menu's Credits page (Prefabs/CreditsPage.prefab): the LOG window's art with one row per team member.
// Names and roles are plain texts inside the prefab, so they can be edited there.
// Built by Lazulite > Build Credits Page. Opened by MainMenuController; closes with X or Esc.
public class CreditsPageUI : MonoBehaviour
{
    [SerializeField] Button closeButton;

    public bool IsOpen => gameObject.activeSelf;
    public event System.Action Closed;

    void Awake()
    {
        if (closeButton != null) closeButton.onClick.AddListener(Close);
    }

    public void Open() => gameObject.SetActive(true);

    public void Close()
    {
        if (!IsOpen) return;
        gameObject.SetActive(false);
        Closed?.Invoke();
    }
}
