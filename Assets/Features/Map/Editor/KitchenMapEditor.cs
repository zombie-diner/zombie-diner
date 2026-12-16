using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using Unity.AI.Navigation.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Inspector for KitchenMap: a tile palette, a paintable grid, and buttons to build the map
// into the scene and bake the NavMesh.
//   Left click / drag  = paint with the selected tile
//   Right click / drag = erase (back to floor)
[CustomEditor(typeof(KitchenMap))]
public class KitchenMapEditor : Editor
{
    private const string GeneratedName = "Generated Kitchen";
    private const string MaterialFolder = "Assets/Features/Map/Materials";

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
            e.Use(); // no right-click menu over the grid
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

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Bake NavMesh")) BakeNavMesh(map);
        if (GUILayout.Button("Hide Old Level Objects")) HideOldLevel(map);
        EditorGUILayout.EndHorizontal();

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

    private static void Build(KitchenMap map)
    {
        AutoFill(map);
        map.FitToSize();

        Undo.SetCurrentGroupName("Build Kitchen Map");
        int undoGroup = Undo.GetCurrentGroup();

        // Replace whatever was built last time
        Transform old = map.transform.Find(GeneratedName);
        if (old != null) Undo.DestroyObjectImmediate(old.gameObject);

        GameObject root = new GameObject(GeneratedName);
        Undo.RegisterCreatedObjectUndo(root, "Build Kitchen Map");
        root.transform.SetParent(map.transform, false);

        float cell = map.cellSize;
        Vector3 counterSize = new Vector3(cell * 0.98f, map.counterHeight, cell * 0.98f);

        // One floor under the whole grid, top at y = 0
        BuildFloor(map, root.transform, cell);

        List<Transform> spawns = new List<Transform>();
        Vector3? playerStart = null;

        for (int y = 0; y < map.height; y++)
        {
            for (int x = 0; x < map.width; x++)
            {
                char symbol = map.GetCell(x, y);
                Vector3 pos = map.CellToLocal(x, y);
                string suffix = $" ({x},{y})";
                float facing = FacingRotation(map, x, y);

                switch (symbol)
                {
                    case KitchenMap.Wall:
                        Block("Wall" + suffix, root.transform, pos, new Vector3(cell, map.wallHeight, cell),
                            Mat(symbol), map.wallModel, facing, fitHeightExact: true);
                        break;

                    case KitchenMap.Counter:
                        Station<TableSlot>("Counter" + suffix, root.transform, pos, counterSize, symbol,
                            map.counterModel, facing);
                        break;

                    case KitchenMap.ChoppingBoard:
                        ChoppingBoard board = Station<ChoppingBoard>("Chopping Board" + suffix, root.transform, pos,
                            counterSize, symbol, map.counterModel, facing);
                        board.gameObject.AddComponent<StationProgressBar>();
                        if (map.choppingBoardProp != null)
                        {
                            AddTopProp(board.transform, map.choppingBoardProp, counterSize.y,
                                new Vector3(0.6f, 0.6f, 0.6f), facing);
                            Transform snap = board.transform.Find("SnapPoint");
                            if (snap != null) snap.localPosition = new Vector3(0f, counterSize.y + 0.08f, 0f);
                        }
                        break;

                    case KitchenMap.Stove:
                        // Comes with its own pan when the game starts; the pan shows the cooking bar
                        CookingPan stove = Station<CookingPan>("Stove" + suffix, root.transform, pos, counterSize,
                            symbol, map.stoveModel, facing);
                        SetStationSound(stove, "readySound", "Pan ready");
                        if (map.panPrefab != null)
                        {
                            SerializedObject stoveSo = new SerializedObject(stove);
                            stoveSo.FindProperty("panPrefab").objectReferenceValue = map.panPrefab;
                            stoveSo.ApplyModifiedPropertiesWithoutUndo();
                        }
                        break;

                    case KitchenMap.Trash:
                        Block("Trash Bin" + suffix, root.transform, pos,
                            new Vector3(cell * 0.7f, map.counterHeight, cell * 0.7f), Mat(symbol),
                            map.trashModel, facing, fitHeightExact: true)
                            .AddComponent<TrashBin>();
                        break;

                    case KitchenMap.ShotgunStation:
                        Guns("Shotgun Station" + suffix, root.transform, pos, counterSize, symbol, map.shotgun,
                            map.counterModel, facing);
                        break;
                    case KitchenMap.FreeShotgunCounter:
                        StockGunCounter("Shotgun Counter" + suffix, root.transform, pos, counterSize, map.shotgun,
                            map.counterModel, facing);
                        break;
                    case KitchenMap.RifleStation:
                        Guns("Rifle Station" + suffix, root.transform, pos, counterSize, symbol, map.rifle,
                            map.counterModel, facing);
                        break;
                    case KitchenMap.FreeRifleCounter:
                        StockGunCounter("Rifle Counter" + suffix, root.transform, pos, counterSize, map.rifle,
                            map.counterModel, facing);
                        break;

                    case KitchenMap.GrenadeLauncherCounter:
                        StockGunCounter("Grenade Launcher Counter" + suffix, root.transform, pos, counterSize,
                            map.grenadeLauncher, map.counterModel, facing);
                        break;

                    case KitchenMap.HealthStation:
                        SetPurchaseSound(Block("Health Station" + suffix, root.transform, pos, counterSize, Mat(symbol),
                            map.counterModel, facing)
                            .AddComponent<HealthStation>());
                        break;

                    case KitchenMap.Serving:
                        ServingTable serving = Station<ServingTable>("Serving Window" + suffix, root.transform, pos,
                            counterSize, symbol, map.servingModel != null ? map.servingModel : map.counterModel, facing);
                        SetArray(serving, "recipes", map.servingRecipes);
                        SetStationSound(serving, "serveSound", "Order served");
                        break;

                    case KitchenMap.MeatCrate:
                        Crate("Meat Crate" + suffix, root.transform, pos, counterSize, symbol, map.meatPrefab,
                            map.meatCrateModel, map.crateModelScale, facing, showIcon: map.meatCrateModel == null);
                        break;
                    case KitchenMap.LettuceCrate:
                        Crate("Lettuce Crate" + suffix, root.transform, pos, counterSize, symbol, map.lettucePrefab,
                            map.lettuceCrateModel, map.crateModelScale, facing, showIcon: map.lettuceCrateModel == null);
                        break;
                    case KitchenMap.BunCrate:
                        Crate("Bun Crate" + suffix, root.transform, pos, counterSize, symbol, map.bunPrefab,
                            map.bunCrateModel, map.crateModelScale, facing, showIcon: map.bunCrateModel == null);
                        break;
                    case KitchenMap.PlateCrate:
                        Crate("Plate Crate" + suffix, root.transform, pos, counterSize, symbol, map.platePrefab,
                            map.plateCrateModel, map.crateModelScale, facing, showIcon: true);
                        break;

                    case KitchenMap.ZombieSpawn:
                        GameObject spawn = new GameObject("Zombie Spawn" + suffix);
                        spawn.transform.SetParent(root.transform, false);
                        spawn.transform.localPosition = pos;
                        spawns.Add(spawn.transform);
                        break;

                    case KitchenMap.PlayerStart:
                        playerStart = map.transform.TransformPoint(pos);
                        break;
                }
            }
        }

        // Hook the spawn points up to the wave spawner
        if (map.waveSpawner != null)
        {
            if (spawns.Count == 0) Debug.LogWarning("KitchenMap: no Zombie Spawn tiles painted, the spawner has nowhere to spawn.");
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

    private const string KayKitFolder = "Assets/External Assets/KayKit_Restaurant_Bits_1.0_FREE/Assets/fbx (unity)";

    private static void BuildFloor(KitchenMap map, Transform parent, float cell)
    {
        Vector3 floorSize = new Vector3(map.width * cell, 0.1f, map.height * cell);
        if (map.floorModel == null)
        {
            GameObject floor = Block("Floor", parent, Vector3.zero, floorSize, Mat(KitchenMap.Floor), walkable: true);
            floor.transform.localPosition = new Vector3(0f, -0.1f, 0f);
            return;
        }

        // Seamless flat collider at y = 0, with tiled 3D floor meshes underneath
        GameObject floorRoot = new GameObject("Floor");
        floorRoot.transform.SetParent(parent, false);
        floorRoot.transform.localPosition = new Vector3(0f, -0.1f, 0f);
        GameObjectUtility.SetStaticEditorFlags(floorRoot, StaticEditorFlags.BatchingStatic);

        BoxCollider box = floorRoot.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.05f, 0f);
        box.size = floorSize;

        Bounds tileBounds = GetPrefabBounds(map.floorModel);
        float scaleX = tileBounds.size.x > 0.001f ? cell / tileBounds.size.x : 1f;
        float scaleZ = tileBounds.size.z > 0.001f ? cell / tileBounds.size.z : 1f;
        float scaleY = Mathf.Min(scaleX, scaleZ);
        Vector3 tileScale = new Vector3(scaleX, scaleY, scaleZ);
        float topY = tileBounds.max.y * scaleY;

        for (int y = 0; y < map.height; y++)
        {
            for (int x = 0; x < map.width; x++)
            {
                GameObject tile = InstantiateModel(map.floorModel, floorRoot.transform, $"Tile ({x},{y})");
                Vector3 pos = map.CellToLocal(x, y);
                tile.transform.localScale = tileScale;
                tile.transform.localPosition = new Vector3(
                    pos.x - tileBounds.center.x * scaleX,
                    0.1f - topY,
                    pos.z - tileBounds.center.z * scaleZ);
                SetBatchingStaticRecursive(tile);
            }
        }
    }

    // Face away from an adjacent wall (or toward an adjacent floor tile; default toward camera / south)
    private static float FacingRotation(KitchenMap map, int x, int y)
    {
        if (map.GetCell(x, y - 1) == KitchenMap.Wall) return 180f;
        if (map.GetCell(x, y + 1) == KitchenMap.Wall) return 0f;
        if (map.GetCell(x - 1, y) == KitchenMap.Wall) return 90f;
        if (map.GetCell(x + 1, y) == KitchenMap.Wall) return 270f;

        if (map.GetCell(x, y + 1) == KitchenMap.Floor) return 180f;
        if (map.GetCell(x, y - 1) == KitchenMap.Floor) return 0f;
        if (map.GetCell(x + 1, y) == KitchenMap.Floor) return 90f;
        if (map.GetCell(x - 1, y) == KitchenMap.Floor) return 270f;
        return 180f;
    }

    // A box with its pivot at floor level: collider on the root, visual model (3D prefab or cube) as a child
    private static GameObject Block(string objectName, Transform parent, Vector3 localPos, Vector3 size, Material material,
        GameObject modelPrefab = null, float yRotation = 0f, Vector3? explicitScale = null, bool fitHeightExact = false,
        bool walkable = false)
    {
        GameObject root = new GameObject(objectName);
        root.transform.SetParent(parent, false);
        root.transform.localPosition = localPos;
        GameObjectUtility.SetStaticEditorFlags(root, StaticEditorFlags.BatchingStatic);

        if (!walkable)
        {
            NavMeshModifier modifier = root.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1; // Not Walkable
        }

        if (modelPrefab != null)
        {
            GameObject model = InstantiateModel(modelPrefab, root.transform, "Model");
            Bounds b = GetLocalBounds(model);

            Vector3 scale;
            if (explicitScale.HasValue)
            {
                scale = explicitScale.Value;
            }
            else
            {
                float sx = b.size.x > 0.001f ? size.x / b.size.x : 1f;
                float sz = b.size.z > 0.001f ? size.z / b.size.z : 1f;
                float refHeight = fitHeightExact ? b.size.y : Mathf.Min(b.size.y, 1f);
                float sy = refHeight > 0.001f ? size.y / refHeight : 1f;
                scale = new Vector3(sx, sy, sz);
            }

            Quaternion rot = Quaternion.Euler(0f, yRotation, 0f);
            Vector3 scaledCenter = Vector3.Scale(b.center, scale);
            Vector3 rotatedOffset = rot * new Vector3(-scaledCenter.x, 0f, -scaledCenter.z);

            model.transform.localScale = scale;
            model.transform.localRotation = rot;
            model.transform.localPosition = new Vector3(rotatedOffset.x, -b.min.y * scale.y, rotatedOffset.z);
            SetBatchingStaticRecursive(model);
        }
        else
        {
            GameObject model = GameObject.CreatePrimitive(PrimitiveType.Cube);
            model.name = "Model";
            Object.DestroyImmediate(model.GetComponent<Collider>());
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
            model.transform.localScale = size;
            model.GetComponent<Renderer>().sharedMaterial = material;
            GameObjectUtility.SetStaticEditorFlags(model, StaticEditorFlags.BatchingStatic);
        }

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, size.y * 0.5f, 0f);
        box.size = size;
        return root;
    }

