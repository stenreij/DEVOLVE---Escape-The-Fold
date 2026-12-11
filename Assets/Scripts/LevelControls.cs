using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class LevelControls : MonoBehaviour
{
    public const float HeaderHeight = 64f;
    public const float TutorialFooterHeight = 46f;
    public static float InterfaceScale(int width, int height) => Mathf.Min(width / 1280f, height / 720f);
    [SerializeField] private string chapter = "LEVEL 1";
    [SerializeField] private string title = "Laat iets achter";
    [SerializeField] private bool showOpening;
    [SerializeField] private Sprite[] openingForms;
    [SerializeField] private Sprite endingExit;
    private PlayerForm player;
    private IntroGuide guide;
    private bool opening;
    private static bool openingSeen;
    [SerializeField, Min(3f)] private float restartHintDelay = 12f;
    private float noFoldsSince = -1f;
    private float restartHintUntil;
    private bool restartHintShown;
    private bool showRestartHint;
    private Vector3 restartHintPosition;
    private const float RestartNoteDuration = 4f;
    public bool Completed { get; private set; }
    private static readonly Color Ink = new Color(0.20f, 0.23f, 0.25f);
    private static Texture2D foldedCorner;
    private static Texture2D restartPaper;
    private static readonly Dictionary<Vector2Int, Texture2D> cardShapes = new Dictionary<Vector2Int, Texture2D>();

    private void Start()
    {
        player = FindFirstObjectByType<PlayerForm>();
        guide = FindFirstObjectByType<IntroGuide>();
        opening = showOpening && !openingSeen;
        if (player != null) player.FoldUnavailable += SuggestRestart;
        if (opening) SetPlayerActive(false);
    }

    private void Update()
    {
        if (PaperTransition.IsBusy)
        {
            showRestartHint = false;
            return;
        }
        if (opening)
        {
            if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) { PaperAudio.Play(PaperCue.Click); Begin(); }
            return;
        }
        if (Completed) return;
        UpdateRestartHint();
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            PaperTransition.LoadLevel(SceneManager.GetActiveScene().buildIndex);
    }

    private void UpdateRestartHint()
    {
        if (player == null) return;
        if (player.RemainingSplits > 0)
        {
            noFoldsSince = -1f;
            showRestartHint = false;
            return;
        }
        if (noFoldsSince < 0) noFoldsSince = Time.unscaledTime;
        if (!restartHintShown && Time.unscaledTime - noFoldsSince >= restartHintDelay) SuggestRestart();
        if (Time.unscaledTime < restartHintUntil
            && (player.transform.position - restartHintPosition).sqrMagnitude > 0.08f * 0.08f)
            restartHintUntil = Mathf.Min(restartHintUntil, Time.unscaledTime + 0.45f);
        // Movement no longer resets the timer. Show the note briefly, once per
        // level, or again if the player tries to fold after running out.
        showRestartHint = guide == null && Time.unscaledTime < restartHintUntil;
    }

    public void SuggestRestart()
    {
        if (guide != null || player == null || player.RemainingSplits > 0 || opening || Completed || PaperTransition.IsBusy) return;
        restartHintShown = true;
        restartHintUntil = Time.unscaledTime + RestartNoteDuration;
        restartHintPosition = player.transform.position;
        showRestartHint = true;
    }

    private void OnDestroy()
    {
        if (player != null) player.FoldUnavailable -= SuggestRestart;
    }

    private void SetPlayerActive(bool active)
    {
        if (player == null) return;
        player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        player.GetComponent<PlayerMovement>().enabled = active;
        player.enabled = active;
    }

    private void Begin() { opening = false; openingSeen = true; SetPlayerActive(true); }

    public void Complete()
    {
        if (Completed) return;
        Completed = true;
        showRestartHint = false;
        PaperAudio.PlayTransition(PaperCue.Finish);
        opening = false;
        SetPlayerActive(false);
    }

    private static GUIStyle Text(int size, Color color, TextAnchor alignment = TextAnchor.MiddleLeft)
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = alignment, wordWrap = true };
        foreach (var state in new[] { style.normal, style.hover, style.active, style.focused,
            style.onNormal, style.onHover, style.onActive, style.onFocused })
        {
            state.textColor = color;
            state.background = null;
        }
        return style;
    }

    private static void Paper(Rect rect, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private static bool PaperButton(Rect rect, string label, Color accent)
    {
        bool hover = rect.Contains(Event.current.mousePosition);
        Paper(new Rect(rect.x + 3, rect.y + 4, rect.width, rect.height), new Color(0.20f, 0.20f, 0.18f, 0.18f));
        var paper = new Color(0.91f, 0.90f, 0.85f);
        Paper(rect, hover ? Color.Lerp(paper, accent, 0.35f) : paper);
        // Draw the label ourselves so no skin state can recolor it on hover.
        bool wasEnabled = GUI.enabled;
        GUI.enabled = wasEnabled && !PaperTransition.IsBusy;
        bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
        GUI.enabled = wasEnabled;
        GUI.Label(rect, label, Text(16, Color.black, TextAnchor.MiddleCenter));
        if (clicked) PaperAudio.Play(PaperCue.Click);
        return clicked;
    }

    private static void EnsureCornerTexture()
    {
        if (foldedCorner == null)
        {
            foldedCorner = new Texture2D(96, 96, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color[96 * 96];
            for (int y = 0; y < 96; y++)
                for (int x = 0; x < 96; x++) pixels[y * 96 + x] = x + y < 96 ? Color.white : Color.clear;
            foldedCorner.SetPixels(pixels); foldedCorner.Apply();
        }
    }

    private static float NoteCrease(Vector2 point, Vector2 start, Vector2 end, float strength)
    {
        Vector2 axis = end - start;
        float along = Vector2.Dot(point - start, axis) / axis.sqrMagnitude;
        Vector2 normal = new Vector2(-axis.y, axis.x).normalized;
        float distance = Vector2.Dot(point - start, normal);
        float fade = Mathf.SmoothStep(0, 1, Mathf.Clamp01(along / 0.18f))
            * Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - along) / 0.18f));
        float shadow = Mathf.Exp(-distance * distance / 0.65f);
        float highlight = Mathf.Exp(-(distance - 1.15f) * (distance - 1.15f) / 0.8f);
        return (highlight * 0.6f - shadow) * strength * fade;
    }

    private static void EnsureRestartPaper()
    {
        if (restartPaper != null) return;
        // One antialiased silhouette: the outer corner is actually absent, and
        // its underside folds inward across the diagonal rather than being pasted on.
        const int density = 3, width = 250, height = 62;
        const float turn = 16f;
        restartPaper = new Texture2D(width * density, height * density, TextureFormat.RGBA32, false)
        { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var pixels = new Color32[restartPaper.width * restartPaper.height];
        for (int y = 0; y < restartPaper.height; y++)
        for (int x = 0; x < restartPaper.width; x++)
        {
            var point = new Vector2((x + 0.5f) / density, height - (y + 0.5f) / density);
            float cut = width + height - turn - point.x - point.y;
            float alpha = Mathf.Clamp01(cut * density + 0.5f);
            float grain = (((x * 17 + y * 31) % 29) / 28f - 0.5f) * 0.003f;
            float creases = NoteCrease(point, new Vector2(174, 2), new Vector2(215, 25), 0.021f)
                + NoteCrease(point, new Vector2(7, 45), new Vector2(58, 60), 0.016f)
                + NoteCrease(point, new Vector2(111, 58), new Vector2(155, 46), 0.012f);
            Color paper = new Color(0.98f + grain + creases, 0.97f + grain + creases, 0.93f + grain + creases, alpha);
            float cornerX = point.x - (width - turn), cornerY = point.y - (height - turn);
            if (cornerX >= 0 && cornerY >= 0)
            {
                float depth = (cornerX + cornerY) / turn;
                float light = 0.865f + depth * 0.055f;
                float crease = Mathf.Exp(-cut * cut / 0.28f) * 0.04f;
                paper = new Color(light + grain - crease, light * 0.982f + grain - crease,
                    light * 0.925f + grain - crease, alpha);
            }
            else
            {
                // Small contact shadow along the two free edges of the turned tip.
                float edge = Mathf.Min(Mathf.Abs(cornerX), Mathf.Abs(cornerY));
                if (cornerX > -2 && cornerY > -2)
                {
                    float shade = Mathf.Exp(-edge * edge / 1.4f) * 0.035f;
                    paper.r -= shade; paper.g -= shade; paper.b -= shade;
                }
            }
            pixels[y * restartPaper.width + x] = paper;
        }
        restartPaper.SetPixels32(pixels);
        restartPaper.Apply(false, true);
    }

    private static void PaperCard(Rect card, Color color)
    {
        var size = new Vector2Int(Mathf.RoundToInt(card.width), Mathf.RoundToInt(card.height));
        if (!cardShapes.TryGetValue(size, out var texture) || texture == null)
        {
            texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false)
            { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size.x * size.y];
            for (int y = 0; y < size.y; y++)
                for (int x = 0; x < size.x; x++)
                    pixels[y * size.x + x] = x + y < size.x + size.y - 48
                        ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
            texture.SetPixels32(pixels); texture.Apply(false, true);
            cardShapes[size] = texture;
        }
        // A single shape avoids seams caused by fractional screen scaling.
        GUI.color = color;
        GUI.DrawTexture(card, texture);
        GUI.color = Color.white;
    }

    private static void FoldedCorner(Rect card)
    {
        EnsureCornerTexture();
        var rect = new Rect(card.xMax - 48, card.y, 48, 48);
        GUI.color = new Color(0.31f, 0.29f, 0.24f, 0.18f);
        GUI.DrawTexture(new Rect(rect.x - 2, rect.y + 4, rect.width, rect.height), foldedCorner);
        GUI.color = new Color(0.84f, 0.82f, 0.74f);
        GUI.DrawTexture(rect, foldedCorner);
        GUI.color = Color.white;
    }

    private void DrawForms(Rect area, float gap, float decrement)
    {
        if (openingForms == null || openingForms.Length == 0) return;
        float total = gap * (openingForms.Length - 1);
        for (int i = 0; i < openingForms.Length; i++) total += 94 - i * decrement;
        float x = area.center.x - total / 2;
        for (int i = 0; i < openingForms.Length; i++)
        {
            float size = 94 - i * decrement;
            if (openingForms[i] != null)
                GUI.DrawTexture(new Rect(x, area.center.y - size / 2, size, size), openingForms[i].texture, ScaleMode.ScaleToFit, true);
            x += size + gap;
        }
    }

    private void OnGUI()
    {
        if (player == null) return;
        float scale = InterfaceScale(Screen.width, Screen.height);
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * scale);
        float width = Screen.width / scale, height = Screen.height / scale;
        Paper(new Rect(0, 0, width, HeaderHeight), new Color(0.97f, 0.96f, 0.92f, 0.97f));
        Paper(new Rect(24, 63, width - 48, 1), new Color(0.65f, 0.65f, 0.59f, 0.4f));
        GUI.Label(new Rect(24, 8, 320, 18), "DEVOLVE / ESCAPE THE FOLD", Text(11, Ink));
        GUI.Label(new Rect(24, 25, 440, 30), chapter + "  /  " + title, Text(20, Ink));
        GUI.Label(new Rect(width - 410, 8, 385, 22), "Vorm " + (player.FormIndex + 1) + " van 4: " + player.FormLabel + "  |  " + player.RemainingSplits + " vouwen over", Text(15, Ink, TextAnchor.MiddleRight));
        GUI.Label(new Rect(width - 400, 30, 375, 22), guide != null
            ? "WASD / pijlen | Spatie: vouwen | R: herstart | M: geluid"
            : "R: herstart | M: geluid", Text(12, Ink, TextAnchor.MiddleRight));
        if (guide != null && !opening)
        {
            Paper(new Rect(0, height - TutorialFooterHeight, width, TutorialFooterHeight), new Color(0.97f, 0.96f, 0.92f, 0.97f));
            GUI.Label(new Rect(28, height - 43, width - 56, 38), guide.Hint, Text(15, Ink, TextAnchor.MiddleCenter));
        }
        if (showRestartHint && !opening && !Completed) DrawRestartHint(width, height, scale);
        if (opening) DrawOpening(width, height);
        if (Completed) DrawEnding(width, height);
        GUI.matrix = Matrix4x4.identity;
    }

    private void DrawRestartHint(float width, float height, float scale)
    {
        Camera camera = Camera.main;
        if (camera == null) return;
        Vector3 screen = camera.WorldToScreenPoint(player.transform.position);
        float playerX = screen.x / scale, playerY = (Screen.height - screen.y) / scale;
        const float cardWidth = 250, cardHeight = 62;
        float x = playerX + 30;
        if (x + cardWidth > width - 18) x = playerX - cardWidth - 30;
        x = Mathf.Clamp(x, 18, Mathf.Max(18, width - cardWidth - 18));
        float y = Mathf.Clamp(playerY + 28, HeaderHeight + 18, Mathf.Max(HeaderHeight + 18, height - cardHeight - 18));
        var card = new Rect(x, y, cardWidth, cardHeight);
        float left = restartHintUntil - Time.unscaledTime;
        Color oldColor = GUI.color;
        float alpha = Mathf.Clamp01(Mathf.Min((RestartNoteDuration - left) / 0.20f, left / 0.35f));
        EnsureRestartPaper();
        GUI.color = new Color(0.20f, 0.18f, 0.14f, alpha * 0.13f);
        GUI.DrawTexture(new Rect(x + 2, y + 3, cardWidth, cardHeight), restartPaper);
        GUI.color = new Color(1, 1, 1, alpha * 0.97f);
        GUI.DrawTexture(card, restartPaper);
        GUI.color = new Color(1, 1, 1, alpha);
        GUI.Label(new Rect(x + 14, y + 6, cardWidth - 28, 23), "Geen weg meer?", Text(14, Ink));
        GUI.Label(new Rect(x + 14, y + 29, cardWidth - 28, 23), "Druk op R om opnieuw te beginnen.", Text(12, Ink));
        GUI.color = oldColor;
    }

    private void DrawOpening(float width, float height)
    {
        Paper(new Rect(0, 0, width, height), new Color(0.20f, 0.22f, 0.25f, 0.66f));
        var card = new Rect(width / 2 - 310, height / 2 - 215, 620, 430);
        PaperCard(new Rect(card.x + 7, card.y + 9, card.width, card.height), new Color(0, 0, 0, 0.16f));
        PaperCard(card, new Color(0.98f, 0.97f, 0.92f));
        FoldedCorner(card);
        GUI.Label(new Rect(card.x + 30, card.y + 24, 560, 48), "DEVOLVE", Text(40, Ink, TextAnchor.MiddleCenter));
        GUI.Label(new Rect(card.x + 30, card.y + 71, 560, 24), "ESCAPE THE FOLD", Text(15, Ink, TextAnchor.MiddleCenter));
        DrawForms(new Rect(card.x + 50, card.y + 113, card.width - 100, 100), 50, 17);
        GUI.Label(new Rect(card.x + 30, card.y + 223, card.width - 60, 94), "Elke vouw brengt je dichter bij de uitgang.\nMaar om verder te komen, moet je iets van jezelf achterlaten.\nWat achterblijft, opent de weg.", Text(18, Ink, TextAnchor.MiddleCenter));
        if (PaperButton(new Rect(card.x + 180, card.y + 335, 260, 44), "Zoek de weg naar buiten", new Color(0.76f, 0.83f, 0.76f))) Begin();
        GUI.Label(new Rect(card.x + 30, card.y + 383, 560, 24), "of druk op Enter", Text(12, Ink, TextAnchor.MiddleCenter));
    }

    private void DrawEnding(float width, float height)
    {
        Paper(new Rect(0, 0, width, height), new Color(0.20f, 0.22f, 0.25f, 0.65f));
        var card = new Rect(width / 2 - 330, height / 2 - 230, 660, 460);
        var gold = new Color(0.79f, 0.65f, 0.36f);
        PaperCard(new Rect(card.x + 17, card.y + 19, card.width, card.height), new Color(0, 0, 0, 0.16f));
        PaperCard(new Rect(card.x - 9, card.y + 8, card.width, card.height), new Color(0.85f, 0.83f, 0.76f));
        PaperCard(card, new Color(0.98f, 0.97f, 0.92f));
        FoldedCorner(card);
        GUI.Label(new Rect(card.x + 42, card.y + 28, 450, 25), "ESCAPE THE FOLD / VOLTOOID", Text(12, Ink));
        GUI.Label(new Rect(card.x + 40, card.y + 66, 460, 75), "Ontsnapt!", Text(55, Color.black));
        var endingQuote = Text(21, Ink);
        endingQuote.fontStyle = FontStyle.Italic;
        GUI.Label(new Rect(card.x + 44, card.y + 147, 470, 66), "“Een paar vouwen kleiner.\nEen wereld verder.”", endingQuote);
        if (endingExit != null) GUI.DrawTexture(new Rect(card.x + 505, card.y + 60, 110, 125), endingExit.texture, ScaleMode.ScaleToFit, true);
        DrawForms(new Rect(card.x + 40, card.y + 228, card.width - 80, 108), 70, 18);
        if (PaperButton(new Rect(card.x + 110, card.y + 389, 210, 43), "Opnieuw spelen", gold)) { openingSeen = false; PaperTransition.LoadLevel(0); }
        if (PaperButton(new Rect(card.x + 340, card.y + 389, 210, 43), "Afsluiten", gold))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
