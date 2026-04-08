using UnityEngine;
using System.Collections;

public class AlgorithmEvaluator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GigaChatAPI api;
    [SerializeField] private AlgorithmStorage storage;

    [ContextMenu("Evaluate Algorithm")]
    public void Evaluate()
    {
        if (api == null) { Debug.LogError("API not assigned"); return; }
        if (storage == null) { Debug.LogError("Storage not assigned"); return; }
        
        StartCoroutine(EvaluateRoutine());
    }

    private IEnumerator EvaluateRoutine()
    {
        string algorithm = storage.GetAlgorithm();
        Debug.Log("Sending algorithm:\n" + algorithm);

        yield return api.SendAlgorithm(
            algorithm,
            OnSuccess,
            OnError
        );
    }

    private void OnSuccess(string response)
    {
        Debug.Log("=== AI EVALUATION ===");
        Debug.Log(response);
    }

    private void OnError(string error)
    {
        Debug.LogError($"Evaluation failed: {error}");
    }
}