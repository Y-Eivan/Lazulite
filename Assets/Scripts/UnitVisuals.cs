using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UnitVisuals : MonoBehaviour
{
    [Header("Visual References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private GameObject selectionIndicator;
    [SerializeField] private GameObject downedIndicator;
    [SerializeField] private GameObject deadCrossOverlay;

    [Header("UI Sliders & Text")]
    [SerializeField] private Slider hpSlider;
    [SerializeField] private Slider spSlider;
    [SerializeField] private TextMeshProUGUI hpText;
    [SerializeField] private TextMeshProUGUI spText;

    private Unit unit;

    // The arrow shown over the selected hero (the marked enemy uses the same one).
    public SpriteRenderer SelectionMarker =>
        selectionIndicator != null ? selectionIndicator.GetComponent<SpriteRenderer>() : null;

    private void Awake()
    {
        unit = GetComponent<Unit>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (selectionIndicator != null)
            selectionIndicator.SetActive(false);

        if (downedIndicator != null)
            downedIndicator.SetActive(false);

        if (deadCrossOverlay != null)
            deadCrossOverlay.SetActive(false);
    }

    private void Start()
    {
        UpdateVisuals();
    }

    // Main update method
    public void UpdateVisuals()
    {
        if (unit == null)
            unit = GetComponent<Unit>();

        if (unit != null)
        {
            if (hpSlider != null)
            {
                hpSlider.minValue = 0;
                hpSlider.maxValue = unit.maxHp;
                hpSlider.value = unit.currentHp;
            }

            if (spSlider != null)
            {
                spSlider.minValue = 0;
                spSlider.maxValue = unit.maxSp;
                spSlider.value = unit.currentSp;
            }

            if (hpText != null)
            {
                hpText.text = $"{unit.currentHp}/{unit.maxHp}";
            }

            if (spText != null)
            {
                spText.text = $"{unit.currentSp}/{unit.maxSp}";
            }

            if (downedIndicator != null)
            {
                downedIndicator.SetActive(unit.isDowned);
            }

            if (deadCrossOverlay != null)
            {
                deadCrossOverlay.SetActive(unit.isDowned);
            }

            PartyCharacterAnimator charAnim = GetComponent<PartyCharacterAnimator>();
            if (charAnim != null)
            {
                charAnim.SetDowned(unit.isDowned);
            }

            if (unit.isDowned && selectionIndicator != null)
            {
                selectionIndicator.SetActive(false);
            }
        }
    }

    // Overloads to accept whatever argument BattleManager is passing
    public void UpdateVisuals(int value) { UpdateVisuals(); }
    public void UpdateVisuals(float value) { UpdateVisuals(); }
    public void UpdateVisuals(bool state) { UpdateVisuals(); }

    public void SetSelected(bool selected)
    {
        if (selectionIndicator != null)
        {
            bool canSelect = selected && (unit == null || !unit.isDowned);
            selectionIndicator.SetActive(canSelect);
        }
    }
}
