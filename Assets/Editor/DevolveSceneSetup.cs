using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Small authored maze trees: branches may be added without bypassing a puzzle door.
public static class DevolveSceneSetup
{
    private const float Step = 1.7f;
    private const float Thickness = 0.26f;
    private const string Art = "Assets/Art/Final/";
    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

    [MenuItem("DEVOLVE/Preview Ending (Play Mode)")]
    public static void PreviewEnding() => Object.FindFirstObjectByType<LevelControls>()?.Complete();

    [MenuItem("DEVOLVE/Preview Ending (Play Mode)", true)]
    public static bool CanPreviewEnding() => EditorApplication.isPlaying;

    [MenuItem("DEVOLVE/Preview Level Fold (Play Mode)")]
    public static void PreviewLevelFold() => PaperTransition.LoadLevel(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex, true);

    [MenuItem("DEVOLVE/Preview Level Fold (Play Mode)", true)]
    public static bool CanPreviewLevelFold() => EditorApplication.isPlaying && !PaperTransition.IsBusy;

    [MenuItem("DEVOLVE/Preview Restart Note (No Folds)")]
    public static void PreviewRestartNote() => Object.FindFirstObjectByType<LevelControls>()?.SuggestRestart();

    [MenuItem("DEVOLVE/Preview Restart Note (No Folds)", true)]
    public static bool CanPreviewRestartNote() => EditorApplication.isPlaying && !PaperTransition.IsBusy
        && Object.FindFirstObjectByType<PlayerForm>() is PlayerForm player && player.RemainingSplits == 0;

    [MenuItem("DEVOLVE/Check Audio (Play Mode)")]
    public static void CheckAudio()
    {
        var players = Object.FindObjectsByType<PaperAudio>(FindObjectsSortMode.None);
        if (players.Length != 1) throw new InvalidOperationException("Expected exactly one persistent audio player.");
        var sources = players[0].GetComponents<AudioSource>();
        if (sources.Length != 2 || sources[0].clip == null || !sources[0].isPlaying || !sources[0].loop)
            throw new InvalidOperationException("Background music is not playing as a loop.");
        var listeners = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        if (listeners.Length != 1 || !listeners[0].enabled) throw new InvalidOperationException("Expected one active audio listener.");
        Debug.Log("DEVOLVE audio check passed: " + sources[0].clip.name + " playing, loop enabled, one music source and one effects source.");
    }

    [MenuItem("DEVOLVE/Check Audio (Play Mode)", true)]
    public static bool CanCheckAudio() => EditorApplication.isPlaying;

    private sealed class Maze
    {
        public readonly int width, height;
        public readonly HashSet<int> passages = new HashSet<int>();
        public readonly HashSet<int> used = new HashSet<int>();
        public readonly HashSet<int> chamber = new HashSet<int>();
        public readonly Dictionary<int, int> doors = new Dictionary<int, int>();
        public readonly Dictionary<int, int> extraNarrow = new Dictionary<int, int>();
        public readonly List<int> plates = new List<int>();
        public int start, exit, narrow = -1, requiredForm;
        public int portalIn = -1, portalOut = -1;

