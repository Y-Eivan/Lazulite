using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Hover look for the fight's 1X / 2X and PAUSE buttons, the same as TopBarButtonHover on the dialogue screen: the
// button grows and its text moves down a little. Here the icon, the line and the text are one picture, so the
// picture is drawn in two pieces, cut just above the text. The click area stays the same.
// BattleUIController adds it to the fight's buttons when the fight starts. The pause screen's EXIT, SETTINGS, RESUME
// and BACK have it in SharedGameHUD: their pictures have no text, so they only grow.
[RequireComponent(typeof(Image))]
public class TopBarSpriteHover : BaseMeshEffect, IPointerEnterHandler, IPointerExitHandler
{
    [Range(1f, 1.4f)] [SerializeField] float hoverScale = 1.15f;
    [Tooltip("How far the text moves down, on top of the growing.")]
    [Range(0f, 20f)] [SerializeField] float labelDrop = 5f;
    [Tooltip("Where the text starts, from the top (0) to the bottom (1) of the picture. 1 = no text.")]
    [Range(0f, 1f)] [SerializeField] float labelStart = 0.71f;
    [Min(0.1f)] [SerializeField] float animationSpeed = 14f;

    float highlight;
    bool hovered;

    public void OnPointerEnter(PointerEventData eventData) { hovered = true; }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; }

    protected override void OnDisable()
    {
        hovered = false;
        highlight = 0f;
        base.OnDisable();
    }

    void Update()
    {
        float target = hovered ? 1f : 0f;
        if (highlight == target) return;
        highlight = Mathf.Lerp(highlight, target, 1f - Mathf.Exp(-animationSpeed * Time.unscaledDeltaTime));
        if (Mathf.Abs(highlight - target) < 0.001f) highlight = target;
        graphic.SetVerticesDirty();
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || highlight <= 0f || mesh.currentVertCount != 4 || ((Image)graphic).overrideSprite == null) return;
        UIVertex bottomLeft = default, topRight = default;
        mesh.PopulateUIVertex(ref bottomLeft, 0);
        mesh.PopulateUIVertex(ref topRight, 2);
        mesh.Clear();
        // Unity leaves out the picture's empty edges, so the cut is looked up in the texture.
        Sprite sprite = ((Image)graphic).overrideSprite;
        float cutInTexture = (sprite.rect.yMax - labelStart * sprite.rect.height) / sprite.texture.height;
        float cut = Mathf.InverseLerp(bottomLeft.uv0.y, topRight.uv0.y, cutInTexture);
        AddPiece(mesh, bottomLeft, topRight, cut, 1f, 0f);
        AddPiece(mesh, bottomLeft, topRight, 0f, cut, labelDrop * highlight);
    }

    // The part of the picture between two heights (0 = bottom, 1 = top), grown around the button's center.
    void AddPiece(VertexHelper mesh, UIVertex bottomLeft, UIVertex topRight, float from, float to, float drop)
    {
        Vector2 center = graphic.rectTransform.rect.center;
        float scale = Mathf.Lerp(1f, hoverScale, highlight);
        int first = mesh.currentVertCount;
        for (int i = 0; i < 4; i++)
        {
            float x = i < 2 ? 0f : 1f;
            float y = i == 0 || i == 3 ? from : to;
            var position = new Vector2(Mathf.Lerp(bottomLeft.position.x, topRight.position.x, x),
                Mathf.Lerp(bottomLeft.position.y, topRight.position.y, y));
            UIVertex vertex = bottomLeft;
            vertex.position = center + (position - center) * scale + Vector2.down * drop;
            vertex.uv0 = new Vector2(Mathf.Lerp(bottomLeft.uv0.x, topRight.uv0.x, x), Mathf.Lerp(bottomLeft.uv0.y, topRight.uv0.y, y));
            mesh.AddVert(vertex);
        }
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first + 2, first + 3, first);
    }
}
