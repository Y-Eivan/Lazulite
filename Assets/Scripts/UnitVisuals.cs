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

    [Header("Smooth Motion & Juice")]
    [SerializeField] private float selectedStepForward = 0.28f;
    [SerializeField] private float selectionSlideSpeed = 10f;
    [SerializeField] private float barLerpSpeed = 8f;

    private Unit unit;
    private Vector3 homeLocalPos;
    private Vector3 indicatorBaseLocalPos;
    private bool hasCachedPositions = false;
    private bool isSelected = false;
    private bool isActing = false;
    private float displayedHp;
    private float displayedSp;
    private bool barsInitialized = false;

    private void Awake()
    {
        unit = GetComponent<Unit>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        CacheRestPositions();

        if (selectionIndicator != null)
            selectionIndicator.SetActive(false);

        if (downedIndicator != null)
            downedIndicator.SetActive(false);

        if (deadCrossOverlay != null)
            deadCrossOverlay.SetActive(false);
    }

    private void Start()
    {
        CacheRestPositions();
        UpdateVisuals(instant: true);
    }

    private void CacheRestPositions()
    {
        if (hasCachedPositions) return;
        homeLocalPos = transform.localPosition;
        if (selectionIndicator != null)
            indicatorBaseLocalPos = selectionIndicator.transform.localPosition;
        hasCachedPositions = true;
    }

    public Vector3 GetHomePosition()
    {
        CacheRestPositions();
        return homeLocalPos;
    }

    public void SetActing(bool acting)
    {
        isActing = acting;
    }

    private void Update()
    {
        // Smoothly glide selected character slightly forward (only when idle in formation)
        if (hasCachedPositions && !isActing)
        {
            bool stepped = isSelected && (unit == null || !unit.isDowned);
            Vector3 targetPos = homeLocalPos + (stepped ? new Vector3(selectedStepForward, 0f, 0f) : Vector3.zero);
            transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * selectionSlideSpeed);
        }

        // Gentle bobbing on the SELECTED indicator arrow
        if (selectionIndicator != null && selectionIndicator.activeSelf)
        {
            float bob = Mathf.Sin(Time.time * 5.2f) * 0.06f;
            selectionIndicator.transform.localPosition = indicatorBaseLocalPos + new Vector3(0f, bob, 0f);
        }

        // Smooth HP / SP bar interpolation
        if (unit != null && barsInitialized)
        {
            if (hpSlider != null)
            {
                displayedHp = Mathf.MoveTowards(displayedHp, unit.currentHp, Time.deltaTime * Mathf.Max(25f, unit.maxHp * 1.4f));
                hpSlider.value = displayedHp;
            }
            if (spSlider != null)
            {
                displayedSp = Mathf.MoveTowards(displayedSp, unit.currentSp, Time.deltaTime * Mathf.Max(20f, unit.maxSp * 1.5f));
                spSlider.value = displayedSp;
            }
        }
    }

    // Main update method
    public void UpdateVisuals() => UpdateVisuals(instant: false);

    public void UpdateVisuals(bool instant)
    {
        if (unit == null)
            unit = GetComponent<Unit>();

        if (unit != null)
        {
            if (hpSlider != null)
            {
                hpSlider.minValue = 0;
                hpSlider.maxValue = unit.maxHp;
                if (instant || !barsInitialized || !Application.isPlaying)
                {
                    displayedHp = unit.currentHp;
                    hpSlider.value = displayedHp;
                }
            }

            if (spSlider != null)
            {
                spSlider.minValue = 0;
                spSlider.maxValue = unit.maxSp;
                if (instant || !barsInitialized || !Application.isPlaying)
                {
                    displayedSp = unit.currentSp;
                    spSlider.value = displayedSp;
                }
            }

            barsInitialized = true;

            if (hpText != null)
                hpText.text = $"{unit.currentHp}/{unit.maxHp}";

            if (spText != null)
                spText.text = $"{unit.currentSp}/{unit.maxSp}";

            if (downedIndicator != null)
                downedIndicator.SetActive(unit.isDowned);

            if (deadCrossOverlay != null)
                deadCrossOverlay.SetActive(unit.isDowned);

            PartyCharacterAnimator charAnim = GetComponent<PartyCharacterAnimator>();
            if (charAnim != null)
                charAnim.SetDowned(unit.isDowned);

            if (unit.isDowned && selectionIndicator != null)
                selectionIndicator.SetActive(false);
        }
    }

    // Overloads to accept whatever argument BattleManager is passing
    public void UpdateVisuals(int value) { UpdateVisuals(false); }
    public void UpdateVisuals(float value) { UpdateVisuals(false); }

    public void SetSelected(bool selected)
    {
        isSelected = selected;
        if (selectionIndicator != null)
        {
            bool canSelect = selected && (unit == null || !unit.isDowned);
            selectionIndicator.SetActive(canSelect);
        }
    }
}
