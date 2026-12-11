using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CircleCollider2D), typeof(Rigidbody2D))]
public sealed class PlayerForm : MonoBehaviour
{
    [Serializable]
    public struct Form
    {
        public Sprite sprite;
        [Min(0.1f)] public float visualSize;
        [Min(0.05f)] public float colliderRadius;
        public string label;
    }

    [SerializeField] private Form[] forms = new Form[4];
    [SerializeField] private PaperFragment fragmentPrefab;
    [SerializeField] private SpriteRenderer visual;
    [SerializeField, Min(0.05f)] private float foldDuration = 0.24f;
    public int FormIndex { get; private set; }
    public int RemainingSplits => Mathf.Max(0, forms.Length - 1 - FormIndex);
    public string FormLabel => forms.Length > 0 ? forms[FormIndex].label : string.Empty;
    public event Action<int> FormChanged;
    public event Action FoldUnavailable;

    private SpriteRenderer spriteRenderer;
    private CircleCollider2D bodyCollider;
    private Rigidbody2D body;
    private float nextTeleportTime;
    private bool folding;
    private float foldElapsed;
    private Sprite previousSprite;
    private Vector3 previousScale;

    private void Awake()
    {
        spriteRenderer = visual != null ? visual : GetComponent<SpriteRenderer>();
        bodyCollider = GetComponent<CircleCollider2D>();
        body = GetComponent<Rigidbody2D>();
        ApplyForm();
    }

    private void Update()
    {
        if (PaperTransition.IsBusy) return;
        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.spaceKey.wasPressedThisFrame) Split();
        }
        if (Gamepad.current != null)
        {
            if (Gamepad.current.buttonSouth.wasPressedThisFrame) Split();
        }
    }

    public void Split()
    {
        if (PaperTransition.IsBusy) return;
        if (RemainingSplits == 0) { FoldUnavailable?.Invoke(); return; }
        if (folding || fragmentPrefab == null) return;
        if (spriteRenderer != null)
        {
            previousSprite = spriteRenderer.sprite;
            previousScale = spriteRenderer.transform.localScale;
        }
        // The remainder stays precisely where the player folded, below the player's sprite.
        var fragment = Instantiate(fragmentPrefab, transform.position, Quaternion.identity);
        var fragmentCollider = fragment.GetComponent<Collider2D>();
        if (fragmentCollider != null) Physics2D.IgnoreCollision(bodyCollider, fragmentCollider);
        FormIndex++;
        PaperAudio.Play(PaperCue.Fold);
        ApplyForm();
        folding = spriteRenderer != null;
        foldElapsed = 0;
        AnimateFold(0);
        FormChanged?.Invoke(FormIndex);
    }

    private void LateUpdate()
    {
        if (!folding) return;
        foldElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(foldElapsed / foldDuration);
        AnimateFold(progress);
        if (progress >= 1) folding = false;
    }

    private void AnimateFold(float progress)
    {
        if (spriteRenderer == null || forms.Length == 0) return;
        var target = forms[FormIndex];
        if (progress < 0.4f)
        {
            float close = Mathf.SmoothStep(0, 1, progress / 0.4f);
            spriteRenderer.sprite = previousSprite;
            spriteRenderer.transform.localScale = Vector3.Scale(previousScale,
                new Vector3(Mathf.Lerp(1, 0.08f, close), Mathf.Lerp(1, 1.06f, close), 1));
        }
        else
        {
            float open = (progress - 0.4f) / 0.6f;
            float unfold = Mathf.SmoothStep(0.08f, 1, open) + Mathf.Sin(open * Mathf.PI) * 0.10f;
            spriteRenderer.sprite = target.sprite;
            spriteRenderer.transform.localScale = new Vector3(unfold, 1 + Mathf.Sin(open * Mathf.PI) * 0.045f, 1) * target.visualSize;
        }
    }

    private void OnDisable()
    {
        if (folding) AnimateFold(1);
        folding = false;
    }

    public bool TryTeleport(Vector3 destination)
    {
        if (PaperTransition.IsBusy || Time.time < nextTeleportTime) return false;
        nextTeleportTime = Time.time + 0.35f;
        body.position = destination;
        body.linearVelocity = Vector2.zero;
        PaperAudio.Play(PaperCue.Teleport);
        return true;
    }

    private void ApplyForm()
    {
        if (forms.Length == 0) return;
        var form = forms[FormIndex];
        if (spriteRenderer != null)
        {
            spriteRenderer.sprite = form.sprite;
            spriteRenderer.transform.localScale = Vector3.one * form.visualSize;
        }
        bodyCollider.radius = form.colliderRadius;
    }
}
