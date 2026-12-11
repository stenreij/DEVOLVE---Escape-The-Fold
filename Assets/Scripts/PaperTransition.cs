using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// One screen overlay persists just long enough to reveal the destination scene.
public sealed class PaperTransition : MonoBehaviour
{
    private static PaperTransition instance;
    private bool busy;
    private float opacity;
    private bool drawFold;
    private float fold;
    private Texture2D page;
    private Rect pageRect;
    private Color paperSurround = new Color(0.84f, 0.82f, 0.76f);
    public static bool IsBusy => instance != null && instance.busy;

    public static bool LoadLevel(int buildIndex, bool exitSound = false)
    {
        if (IsBusy || buildIndex < 0 || buildIndex >= SceneManager.sceneCountInBuildSettings) return false;
        return Begin(() => SceneManager.LoadScene(buildIndex), exitSound, exitSound, false);
    }

    public static bool Finish(LevelControls controls)
    {
        if (controls == null || controls.Completed || IsBusy) return false;
        return Begin(controls.Complete, false, true, true);
    }

    private static bool Begin(Action change, bool exitSound, bool foldPage, bool ending)
    {
        if (instance == null)
        {
            var go = new GameObject("Paper level transition");
            instance = go.AddComponent<PaperTransition>();
            DontDestroyOnLoad(go);
        }
        instance.busy = true;
        foreach (var player in FindObjectsByType<PlayerForm>(FindObjectsSortMode.None))
            player.GetComponent<Rigidbody2D>().linearVelocity = Vector2.zero;
        if (exitSound) PaperAudio.PlayTransition(PaperCue.Exit);
        instance.StartCoroutine(instance.Change(change, foldPage, ending));
        return true;
    }

    private IEnumerator Change(Action change, bool foldPage, bool ending)
    {
        if (foldPage && CapturePage())
        {
            drawFold = true;
            yield return Fold(0, 1, 0.38f);
            change();
            yield return null;
            if (!ending)
            {
                // Fit and render the new board while the previous sheet is closed.
                yield return new WaitForEndOfFrame();
                if (CapturePage()) yield return Fold(1, 0, 0.55f);
            }
            drawFold = false;
            ReleasePage();
            busy = false;
            yield break;
        }
        yield return Fade(0, 1, 0.20f);
        change();
        // Let destination Awake/Start and camera fitting finish behind the sheet.
        yield return null;
        yield return Fade(1, 0, 0.18f);
        busy = false;
    }

    private IEnumerator Fold(float from, float to, float duration)
    {
        float elapsed = 0;
        fold = from;
        // Present the fully closed new sheet before starting the reveal. Scene
        // loading and ReadPixels can otherwise consume an entire opening frame.
        yield return null;
        while (elapsed < duration)
        {
            elapsed += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            fold = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        fold = to;
    }

    private bool CapturePage()
    {
        Camera camera = Camera.main;
        var sheet = GameObject.Find("The folded sheet")?.GetComponent<SpriteRenderer>();
        if (camera == null || sheet == null || Screen.width < 1 || Screen.height < 1) return false;
        Bounds bounds = sheet.bounds;
        var shadow = GameObject.Find("Paper edge shadow")?.GetComponent<SpriteRenderer>();
        if (shadow != null) bounds.Encapsulate(shadow.bounds);
        Vector3 min = camera.WorldToScreenPoint(bounds.min), max = camera.WorldToScreenPoint(bounds.max);
        pageRect = new Rect(min.x, Screen.height - max.y, max.x - min.x, max.y - min.y);
        var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
        RenderTexture previousTarget = camera.targetTexture, previousActive = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            if (GraphicsSettings.currentRenderPipeline != null)
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            else camera.Render();
            RenderTexture.active = target;
            ReleasePage();
            page = new Texture2D(Screen.width, Screen.height, TextureFormat.RGBA32, false);
            page.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
            page.Apply(false);
            paperSurround = page.GetPixel(Mathf.Clamp(Mathf.RoundToInt(pageRect.x - 12), 0, page.width - 1),
                Mathf.Clamp(Mathf.RoundToInt(Screen.height - pageRect.center.y), 0, page.height - 1));
            paperSurround.a = 1;
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(target);
        }
        return true;
    }

    private void ReleasePage()
    {
        if (page != null) Destroy(page);
        page = null;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float elapsed = 0;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            opacity = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / duration)));
            yield return null;
        }
        opacity = to;
    }

    private void OnGUI()
    {
        if (opacity <= 0 && !drawFold) return;
        Matrix4x4 matrix = GUI.matrix;
        Color color = GUI.color;
        int depth = GUI.depth;
        GUI.matrix = Matrix4x4.identity;
        GUI.depth = -10000;
        if (drawFold && page != null) DrawFoldedPage();
        else
        {
            GUI.color = new Color(0.98f, 0.97f, 0.94f, opacity);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        }
        GUI.matrix = matrix;
        GUI.color = color;
        GUI.depth = depth;
    }

    private void DrawFoldedPage()
    {
        float header = LevelControls.HeaderHeight * LevelControls.InterfaceScale(Screen.width, Screen.height);
        GUI.color = paperSurround;
        GUI.DrawTexture(new Rect(0, header, Screen.width, Screen.height - header), Texture2D.whiteTexture);
        float angle = fold * Mathf.PI * 0.5f;
        var currentRect = new Rect(pageRect.x * Screen.width / page.width, pageRect.y * Screen.height / page.height,
            pageRect.width * Screen.width / page.width, pageRect.height * Screen.height / page.height);
        float width = currentRect.width * Mathf.Max(0.012f, Mathf.Cos(angle));
        float height = currentRect.height * (1 - Mathf.Sin(angle) * 0.10f);
        var projected = new Rect(currentRect.center.x - width * 0.5f, currentRect.center.y - height * 0.5f, width, height);
        GUI.color = new Color(0.24f, 0.21f, 0.16f, Mathf.Sin(angle) * 0.17f);
        GUI.DrawTexture(new Rect(projected.x + fold * 6, projected.y + fold * 7, width, height), Texture2D.whiteTexture);
        const int panels = 6;
        for (int i = 0; i < panels; i++)
        {
            float shade = 1 - Mathf.Sin(angle) * (i % 2 == 0 ? 0.32f : 0.09f);
            GUI.color = new Color(shade, shade, shade, 1);
            var face = new Rect(projected.x + width * i / panels, projected.y, width / panels + 0.5f, height);
            var uv = new Rect((pageRect.x + pageRect.width * i / panels) / page.width,
                1 - pageRect.yMax / page.height, pageRect.width / panels / page.width, pageRect.height / page.height);
            GUI.DrawTextureWithTexCoords(face, page, uv, false);
            if (i > 0)
            {
                GUI.color = new Color(0.28f, 0.24f, 0.18f, Mathf.Sin(angle) * 0.28f);
                GUI.DrawTexture(new Rect(face.x, face.y, Mathf.Min(1.5f, face.width * 0.2f), height), Texture2D.whiteTexture);
            }
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
        ReleasePage();
    }
}