        public Maze(int w, int h) { width = w; height = h; }
        public int Cell(int x, int y) => y * width + x;
        public int Edge(int a, int b) => Mathf.Min(a, b) * 100 + Mathf.Max(a, b);
        public Vector2 Position(int cell) => new Vector2((cell % width - (width - 1) * 0.5f) * Step, (cell / width - (height - 1) * 0.5f) * Step);
        public void Path(string route)
        {
            int previous = -1;
            foreach (string pair in route.Split(' '))
            {
                var xy = pair.Split(',');
                int cell = Cell(int.Parse(xy[0]), int.Parse(xy[1]));
                if (previous >= 0)
                {
                    if ((Position(previous) - Position(cell)).magnitude > Step + 0.01f)
                        throw new InvalidOperationException("Maze path contains a non-adjacent step.");
                    passages.Add(Edge(previous, cell));
                }
                used.Add(cell);
                previous = cell;
            }
        }
        public IEnumerable<int> Neighbors(int cell)
        {
            int x = cell % width, y = cell / width;
            if (x > 0) yield return cell - 1;
            if (x < width - 1) yield return cell + 1;
            if (y > 0) yield return cell - width;
            if (y < height - 1) yield return cell + width;
        }
        public void FillBranches(int seed)
        {
            var random = new System.Random(seed);
            while (used.Count < width * height)
            {
                var options = new List<Vector2Int>();
                for (int a = 0; a < width * height; a++)
                    if (used.Contains(a) && !chamber.Contains(a))
                        foreach (int b in Neighbors(a))
                            if (!used.Contains(b)) options.Add(new Vector2Int(a, b));
                if (options.Count == 0) throw new InvalidOperationException("Unreachable maze cells.");
                var choice = options[random.Next(options.Count)];
                passages.Add(Edge(choice.x, choice.y));
                used.Add(choice.y);
            }
        }
    }

