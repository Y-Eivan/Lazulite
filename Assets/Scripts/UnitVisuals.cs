using UnityEngine;
using UnityEngine.UI;

public class UnitVisuals : MonoBehaviour
{
    [Header("Visual References")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private GameObject selectionIndicator;

    [Header("UI Sliders")]
    [SerializeField] private Slider hpSlider;
    [SerializeField] private Slider spSlider;

    private Unit unit;

    private void Awake()
    {
        unit = GetComponent<Unit>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
            
        if (selectionIndicator != null)
            selectionIndicator.SetActive(false);
    }

    private void Start()
    {
        UpdateVisuals();
    }

    // Main update method
    public void UpdateVisuals()
    {
        if (unit != null)
        {
            if (hpSlider != null)
            {
                hpSlider.maxValue = unit.maxHp;
                hpSlider.value = unit.currentHp;
            }

            // Added SP Slider sync
            if (spSlider != null)
            {
                spSlider.maxValue = unit.maxSp;
                spSlider.value = unit.currentSp;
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
            selectionIndicator.SetActive(selected);
    }
}