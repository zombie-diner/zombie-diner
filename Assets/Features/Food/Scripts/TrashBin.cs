using UnityEngine;

// Press E next to it while holding something:
//   - a pan or plate: empties it (you keep the pan / plate)
//   - anything else: throws it away
public class TrashBin : MonoBehaviour, IInteractable
{
    [SerializeField] private AudioClip throwAwaySound;
    [SerializeField] private float soundVolume = 0.65f;
    public bool CanInteract(PlayerCarry player) => player.Held != null;

    public void Interact(PlayerCarry player)
    {
        Pan pan = player.Held.GetComponent<Pan>();
        if (pan != null)
        {
            pan.Empty();
            AudioSource.PlayClipAtPoint(throwAwaySound, transform.position, soundVolume);
            return;
        }

        Plate plate = player.Held.GetComponent<Plate>();
        if (plate != null)
        {
            plate.Empty();
            AudioSource.PlayClipAtPoint(throwAwaySound, transform.position, soundVolume);
            return;
        }

        player.DestroyHeld();
    }
}
