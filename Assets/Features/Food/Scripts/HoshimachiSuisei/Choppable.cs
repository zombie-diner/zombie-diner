using UnityEngine;

// Put this on a raw ingredient that has to be chopped first (raw meat, a whole lettuce head).
// When it's chopped on a ChoppingBoard it's swapped for the choppedPrefab (patty, lettuce leaves).
[RequireComponent(typeof(Carryable))]
public class Choppable : MonoBehaviour
{
    [Tooltip("Seconds of holding Chop to finish")]
    [SerializeField] private float chopTime = 2f;

    [Tooltip("What this becomes once chopped. Needs a Carryable (e.g. the Patty or Lettuce prefab).")]
    [SerializeField] private GameObject choppedPrefab;

    public float ChopTime => chopTime;

    public Carryable SpawnChopped(Vector3 position, Quaternion rotation)
    {
        if (choppedPrefab == null)
        {
            Debug.LogWarning(name + ": no chopped prefab assigned.");
            return null;
        }

        GameObject chopped = Instantiate(choppedPrefab, position, rotation);
        Carryable carryable = chopped.GetComponent<Carryable>();
        if (carryable == null)
        {
            Debug.LogError(name + ": the chopped prefab needs a Carryable component.");
            Destroy(chopped);
        }
        return carryable;
    }
}
