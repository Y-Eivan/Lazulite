using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// How the loading screen leaves: it's cut along a slanted line and the two halves slide apart, showing the
// next scene already running behind it. The halves are a picture of the loading screen, taken once the scene
// is ready, so the loading screen can be redesigned freely. LoadingScreenUI plays this.
public class LoadingScreenSplit : MonoBehaviour
{
    const float LongestStep = 0.05f; // a new scene's first frames are slow; don't let them skip the split

    [Tooltip("Seconds the halves take to slide off the screen.")]
    [Min(0f)] [SerializeField] float seconds = 0.6f;
    [Tooltip("How far the cut leans: its top is this much further right than its bottom.")]
    [SerializeField] float lean = 320f;
    [Tooltip("Width of the coloured line along each half's cut.")]
    [Min(0f)] [SerializeField] float edgeWidth = 14f;
    [SerializeField] Color edgeColor = Color.white;

    Texture2D picture;
    RectTransform left, right;
    float travel;

    public IEnumerator Open()
    {
        yield return TakePicture();
        yield return SlideApart();
    }

    // Replaces what's on screen now with two halves of its picture, still closed. StageClearedScreen uses the two
    // steps separately: it needs the picture before the scene changes.
    public IEnumerator TakePicture()
    {
        yield return new WaitForEndOfFrame(); // the screen can only be read once it's drawn
        picture = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        picture.Apply();

        Cut(picture);
    }

    public IEnumerator SlideApart()
    {
        for (float t = 0f; t < seconds; t += Mathf.Min(Time.unscaledDeltaTime, LongestStep))
        {
            Place(t / seconds);
            yield return null;
        }
    }

    // Swaps the loading screen for two halves of its picture.
    public void Cut(Texture screen)
    {
        foreach (Transform child in transform) child.gameObject.SetActive(false);

        Vector2 size = ((RectTransform)transform).rect.size;
        float top = (size.x + lean) / 2f, bottom = (size.x - lean) / 2f;
        travel = (size.x + Mathf.Abs(lean)) / 2f;

        left = AddPiece("LeftHalf", transform, screen, Color.white, 0f, 0f, bottom, top);
        AddPiece("Edge", left, null, edgeColor, bottom - edgeWidth, top - edgeWidth, bottom, top);
        right = AddPiece("RightHalf", transform, screen, Color.white, bottom, top, size.x, size.x);
        AddPiece("Edge", right, null, edgeColor, bottom, top, bottom + edgeWidth, top + edgeWidth);
        Place(0f);
    }

    // progress: 0 = closed, 1 = both halves off the screen. Starts and lands softly.
    public void Place(float progress)
    {
        float x = Mathf.Clamp01(progress), back = 1f - x;
        float moved = x < 0.5f ? 4f * x * x * x : 1f - 4f * back * back * back;
        left.anchoredPosition = new Vector2(-travel * moved, 0f);
        right.anchoredPosition = new Vector2(travel * moved, 0f);
    }

    void OnDestroy()
    {
        if (picture != null) Destroy(picture);
    }

    // A full-height piece between two slanted sides, given as x positions from the screen's left edge.
    static RectTransform AddPiece(string name, Transform parent, Texture texture, Color color,
        float leftBottom, float leftTop, float rightBottom, float rightTop)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var piece = rect.gameObject.AddComponent<SlantedPiece>();
        piece.texture = texture;
        piece.sides = new Vector4(leftBottom, leftTop, rightBottom, rightTop);
        piece.color = color;
        return rect;
    }

    // Shows the part of a full-screen texture between its sides (or a plain colour without a texture).
    class SlantedPiece : MaskableGraphic
    {
        public Texture texture;
        public Vector4 sides;

        public override Texture mainTexture => texture != null ? texture : s_WhiteTexture;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Add(mesh, sides.x, 0f);
            Add(mesh, sides.y, 1f);
            Add(mesh, sides.w, 1f);
            Add(mesh, sides.z, 0f);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
        }

        void Add(VertexHelper mesh, float x, float v)
        {
            Rect area = rectTransform.rect;
            mesh.AddVert(new Vector3(area.xMin + x, area.yMin + area.height * v), color, new Vector2(x / area.width, v));
        }
    }
}
