using UnityEngine;

// Press E next to it while holding something:
//   - a pan or plate: empties it (you keep the pan / plate)
//   - anything else: throws it away
public class TrashBin : MonoBehaviour, IInteractable
{
    public bool CanInteract(PlayerCarry player) => player.Held != null;

    public void Interact(PlayerCarry player)
    {
        Pan pan = player.Held.GetComponent<Pan>();
        if (pan != null)
        {
            pan.Empty();
            return;
        }

        Plate plate = player.Held.GetComponent<Plate>();
        if (plate != null)
        {
            plate.Empty();
            return;
        }

        player.DestroyHeld();
    }
}
