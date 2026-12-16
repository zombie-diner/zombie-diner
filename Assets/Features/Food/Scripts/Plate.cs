using System.Collections.Generic;
using UnityEngine;

//put on plate prefab with Carryable and Edible scripts
//accepts next ingredient in recipes
//food zombies only target when food is actively on it
[RequireComponent(typeof(Carryable), typeof(Edible))]
public class Plate : MonoBehaviour, IInteractable
{
    public int InteractPriority => 20;

    public bool CanInteract(PlayerCarry player)
    {
        if (IsBeingCarried || player.Held == null) return false;

        Ingredient heldIngredient = player.Held.GetComponent<Ingredient>();
        if (heldIngredient != null) return CanAccept(heldIngredient);

        Pan heldPan = player.Held.GetComponent<Pan>();
        return heldPan != null && !heldPan.IsEmpty && heldPan.Contents.IsCooked && CanAccept(heldPan.Contents.Ingredient);
    }

    public void Interact(PlayerCarry player)
    {
        Ingredient heldIngredient = player.Held.GetComponent<Ingredient>();
        if (heldIngredient != null)
        {
            player.Release();
            Add(heldIngredient);
            return;
        }

        Pan heldPan = player.Held.GetComponent<Pan>();
        if (heldPan != null) Add(heldPan.TakeOut());
    }
    [Tooltip("Empty child where stack starts")]
    [SerializeField] private Transform stackPoint;

    [Tooltip("Recipes allowed")]
    [SerializeField] private Recipe[] recipes;

    private readonly List<Ingredient> layers = new List<Ingredient>();
    private float stackTop;
    private Carryable carryable;
    private Edible edible;

    public bool IsBeingCarried
    {
        get {return carryable.IsHeld;}
    }

    private void Awake()
    {
        carryable = GetComponent<Carryable>();
        edible = GetComponent<Edible>();

        //plate is not food so ignored
        edible.destroyOnConsume = false;
        edible.onEaten.AddListener(ClearContents);
        RefreshEdible();
    }

    // Forget any ingredient that is no longer actually on the plate (eaten, destroyed or taken off),
    // so the plate is only judged on what's really stacked on it
    private void RemoveMissingLayers()
    {
        Transform anchor = stackPoint != null ? stackPoint : transform;
        int removed = layers.RemoveAll(layer =>
            layer == null || layer.transform.parent != anchor ||
            !layer.GetComponent<Carryable>().InContainer);

        if (removed == 0) return;

        Restack();
        RefreshEdible();
    }

    private int CountOnPlate(IngredientType type)
    {
        int count = 0;
        foreach (Ingredient layer in layers)
        {
            if (layer.type == type) count++;
        }
        return count;
    }

    private static int CountInRecipe(Recipe recipe, IngredientType type)
    {
        int count = 0;
        foreach (IngredientType t in recipe.layers)
        {
            if (t == type) count++;
        }
        return count;
    }

    // Is every ingredient currently on the plate still part of this recipe (in any order)?
    private bool IsSubsetOf(Recipe recipe)
    {
        if (recipe == null || recipe.layers == null || layers.Count > recipe.layers.Length) return false;

        foreach (Ingredient layer in layers)
        {
            if (CountOnPlate(layer.type) > CountInRecipe(recipe, layer.type)) return false;
        }
        return true;
    }

    // Accepts any ingredient still needed by at least one compatible recipe (order-independent)
    public bool CanAccept(Ingredient ingredient)
    {
        if (ingredient == null || recipes == null) return false;
        RemoveMissingLayers();

        foreach (Recipe recipe in recipes)
        {
            if (!IsSubsetOf(recipe)) continue;
            if (CountOnPlate(ingredient.type) + 1 <= CountInRecipe(recipe, ingredient.type)) return true;
        }
        return false;
    }

    public void Add(Ingredient ingredient)
    {
        Carryable item = ingredient.GetComponent<Carryable>();
        if (item == null) return;

        RemoveMissingLayers();
        layers.Add(ingredient);

        item.AttachTo(stackPoint != null ? stackPoint : transform, Vector3.zero);
        Restack();
        RefreshEdible();
    }

    // Arrange stacked items neatly in the first compatible recipe's bottom-to-top order,
    // and lift a Bun's "BunTop" child over all fillings so the burger wraps around them
    private void Restack()
    {
        Recipe order = null;
        if (recipes != null)
        {
            foreach (Recipe recipe in recipes)
            {
                if (IsSubsetOf(recipe)) { order = recipe; break; }
            }
        }

        if (order != null)
        {
            layers.Sort((a, b) =>
            {
                int ia = System.Array.IndexOf(order.layers, a.type);
                int ib = System.Array.IndexOf(order.layers, b.type);
                return ia.CompareTo(ib);
            });
        }

        stackTop = 0f;
        Ingredient bun = null;
        foreach (Ingredient layer in layers)
        {
            if (layer.type == IngredientType.Bun) bun = layer;
            layer.transform.localPosition = new Vector3(0f, stackTop + layer.stackHeight * 0.5f, 0f);
            stackTop += layer.stackHeight;
        }

        if (bun != null)
        {
            Transform bunTop = bun.transform.Find("BunTop");
            if (bunTop != null)
            {
                float topY = stackTop - bun.transform.localPosition.y;
                bunTop.localPosition = new Vector3(0f, topY, 0f);
            }
        }
    }

    // True if the plate has the exact ingredients of the recipe (in any order)
    public bool Matches(Recipe recipe)
    {
        RemoveMissingLayers();
        if (recipe == null || recipe.layers == null || layers.Count != recipe.layers.Length) return false;

        return IsSubsetOf(recipe);
    }

    // Zombies target a plate only while there is food on it
    private void RefreshEdible()
    {
        //if layers have at least 1 ingredient it is edible
        edible.SetEdible(layers.Count > 0);
    }

    // Throw away the food but keep the plate (trash bin)
    public void Empty()
    {
        ClearContents();
    }

    // Removes the food but keeps the plate (used when a zombie eats it)
    private void ClearContents()
    {
        foreach (Ingredient layer in layers)
        {
            if (layer != null) Destroy(layer.gameObject);
        }
        layers.Clear();
        stackTop = 0f;
        RefreshEdible();
    }

}