    [MenuItem("DEVOLVE/Build Escape the Fold Levels")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before rebuilding levels.");
        Directory.CreateDirectory("Assets/Prefabs");
        AssetDatabase.Refresh();
        var musicImporter = AssetImporter.GetAtPath("Assets/Art/Incoming/Paper Fold Pulse.mp3") as AudioImporter;
        if (musicImporter != null)
        {
            var settings = musicImporter.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.Streaming;
            musicImporter.defaultSampleSettings = settings;
            musicImporter.SaveAndReimport();
        }
        Sprites.Clear();
        var prefab = PlayerPrefab();
        var intro = new Maze(5, 3);
        intro.Path("0,0 1,0 1,1 2,1 3,1 4,1");
        intro.Path("1,1 0,1 0,2");
        intro.Path("4,2 3,2");
        intro.chamber.UnionWith(new[] { intro.Cell(4,2), intro.Cell(3,2) });
        intro.start = intro.Cell(0, 0); intro.exit = intro.Cell(3, 2);
        intro.doors.Add(intro.Edge(intro.Cell(2, 1), intro.Cell(3, 1)), 0);
        intro.plates.Add(intro.Cell(0, 2));
        intro.narrow = intro.Edge(intro.Cell(3, 1), intro.Cell(4, 1)); intro.requiredForm = 2;
        intro.portalIn = intro.Cell(4, 1); intro.portalOut = intro.Cell(4, 2);
        intro.FillBranches(12);
        SaveLevel(intro, prefab, "Intro", "TUTORIAL", "The First Fold", true);

        var one = new Maze(9, 5);
        one.Path("0,0 0,1 1,1 2,1 2,2 1,2 1,3 2,3 3,3 3,2 4,2 4,1 5,1 6,1 6,2 5,2 5,3 6,3 7,3 7,2 8,2 8,3 8,4 7,4 6,4");
        one.Path("1,3 0,3 0,4");
        one.start = one.Cell(0, 0); one.exit = one.Cell(6, 4);
        one.plates.Add(one.Cell(0, 4));
        one.doors.Add(one.Edge(one.Cell(3, 3), one.Cell(3, 2)), 0);
        one.narrow = one.Edge(one.Cell(6, 1), one.Cell(6, 2)); one.requiredForm = 2;
        one.FillBranches(35);
        SaveLevel(one, prefab, "Level01", "LEVEL 1 VAN 3", "Pieces of Yourself", false);

        var two = new Maze(9, 5);
        two.Path("8,0 7,0 7,1 8,1 8,2 7,2 6,2 6,1 5,1 5,0 4,0 3,0 3,1 4,1 4,2 3,2 2,2 2,3 3,3 4,3 5,3 5,4 4,4 3,4 2,4 1,4 0,4");
        two.Path("7,2 7,3 6,3 6,4");
        two.Path("3,0 2,0 1,0");
        two.Path("8,3 8,4 7,4");
        two.chamber.UnionWith(new[] { two.Cell(8,3), two.Cell(8,4), two.Cell(7,4) });
        two.start = two.Cell(8, 0); two.exit = two.Cell(7, 4);
        two.plates.Add(two.Cell(6, 4)); two.plates.Add(two.Cell(1, 0));
        two.doors.Add(two.Edge(two.Cell(6, 2), two.Cell(6, 1)), 0);
        two.doors.Add(two.Edge(two.Cell(4, 2), two.Cell(3, 2)), 1);
        two.narrow = two.Edge(two.Cell(2, 3), two.Cell(3, 3)); two.requiredForm = 3;
        two.portalIn = two.Cell(0, 4); two.portalOut = two.Cell(8, 3);
        two.FillBranches(61);
        SaveLevel(two, prefab, "Level02", "LEVEL 2 VAN 3", "The Art of Letting Go", false);

        var three = new Maze(12, 7);
        three.Path("0,6 1,6 2,6 2,5 1,5 1,4 2,4 3,4 3,5 3,6 4,6 5,6 5,5 4,5 4,4 5,4 6,4 6,5 7,5 7,6 8,6 9,6 9,5 8,5 8,4 9,4 10,4 11,4 11,3 10,3 9,3 9,2 10,2 11,2 11,1 10,1 9,1 8,1 8,2 7,2 7,3 8,3");
        three.Path("1,4 0,4 0,5");
        three.Path("5,4 5,3 4,3 3,3 3,2 4,2 4,1 3,1");
        three.Path("9,6 10,6 11,6 11,5 10,5");
        three.Path("0,0 1,0 2,0 2,1");
        three.chamber.UnionWith(new[] { three.Cell(0,0), three.Cell(1,0), three.Cell(2,0), three.Cell(2,1) });
        three.start = three.Cell(0, 6); three.exit = three.Cell(2, 1);
        three.plates.Add(three.Cell(0, 5)); three.plates.Add(three.Cell(3, 1)); three.plates.Add(three.Cell(10, 5));
        three.doors.Add(three.Edge(three.Cell(3, 6), three.Cell(4, 6)), 0);
        three.doors.Add(three.Edge(three.Cell(6, 4), three.Cell(6, 5)), 1);
        three.doors.Add(three.Edge(three.Cell(9, 4), three.Cell(10, 4)), 2);
        three.extraNarrow.Add(three.Edge(three.Cell(5, 4), three.Cell(5, 3)), 1);
        three.extraNarrow.Add(three.Edge(three.Cell(8, 5), three.Cell(8, 4)), 2);
        three.narrow = three.Edge(three.Cell(9, 2), three.Cell(10, 2)); three.requiredForm = 3;
        three.portalIn = three.Cell(8, 3); three.portalOut = three.Cell(0, 0);
        three.FillBranches(92);
        SaveLevel(three, prefab, "Level03", "LEVEL 3 VAN 3", "The Final Fold", false);

        EditorBuildSettings.scenes = new[] {
            new EditorBuildSettingsScene("Assets/Scenes/Intro.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Level01.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Level02.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/Level03.unity", true) };
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene("Assets/Scenes/Intro.unity");
        Debug.Log("DEVOLVE: one tutorial and three puzzle levels built; all routes validated with three folds.");
    }

