using System;
using UnityEngine;

// A grid layout for the kitchen. Paint tiles in the Inspector, then click "Build Map".
// The builder (KitchenMapEditor) creates walls, counters, stations, crates and spawn points
// as children of this object. Put this on an empty GameObject at the world origin.
public class KitchenMap : MonoBehaviour
{
    // ---- Tile types ----

    [Serializable]
    public struct Tile
    {
        public char symbol;
        public string label;
        public Color color;

        public Tile(char symbol, string label, Color color)
        {
            this.symbol = symbol;
            this.label = label;
            this.color = color;
        }
    }

    public const char Floor = '.';
    public const char Wall = '#';
    public const char Counter = 'C';
    public const char ChoppingBoard = 'K';
    public const char Stove = 'S';
    public const char Serving = 'X';
    public const char MeatCrate = 'M';
    public const char LettuceCrate = 'L';
    public const char BunCrate = 'B';
    public const char PlateCrate = 'P';
    public const char Trash = 'T';
    public const char ShotgunStation = 'G';
    public const char RifleStation = 'R';
    public const char FreeShotgunCounter = 'g';
    public const char FreeRifleCounter = 'r';
    public const char GrenadeLauncherCounter = 'N';
    public const char HealthStation = 'H';
    public const char ZombieSpawn = 'Z';
    public const char PlayerStart = '@';

    // The brush palette, in the order shown in the Inspector
    public static readonly Tile[] Tiles =
    {
        new Tile(Floor, "Floor", new Color(0.85f, 0.82f, 0.75f)),
        new Tile(Wall, "Wall", new Color(0.35f, 0.35f, 0.4f)),
        new Tile(Counter, "Counter", new Color(0.75f, 0.6f, 0.4f)),
        new Tile(ChoppingBoard, "Chopping Board", new Color(0.9f, 0.85f, 0.55f)),
        new Tile(Stove, "Stove", new Color(0.25f, 0.25f, 0.25f)),
        new Tile(Serving, "Serving Window", new Color(0.3f, 0.7f, 0.95f)),
        new Tile(MeatCrate, "Meat Crate", new Color(0.85f, 0.35f, 0.35f)),
        new Tile(LettuceCrate, "Lettuce Crate", new Color(0.4f, 0.8f, 0.35f)),
        new Tile(BunCrate, "Bun Crate", new Color(0.95f, 0.7f, 0.3f)),
        new Tile(PlateCrate, "Plate Crate", new Color(0.95f, 0.95f, 0.95f)),
        new Tile(Trash, "Trash Bin", new Color(0.15f, 0.15f, 0.15f)),
        new Tile(ShotgunStation, "Shotgun Station", new Color(0.7f, 0.45f, 0.25f)),
        new Tile(RifleStation, "Rifle Station", new Color(0.45f, 0.55f, 0.4f)),
        new Tile(FreeShotgunCounter, "Free Shotgun Counter", new Color(0.7f, 0.45f, 0.25f)),
        new Tile(FreeRifleCounter, "Free Rifle Counter", new Color(0.45f, 0.55f, 0.4f)),
        new Tile(GrenadeLauncherCounter, "Grenade Launcher Counter", new Color(0.32f, 0.45f, 0.3f)),
        new Tile(HealthStation, "Health Station", new Color(0.55f, 0.95f, 0.75f)),
        new Tile(ZombieSpawn, "Zombie Spawn", new Color(0.45f, 0.75f, 0.3f)),
        new Tile(PlayerStart, "Player Start", new Color(0.95f, 0.3f, 0.85f)),
    };

    public static Tile GetTile(char symbol)
    {
        foreach (Tile tile in Tiles)
        {
            if (tile.symbol == symbol) return tile;
        }
        return Tiles[0];
    }

    // ---- Settings ----

    [Header("Grid")]
    [Min(4)] public int width = 22;
    [Min(4)] public int height = 16;
    [Tooltip("Size of one tile in meters")]
    [Min(0.5f)] public float cellSize = 1.5f;

    [Header("Heights")]
    [Tooltip("Counter / station height. Keep it under 0.9 so shots go over counters.")]
    public float counterHeight = 0.85f;
    public float wallHeight = 2f;

    [Header("Food (auto-filled by name if empty)")]
    public GameObject meatPrefab;
    public GameObject lettucePrefab;
    public GameObject bunPrefab;
    public GameObject platePrefab;
    public GameObject panPrefab;
    [Tooltip("Dishes the serving window accepts")]
    public Recipe[] servingRecipes;

    [Header("3D Models (optional — falls back to colored cubes)")]
    public GameObject floorModel;
    public GameObject wallModel;
    public GameObject counterModel;
    [Tooltip("Placed on top of a counter for Chopping Board tiles")]
    public GameObject choppingBoardProp;
    public GameObject stoveModel;
    public GameObject servingModel;
    public GameObject trashModel;
    public GameObject meatCrateModel;
    public GameObject lettuceCrateModel;
    public GameObject bunCrateModel;
    public GameObject plateCrateModel;
    [Tooltip("Scale applied to crate 3D models (0.7 on X/Z fits 2m crates into 1.5m cells)")]
    public Vector3 crateModelScale = new Vector3(0.7f, 0.85f, 0.7f);

    [Header("Guns (auto-filled by name if empty)")]
    public GunData shotgun;
    public GunData rifle;
    public GunData grenadeLauncher;

    [Header("Scene (auto-found if empty)")]
    public WaveSpawner waveSpawner;
    public Transform player;

    // Row 0 is the top (north / far from the camera). Painted in the Inspector.
    [HideInInspector] public string[] rows = DefaultLayout();

    // ---- Helpers ----

    public char GetCell(int x, int y)
    {
        if (y < 0 || y >= rows.Length || x < 0 || x >= rows[y].Length) return Floor;
        return rows[y][x];
    }

    public void SetCell(int x, int y, char symbol)
    {
        if (y < 0 || y >= rows.Length || x < 0 || x >= rows[y].Length) return;
        char[] row = rows[y].ToCharArray();
        row[x] = symbol;
        rows[y] = new string(row);
    }

    // Pads or trims the rows to match width and height
    public void FitToSize()
    {
        if (rows == null) rows = new string[0];

        string[] fitted = new string[height];
        for (int y = 0; y < height; y++)
        {
            string row = y < rows.Length && rows[y] != null ? rows[y] : "";
            fitted[y] = row.Length >= width ? row.Substring(0, width) : row.PadRight(width, Floor);
        }
        rows = fitted;
    }

    // Local position of the center of a tile, at floor level. The grid is centered on this object.
    public Vector3 CellToLocal(int x, int y)
    {
        return new Vector3((x - (width - 1) * 0.5f) * cellSize, 0f, ((height - 1) * 0.5f - y) * cellSize);
    }

    // A starter kitchen: crates and stations along the top wall, two islands, doors left/right/bottom
    // with zombie spawns just outside them.
    public static string[] DefaultLayout()
    {
        return new[]
        {
            "......................",
            ".##########XX########.",
            ".#BBMLLPP........KKS#.",
            ".#.................S#.",
            ".#.................T#.",
            ".#.....CCgrNC.......#.",
            ".#.....CCCCCC.......#.",
            "Z.........@..........Z",
            ".#..................#.",
            ".#..................#.",
            ".#..CCC........CCC..#.",
            ".#G.................#.",
            ".#R................H#.",
            ".#########....#######.",
            "......................",
            "...........Z..........",
        };
    }

    private void Reset()
    {
        rows = DefaultLayout();
        width = rows[0].Length;
        height = rows.Length;
    }

    private void OnValidate()
    {
        FitToSize();
    }
}
