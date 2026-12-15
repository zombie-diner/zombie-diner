using System.Collections.Generic;
using UnityEngine;

//put on plate prefab with Carryable and Edible scripts
//accepts next ingredient in recipes
//food zombies only target when food is actively on it
[RequireComponent(typeof(Carryable), typeof(Edible))]
public class Plate : MonoBehaviour
{
    public static readonly List<Plate> All = new List<Plate>();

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

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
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

        // Re-stack what's left so there are no gaps
        stackTop = 0f;
        foreach (Ingredient layer in layers)
        {
            layer.transform.localPosition = new Vector3(0f, stackTop + layer.stackHeight * 0.5f, 0f);
            stackTop += layer.stackHeight;
        }
        RefreshEdible();
    }

    // Is this recipe consistent with everything already on the plate, and not finished yet?
    private bool AgreesWithPlate(Recipe recipe)
    {
        if (recipe == null || layers.Count >= recipe.layers.Length) return false;

        for (int i = 0; i < layers.Count; i++)
        {
            if (layers[i].type != recipe.layers[i]) return false;
        }
        return true;
    }

    //checks if ingredient is next in recipe
    public bool CanAccept(Ingredient ingredient)
    {
        if (ingredient == null || recipes == null) return false;
        RemoveMissingLayers();

        foreach (Recipe recipe in recipes)
        {
            if (AgreesWithPlate(recipe) && recipe.layers[layers.Count] == ingredient.type) return true;
        }
        return false;
    }

    public void Add(Ingredient ingredient)
    {
        Carryable item = ingredient.GetComponent<Carryable>();
        if (item == null) return;

        RemoveMissingLayers();
        layers.Add(ingredient);
        
        Vector3 localPosition = new Vector3(0f, stackTop + ingredient.stackHeight * 0.5f, 0f);
        stackTop += ingredient.stackHeight;
        item.AttachTo(stackPoint != null ? stackPoint : transform, localPosition);

        RefreshEdible(); 
    }

    //if the full recipe is on the plate and correct
    public bool Matches(Recipe recipe)
    {
        RemoveMissingLayers();
        if (recipe == null || layers.Count != recipe.layers.Length) return false;

        for (int i = 0; i < layers.Count; i++)
        {
            if (layers[i].type != recipe.layers[i]) return false;
        }
        return true;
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
