using UnityEngine;

public sealed class IntroGuide : MonoBehaviour
{
    [SerializeField] private PlayerForm player;
    [SerializeField] private PaperDoor door;
    [SerializeField] private Transform plate;
    [SerializeField] private Transform narrowOpening;
    [SerializeField] private Transform portalArrival;
    private Vector3 startPosition;
    private bool moved;
    private bool reachedArrival;
    public string Hint { get; private set; } = "Volg de papieren gangen. Beweeg met WASD of de pijltjestoetsen.";

    private void Start() { if (player != null) startPosition = player.transform.position; }

    private void Update()
    {
        if (player == null || plate == null || door == null) return;
        if (Vector2.Distance(player.transform.position, startPosition) > 0.6f) moved = true;
        if (portalArrival != null && Vector2.Distance(player.transform.position, portalArrival.position) < 0.7f) reachedArrival = true;
        if (!moved)
            Hint = "Beweeg met WASD of de pijltjestoetsen. Volg de gang naar de grijze drukplaat.";
        else if (reachedArrival)
            Hint = "De papiervouw bracht je naar de overkant. Bereik nu de gouden uitgang.";
        else if (door.IsOpen && player.FormIndex >= 2)
            Hint = "Stap op de paarse papiervouw. Die brengt je naar een afgesloten deel van het vel.";
        else if (door.IsOpen && player.RemainingSplits < 3)
            Hint = narrowOpening != null && Vector2.Distance(player.transform.position, narrowOpening.position) < 2f
                ? "Deze opening is te smal. Vouw nog een keer met spatie om erdoor te passen."
                : "Je restje houdt de deur open. Loop terug naar de geopende papieren deur.";
        else if (Vector2.Distance(player.transform.position, plate.position) < 1.1f)
            Hint = player.RemainingSplits > 0
                ? "Sta midden op de drukplaat en druk op spatie. Het restje houdt de deur open."
                : "Je vouwen zijn op. Druk op R om het opnieuw te proberen.";
        else if (player.RemainingSplits < 3)
            Hint = "Een restje moet op de drukplaat liggen. Met R begin je opnieuw als je vouwen op zijn.";
        else if (Vector2.Distance(player.transform.position, door.transform.position) < 2f)
            Hint = "Deze deur zit dicht. Zoek de grijze drukplaat in het zijpad.";
        else
            Hint = "Verken de vouwen van dit vel. Zoek een grijze drukplaat om de deur te openen.";
    }
}
