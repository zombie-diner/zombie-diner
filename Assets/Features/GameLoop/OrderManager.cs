using System;
using System.Collections.Generic;
using UnityEngine;

// One customer order: a dish and how long the player has left to serve it
public class Order
{
    public Recipe Recipe;
    public int Id;
    public float TimeLimit;
    public float TimeLeft;

    // 1 = just ordered, 0 = out of time
    public float FractionLeft => TimeLimit > 0f ? Mathf.Clamp01(TimeLeft / TimeLimit) : 0f;
}

// Hands out orders during a wave, a few open at a time. Every wave has more orders, and they come faster.
// Each recipe joins the menu on its own first wave.
// The wave's orders are done when every one has been served or has run out of time.
public class OrderManager : MonoBehaviour
{
    public static OrderManager Instance { get; private set; }

    [Tooltip("Dishes customers can order (e.g. Burger)")]
    [SerializeField] private Recipe[] recipes;

    [Tooltip("Orders in wave 1")]
    [SerializeField, Min(1)] private int startingOrders = 2;

    [Tooltip("Extra orders added each wave after that")]
    [SerializeField, Min(0)] private int ordersPerWave = 1;

    [Tooltip("Most orders on screen at once")]
    [SerializeField] private int maxOpenOrders = 3;

    [Tooltip("Seconds between new orders while there are still orders to hand out")]
    [SerializeField] private float timeBetweenOrders = 20f;

    [Tooltip("How many seconds shorter that wait gets each wave")]
    [SerializeField, Min(0f)] private float fasterPerWave = 1.5f;

    [Tooltip("The wait never gets shorter than this")]
    [SerializeField, Min(1f)] private float minTimeBetweenOrders = 15f;

    [Tooltip("Seconds before the first order of a wave (or the next one, when no order is open)")]
    [SerializeField] private float quickOrderDelay = 2f;

    private readonly List<Order> open = new List<Order>();
    private bool running;
    private int nextOrderId;
    private readonly Dictionary<int, Order> replicatedOrders = new();
    private float nextOrderTime;
    private int currentWave;
    private bool firstOrderOfWave;
    private readonly List<Recipe> menu = new List<Recipe>();

    private float CurrentTimeBetweenOrders =>
        Mathf.Max(minTimeBetweenOrders, timeBetweenOrders - fasterPerWave * (currentWave - 1));

    public IReadOnlyList<Order> OpenOrders => open;
    public int OrdersStillToCome { get; private set; }
    public bool IsRunning => running;

    public event Action<Order> OrderAdded;
    public event Action<Order> OrderServed;
    public event Action<Order> OrderFailed;
    public event Action WaveOrdersDone;

    private void Awake()
    {
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void StartWave(int wave)
    {
        open.Clear();
        currentWave = wave;
        firstOrderOfWave = true;
        BuildMenu(wave);
        OrdersStillToCome = startingOrders + ordersPerWave * (wave - 1);
        nextOrderTime = Time.time + quickOrderDelay;
        running = true;
    }

    public void Stop()
    {
        running = false;
        open.Clear();
        OrdersStillToCome = 0;
    }

    // Does any open order want this dish?
    public bool WantsDish(Recipe recipe)
    {
        return running && FindOrderFor(recipe) != null;
    }

    // Serve a dish: completes the open order for it that is closest to running out
    public bool TryServe(Recipe recipe)
    {
        Order order = FindOrderFor(recipe);
        if (order == null) return false;

        open.Remove(order);
        OrderServed?.Invoke(order);

        // Don't leave the player waiting long for the next one
        if (open.Count == 0) nextOrderTime = Mathf.Min(nextOrderTime, Time.time + quickOrderDelay);

        CheckDone();
        return true;
    }

    private void Update()
    {
        if (CoopSession.IsClient || !running) return;

        // Count down every open order; ones that run out fail
        for (int i = open.Count - 1; i >= 0; i--)
        {
            Order order = open[i];
            order.TimeLeft -= Time.deltaTime;
            if (order.TimeLeft <= 0f)
            {
                open.RemoveAt(i);
                OrderFailed?.Invoke(order);
                if (!running) return; // a failed order can end the game
            }
        }

        // Hand out the next order when it's time and there's room
        if (OrdersStillToCome > 0 && open.Count < maxOpenOrders && Time.time >= nextOrderTime)
        {
            AddOrder();
            nextOrderTime = Time.time + CurrentTimeBetweenOrders;
        }

        CheckDone();
    }

    // Every recipe that's unlocked by this wave
    private void BuildMenu(int wave)
    {
        menu.Clear();
        foreach (Recipe recipe in recipes)
        {
            if (recipe.firstWave <= wave) menu.Add(recipe);
        }
        if (menu.Count == 0) throw new InvalidOperationException($"{name}: no recipe is unlocked by wave {wave}.");
    }

    private Recipe NewestOnMenu()
    {
        Recipe newest = menu[0];
        foreach (Recipe recipe in menu)
        {
            if (recipe.firstWave > newest.firstWave) newest = recipe;
        }
        return newest;
    }

    private void AddOrder()
    {
        // Open each wave with the newest dish, so a dish that just unlocked always shows up
        Recipe recipe = firstOrderOfWave ? NewestOnMenu() : menu[UnityEngine.Random.Range(0, menu.Count)];
        firstOrderOfWave = false;
        Order order = new Order { Id = ++nextOrderId, Recipe = recipe, TimeLimit = recipe.orderTime, TimeLeft = recipe.orderTime };

        open.Add(order);
        OrdersStillToCome--;
        OrderAdded?.Invoke(order);
    }

    internal CoopOrder[] CaptureOrders()
    {
        var result = new CoopOrder[open.Count];
        for (int i = 0; i < result.Length; i++)
        {
            Order order = open[i];
            result[i] = new CoopOrder
            {
                id = order.Id, recipe = (byte)Array.IndexOf(recipes, order.Recipe), remaining = order.TimeLeft
            };
        }
        return result;
    }

    internal void ApplyCoopOrders(CoopOrder[] orders, int coming, bool waveRunning)
    {
        open.Clear();
        var next = new Dictionary<int, Order>();
        foreach (CoopOrder state in orders)
        {
            if (!replicatedOrders.TryGetValue(state.id, out Order order))
            {
                Recipe recipe = recipes[state.recipe];
                order = new Order { Id = state.id, Recipe = recipe, TimeLimit = recipe.orderTime };
            }
            order.TimeLeft = state.remaining;
            open.Add(order);
            next.Add(state.id, order);
        }
        replicatedOrders.Clear();
        foreach (var entry in next) replicatedOrders.Add(entry.Key, entry.Value);
        OrdersStillToCome = coming;
        running = waveRunning;
    }

    private void CheckDone()
    {
        if (!running || OrdersStillToCome > 0 || open.Count > 0) return;

        running = false;
        WaveOrdersDone?.Invoke();
    }

    private Order FindOrderFor(Recipe recipe)
    {
        Order best = null;
        foreach (Order order in open)
        {
            if (order.Recipe != recipe) continue;
            if (best == null || order.TimeLeft < best.TimeLeft) best = order;
        }
        return best;
    }
}
