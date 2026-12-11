using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Read-only checks against saved scenes, including the actual collision geometry.
public static class DevolvePuzzleChecks
{
    private const float Step = 1.7f;
    private struct Obstacle { public Vector2 min, max; public int door; }
    private struct State : IEquatable<State>
    {
        public int cell, form, plates;
        public State(int c, int f, int p) { cell = c; form = f; plates = p; }
        public bool Equals(State other) => cell == other.cell && form == other.form && plates == other.plates;
        public override bool Equals(object obj) => obj is State other && Equals(other);
        public override int GetHashCode() => (cell * 397 ^ form) * 397 ^ plates;
    }

    [MenuItem("DEVOLVE/Check Saved Puzzle Routes")]
    public static void CheckAll()
    {
        foreach (string name in new[] { "Intro", "Level01", "Level02", "Level03" }) Check(name);
        Debug.Log("DEVOLVE puzzle checks PASSED: all four saved scenes can be escaped with three folds, using actual colliders, linked plates, doors and portals.");
    }

    [MenuItem("DEVOLVE/Check Saved Puzzle Routes", true)]
    private static bool CanCheck() => !EditorApplication.isPlaying;

    private static void Check(string name)
    {
        var scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/" + name + ".unity");
        try
        {
            var roots = scene.GetRootGameObjects();
            var transforms = roots.SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
            var player = transforms.Select(t => t.GetComponent<PlayerForm>()).FirstOrDefault(p => p != null);
            var exit = transforms.Select(t => t.GetComponent<LevelExit>()).FirstOrDefault(p => p != null);
            var sheet = transforms.FirstOrDefault(t => t.name == "The folded sheet")?.GetComponent<SpriteRenderer>();
            if (player == null || exit == null || sheet == null) throw new InvalidOperationException(name + ": missing player, exit or paper sheet.");
            var sheetSize = Vector3.Scale(sheet.sprite.bounds.size, sheet.transform.lossyScale);
            int width = Mathf.RoundToInt((sheetSize.x - 0.65f) / Step);
            int height = Mathf.RoundToInt((sheetSize.y - 0.65f) / Step);
            Func<Vector3, int> cell = position => Mathf.RoundToInt(position.x / Step + (width - 1) * 0.5f)
                + width * Mathf.RoundToInt(position.y / Step + (height - 1) * 0.5f);
            Func<int, Vector2> positionOf = c => new Vector2((c % width - (width - 1) * 0.5f) * Step,
                (c / width - (height - 1) * 0.5f) * Step);
            var data = new SerializedObject(player);
            var forms = data.FindProperty("forms");
            var radii = new float[forms.arraySize];
            for (int i = 0; i < radii.Length; i++) radii[i] = forms.GetArrayElementAtIndex(i).FindPropertyRelative("colliderRadius").floatValue;
            if (radii.Length != 4 || data.FindProperty("fragmentPrefab").objectReferenceValue == null)
                throw new InvalidOperationException(name + ": invalid forms or missing fragment prefab.");

            var plateCells = new Dictionary<int, int>();
            var doors = new Dictionary<PaperDoor, int>();
            foreach (var t in transforms)
            {
                var plate = t.GetComponent<PaperSwitch>();
                if (plate == null) continue;
                var plateData = new SerializedObject(plate);
                var door = plateData.FindProperty("door").objectReferenceValue as PaperDoor;
                if (door == null || plateData.FindProperty("activeSprite").objectReferenceValue == null
                    || plateData.FindProperty("inactiveSprite").objectReferenceValue == null)
                    throw new InvalidOperationException(name + ": incomplete plate setup.");
                int index = doors.Count;
                doors.Add(door, index);
                plateCells.Add(cell(t.position), index);
            }
            var portals = new Dictionary<int, int>();
            foreach (var t in transforms)
            {
                var portal = t.GetComponent<PaperTeleporter>();
                if (portal == null) continue;
                var destination = new SerializedObject(portal).FindProperty("destination").objectReferenceValue as Transform;
                if (destination == null) throw new InvalidOperationException(name + ": unlinked portal.");
                portals.Add(cell(t.position), cell(destination.position));
            }
            var obstacles = new List<Obstacle>();
            foreach (var collider in roots.SelectMany(root => root.GetComponentsInChildren<BoxCollider2D>(true)))
            {
                if (!collider.enabled || collider.isTrigger || !collider.gameObject.activeSelf) continue;
                var door = collider.GetComponent<PaperDoor>();
                int doorIndex = -1;
                if (door != null && !doors.TryGetValue(door, out doorIndex)) throw new InvalidOperationException(name + ": unlinked door.");
                Transform t = collider.transform;
                Vector2 center = t.TransformPoint(collider.offset);
                Vector3 x = t.TransformVector(new Vector3(collider.size.x * 0.5f, 0, 0));
                Vector3 y = t.TransformVector(new Vector3(0, collider.size.y * 0.5f, 0));
                var extent = new Vector2(Mathf.Abs(x.x) + Mathf.Abs(y.x), Mathf.Abs(x.y) + Mathf.Abs(y.y));
                obstacles.Add(new Obstacle { min = center - extent, max = center + extent, door = doorIndex });
            }

            var queue = new Queue<State>();
            var seen = new HashSet<State>();
            queue.Enqueue(new State(cell(player.transform.position), 0, 0));
            int goal = cell(exit.transform.position);
            while (queue.Count > 0)
            {
                State state = queue.Dequeue();
                if (!seen.Add(state)) continue;
                if (state.cell == goal)
                {
                    Debug.Log("DEVOLVE " + name + ": collision route passed, " + state.form + " folds, " + seen.Count + " states checked.");
                    return;
                }
                if (state.form + 1 < radii.Length)
                {
                    int mask = state.plates;
                    if (plateCells.TryGetValue(state.cell, out int index)) mask |= 1 << index;
                    queue.Enqueue(new State(state.cell, state.form + 1, mask));
                }
                int column = state.cell % width, row = state.cell / width;
                var neighbors = new List<int>();
                if (column > 0) neighbors.Add(state.cell - 1);
                if (column + 1 < width) neighbors.Add(state.cell + 1);
                if (row > 0) neighbors.Add(state.cell - width);
                if (row + 1 < height) neighbors.Add(state.cell + width);
                foreach (int next in neighbors)
                {
                    Vector2 a = positionOf(state.cell), b = positionOf(next);
                    if (!obstacles.Any(obstacle => (obstacle.door < 0 || (state.plates & (1 << obstacle.door)) == 0)
                        && Blocks(a, b, radii[state.form], obstacle)))
                        queue.Enqueue(new State(next, state.form, state.plates));
                }
                if (portals.TryGetValue(state.cell, out int destination)) queue.Enqueue(new State(destination, state.form, state.plates));
            }
            throw new InvalidOperationException(name + ": no collision-safe route with three folds.");
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }

    private static bool Blocks(Vector2 a, Vector2 b, float radius, Obstacle obstacle)
    {
        Vector2 min = obstacle.min - Vector2.one * (radius - 0.002f);
        Vector2 max = obstacle.max + Vector2.one * (radius - 0.002f);
        if (Mathf.Abs(a.x - b.x) < 0.01f)
            return a.x > min.x && a.x < max.x && Mathf.Max(a.y, b.y) > min.y && Mathf.Min(a.y, b.y) < max.y;
        return a.y > min.y && a.y < max.y && Mathf.Max(a.x, b.x) > min.x && Mathf.Min(a.x, b.x) < max.x;
    }
}
