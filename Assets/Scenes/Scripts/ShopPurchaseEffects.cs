using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// What the player sees and hears after PURCHASE: a sound, the OUT OF STOCK stamp slamming onto the card, the coins
// counting down with the price floating off, and the item flying to its bag slot, which bounces when it lands.
// Only for show: ShopController has already taken the coins and added the item before this plays.
public class ShopPurchaseEffects : MonoBehaviour
{
    [Header("Sound")]
    [SerializeField] AudioClip purchaseSound;
    [Tooltip("On top of the player's own sound effects volume.")]
    [Range(0f, 1f)] [SerializeField] float purchaseVolume = 1f;

    [Header("Stamp")]
    [Range(1f, 3f)] [SerializeField] float stampStartScale = 1.9f;
    [Min(0.01f)] [SerializeField] float stampSeconds = 0.15f;
    [Tooltip("How far the card shakes when the stamp hits, in pixels.")]
    [Min(0f)] [SerializeField] float shakePixels = 7f;
    [Min(0.01f)] [SerializeField] float shakeSeconds = 0.22f;

    [Header("Coins")]
    [SerializeField] TMP_Text coinsText;
    [SerializeField] RectTransform coinsBanner;
    [Min(0.01f)] [SerializeField] float countSeconds = 0.45f;
    [Range(1f, 1.3f)] [SerializeField] float bannerPulse = 1.08f;
    [Tooltip("The floating price, on the light background above the banner.")]
    [SerializeField] Color priceColor = new Color32(29, 60, 82, 255);
    [SerializeField] Vector2 priceOffset = new Vector2(0f, 80f);
    [SerializeField] float priceRise = 50f;
    [Min(0.01f)] [SerializeField] float priceSeconds = 0.8f;

    [Header("Item flying to the bag")]
    [Tooltip("The tile behind the flying icon. The icons are white line art, so they need one to show on the light background.")]
    [SerializeField] Sprite tileSprite;
    [SerializeField] Color iconColor = new Color32(29, 60, 82, 255);
    [Tooltip("Flying items are drawn just under this layer (the item info).")]
    [SerializeField] Transform drawUnder;
    [Min(0f)] [SerializeField] float flyDelay = 0.12f;
    [Min(0.01f)] [SerializeField] float flySeconds = 0.5f;
    [SerializeField] float flyArc = 170f;
    [Range(1f, 2.5f)] [SerializeField] float flyStartScale = 1.5f;
    [Range(1f, 1.6f)] [SerializeField] float slotPop = 1.35f;

    AudioSource source;
    Coroutine counting, floating;
    TMP_Text floatingPrice;
    float shownCoins;

    public void SetCoins(int coins) => ShowCoins(coins);

    // landed runs when the item reaches the bag, just before the slot bounces.
    public void Play(RectTransform card, GameObject stamp, Vector3 from, Sprite icon, RectTransform slot,
        int price, int coinsLeft, Action landed)
    {
        if (purchaseSound != null)
        {
            if (source == null) source = gameObject.AddComponent<AudioSource>();
            source.PlayOneShot(purchaseSound, purchaseVolume * GameSettings.SfxVolume);
        }
        if (card != null && stamp != null) StartCoroutine(Stamp(card, stamp));
        if (coinsText != null)
        {
            if (counting != null) StopCoroutine(counting); // a quick second purchase carries on from the number shown
            counting = StartCoroutine(CountCoins(coinsLeft));
            // A quick second price replaces the first instead of overlapping it.
            if (floating != null) StopCoroutine(floating);
            if (floatingPrice != null) Destroy(floatingPrice.gameObject);
            floating = StartCoroutine(FloatPrice(price));
        }
        StartCoroutine(Fly(from, icon, slot, landed));
    }

    public void PopSlot(Component slot)
    {
        if (slot != null && slot.TryGetComponent(out ShopButtonHover hover)) hover.Pop(slotPop);
    }

    IEnumerator Stamp(RectTransform card, GameObject stamp)
    {
        card.SetAsLastSibling(); // the oversized stamp covers the cards next to it
        Transform mark = stamp.transform;
        var graphic = stamp.GetComponent<Graphic>();
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / stampSeconds)
        {
            mark.localScale = Vector3.one * Mathf.Lerp(stampStartScale, 1f, t * t);
            SetAlpha(graphic, t);
            yield return null;
        }
        mark.localScale = Vector3.one;
        SetAlpha(graphic, 1f);

        Vector2 rest = card.anchoredPosition;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / shakeSeconds)
        {
            float strength = shakePixels * (1f - t);
            card.anchoredPosition = rest + new Vector2(Mathf.Sin(t * 25f), Mathf.Cos(t * 19f)) * strength;
            yield return null;
        }
        card.anchoredPosition = rest;
    }

    IEnumerator CountCoins(int target)
    {
        float start = shownCoins;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / countSeconds)
        {
            ShowCoins(Mathf.Lerp(start, target, 1f - (1f - t) * (1f - t)));
            if (coinsBanner != null)
                coinsBanner.localScale = Vector3.one * Mathf.Lerp(1f, bannerPulse, Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        ShowCoins(target);
        if (coinsBanner != null) coinsBanner.localScale = Vector3.one;
        counting = null;
    }

    IEnumerator FloatPrice(int price)
    {
        TMP_Text label = Instantiate(coinsText, coinsText.transform.parent);
        floatingPrice = label;
        label.name = "SpentCoins";
        label.text = "-" + price;
        Vector2 start = coinsText.rectTransform.anchoredPosition + priceOffset;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / priceSeconds)
        {
            label.rectTransform.anchoredPosition = start + new Vector2(0f, priceRise * (1f - (1f - t) * (1f - t)));
            Color color = priceColor;
            color.a *= Mathf.Clamp01((1f - t) * 2f); // solid for the first half
            label.color = color;
            yield return null;
        }
        Destroy(label.gameObject);
    }

    IEnumerator Fly(Vector3 from, Sprite icon, RectTransform slot, Action landed)
    {
        if (slot != null)
        {
            RectTransform tile = NewImage("FlyingItem", transform, tileSprite, Color.white, slot.rect.size);
            if (drawUnder != null) tile.SetSiblingIndex(drawUnder.GetSiblingIndex());
            NewImage("Icon", tile, icon, iconColor, slot.rect.size * 0.75f).anchoredPosition = new Vector2(4f, 4f);
            tile.position = from;
            tile.localScale = Vector3.one * flyStartScale;
            for (float wait = 0f; wait < flyDelay; wait += Time.unscaledDeltaTime) yield return null;

            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / flySeconds)
            {
                float k = t * t * (3f - 2f * t);
                Vector3 to = slot.position;
                Vector3 top = (from + to) / 2f + transform.TransformVector(new Vector3(0f, flyArc, 0f));
                tile.position = Vector3.Lerp(Vector3.Lerp(from, top, k), Vector3.Lerp(top, to, k), k);
                tile.localScale = Vector3.one * Mathf.Lerp(flyStartScale, 1f, k);
                yield return null;
            }
            Destroy(tile.gameObject);
        }
        landed?.Invoke();
    }

    void ShowCoins(float coins)
    {
        shownCoins = coins;
        if (coinsText != null) coinsText.text = "COINS: " + Mathf.RoundToInt(coins);
    }

    static RectTransform NewImage(string name, Transform parent, Sprite sprite, Color color, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = parent.gameObject.layer;
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return rect;
    }

    static void SetAlpha(Graphic graphic, float alpha)
    {
        if (graphic == null) return;
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
