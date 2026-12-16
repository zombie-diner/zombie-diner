using UnityEngine;

public class ChoppingBoardProgressBar : MonoBehaviour
{
    [SerializeField] private ChoppingBoard board;
    [SerializeField] private StationProgressBar progressBar;

    private void LateUpdate()
    {
        Choppable food = board.CurrentChoppable;
        progressBar.SetProgress(food != null ? food.ChopProgress : 0f);
    }
}
