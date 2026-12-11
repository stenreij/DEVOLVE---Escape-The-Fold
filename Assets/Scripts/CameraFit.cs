using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class CameraFit : MonoBehaviour
{
    [SerializeField, Min(1f)] private float levelWidth = 16.4f;
    [SerializeField, Min(1f)] private float levelHeight = 10.4f;
    private Camera levelCamera;
    private SpriteRenderer sheet, sheetShadow;
    private bool tutorial;
    private Vector3 authoredPosition;

    private void Awake()
    {
        levelCamera = GetComponent<Camera>();
        authoredPosition = transform.position;
    }

    private void Start()
    {
        sheet = GameObject.Find("The folded sheet")?.GetComponent<SpriteRenderer>();
        sheetShadow = GameObject.Find("Paper edge shadow")?.GetComponent<SpriteRenderer>();
        tutorial = FindFirstObjectByType<IntroGuide>() != null;
    }

    private void LateUpdate()
    {
        if (Screen.width <= 0 || Screen.height <= 0) return;
        // Fit the complete sheet into the space actually left by the HUD. This
        // reserves the same scaled 64px header at every resolution and aspect.
        float scale = LevelControls.InterfaceScale(Screen.width, Screen.height);
        float padding = 18f * scale;
        float header = LevelControls.HeaderHeight * scale;
        float footer = tutorial ? LevelControls.TutorialFooterHeight * scale : 0f;
        float usableHeight = Mathf.Max(1f, Screen.height - header - footer - padding * 2f);
        float usableWidth = Mathf.Max(1f, Screen.width - padding * 2f);
        var bounds = sheet != null ? sheet.bounds : new Bounds(Vector3.zero, new Vector3(levelWidth, levelHeight, 0));
        if (sheetShadow != null) bounds.Encapsulate(sheetShadow.bounds);
        float heightFraction = usableHeight / Screen.height;
        float widthFraction = usableWidth / Screen.width;
        float size = Mathf.Max(bounds.size.y / (2f * heightFraction),
            bounds.size.x / (2f * levelCamera.aspect * widthFraction));
        levelCamera.orthographicSize = size;
        float usableCenterY = footer + padding + usableHeight * 0.5f;
        float cameraY = bounds.center.y - (usableCenterY / Screen.height - 0.5f) * 2f * size;
        transform.position = new Vector3(bounds.center.x, cameraY, authoredPosition.z);
    }
}
