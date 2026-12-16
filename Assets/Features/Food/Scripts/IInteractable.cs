using UnityEngine;

public interface IInteractable
{
    Transform transform { get; }
    int InteractPriority => 0;
    bool CanInteract(PlayerCarry player);
    void Interact(PlayerCarry player);
}
