using UnityEngine;

[RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
public sealed class SizeGate : MonoBehaviour
{
    [SerializeField, Range(1, 3)] private int minimumFormIndex = 2;
    private PlayerForm player;

    private void Start()
    {
        player = FindFirstObjectByType<PlayerForm>();
        if (player == null) return;
        player.FormChanged += OnFormChanged;
        OnFormChanged(player.FormIndex);
    }

    private void OnDestroy()
    {
        if (player != null) player.FormChanged -= OnFormChanged;
    }

    private void OnFormChanged(int index)
    {
        bool passable = index >= minimumFormIndex;
        GetComponent<Collider2D>().enabled = !passable;
        GetComponent<SpriteRenderer>().color = passable
            ? new Color(0.48f, 0.83f, 0.79f, 0.24f)
            : new Color(0.48f, 0.83f, 0.79f, 1f);
    }
}
