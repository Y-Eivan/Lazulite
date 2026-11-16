using UnityEngine;
using TMPro;
using System.Collections;

public class Typewriter : MonoBehaviour
{
    public TMP_Text textlabel;
    public GameObject continueIndicator;

    [Min(0f)] public float cps = 40f;

    Coroutine typing;
    public bool IsTyping => typing != null;

    public void FinishTyping()
    {
        StopTyping();
        textlabel.maxVisibleCharacters = int.MaxValue;
        SetIndicator(true);
    }

    void Awake()
    {
        SetIndicator(false);
    }

    public void ShowLine(string text)
    {
        StopTyping();
        textlabel.text = text;
        textlabel.maxVisibleCharacters = 0;
        textlabel.ForceMeshUpdate();

        int count = textlabel.textInfo.characterCount;

        if (count == 0 || cps <= 0f)
        {
            textlabel.maxVisibleCharacters = int.MaxValue;
            SetIndicator(true);
            return;
        }

        typing = StartCoroutine(Reveal(count));
    }

    IEnumerator Reveal(int count)
    {
        float shown = 0f;

        while (textlabel.maxVisibleCharacters < count)
        {
            yield return null;

            if (cps <= 0f) break;

            shown += Time.unscaledDeltaTime * cps;
            textlabel.maxVisibleCharacters =
                Mathf.Min(count, Mathf.FloorToInt(shown));
        }

        textlabel.maxVisibleCharacters = int.MaxValue;
        typing = null;
        SetIndicator(true);
    }

    public void ShowInstant(string text)
    {
        StopTyping();
        textlabel.text = text;
        textlabel.maxVisibleCharacters = int.MaxValue;
    }

    void StopTyping()
    {
        if (typing != null) StopCoroutine(typing);
        typing = null;
        SetIndicator(false);
    }

    void SetIndicator(bool visible)
    {
        if (continueIndicator != null)
            continueIndicator.SetActive(visible);
    }

    void OnDisable()
    {
        StopTyping();

        if (textlabel != null)
            textlabel.maxVisibleCharacters = int.MaxValue;
    }
}
