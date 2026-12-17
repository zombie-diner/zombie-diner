using System;
using UnityEngine;

[CreateAssetMenu(fileName = "GameOverMessages", menuName = "Game/Game Over Messages")]
public class GameOverMessages : ScriptableObject
{
    [SerializeField] private string[] playerDied;
    [SerializeField] private string[] tooManyFailedOrders;

    public string RandomPlayerDied() => PickRandom(playerDied, nameof(playerDied));
    public string RandomTooManyFailedOrders() => PickRandom(tooManyFailedOrders, nameof(tooManyFailedOrders));

    private static string PickRandom(string[] lines, string fieldName)
    {
        if (lines == null || lines.Length == 0)
            throw new InvalidOperationException($"{nameof(GameOverMessages)}.{fieldName} has no entries.");

        return lines[UnityEngine.Random.Range(0, lines.Length)];
    }
}
