using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public sealed class PaperTeleporter : MonoBehaviour
{
    [SerializeField] private Transform destination;
    [SerializeField] private Shader coreShader;
    [SerializeField, Range(0f, 60f)] private float swirlSpeed = 28f;
    [SerializeField, Range(0f, 0.1f)] private float breathingAmount = 0.045f;
    [SerializeField, Min(0.05f)] private float arrivalPulseDuration = 0.6f;
    private Material animatedPaper;
    private float pulse;
    private static readonly int Speed = Shader.PropertyToID("_Speed");
    private static readonly int Breathing = Shader.PropertyToID("_Pulse");
    private static readonly int Arrival = Shader.PropertyToID("_Arrival");

    private void Awake()
    {
        var display = GetComponent<SpriteRenderer>();
        if (coreShader == null || display == null) return;
        // Keep the original paper sprite and collider; animate only its purple core.
        animatedPaper = new Material(coreShader) { name = "Animated paper portal" };
        display.sharedMaterial = animatedPaper;
        PaperWorldStyle.BindTexture(display);
    }

    private void Update()
    {
        if (animatedPaper == null) return;
        pulse = Mathf.MoveTowards(pulse, 0f, Time.deltaTime / arrivalPulseDuration);
        animatedPaper.SetFloat(Speed, swirlSpeed * Mathf.Deg2Rad);
        animatedPaper.SetFloat(Breathing, breathingAmount);
        animatedPaper.SetFloat(Arrival, Mathf.Sin(pulse * Mathf.PI));
    }

    private void OnDestroy()
    {
        if (animatedPaper != null) Destroy(animatedPaper);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (destination != null && other.TryGetComponent(out PlayerForm player) && player.TryTeleport(destination.position))
        {
            pulse = 1f;
            if (destination.TryGetComponent(out PaperTeleporter arrival)) arrival.pulse = 1f;
        }
    }
}
