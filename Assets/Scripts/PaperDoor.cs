using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class PaperDoor : MonoBehaviour
{
    [SerializeField] private GameObject closedVisual;
    [SerializeField] private GameObject openVisual;
    [SerializeField, Min(0.01f)] private float foldDuration = 0.22f;
    [field: SerializeField, HideInInspector] public bool IsOpen { get; private set; }
    [SerializeField, HideInInspector] private Vector3 closedScale;
    [SerializeField, HideInInspector] private bool scalesCaptured;
    [SerializeField, HideInInspector] private float openness;
    [SerializeField, HideInInspector] private Transform leftFold, rightFold;
    [SerializeField, HideInInspector] private Sprite leftSprite, rightSprite;

    private void Awake()
    {
        if (!scalesCaptured)
        {
            if (closedVisual != null) closedScale = closedVisual.transform.localScale;
            scalesCaptured = true;
        }
        CreateHalves();
        openness = IsOpen ? 1f : 0f;
        GetComponent<Collider2D>().enabled = !IsOpen;
        ApplyVisual();
    }

    private void OnEnable()
    {
        if (scalesCaptured) ApplyVisual();
    }

    private void Update()
    {
        openness = Mathf.MoveTowards(openness, IsOpen ? 1f : 0f, Time.deltaTime / foldDuration);
        ApplyVisual();
    }

    private void ApplyVisual()
    {
        float fold = Mathf.SmoothStep(0, 1, openness);
        if (closedVisual != null)
        {
            closedVisual.SetActive(true);
            closedVisual.transform.localScale = closedScale;
        }
        if (openVisual != null) openVisual.SetActive(false);
        // The two outside edges stay anchored to the walls. The center separates
        // into a passage while the same folds gather at both sides.
        Vector3 gathering = new Vector3(Mathf.Lerp(1, 0.12f, fold), Mathf.Lerp(1, 1.035f, fold), 1);
        if (leftFold != null) leftFold.localScale = gathering;
        if (rightFold != null) rightFold.localScale = gathering;
    }

    private void CreateHalves()
    {
        if (closedVisual == null || leftFold != null || rightFold != null) return;
        var source = closedVisual.GetComponent<SpriteRenderer>();
        if (source == null || source.sprite == null) return;
        Sprite original = source.sprite;
        Rect rect = original.rect;
        float halfWidth = rect.width * 0.5f;
        leftSprite = Sprite.Create(original.texture, new Rect(rect.x, rect.y, halfWidth, rect.height),
            new Vector2(0, 0.5f), original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        rightSprite = Sprite.Create(original.texture, new Rect(rect.x + halfWidth, rect.y, halfWidth, rect.height),
            new Vector2(1, 0.5f), original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        leftSprite.name = "DoorClosed left accordion";
        rightSprite.name = "DoorClosed right accordion";
        leftFold = Half(source, leftSprite, original.bounds.min.x);
        rightFold = Half(source, rightSprite, original.bounds.max.x);
        source.enabled = false;
    }

    private Transform Half(SpriteRenderer source, Sprite sprite, float anchor)
    {
        var go = new GameObject(sprite.name);
        go.transform.SetParent(closedVisual.transform, false);
        go.transform.localPosition = new Vector3(anchor, source.sprite.bounds.center.y, 0);
        var display = go.AddComponent<SpriteRenderer>();
        display.sprite = sprite;
        display.sharedMaterial = source.sharedMaterial;
        display.color = source.color;
        display.sortingLayerID = source.sortingLayerID;
        display.sortingOrder = source.sortingOrder;
        PaperWorldStyle.BindTexture(display);
        return go.transform;
    }

    private void OnDestroy()
    {
        if (leftSprite != null) Destroy(leftSprite);
        if (rightSprite != null) Destroy(rightSprite);
    }

    public void SetOpen(bool open)
    {
        if (IsOpen != open) PaperAudio.Play(open ? PaperCue.Open : PaperCue.Close);
        IsOpen = open;
        GetComponent<Collider2D>().enabled = !open;
    }
}
