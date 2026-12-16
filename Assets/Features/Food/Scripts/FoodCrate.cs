using System.Collections.Generic;
using UnityEngine;

//crate with infinite food. press E to grab from crate with empty hands
public class FoodCrate : MonoBehaviour
{
    // Every enabled crate in the scene, so the player can find the nearest one
    public static readonly List<FoodCrate> All = new List<FoodCrate>();

    [SerializeField] private Carryable foodPrefab;

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    public Carryable Spawn(Transform spawnPoint)
    {
        return Instantiate(foodPrefab, spawnPoint.position, spawnPoint.rotation);
    }
}