    private static void SaveLevel(Maze maze, GameObject prefab, string name, string chapter, string title, bool tutorial)
    {
        Validate(maze);
        var scene = EditorSceneManager.OpenScene("Assets/Settings/Scenes/URP2DSceneTemplate.unity");
        var camera = Camera.main;
        camera.backgroundColor = new Color(0.88f, 0.86f, 0.81f);
        camera.orthographicSize = 5.2f;
        camera.transform.position = new Vector3(0, 0.15f, -10);
        var fit = camera.gameObject.AddComponent<CameraFit>();
        var cameraData = new SerializedObject(fit);
        cameraData.FindProperty("levelWidth").floatValue = maze.width * Step + 1.1f;
        cameraData.FindProperty("levelHeight").floatValue = tutorial ? 8f : Mathf.Max(10.4f, maze.height * Step / 0.8f);
        cameraData.ApplyModifiedPropertiesWithoutUndo();
        var floor = Picture("Paper surrounds", Vector2.zero, new Vector2(24, 15), "PaperFloor", -20, new Color(0.90f, 0.88f, 0.82f));
        floor.AddComponent<FloorFill>();
        var paperStyle = floor.AddComponent<PaperWorldStyle>();
        Reference(paperStyle, "paperShader", AssetDatabase.LoadAssetAtPath<Shader>("Assets/Art/Shaders/PaperSurface.shader"));
        var boardSize = new Vector2(maze.width * Step + 0.65f, maze.height * Step + 0.65f);
        Picture("Paper edge shadow", new Vector2(0.10f, -0.10f), boardSize, "PaperFloor", -12, new Color(0.66f, 0.64f, 0.58f));
        Picture("The folded sheet", Vector2.zero, boardSize, "PaperFloor", -10, Color.white);
        var controls = new GameObject("Level / " + title).AddComponent<LevelControls>();
        var audio = new GameObject("Paper audio").AddComponent<PaperAudio>();
        Reference(audio, "music", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Incoming/Paper Fold Pulse.mp3"));
        Value(controls, "chapter", chapter); Value(controls, "title", title);
        Reference(controls, "endingExit", Sprite("Exit"));
        var controlsData = new SerializedObject(controls);
        controlsData.FindProperty("showOpening").boolValue = tutorial;
        var openingForms = controlsData.FindProperty("openingForms"); openingForms.arraySize = 4;
        for (int i = 0; i < 4; i++) openingForms.GetArrayElementAtIndex(i).objectReferenceValue = Sprite("Form" + (i + 1));
        controlsData.ApplyModifiedPropertiesWithoutUndo();
        var parent = new GameObject("Connected paper walls").transform;
        var joints = new Dictionary<Vector2Int, int>();
        for (int x = 0; x <= maze.width; x++)
        for (int y = 0; y < maze.height; y++)
        {
            if (x > 0 && x < maze.width && maze.passages.Contains(maze.Edge(maze.Cell(x - 1, y), maze.Cell(x, y)))) continue;
            Wall(new Vector2((x - maze.width * 0.5f) * Step, (y - (maze.height - 1) * 0.5f) * Step), true, parent);
            Joint(joints, new Vector2Int(x, y), 2); Joint(joints, new Vector2Int(x, y + 1), 8);
        }
        for (int y = 0; y <= maze.height; y++)
        for (int x = 0; x < maze.width; x++)
        {
            if (y > 0 && y < maze.height && maze.passages.Contains(maze.Edge(maze.Cell(x, y - 1), maze.Cell(x, y)))) continue;
            Wall(new Vector2((x - (maze.width - 1) * 0.5f) * Step, (y - maze.height * 0.5f) * Step), false, parent);
            Joint(joints, new Vector2Int(x, y), 1); Joint(joints, new Vector2Int(x + 1, y), 4);
        }
        foreach (var pair in joints)
        {
            var joint = pair.Key;
            var position = new Vector2((joint.x - maze.width * 0.5f) * Step, (joint.y - maze.height * 0.5f) * Step);
            int mask = pair.Value;
            int count = 0;
            for (int bit = 0; bit < 4; bit++) if ((mask & (1 << bit)) != 0) count++;
            string art = "WallJoint"; Vector2 size = Vector2.one * 0.30f, offset = Vector2.zero; int basis = mask;
            if (count == 4) { art = "WallCross"; size = Vector2.one * 0.61f; }
            else if (count == 3) { art = "WallT"; size = new Vector2(0.61f, 0.44f); offset = new Vector2(0, 0.095f); basis = 7; }
            else if (count == 2 && mask != 5 && mask != 10)
            { art = "WallCorner"; size = Vector2.one * 0.47f; offset = new Vector2(0.095f, -0.095f); basis = 9; }
            else if (mask == 5 || mask == 10)
            { art = "WallHorizontal"; size = new Vector2(0.40f, Thickness); basis = 5; }
            int turns = 0;
            while (basis != mask && turns < 4) { basis = ((basis << 1) & 15) | (basis >> 3); turns++; }
            var rotation = Quaternion.Euler(0, 0, turns * 90f);
            var cap = Picture("Folded paper joint", position + (Vector2)(rotation * offset), size, art, 2, Color.white);
            cap.transform.rotation = rotation;
            cap.transform.SetParent(parent, true);
        }
        var doors = new PaperDoor[maze.plates.Count];
        foreach (var pair in maze.doors)
        {
            int a = pair.Key / 100, b = pair.Key % 100;
            doors[pair.Value] = Door((maze.Position(a) + maze.Position(b)) / 2, a / maze.width == b / maze.width);
        }
        var plates = new Transform[maze.plates.Count];
        for (int i = 0; i < plates.Length; i++)
        {
            var plate = Picture("Pressure plate " + (i + 1), maze.Position(maze.plates[i]), Vector2.one * 0.85f, "SwitchInactive", -2, Color.white);
            plate.AddComponent<BoxCollider2D>().isTrigger = true;
            var component = plate.AddComponent<PaperSwitch>();
            Reference(component, "door", doors[i]); Reference(component, "inactiveSprite", Sprite("SwitchInactive")); Reference(component, "activeSprite", Sprite("SwitchActive"));
            plates[i] = plate.transform;
        }
        if (maze.narrow >= 0)
        {
            NarrowOpening(maze, maze.narrow, maze.requiredForm);
        }
        foreach (var opening in maze.extraNarrow) NarrowOpening(maze, opening.Key, opening.Value);
        if (maze.portalIn >= 0)
        {
            var a = Portal(maze.Position(maze.portalIn)); var b = Portal(maze.Position(maze.portalOut));
            Reference(a, "destination", b.transform); Reference(b, "destination", a.transform);
        }
        var exit = Picture("Golden way out", maze.Position(maze.exit), Vector2.one * 1.03f, "Exit", -1, Color.white);
        exit.AddComponent<BoxCollider2D>().isTrigger = true; exit.AddComponent<LevelExit>();
        var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        player.transform.position = maze.Position(maze.start);
        if (tutorial)
        {
            var guide = new GameObject("Tutorial guidance").AddComponent<IntroGuide>();
            Reference(guide, "player", player.GetComponent<PlayerForm>()); Reference(guide, "door", doors[0]); Reference(guide, "plate", plates[0]);
            var narrow = new GameObject("Tutorial narrow opening");
            narrow.transform.position = (maze.Position(maze.narrow / 100) + maze.Position(maze.narrow % 100)) / 2;
            Reference(guide, "narrowOpening", narrow.transform);
            var portal = new GameObject("Tutorial portal arrival"); portal.transform.position = maze.Position(maze.portalOut);
            Reference(guide, "portalArrival", portal.transform);
        }
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/" + name + ".unity");
    }

    private static void Joint(Dictionary<Vector2Int, int> joints, Vector2Int vertex, int direction)
    {
        joints.TryGetValue(vertex, out int mask); joints[vertex] = mask | direction;
    }

    private static Vector2 NarrowOpening(Maze maze, int edge, int requiredForm)
    {
        int a = edge / 100, b = edge % 100;
        var center = (maze.Position(a) + maze.Position(b)) / 2;
        bool vertical = a / maze.width == b / maze.width;
        float gap = requiredForm == 3 ? 0.37f : requiredForm == 2 ? 0.53f : 0.73f;
        float length = (Step - gap) / 2;
        for (int sign = -1; sign <= 1; sign += 2)
        {
            float offset = sign * (gap / 2 + length / 2);
            var go = Picture("Narrow folded opening", center + (vertical ? Vector2.up : Vector2.right) * offset,
                new Vector2(length + 0.04f, Thickness), "WallHorizontal", 1, new Color(0.79f, 0.85f, 0.81f));
            go.AddComponent<BoxCollider2D>();
            if (vertical) go.transform.rotation = Quaternion.Euler(0, 0, 90);
        }
        return center;
    }

    private static void Wall(Vector2 position, bool vertical, Transform parent)
    {
        var wall = Picture("Folded wall", position, new Vector2(Step + 0.13f, Thickness), "WallHorizontal", 1, Color.white);
        wall.AddComponent<BoxCollider2D>();
        if (vertical) wall.transform.rotation = Quaternion.Euler(0, 0, 90);
        wall.transform.SetParent(parent, true);
    }

    private static PaperDoor Door(Vector2 position, bool vertical)
    {
        var root = new GameObject("Accordion door"); root.transform.position = position;
        if (vertical) root.transform.rotation = Quaternion.Euler(0, 0, 90);
        root.AddComponent<BoxCollider2D>().size = new Vector2(Step, 0.38f);
        var closed = Picture("Closed paper folds", Vector2.zero, new Vector2(Step + 0.08f, 0.48f), "DoorClosed", 3, Color.white);
        closed.transform.SetParent(root.transform, false);
        var opened = new GameObject("Folds gathered at the edges"); opened.transform.SetParent(root.transform, false);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var fold = Picture("Gathered paper", new Vector2(sign * (Step / 2 - 0.12f), 0), new Vector2(0.27f, 0.48f), "DoorOpen", 3, Color.white);
            fold.GetComponent<SpriteRenderer>().flipX = sign > 0;
            fold.transform.SetParent(opened.transform, false);
        }
        opened.SetActive(false);
        var door = root.AddComponent<PaperDoor>(); Reference(door, "closedVisual", closed); Reference(door, "openVisual", opened);
        return door;
    }

