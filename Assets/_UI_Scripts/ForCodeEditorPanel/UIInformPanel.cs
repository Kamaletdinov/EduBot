using UnityEngine;

public class UIInformPanel : MonoBehaviour
{
    public GameObject informPanel; // объект InformPanel
    private bool startVisible = false; // будет невидима при старте

    void Start()
    {
        if (informPanel != null)
            informPanel.SetActive(startVisible);
    }

    public void ToggleInfoPanel()
    {
        if (informPanel != null)
            informPanel.SetActive(!informPanel.activeSelf);
    }
}
