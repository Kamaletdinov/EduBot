using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class LineNumberController : MonoBehaviour
{
    [Header("References")]
    public TMP_InputField codeInput;        // ссылка на поле ввода
    public TextMeshProUGUI lineNumbers; // поле для нумерации строк

    [Header("Appearance")]
    [SerializeField] private float numbersWidth = 40f;   // ширина области нумерации
    [SerializeField] private float leftOffset = 10f;     // отступ от левого края

    private RectTransform lineNumbersRect;
    private RectTransform inputTextRect;
    private RectTransform viewportRect;

    void Start()
    {
        if (codeInput == null || lineNumbers == null)
        {
            Debug.LogError("LineNumberController: ссылки не назначены!");
            return;
        }

        lineNumbersRect = lineNumbers.rectTransform;
        inputTextRect = codeInput.textComponent.rectTransform;
        viewportRect = codeInput.textViewport;

        if (viewportRect == null)
        {
            Debug.LogError("LineNumberController: Viewport не найден!");
            return;
        }

        // Внешний вид нумерации
        lineNumbers.raycastTarget = false;
        lineNumbers.textWrappingMode = TextWrappingModes.NoWrap;
        lineNumbers.overflowMode = TextOverflowModes.Overflow;

        lineNumbersRect.anchorMin = new Vector2(0, 0);
        lineNumbersRect.anchorMax = new Vector2(0, 1);
        lineNumbersRect.pivot = new Vector2(0, 0.5f);
        lineNumbersRect.sizeDelta = new Vector2(numbersWidth, 0);
        lineNumbersRect.anchoredPosition = new Vector2(leftOffset, 0);

        // Подписываемся на изменение текста
        codeInput.onValueChanged.AddListener(OnCodeChanged);

        OnCodeChanged(codeInput.text);
    }

    void LateUpdate()
    {
        // синхронизация с текстовым полем по У
        if (inputTextRect == null || lineNumbersRect == null) return;

        Vector2 newPos = lineNumbersRect.anchoredPosition;
        float yOffset = 10f;
        newPos.y = inputTextRect.anchoredPosition.y - yOffset;
        //newPos.y = inputTextRect.anchoredPosition.y;
        lineNumbersRect.anchoredPosition = newPos;

        Vector2 newSize = lineNumbersRect.sizeDelta;
        newSize.y = inputTextRect.sizeDelta.y;
        lineNumbersRect.sizeDelta = newSize;
    }

    void OnCodeChanged(string newText)
    {
        lineNumbers.text = GetLineNumbersString(newText);
    }

    void OnDestroy()
    {
        if (codeInput != null)
            codeInput.onValueChanged.RemoveListener(OnCodeChanged);
    }

    // Генерация номеров строк
    private string GetLineNumbersString(string code)
    {
        if (string.IsNullOrEmpty(code)) return "1";
        int lineCount = code.Split('\n').Length;
        var sb = new System.Text.StringBuilder();
        for (int i = 1; i <= lineCount; i++)
        {
            sb.Append(i);
            if (i < lineCount) sb.Append('\n');
        }
        return sb.ToString();
    }
}
