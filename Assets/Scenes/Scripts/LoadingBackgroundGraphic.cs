using UnityEngine;
using UnityEngine.UI;

public class LoadingBackgroundGraphic : MaskableGraphic
{
    [SerializeField] Color topColor = new Color(0f, 0.58f, 1f, 1f);
    [SerializeField] Color bottomColor = new Color(0f, 0.32f, 0.56f, 1f);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        Rect rect = rectTransform.rect;
        mesh.Clear();
        mesh.AddVert(new Vector3(rect.xMin, rect.yMin, 0f), bottomColor * color, Vector2.zero);
        mesh.AddVert(new Vector3(rect.xMin, rect.yMax, 0f), topColor * color, Vector2.up);
        mesh.AddVert(new Vector3(rect.xMax, rect.yMax, 0f), topColor * color, Vector2.one);
        mesh.AddVert(new Vector3(rect.xMax, rect.yMin, 0f), bottomColor * color, Vector2.right);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(2, 3, 0);
    }
}
