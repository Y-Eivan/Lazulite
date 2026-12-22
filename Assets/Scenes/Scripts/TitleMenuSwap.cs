using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Turns the title screen into the main menu. After the press: a click sound, a white flicker and a blinking
// PRESS ANY KEY while the menu loads. The title canvas then stays on top of the menu scene, and each of its
// pieces flies out while the menu's pieces that replace it fly in:
//
//   PRESS ANY KEY > the menu buttons     white strip > the big MAIN MENU text
//   city          > the hero picture     LAZELITE    > the big slanted logo
//
// TitleSwap has the timing. The menu scene knows nothing about this: its pieces are found by name and fly to
// wherever they are in the scene, so the menu can be rearranged freely and still works when opened directly.
[DefaultExecutionOrder(1000)] // after MainMenuParallax, which moves some of the same pieces
public class TitleMenuSwap : MonoBehaviour
{
    const float LongestStep = 0.05f; // loading the menu makes one slow frame; don't let it skip the start

    // A menu piece and where it flies in from.
    class Piece
    {
        public RectTransform rect;
        public int step, order;
        public Vector2 from;
        public Vector2 rest;    // its own place, which the parallax can still move during the swap
        public Vector2 written; // where this script last put it
    }

    [SerializeField] TitleSwap.Timings timings = new TitleSwap.Timings();
    [SerializeField] RectTransform city;
    [SerializeField] RectTransform whiteStrip;
    [SerializeField] AudioClip clickSound;
    [Tooltip("On top of the player's own sound effects volume.")]
    [Range(0f, 1f)] [SerializeField] float clickVolume = 0.35f;

    RectTransform[] titlePieces; // one per step
    Vector2[] titlePlaces;
    TMP_Text prompt;
    Graphic flash;
    Piece[] menuPieces;
    CanvasGroup menuButtons;
    string menuScene;
    bool swapping;
    float time;

    static readonly Vector2[] TitleExits =
    {
        new Vector2(500f, 0f), new Vector2(500f, 0f), new Vector2(-1800f, 0f), new Vector2(-700f, 0f),
    };

    public void Play(string scene, TMP_Text promptText, Graphic flashImage, RectTransform word)
    {
        menuScene = scene;
        prompt = promptText;
        flash = flashImage;
        titlePieces = new[] { promptText.rectTransform, whiteStrip, city, word };
        titlePlaces = System.Array.ConvertAll(titlePieces, piece => piece.anchoredPosition);
        if (clickSound != null) gameObject.AddComponent<AudioSource>().PlayOneShot(clickSound, clickVolume * GameSettings.SfxVolume);
        StartCoroutine(FlickerAndLoad());
    }

    IEnumerator FlickerAndLoad()
    {
        AsyncOperation load = SceneManager.LoadSceneAsync(menuScene);
        load.allowSceneActivation = false;
        for (float t = 0f; t < timings.press || load.progress < 0.9f; t += Mathf.Min(Time.unscaledDeltaTime, LongestStep))
        {
            SetAlpha(flash, TitleSwap.PressFlash(t, timings));
            SetAlpha(prompt, TitleSwap.PressPrompt(t, timings));
            yield return null;
        }
        SetAlpha(flash, 0f);
        SetAlpha(prompt, 1f);

        // Stay on top of the menu while the pieces change places.
        DontDestroyOnLoad(gameObject);
        GetComponent<Canvas>().sortingOrder = 1000;
        SceneManager.sceneLoaded += StartSwap; // runs before the menu is first drawn
        load.allowSceneActivation = true;
    }

    void OnDestroy() => SceneManager.sceneLoaded -= StartSwap;

    void StartSwap(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= StartSwap;
        if (scene.name != menuScene)
        {
            Destroy(gameObject);
            return;
        }
        FindMenuPieces(scene);
        swapping = true;
        Move();
    }

    void FindMenuPieces(Scene scene)
    {
        Transform panel = null;
        foreach (GameObject root in scene.GetRootGameObjects())
            if (panel == null) panel = root.transform.Find("MainMenuPanel");

        var found = new System.Collections.Generic.List<Piece>();
        void Add(string path, int step, int order, Vector2 from)
        {
            var rect = panel != null ? panel.Find(path) as RectTransform : null;
            if (rect == null) Debug.LogWarning($"Title to menu: '{path}' isn't in {scene.name}, so it won't fly in.");
            else AddPiece(rect, step, order, from);
        }
        void AddPiece(RectTransform rect, int step, int order, Vector2 from) => found.Add(new Piece
            { rect = rect, step = step, order = order, from = from, rest = rect.anchoredPosition, written = rect.anchoredPosition });

        Transform buttons = panel != null ? panel.Find("MenuButtons") : null;
        if (buttons != null)
        {
            for (int i = 0; i < buttons.childCount; i++)
                if (buttons.GetChild(i) is RectTransform button)
                    AddPiece(button, 0, Mathf.Min(i, TitleSwap.MostPieces - 1), new Vector2(700f, 0f));
            // Not clickable while they move. MainMenuController uses this group's other switch.
            if (!buttons.TryGetComponent(out menuButtons)) menuButtons = buttons.gameObject.AddComponent<CanvasGroup>();
            menuButtons.blocksRaycasts = false;
        }
        Add("StaticArtwork/BottomText", 1, 0, new Vector2(0f, -400f));
        Add("MovingArtwork/RightBorder", 2, 0, new Vector2(-1700f, 0f));
        Add("MovingArtwork/DarkBluePanel", 2, 1, new Vector2(-1700f, 0f));
        Add("MovingArtwork/LeftShape", 2, 2, new Vector2(-1700f, 0f));
        // The logo's letters come in along the line they're written on. The band behind them comes straight from
        // the side: its art is cut off at the top of the screen, which would show if it came from below.
        Add("MovingArtwork/LogoBand", 3, 0, new Vector2(-1300f, 0f));
        Add("MovingArtwork/LogoShadow", 3, 1, new Vector2(-1200f, -1200f));
        Add("MovingArtwork/Logo", 3, 2, new Vector2(-1200f, -1200f));
        menuPieces = found.ToArray();
    }

    void LateUpdate()
    {
        if (!swapping) return;
        time += Mathf.Min(Time.unscaledDeltaTime, LongestStep);
        Move();
        if (time < TitleSwap.Duration(timings)) return;

        swapping = false;
        if (menuButtons != null) menuButtons.blocksRaycasts = true;
        Destroy(gameObject);
    }

    void Move()
    {
        for (int step = 0; step < titlePieces.Length; step++)
            titlePieces[step].anchoredPosition = titlePlaces[step] + TitleExits[step] * TitleSwap.Out(step, time, timings);

        bool done = time >= TitleSwap.Duration(timings);
        foreach (Piece piece in menuPieces)
        {
            if (piece.rect == null) continue;
            if (piece.rect.anchoredPosition != piece.written) piece.rest = piece.rect.anchoredPosition; // the parallax moved it
            float away = done ? 0f : 1f - TitleSwap.In(piece.step, piece.order, time, timings);
            piece.rect.anchoredPosition = piece.rest + piece.from * away;
            piece.written = piece.rect.anchoredPosition;
        }
    }

    static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
