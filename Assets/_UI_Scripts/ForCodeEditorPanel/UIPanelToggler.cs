using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using TMPro;

public class UIPanelToggler : MonoBehaviour
{
    [Header("Panel Settings")]
    public RectTransform panelRect;
    public float expandedX = -343f;      // развёрнутое положение окна
    public float collapsedX = 330f;      // свернутое --//--
    public float animationDuration = 0.3f;

    [Header("Toggle Button")]
    public Button toggleButton;

    private bool isExpanded = true;
    private Coroutine animationCoroutine;

    void Start()
    {
        SetPanelPosition(true);
        UpdateButtonIcon();
        toggleButton.onClick.AddListener(TogglePanel);
    }

    void TogglePanel()
    {
        if (animationCoroutine != null)
            StopCoroutine(animationCoroutine);
        isExpanded = !isExpanded;
        animationCoroutine = StartCoroutine(AnimatePanel(isExpanded));
        UpdateButtonIcon();
    }

    IEnumerator AnimatePanel(bool expand)
    {
        float targetX = expand ? expandedX : collapsedX;
        Vector2 startPos = panelRect.anchoredPosition;
        Vector2 endPos = new Vector2(targetX, startPos.y);
        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / animationDuration;
            panelRect.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
            yield return null;
        }
        panelRect.anchoredPosition = endPos;
    }

    void SetPanelPosition(bool expand)
    {
        float x = expand ? expandedX : collapsedX;
        panelRect.anchoredPosition = new Vector2(x, panelRect.anchoredPosition.y);
    }

    void UpdateButtonIcon()
    {
        var tmpText = toggleButton.GetComponentInChildren<TextMeshProUGUI>();
        if (tmpText != null)
            tmpText.text = isExpanded ? ">>" : "<<";
        else
        {
            var legacyText = toggleButton.GetComponentInChildren<Text>();
            if (legacyText != null)
                legacyText.text = isExpanded ? ">>" : "<<";
        }
    }
}