    private static void AddTopProp(Transform parent, GameObject propPrefab, float surfaceY, Vector3 scale, float yRotation)
    {
        GameObject prop = InstantiateModel(propPrefab, parent, "Prop");
        Bounds b = GetLocalBounds(prop);
        Quaternion rot = Quaternion.Euler(0f, yRotation, 0f);
        Vector3 scaledCenter = Vector3.Scale(b.center, scale);
        Vector3 rotatedOffset = rot * new Vector3(-scaledCenter.x, 0f, -scaledCenter.z);

        prop.transform.localScale = scale;
        prop.transform.localRotation = rot;
        prop.transform.localPosition = new Vector3(rotatedOffset.x, surfaceY - b.min.y * scale.y, rotatedOffset.z);
        SetBatchingStaticRecursive(prop);
    }

    private static GameObject InstantiateModel(GameObject prefab, Transform parent, string name)
    {
        GameObject instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
        if (instance == null)
        {
            instance = Object.Instantiate(prefab, parent);
        }
        instance.name = name;
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        foreach (Collider col in instance.GetComponentsInChildren<Collider>(true))
        {
            Object.DestroyImmediate(col);
        }
        return instance;
    }

    private static Bounds GetPrefabBounds(GameObject prefab)
    {
        GameObject temp = InstantiateModel(prefab, null, "TempBounds");
        Bounds b = GetLocalBounds(temp);
        Object.DestroyImmediate(temp);
        return b;
    }

