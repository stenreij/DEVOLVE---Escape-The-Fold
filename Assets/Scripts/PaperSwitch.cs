using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
public sealed class PaperSwitch : MonoBehaviour
{
    [SerializeField] private PaperDoor door;
    [SerializeField] private Sprite inactiveSprite;
    [SerializeField] private Sprite activeSprite;
    [SerializeField] private Color idleColor = new Color(0.83f, 0.52f, 0.33f);
    [SerializeField] private Color activeColor = new Color(0.47f, 0.83f, 0.64f);
    private readonly HashSet<Collider2D> occupants = new HashSet<Collider2D>();
    private SpriteRenderer display;
    [SerializeField, Min(0.01f)] private float pressDuration = 0.16f;
    private float depression;

    private void Awake()
    {
        var source = GetComponent<SpriteRenderer>();
        var surface = new GameObject("Animated paper surface");
        surface.transform.SetParent(transform, false);
        display = surface.AddComponent<SpriteRenderer>();
        display.sprite = source.sprite;
        display.sharedMaterial = source.sharedMaterial;
        display.sortingLayerID = source.sortingLayerID;
        display.sortingOrder = source.sortingOrder;
        display.color = source.color;
        source.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PaperFragment>() == null && other.GetComponent<PlayerForm>() == null) return;
        occupants.Add(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        occupants.Remove(other);
    }

    // Physics can report the shrinking player's exit before the fragment enters.
    // Apply the final occupancy once all callbacks for this frame have finished.
    private void LateUpdate()
    {
        occupants.RemoveWhere(occupant => occupant == null || !occupant.enabled);
        UpdateState();
    }

    private void UpdateState()
    {
        bool pressed = occupants.Count > 0;
        depression = Mathf.MoveTowards(depression, pressed ? 1 : 0, Time.deltaTime / pressDuration);
        float fold = Mathf.SmoothStep(0, 1, depression);
        display.transform.localScale = Vector3.one * Mathf.Lerp(1, 0.97f, fold);
        display.transform.localPosition = new Vector3(0, -0.025f * fold, 0);
        Sprite nextSprite = pressed ? activeSprite : inactiveSprite;
        if (display.sprite != nextSprite)
        {
            display.sprite = nextSprite;
            PaperWorldStyle.BindTexture(display);
        }
        display.color = inactiveSprite != null && activeSprite != null ? Color.white : (pressed ? activeColor : idleColor);
        if (door != null) door.SetOpen(pressed);
    }
}
