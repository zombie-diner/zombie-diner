using System.Collections.Generic;
using Unity.AI.Navigation;
using Unity.AI.Navigation.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Inspector for KitchenMap: a tile palette, a paintable grid, and buttons to instantiate tile prefabs
// into the scene and bake the NavMesh.
//   Left click / drag  = paint with the selected tile
//   Right click / drag = erase (back to floor)
[CustomEditor(typeof(KitchenMap))]
public class KitchenMapEditor : Editor
{
    private const string GeneratedName = "Generated Kitchen";

    private char brush = KitchenMap.Wall;
    private bool bakeAfterBuild = true;
    private Vector2Int hovered = new Vector2Int(-1, -1);
    private GUIStyle cellLabel;

    public override void OnInspectorGUI()
    {
        KitchenMap map = (KitchenMap)target;

        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script");
        serializedObject.ApplyModifiedProperties();
        map.FitToSize();

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("Paint", EditorStyles.boldLabel);
        DrawPalette();

        EditorGUILayout.Space(6);
        DrawGrid(map);

        EditorGUILayout.Space(10);
        DrawButtons(map);
    }

    // ---- Palette ----

    private void DrawPalette()
    {
        const int perRow = 3;
        Color oldBackground = GUI.backgroundColor;

        for (int i = 0; i < KitchenMap.Tiles.Length; i += perRow)
        {
            EditorGUILayout.BeginHorizontal();
            for (int j = i; j < Mathf.Min(i + perRow, KitchenMap.Tiles.Length); j++)
            {
                KitchenMap.Tile tile = KitchenMap.Tiles[j];
                bool selected = brush == tile.symbol;

                GUI.backgroundColor = selected ? Color.white : tile.color;
                string text = (selected ? "▶ " : "") + tile.label + "  (" + tile.symbol + ")";
                if (GUILayout.Toggle(selected, text, "Button", GUILayout.Height(24))) brush = tile.symbol;
            }
            EditorGUILayout.EndHorizontal();
        }
        GUI.backgroundColor = oldBackground;

        EditorGUILayout.HelpBox(
            "Left click/drag to paint, right click/drag to erase. Row at the top = far side of the screen.\n" +
            "Zombie spawns go OUTSIDE the walls, with a gap (door) in the wall so they can walk in.",
            MessageType.None);
    }

    // ---- Grid ----

    private void DrawGrid(KitchenMap map)
    {
        if (cellLabel == null)
        {
            cellLabel = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleCenter };
            cellLabel.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
        }

        float available = EditorGUIUtility.currentViewWidth - 40f;
        float cell = Mathf.Clamp(Mathf.Floor(available / map.width), 8f, 26f);

        Rect grid = GUILayoutUtility.GetRect(cell * map.width, cell * map.height,
            GUILayout.ExpandWidth(false));

        HandleMouse(map, grid, cell);

        if (Event.current.type != EventType.Repaint) return;

        EditorGUI.DrawRect(grid, new Color(0.1f, 0.1f, 0.1f));
        for (int y = 0; y < map.height; y++)
        {
            for (int x = 0; x < map.width; x++)
            {
                char symbol = map.GetCell(x, y);
                Rect r = new Rect(grid.x + x * cell + 1f, grid.y + y * cell + 1f, cell - 1f, cell - 1f);

                Color color = KitchenMap.GetTile(symbol).color;
                if (hovered.x == x && hovered.y == y) color = Color.Lerp(color, Color.white, 0.5f);
                EditorGUI.DrawRect(r, color);

                if (symbol != KitchenMap.Floor && cell >= 14f) GUI.Label(r, symbol.ToString(), cellLabel);
            }
        }

