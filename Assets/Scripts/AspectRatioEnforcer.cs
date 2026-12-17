using UnityEngine;

/// <summary>
/// Locks the Main Camera viewport to an exact 16:9 aspect ratio (with clean black letterbox/pillarbox
/// bars when the window is not 16:9) so both the 2D battle scene and ScreenSpaceCamera UI always
/// match the 1920x1080 Figma layout identically.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class AspectRatioEnforcer : MonoBehaviour
{
    public float targetAspect = 16f / 9f;

    private Camera mainCam;
    private int lastScreenW = -1;
    private int lastScreenH = -1;

    void OnEnable()
    {
        mainCam = GetComponent<Camera>();
        ApplyAspect();
    }

    void Update()
    {
        if (Screen.width != lastScreenW || Screen.height != lastScreenH)
        {
            ApplyAspect();
        }
    }

    public void ApplyAspect()
    {
        if (mainCam == null) mainCam = GetComponent<Camera>();
        if (mainCam == null || Screen.height <= 0 || Screen.width <= 0) return;

        lastScreenW = Screen.width;
        lastScreenH = Screen.height;

        float windowAspect = (float)Screen.width / Screen.height;
        float scaleHeight = windowAspect / targetAspect;

        if (scaleHeight < 1f)
        {
            // Letterbox (bars top & bottom)
            Rect rect = mainCam.rect;
            rect.width = 1f;
            rect.height = scaleHeight;
            rect.x = 0f;
            rect.y = (1f - scaleHeight) * 0.5f;
            mainCam.rect = rect;
        }
        else
        {
            // Pillarbox (bars left & right)
            float scaleWidth = 1f / scaleHeight;
            Rect rect = mainCam.rect;
            rect.width = scaleWidth;
            rect.height = 1f;
            rect.x = (1f - scaleWidth) * 0.5f;
            rect.y = 0f;
            mainCam.rect = rect;
        }
    }
}
