using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public sealed class OrderQueue : MonoBehaviour
{
    [SerializeField] private PlayerWallet wallet;
    [SerializeField] private RecipeMenu menu;
    [SerializeField, Min(1)] private int capacity = 3;
    [SerializeField, Min(0.1f)] private float minOrderDelay = 7f;
    [SerializeField, Min(0.1f)] private float maxOrderDelay = 12f;

    private readonly List<Recipe> pending = new List<Recipe>();
    private readonly List<Recipe> available = new List<Recipe>();

    public IReadOnlyList<Recipe> Pending => pending;
    public event Action Changed;

    private void OnEnable()
    {
        if (menu == null || menu.Recipes.Count == 0) return;

        if (pending.Count == 0 && menu.Recipes[0] != null)
        {
            pending.Add(menu.Recipes[0]);
            Changed?.Invoke();
        }
        ScheduleOrder();
    }

    private void OnDisable()
    {
        CancelInvoke(nameof(AddOrder));
    }

    public bool TryFulfill(Recipe recipe)
    {
        if (!pending.Remove(recipe)) return false;

        wallet.Earn(recipe.payout);
        Changed?.Invoke();
        if (!IsInvoking(nameof(AddOrder))) ScheduleOrder();
        return true;
    }

    private void AddOrder()
    {
        available.Clear();
        foreach (Recipe recipe in menu.Recipes)
        {
            if (recipe != null && !pending.Contains(recipe)) available.Add(recipe);
        }
        if (available.Count == 0 || pending.Count >= capacity) return;

        pending.Add(available[Random.Range(0, available.Count)]);
        Changed?.Invoke();
        if (pending.Count < capacity) ScheduleOrder();
    }

    private void ScheduleOrder()
    {
        Invoke(nameof(AddOrder), Random.Range(minOrderDelay, Mathf.Max(minOrderDelay, maxOrderDelay)));
    }
}