        string hoverText = hovered.x >= 0
            ? $"Tile ({hovered.x}, {hovered.y}): {KitchenMap.GetTile(map.GetCell(hovered.x, hovered.y)).label}"
            : $"{map.width} x {map.height} tiles, {map.width * map.cellSize:0.#} x {map.height * map.cellSize:0.#} m";
        Rect info = new Rect(grid.x, grid.yMax + 2f, grid.width + 200f, 18f);
        GUI.Label(info, hoverText, EditorStyles.miniLabel);
    }

    private void HandleMouse(KitchenMap map, Rect grid, float cell)
    {
        Event e = Event.current;
        bool inside = grid.Contains(e.mousePosition);

        Vector2Int newHover = inside
            ? new Vector2Int((int)((e.mousePosition.x - grid.x) / cell), (int)((e.mousePosition.y - grid.y) / cell))
            : new Vector2Int(-1, -1);
        if (newHover != hovered)
        {
            hovered = newHover;
            Repaint();
        }

        if (!inside) return;

        if (e.type == EventType.ContextClick)
        {
            e.Use();
            return;
        }

        if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && (e.button == 0 || e.button == 1))
        {
            char paint = e.button == 1 ? KitchenMap.Floor : brush;
            Paint(map, hovered.x, hovered.y, paint);
            e.Use();
        }
    }

    private void Paint(KitchenMap map, int x, int y, char symbol)
    {
        if (map.GetCell(x, y) == symbol) return;

        Undo.RecordObject(map, "Paint Kitchen Map");

        // Only one player start
        if (symbol == KitchenMap.PlayerStart)
        {
            for (int yy = 0; yy < map.height; yy++)
                for (int xx = 0; xx < map.width; xx++)
                    if (map.GetCell(xx, yy) == KitchenMap.PlayerStart) map.SetCell(xx, yy, KitchenMap.Floor);
        }

        map.SetCell(x, y, symbol);
        EditorUtility.SetDirty(map);
        Repaint();
    }

    // ---- Buttons ----

    private void DrawButtons(KitchenMap map)
    {
        bakeAfterBuild = EditorGUILayout.ToggleLeft("Bake NavMesh after building", bakeAfterBuild);

        GUI.backgroundColor = new Color(0.5f, 0.9f, 0.5f);
        if (GUILayout.Button("Build Map", GUILayout.Height(34)))
        {
            Build(map);
            if (bakeAfterBuild) BakeNavMesh(map);
        }
        GUI.backgroundColor = Color.white;

        if (GUILayout.Button("Bake NavMesh")) BakeNavMesh(map);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Reset to Starter Kitchen") &&
            EditorUtility.DisplayDialog("Reset map", "Replace the painted layout with the starter kitchen?", "Reset", "Cancel"))
        {
            Undo.RecordObject(map, "Reset Kitchen Map");
            map.rows = KitchenMap.DefaultLayout();
            map.width = map.rows[0].Length;
            map.height = map.rows.Length;
            EditorUtility.SetDirty(map);
        }
        if (GUILayout.Button("Clear All") &&
            EditorUtility.DisplayDialog("Clear map", "Erase every tile back to floor?", "Clear", "Cancel"))
        {
            Undo.RecordObject(map, "Clear Kitchen Map");
            for (int y = 0; y < map.height; y++) map.rows[y] = new string(KitchenMap.Floor, map.width);
            EditorUtility.SetDirty(map);
        }
        EditorGUILayout.EndHorizontal();
    }

    // ---- Building ----

    public static void Build(KitchenMap map)
    {
        map.FitToSize();

        Undo.SetCurrentGroupName("Build Kitchen Map");
        int undoGroup = Undo.GetCurrentGroup();

        // Replace whatever was built last time
        Transform old = map.transform.Find(GeneratedName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject root = new GameObject(GeneratedName);
        Undo.RegisterCreatedObjectUndo(root, "Build Kitchen Map");
        root.transform.SetParent(map.transform, false);

        BuildFloor(map, root.transform);

        List<Transform> spawns = new List<Transform>();
        Vector3? playerStart = null;

        for (int y = 0; y < map.height; y++)
        {
            for (int x = 0; x < map.width; x++)
            {
                char symbol = map.GetCell(x, y);
                if (symbol == KitchenMap.Floor) continue;

                Vector3 pos = map.CellToLocal(x, y);
                if (symbol == KitchenMap.PlayerStart)
                {
                    playerStart = map.transform.TransformPoint(pos);
                    continue;
                }

                GameObject prefab = map.GetPrefab(symbol);
                if (prefab == null)
                {
                    Debug.LogError($"KitchenMap: missing prefab for tile '{symbol}' ({KitchenMap.GetTile(symbol).label}).");
                    continue;
                }

                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
                instance.name = $"{KitchenMap.GetTile(symbol).label} ({x},{y})";
                instance.transform.localPosition = pos;

                bool rotate = symbol != KitchenMap.Wall && symbol != KitchenMap.ZombieSpawn;
                bool wallOpening = symbol == KitchenMap.Door || symbol == KitchenMap.Serving;
                float yaw = wallOpening ? WallOpeningRotation(map, x, y) : FacingRotation(map, x, y);
                instance.transform.localRotation = rotate ? Quaternion.Euler(0f, yaw, 0f) : Quaternion.identity;

                if (symbol == KitchenMap.ZombieSpawn) spawns.Add(instance.transform);
            }
        }

        // Hook the spawn points up to the wave spawner
        if (map.waveSpawner != null)
        {
            Undo.RecordObject(map.waveSpawner, "Build Kitchen Map");
            SetArray(map.waveSpawner, "spawnPoints", spawns.ToArray());
        }

        // Move the player to their start tile, keeping their height
        if (playerStart.HasValue && map.player != null)
        {
            Undo.RecordObject(map.player, "Build Kitchen Map");
            Vector3 start = playerStart.Value;
            map.player.position = new Vector3(start.x, map.player.position.y, start.z);
        }

        Undo.CollapseUndoOperations(undoGroup);
        EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
        Debug.Log($"KitchenMap: built {map.width}x{map.height} kitchen with {spawns.Count} zombie spawns.");
    }

    private static void BuildFloor(KitchenMap map, Transform parent)
    {
        float cell = map.cellSize;
        Vector3 floorSize = new Vector3(map.width * cell, 0.1f, map.height * cell);

        GameObject floorRoot = new GameObject("Floor");
        floorRoot.transform.SetParent(parent, false);
        floorRoot.transform.localPosition = new Vector3(0f, -0.1f, 0f);
        GameObjectUtility.SetStaticEditorFlags(floorRoot, StaticEditorFlags.BatchingStatic);

        BoxCollider box = floorRoot.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.05f, 0f);
        box.size = floorSize;

        if (map.floorTilePrefab == null)
        {
            Debug.LogError("KitchenMap: missing floorTilePrefab.");
            return;
        }

        // Only lay interior checkered floor tiles inside the perimeter wall bounding box
        int minX = map.width, maxX = -1, minY = map.height, maxY = -1;
        for (int y = 0; y < map.height; y++)
        {
            for (int x = 0; x < map.width; x++)
            {
                char s = map.GetCell(x, y);
                if (s == KitchenMap.Wall || s == KitchenMap.Door || s == KitchenMap.Serving)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }
        if (maxX < minX) { minX = 0; maxX = map.width - 1; minY = 0; maxY = map.height - 1; }

        float tileY = map.floorTilePrefab.transform.localPosition.y;
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                GameObject tile = (GameObject)PrefabUtility.InstantiatePrefab(map.floorTilePrefab, floorRoot.transform);
                tile.name = $"Tile ({x},{y})";
                Vector3 pos = map.CellToLocal(x, y);
                tile.transform.localPosition = new Vector3(pos.x, tileY, pos.z);
            }
        }
    }

    // Align doors and serving windows flush with the surrounding wall and face inward into the kitchen
    private static float WallOpeningRotation(KitchenMap map, int x, int y)
    {
        bool verticalWall = map.GetCell(x, y - 1) == KitchenMap.Wall || map.GetCell(x, y + 1) == KitchenMap.Wall;
        if (verticalWall) return x < map.width / 2 ? 90f : 270f;
        return y < map.height / 2 ? 180f : 0f;
    }

    // Face away from an adjacent wall (or toward an adjacent floor tile; default toward camera / south)
    private static float FacingRotation(KitchenMap map, int x, int y)
    {
        if (map.GetCell(x, y - 1) == KitchenMap.Wall) return 180f;
        if (map.GetCell(x, y + 1) == KitchenMap.Wall) return 0f;
        if (map.GetCell(x - 1, y) == KitchenMap.Wall) return 90f;
        if (map.GetCell(x + 1, y) == KitchenMap.Wall) return 270f;

        if (IsOpen(map.GetCell(x, y + 1))) return 180f;
        if (IsOpen(map.GetCell(x, y - 1))) return 0f;
        if (IsOpen(map.GetCell(x + 1, y))) return 90f;
        if (IsOpen(map.GetCell(x - 1, y))) return 270f;
        return 180f;
    }

    private static bool IsOpen(char symbol)
    {
        return symbol == KitchenMap.Floor || symbol == KitchenMap.PlayerStart || symbol == KitchenMap.ZombieSpawn;
    }

    private static void SetArray(Object target, string field, Object[] values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty array = so.FindProperty(field);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ---- NavMesh ----

    private static void BakeNavMesh(KitchenMap map)
    {
        NavMeshSurface[] surfaces = Object.FindObjectsByType<NavMeshSurface>();
        if (surfaces.Length == 0)
        {
            EditorUtility.DisplayDialog("No NavMesh Surface",
                "There's no NavMeshSurface in the scene. Add one (e.g. on an empty 'NavMesh' object) and try again.", "OK");
            return;
        }

        // Hide the player while the NavMesh collects geometry, so it doesn't leave a hole where they stand
        GameObject player = map.player != null ? map.player.gameObject : null;
        bool playerWasActive = player != null && player.activeSelf;
        if (playerWasActive) player.SetActive(false);

        NavMeshAssetManager.instance.StartBakingSurfaces(surfaces);

        if (playerWasActive) player.SetActive(true);
        Debug.Log("KitchenMap: baking NavMesh...");
    }
}
