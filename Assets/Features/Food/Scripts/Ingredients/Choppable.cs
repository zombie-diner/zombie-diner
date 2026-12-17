using UnityEngine;

// Put this on a raw ingredient that has to be chopped first (raw meat, a whole lettuce head).
// When it's chopped on a ChoppingBoard it's swapped for the choppedPrefab (patty, lettuce leaves).
[RequireComponent(typeof(Carryable))]
public class Choppable : MonoBehaviour
{
    [Tooltip("Seconds of holding Chop to finish")]
    [SerializeField] private float chopTime = 2f;

    [SerializeField] private Carryable choppedPrefab;

    private float progress;

    public float ChopTime => chopTime;
    public float ChopProgress => chopTime > 0f ? Mathf.Clamp01(progress / chopTime) : 1f;
    public bool IsChopped => progress >= chopTime;

    public void Chop(float deltaTime)
    {
        if (IsChopped) return;
        progress = Mathf.Min(progress + deltaTime, chopTime);
    }

    public Carryable SpawnChopped(Vector3 position, Quaternion rotation)
    {
        return CoopSession.Spawn(choppedPrefab, position, rotation);
    }
}
