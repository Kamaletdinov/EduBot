using UnityEngine;

public class AlgorithmStorage : MonoBehaviour
{
    [TextArea(10,20)]
    [SerializeField]
    private string testAlgorithm =
@"MOVE 3
TURN RIGHT
MOVE 2
TURN LEFT
MOVE 5";

    public string GetAlgorithm()
    {
        return testAlgorithm;
    }
}