    private static PaperTeleporter Portal(Vector2 position)
    {
        var go = Picture("Paper fold / teleporter", position, Vector2.one * 0.98f, "Teleporter", -1, Color.white);
        go.AddComponent<BoxCollider2D>().isTrigger = true;
        var portal = go.AddComponent<PaperTeleporter>();
        Reference(portal, "coreShader", AssetDatabase.LoadAssetAtPath<Shader>("Assets/Art/Shaders/PaperPortal.shader"));
        return portal;
    }

    private static GameObject PlayerPrefab()
    {
        var fragment = Picture("Paper Fragment", Vector2.zero, Vector2.one * 0.39f, "PaperFragment", 4, Color.white);
        fragment.AddComponent<BoxCollider2D>(); fragment.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        fragment.AddComponent<PaperFragment>();
        var fragmentPrefab = PrefabUtility.SaveAsPrefabAsset(fragment, "Assets/Prefabs/PaperFragment.prefab"); Object.DestroyImmediate(fragment);
        var player = new GameObject("Player");
        player.AddComponent<CircleCollider2D>().radius = 0.38f;
        var body = player.AddComponent<Rigidbody2D>(); body.gravityScale = 0; body.freezeRotation = true; body.interpolation = RigidbodyInterpolation2D.Interpolate;
        var visual = Picture("Origami creature", Vector2.zero, Vector2.one, "Form1", 5, Color.white);
        visual.transform.SetParent(player.transform, false);
        visual.transform.localScale = Vector3.one * 0.98f;
        var movement = player.AddComponent<PlayerMovement>(); Reference(movement, "visual", visual.transform);
        var form = player.AddComponent<PlayerForm>(); Reference(form, "visual", visual.GetComponent<SpriteRenderer>());
        Reference(form, "fragmentPrefab", fragmentPrefab.GetComponent<PaperFragment>());
        var data = new SerializedObject(form); var array = data.FindProperty("forms"); array.arraySize = 4;
        string[] labels = { "Draak", "Vogel", "Vlinder", "Vouw" };
        float[] sizes = { 0.98f, 0.76f, 0.55f, 0.34f }, radii = { 0.38f, 0.30f, 0.21f, 0.13f };
        for (int i = 0; i < 4; i++)
        {
            var item = array.GetArrayElementAtIndex(i);
            item.FindPropertyRelative("sprite").objectReferenceValue = Sprite("Form" + (i + 1));
            item.FindPropertyRelative("visualSize").floatValue = sizes[i]; item.FindPropertyRelative("colliderRadius").floatValue = radii[i]; item.FindPropertyRelative("label").stringValue = labels[i];
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        var prefab = PrefabUtility.SaveAsPrefabAsset(player, "Assets/Prefabs/Player.prefab"); Object.DestroyImmediate(player);
        return prefab;
    }

    private static GameObject Picture(string name, Vector2 position, Vector2 size, string sprite, int order, Color tint)
    {
        var go = new GameObject(name); go.transform.position = position;
        var display = go.AddComponent<SpriteRenderer>(); display.sprite = Sprite(sprite); display.sortingOrder = order; display.color = tint;
        var bounds = display.sprite.bounds.size;
        go.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1);
        return go;
    }

