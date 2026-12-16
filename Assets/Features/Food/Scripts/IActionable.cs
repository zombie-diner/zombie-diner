using UnityEngine;

public interface IActionable
{
    Transform transform { get; }
    bool CanPerformAction(PlayerCarry player);
    void PerformAction(PlayerCarry player, float deltaTime);
}
