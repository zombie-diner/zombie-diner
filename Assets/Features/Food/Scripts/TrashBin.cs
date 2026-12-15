using System.Collections.Generic;
using UnityEngine;

// Press E next to it while holding something:
//   - a pan or plate: empties it (you keep the pan / plate)
//   - anything else: throws it away
public class TrashBin : MonoBehaviour
{
    public static readonly List<TrashBin> All = new List<TrashBin>();

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }
}