    private static Sprite Sprite(string name)
    {
        if (Sprites.TryGetValue(name, out var cached)) return cached;
        string path = Art + name + ".png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidOperationException("Missing sprite: " + path);
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = Mathf.Max(texture.width, texture.height); importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear; importer.alphaIsTransparency = true;
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        return Sprites[name] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void Reference(Object component, string property, Object target)
    {
        var data = new SerializedObject(component); data.FindProperty(property).objectReferenceValue = target; data.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void Value(Object component, string property, string value)
    {
        var data = new SerializedObject(component); data.FindProperty(property).stringValue = value; data.ApplyModifiedPropertiesWithoutUndo();
    }

    // Search the puzzle state space: walking, leaving a fold on a plate, and shrinking.
    // This verifies the actual authored graph, including mandatory doors and the portal.
    private static void Validate(Maze maze)
    {
        var queue = new Queue<Vector3Int>(); var seen = new HashSet<Vector3Int>();
        queue.Enqueue(new Vector3Int(maze.start, 0, 0));
        while (queue.Count > 0)
        {
            var state = queue.Dequeue(); if (!seen.Add(state)) continue;
            if (state.x == maze.exit) return;
            if (state.y < 3)
            {
                int plate = maze.plates.IndexOf(state.x);
                queue.Enqueue(new Vector3Int(state.x, state.y + 1, plate < 0 ? state.z : state.z | (1 << plate)));
            }
            foreach (int next in maze.Neighbors(state.x))
            {
                int edge = maze.Edge(state.x, next);
                if (!maze.passages.Contains(edge)) continue;
                if (maze.doors.TryGetValue(edge, out int door) && (state.z & (1 << door)) == 0) continue;
                if (edge == maze.narrow && state.y < maze.requiredForm) continue;
                if (maze.extraNarrow.TryGetValue(edge, out int required) && state.y < required) continue;
                queue.Enqueue(new Vector3Int(next, state.y, state.z));
            }
            if (state.x == maze.portalIn) queue.Enqueue(new Vector3Int(maze.portalOut, state.y, state.z));
            if (state.x == maze.portalOut) queue.Enqueue(new Vector3Int(maze.portalIn, state.y, state.z));
        }
        throw new InvalidOperationException("Maze cannot be escaped with three folds.");
    }
}
