using UnityEngine;

//crate with infinite food. press E to grab from crate with empty hands
public class FoodCrate : MonoBehaviour, IInteractable
{
    [SerializeField] private Carryable foodPrefab;

    public int InteractPriority => 10;

    public bool CanInteract(PlayerCarry player) => player.Held == null;

    public void Interact(PlayerCarry player)
    {
        player.Grab(Spawn(player.HoldPoint));
    }

    public Carryable Spawn(Transform spawnPoint)
    {
        return CoopSession.Spawn(foodPrefab, spawnPoint.position, spawnPoint.rotation);
    }
}