    private static Bounds GetLocalBounds(GameObject obj)
    {
        MeshFilter[] filters = obj.GetComponentsInChildren<MeshFilter>();
        bool hasBounds = false;
        Bounds combined = new Bounds(Vector3.zero, Vector3.one);

        foreach (MeshFilter mf in filters)
        {
            if (mf.sharedMesh == null) continue;
            Bounds mb = mf.sharedMesh.bounds;
            Matrix4x4 toRoot = obj.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;

            Vector3 min = mb.min;
            Vector3 max = mb.max;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? min.x : max.x,
                    (i & 2) == 0 ? min.y : max.y,
                    (i & 4) == 0 ? min.z : max.z);
                Vector3 localCorner = toRoot.MultiplyPoint3x4(corner);
                if (!hasBounds)
                {
                    combined = new Bounds(localCorner, Vector3.zero);
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(localCorner);
                }
            }
        }
        return combined;
    }

    private static void SetBatchingStaticRecursive(GameObject obj)
    {
        GameObjectUtility.SetStaticEditorFlags(obj, StaticEditorFlags.BatchingStatic);
        foreach (Transform child in obj.transform)
        {
            SetBatchingStaticRecursive(child.gameObject);
        }
    }

    // A counter-height block with a station script and a snap point on top
    private static T Station<T>(string objectName, Transform parent, Vector3 localPos, Vector3 size, char symbol,
        GameObject modelPrefab = null, float yRotation = 0f)
        where T : TableSlot
    {
        GameObject root = Block(objectName, parent, localPos, size, Mat(symbol), modelPrefab, yRotation);

        GameObject snap = new GameObject("SnapPoint");
        snap.transform.SetParent(root.transform, false);
        snap.transform.localPosition = new Vector3(0f, size.y, 0f);

        T station = root.AddComponent<T>();
        SerializedObject so = new SerializedObject(station);
        so.FindProperty("snapPoint").objectReferenceValue = snap.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
        return station;
    }

    // A counter-height crate with a little model of its food on top so you can tell them apart
    private static void Crate(string objectName, Transform parent, Vector3 localPos, Vector3 size, char symbol,
        GameObject food, GameObject crateModel = null, Vector3? crateScale = null, float yRotation = 0f, bool showIcon = true)
    {
        GameObject root = Block(objectName, parent, localPos, size, Mat(symbol), crateModel, yRotation,
            crateModel != null ? crateScale : null);
        FoodCrate crate = root.AddComponent<FoodCrate>();

        if (food == null)
        {
            Debug.LogWarning($"KitchenMap: {objectName} has no food prefab assigned.");
            return;
        }

        SerializedObject so = new SerializedObject(crate);
        so.FindProperty("foodPrefab").objectReferenceValue = food;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (!showIcon) return;

        // Icon: copy just the mesh and materials of the food
        MeshFilter foodMesh = food.GetComponentInChildren<MeshFilter>();
        MeshRenderer foodRenderer = food.GetComponentInChildren<MeshRenderer>();
        if (foodMesh == null || foodRenderer == null || foodMesh.sharedMesh == null) return;

        GameObject icon = new GameObject("Icon");
        icon.transform.SetParent(root.transform, false);
        icon.transform.localScale = foodMesh.transform.lossyScale * 1.15f;
        icon.AddComponent<MeshFilter>().sharedMesh = foodMesh.sharedMesh;
        MeshRenderer iconRenderer = icon.AddComponent<MeshRenderer>();
        iconRenderer.sharedMaterials = foodRenderer.sharedMaterials;

        float iconBottom = foodMesh.sharedMesh.bounds.min.y * icon.transform.localScale.y;
        float topSurface = size.y;
        Transform crateVisual = root.transform.Find("Model");
        if (crateVisual != null && crateModel != null)
        {
            Bounds cb = GetLocalBounds(crateVisual.gameObject);
            topSurface = crateVisual.localPosition.y + cb.max.y * crateVisual.localScale.y;
        }
        icon.transform.localPosition = new Vector3(0f, topSurface - iconBottom + 0.02f, 0f);
    }

    // A counter-height block that sells a gun
    private static void Guns(string objectName, Transform parent, Vector3 localPos, Vector3 size, char symbol, GunData gun,
        GameObject modelPrefab = null, float yRotation = 0f)
    {
        if (gun == null) Debug.LogWarning($"KitchenMap: {objectName} has no gun assigned.");

        GunStation station = Block(objectName, parent, localPos, size, Mat(symbol), modelPrefab, yRotation)
            .AddComponent<GunStation>();
        SerializedObject so = new SerializedObject(station);
        so.FindProperty("gun").objectReferenceValue = gun;
        so.ApplyModifiedPropertiesWithoutUndo();
        SetPurchaseSound(station);
    }

    private static void StockGunCounter(string objectName, Transform parent, Vector3 localPos, Vector3 size, GunData gun,
        GameObject modelPrefab = null, float yRotation = 0f)
    {
        if (gun == null) Debug.LogWarning($"KitchenMap: {objectName} has no gun assigned.");

        TableSlot slot = Station<TableSlot>(objectName, parent, localPos, size, KitchenMap.Counter, modelPrefab, yRotation);
        GunCounter station = slot.gameObject.AddComponent<GunCounter>();
        SerializedObject so = new SerializedObject(station);
        so.FindProperty("gun").objectReferenceValue = gun;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetPurchaseSound(ShopStation station)
    {
        SetStationSound(station, "purchaseSound", "Purchase");
    }

    private static void SetStationSound(Component station, string field, string clipName)
    {
        SerializedObject settings = new SerializedObject(station);
        settings.FindProperty(field).objectReferenceValue =
            AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Features/Audio/Stations/{clipName}.ogg");
        settings.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetArray(Object target, string property, Object[] values)
    {
        SerializedObject so = new SerializedObject(target);
        SerializedProperty array = so.FindProperty(property);
        if (array == null) return;

        values = values ?? new Object[0];
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedProperties();
    }

    // One material asset per tile type, created the first time it's needed
    private static Material Mat(char symbol)
    {
        KitchenMap.Tile tile = KitchenMap.GetTile(symbol);
        string path = $"{MaterialFolder}/Map_{tile.label.Replace(" ", "")}.mat";

        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        if (!AssetDatabase.IsValidFolder(MaterialFolder))
        {
            Directory.CreateDirectory(MaterialFolder);
            AssetDatabase.Refresh();
        }

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", tile.color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", tile.color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // Fill empty fields by looking up the usual prefabs and scene objects
    private static void AutoFill(KitchenMap map)
    {
        Undo.RecordObject(map, "Build Kitchen Map");
        if (map.meatPrefab == null) map.meatPrefab = FindPrefab("RawMeat");
        if (map.lettucePrefab == null) map.lettucePrefab = FindPrefab("LettuceHead");
        if (map.bunPrefab == null) map.bunPrefab = FindPrefab("Bun");
        if (map.platePrefab == null) map.platePrefab = FindPrefab("Plate");
        if (map.panPrefab == null) map.panPrefab = FindPrefab("Pan");

        if (map.floorModel == null) map.floorModel = LoadKayKit("floor_kitchen_small.fbx");
        if (map.counterModel == null) map.counterModel = LoadKayKit("kitchencounter_straight_A.fbx");
        if (map.choppingBoardProp == null) map.choppingBoardProp = LoadKayKit("cuttingboard.fbx");
        if (map.stoveModel == null) map.stoveModel = LoadKayKit("stove_single.fbx");
        if (map.servingModel == null) map.servingModel = LoadKayKit("kitchencounter_straight_B.fbx");
        if (map.meatCrateModel == null) map.meatCrateModel = LoadKayKit("crate_steak.fbx");
        if (map.lettuceCrateModel == null) map.lettuceCrateModel = LoadKayKit("crate_lettuce.fbx");
        if (map.bunCrateModel == null) map.bunCrateModel = LoadKayKit("crate_buns.fbx");
        if (map.plateCrateModel == null) map.plateCrateModel = LoadKayKit("crate.fbx");

        if (map.shotgun == null) map.shotgun = FindGun("Shotgun");
        if (map.rifle == null) map.rifle = FindGun("Rifle");
        if (map.grenadeLauncher == null) map.grenadeLauncher = FindGun("Grenade Launcher");

        if (map.servingRecipes == null || map.servingRecipes.Length == 0)
        {
            List<Recipe> recipes = new List<Recipe>();
            foreach (string guid in AssetDatabase.FindAssets("t:Recipe"))
                recipes.Add(AssetDatabase.LoadAssetAtPath<Recipe>(AssetDatabase.GUIDToAssetPath(guid)));
            map.servingRecipes = recipes.ToArray();
        }

        if (map.waveSpawner == null) map.waveSpawner = Object.FindAnyObjectByType<WaveSpawner>();
        if (map.player == null)
        {
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null) map.player = player.transform;
        }
        EditorUtility.SetDirty(map);
    }

    private static GameObject LoadKayKit(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<GameObject>($"{KayKitFolder}/{fileName}");
    }

    private static GunData FindGun(string assetName)
    {
        foreach (string guid in AssetDatabase.FindAssets(assetName + " t:GunData"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == assetName) return AssetDatabase.LoadAssetAtPath<GunData>(path);
        }
        return null;
    }

    private static GameObject FindPrefab(string prefabName)
    {
        foreach (string guid in AssetDatabase.FindAssets(prefabName + " t:Prefab"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == prefabName)
                return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        return null;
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

    // ---- Old level ----

    private static void HideOldLevel(KitchenMap map)
    {
        Transform generated = map.transform.Find(GeneratedName);
        List<GameObject> found = new List<GameObject>();

        foreach (GameObject go in map.gameObject.scene.GetRootGameObjects())
        {
            if (go == map.gameObject || !go.activeSelf) continue;

            bool isOldLevel = go.name == "Floor" || go.name.StartsWith("Obstacle") ||
                              go.GetComponent<TableSlot>() != null || go.GetComponent<FoodCrate>() != null ||
                              go.name == "ZombieSpawnPoints";
            if (isOldLevel) found.Add(go);
        }

        if (found.Count == 0)
        {
            EditorUtility.DisplayDialog("Hide old level", "Didn't find any old floor, obstacles, stations or crates.", "OK");
            return;
        }

        List<string> names = new List<string>();
        foreach (GameObject go in found) names.Add(go.name);
        if (!EditorUtility.DisplayDialog("Hide old level",
                "Turn these objects off? (They're only disabled, not deleted.)\n\n" + string.Join("\n", names),
                "Turn off", "Cancel")) return;

        foreach (GameObject go in found)
        {
            Undo.RecordObject(go, "Hide Old Level");
            go.SetActive(false);
        }
        EditorSceneManager.MarkSceneDirty(map.gameObject.scene);
    }
}
