using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The first scene of the game: the logo intro, then the title screen. TitleIntro works out what shows when;
// this puts it on screen, starts the music and listens for a press.
// On the title screen any key, click or button opens the main menu (TitleMenuSwap); during the intro they do nothing.
// Built by Lazulite > Build Title Scene.
public class TitleScreenController : MonoBehaviour
{
    const string MenuScene = "MainMenuScene";
    const float LongestStep = 0.05f; // a slow frame (the first ones, usually) must not eat part of the intro

    [SerializeField] TitleIntro.Timings timings = new TitleIntro.Timings();

    [Header("Pieces")]
    [Tooltip("Turns the title screen into the main menu after the press.")]
    [SerializeField] TitleMenuSwap menuSwap;
    [Tooltip("Holds the title art, the black and the word: the part that shakes.")]
    [SerializeField] RectTransform stage;
    [Tooltip("Covers the title art during the intro.")]
    [SerializeField] GameObject black;
    [SerializeField] Graphic logo;
    [Tooltip("LAZELITE, cut from the title art. Leave it where it is: that's its place in the art, where it lands.")]
    [SerializeField] Graphic word;
    [SerializeField] TMP_Text prompt;
    [SerializeField] Graphic flash;

    [Header("Movement (1920x1080 pixels)")]
    [Tooltip("Where the word appears, below the logo, measured from its place in the title art.")]
    [SerializeField] Vector2 wordUnderLogo = new Vector2(732f, -195f);
    [Tooltip("Where it waits before the dash (the middle of the screen), measured from its place in the title art.")]
    [SerializeField] Vector2 wordMiddle = new Vector2(732f, 0f);
    [Tooltip("How hard the boom shakes the screen. 0 = no shake.")]
    [Min(0f)]
    [SerializeField] float shakePixels = 14f;

    [Header("Sound (optional)")]
    [SerializeField] AudioClip boomSound;

    float time;
    bool musicStarted;
    bool boomed;
    bool leaving;

    void Start() => Show(TitleIntro.Evaluate(0f, timings));

    void Update()
    {
        // Unity's own splash can still be up in a build when the first scene starts.
        if (leaving || (!Application.isEditor && !SplashScreen.isFinished)) return;

        time += Mathf.Min(Time.unscaledDeltaTime, LongestStep);
        TitleIntro.Frame frame = TitleIntro.Evaluate(time, timings);
        Show(frame);

        if (frame.musicCue && !musicStarted)
        {
            musicStarted = true;
            MusicPlayer.PlayMusicFor(MenuScene);
        }
        if (frame.titleShown && !boomed)
        {
            boomed = true;
            if (boomSound != null) gameObject.AddComponent<AudioSource>().PlayOneShot(boomSound, GameSettings.SfxVolume);
        }
        if (frame.ready && Pressed())
        {
            leaving = true;
            if (menuSwap != null) menuSwap.Play(MenuScene, prompt, flash, word.rectTransform);
            else SceneManager.LoadScene(MenuScene);
        }
    }

    void Show(TitleIntro.Frame frame)
    {
        black.SetActive(!frame.titleShown);
        SetAlpha(logo, frame.logoAlpha);
        SetAlpha(word, frame.wordAlpha);
        SetAlpha(prompt, frame.promptAlpha);
        SetAlpha(flash, frame.flashAlpha);

        Vector2 position = Vector2.Lerp(wordUnderLogo, wordMiddle, frame.wordRise);
        word.rectTransform.anchoredPosition = Vector2.Lerp(position, Vector2.zero, frame.wordWhip);

        // Zoomed in by as much as it moves, so the shake never shows the edge of the art.
        float shake = shakePixels * frame.shake;
        stage.anchoredPosition = Random.insideUnitCircle * shake;
        stage.localScale = Vector3.one * (1f + 2f * shake / Mathf.Max(1f, Mathf.Min(stage.rect.width, stage.rect.height)));
    }

    static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }

    static bool Pressed()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) return true;

        Mouse mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame ||
            mouse.middleButton.wasPressedThisFrame)) return true;

        if (Gamepad.current == null) return false;
        foreach (InputControl control in Gamepad.current.allControls)
            if (control is ButtonControl button && !button.synthetic && button.wasPressedThisFrame) return true;
        return false;
    }
}
