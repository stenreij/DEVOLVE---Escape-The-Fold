using System.Collections.Generic;
using UnityEngine;

// Run after switch Awake has created its animated surface and before the first frame.
[DefaultExecutionOrder(100)]
public sealed class PaperWorldStyle : MonoBehaviour
{
    [SerializeField] private Shader paperShader;
    [SerializeField, Range(0f, 0.3f)] private float contactShadowStrength = 0.12f;
    private readonly List<Material> materials = new List<Material>();
    private Material surface, sheet, shadow, doorPaper, platePaper, exitPaper, insetPaper, wallPaper;

    public static void BindTexture(SpriteRenderer display)
    {
        if (display == null || display.sprite == null) return;
        // Bind before a renderer's first draw, including currently inactive door folds.
        // Refresh this binding when a switch changes from its idle to active texture.
        var properties = new MaterialPropertyBlock();
        display.GetPropertyBlock(properties);
        Texture texture = display.sprite.texture;
        properties.SetTexture("_MainTex", texture);
        properties.SetVector("_MainTex_TexelSize", new Vector4(1f / texture.width, 1f / texture.height, texture.width, texture.height));
        display.SetPropertyBlock(properties);
    }

    private void Start()
    {
        if (paperShader == null) return;
        surface = CreateMaterial("Shared warm paper");
        sheet = CreateMaterial("Textured paper sheet");
        sheet.SetFloat("_Floor", 1);
        shadow = CreateMaterial("Soft paper contact shadows");
        shadow.SetFloat("_ShadowOnly", 1);
        shadow.SetFloat("_ShadowStrength", contactShadowStrength);
        doorPaper = CreateMaterial("Warm grey accordion folds");
        doorPaper.SetFloat("_PaperDepth", 0.055f);
        // The source accordion was photographed much darker than the wall paper.
        doorPaper.SetFloat("_PaperLift", 0.36f);
        wallPaper = CreateMaterial("Defined warm paper walls");
        wallPaper.SetFloat("_PaperDepth", 0.075f);
        wallPaper.SetFloat("_PaperContrast", 1.18f);
        platePaper = CreateMaterial("Recessed paper socket");
        platePaper.SetFloat("_PaperDepth", 0.035f);
        platePaper.SetFloat("_Socket", 1);
        exitPaper = CreateMaterial("Gently animated golden exit");
        exitPaper.SetFloat("_Exit", 1);
        insetPaper = CreateMaterial("Folded edges of paper recesses");
        insetPaper.SetFloat("_Flat", 1);

        // Snapshot before adding shadow renderers; include gathered door folds.
        foreach (var display in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (display.sprite == null || display.gameObject.scene != gameObject.scene) continue;
            string sprite = display.sprite.name;
            bool floor = sprite.StartsWith("PaperFloor");
            bool wall = sprite.StartsWith("Wall");
            bool door = sprite.StartsWith("Door");
            bool plate = sprite.StartsWith("Switch");
            bool portal = sprite.StartsWith("Teleporter");
            bool exit = sprite.StartsWith("Exit");
            if (!floor && !wall && !door && !plate && !portal && !exit) continue;
            // The portal shader shares PaperMaterial.hlsl and keeps its animation.
            if (!portal) display.sharedMaterial = floor ? sheet : door ? doorPaper : plate ? platePaper : exit ? exitPaper : wall ? wallPaper : surface;
            if (floor && (display.name == "The folded sheet" || display.name == "Paper edge shadow"))
            {
                var details = new MaterialPropertyBlock();
                display.GetPropertyBlock(details);
                details.SetFloat("_SheetDetails", 1);
                display.SetPropertyBlock(details);
            }
            BindTexture(display);
            if (floor || !display.enabled) continue;
            // Recesses have inner shadows. A silhouette shadow underneath them
            // would bring back the appearance of an object lying on the paper.
            if (plate || portal || exit) AddInset(display, portal ? 1 : exit ? 2 : 0);
            else AddShadow(display, false);
        }
    }

    private Material CreateMaterial(string label)
    {
        var material = new Material(paperShader) { name = label };
        materials.Add(material);
        return material;
    }

    private void AddShadow(SpriteRenderer source, bool recessed)
    {
        var go = new GameObject("Paper contact shadow");
        go.transform.SetParent(source.transform, false);
        // World-space light direction stays consistent even on rotated doors.
        go.transform.localPosition = source.transform.InverseTransformVector(new Vector3(0.022f, -0.028f, 0));
        go.transform.localScale = Vector3.one * (recessed ? 1f : 1.012f);
        var display = go.AddComponent<SpriteRenderer>();
        display.sprite = source.sprite;
        display.flipX = source.flipX;
        display.flipY = source.flipY;
        display.sharedMaterial = shadow;
        display.color = new Color(1, 1, 1, recessed ? 0.55f : 1f);
        display.sortingLayerID = source.sortingLayerID;
        display.sortingOrder = source.sortingOrder - 1;
        BindTexture(display);
    }

    private Sprite insetSprite;

    private void AddInset(SpriteRenderer source, int kind)
    {
        // Use SpriteRenderer for the floor folds as well as the mechanism itself.
        // This keeps their rendering and sorting consistent in the 2D renderer.
        if (insetSprite == null)
        {
            var texture = Texture2D.whiteTexture;
            insetSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), texture.width, 0, SpriteMeshType.FullRect);
            insetSprite.name = "Paper floor cutout";
        }
        var go = new GameObject("Mechanism folded into floor sheet");
        var plate = source.GetComponentInParent<PaperSwitch>();
        go.transform.SetParent(plate != null ? plate.transform : source.transform, false);
        go.transform.localPosition = source.sprite.bounds.center;
        Vector3 size = source.sprite.bounds.size;
        go.transform.localScale = new Vector3(size.x * 1.35f, size.y * 1.35f, 1);
        var display = go.AddComponent<SpriteRenderer>();
        display.sprite = insetSprite;
        display.sharedMaterial = insetPaper;
        display.sortingLayerID = source.sortingLayerID;
        display.sortingOrder = source.sortingOrder - 1;
        var properties = new MaterialPropertyBlock();
        properties.SetFloat("_InsetKind", kind);
        display.SetPropertyBlock(properties);
    }
    private void OnDestroy()
    {
        foreach (var material in materials) if (material != null) Destroy(material);
        if (insetSprite != null) Destroy(insetSprite);
    }
}
