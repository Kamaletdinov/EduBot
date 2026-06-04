using UnityEngine;
using TMPro;
using System.Text.RegularExpressions;
using UnityEngine.UI;

public class SyncHighlightScript : MonoBehaviour
{
    public TMP_InputField codeInput;      // поле ввода
    public TextMeshProUGUI codeHighlight; // поле отображения (highlight)

    private const float ExtraEditorHeight = 40f;
    private const float LowerInfoOffset = 40f;

    private RectTransform inputTextRect;
    private RectTransform highlightRect;
    private bool layoutExpanded;

    void Start()
    {
        SetupScrollableHighlight();
        codeInput.onValueChanged.AddListener(OnCodeChanged);
        OnCodeChanged(codeInput.text);
    }

    void LateUpdate()
    {
        SyncHighlightPosition();
    }

    private void OnCodeChanged(string newText)
    {
        //будем преобразовывать в цветной полученый текст
        string highlighted = HighlightSyntax(newText);
        codeHighlight.text = highlighted;
        SyncHighlightPosition();
    }

    void OnDestroy()
    {
        if (codeInput != null)
            codeInput.onValueChanged.RemoveListener(OnCodeChanged);
    }

    private void SetupScrollableHighlight()
    {
        if (codeInput == null || codeHighlight == null || codeInput.textViewport == null)
            return;

        ExpandEditorLayout();
        codeInput.lineType = TMP_InputField.LineType.MultiLineNewline;
        codeInput.scrollSensitivity = Mathf.Max(codeInput.scrollSensitivity, 18f);

        if (codeInput.textViewport.GetComponent<RectMask2D>() == null)
            codeInput.textViewport.gameObject.AddComponent<RectMask2D>();

        inputTextRect = codeInput.textComponent != null ? codeInput.textComponent.rectTransform : null;

        if (codeInput.textComponent != null)
        {
            // Левый отступ 50 пикселей для обеспеченья места для нумерации
            codeInput.textComponent.margin = new Vector4(50f, 0, 0, 0);
        }
        // Для подсветки
        if (codeHighlight != null)
        {
            codeHighlight.margin = new Vector4(50f, 0, 0, 0);
        }

        highlightRect = codeHighlight.rectTransform;

        if (highlightRect.parent != codeInput.textViewport)
            highlightRect.SetParent(codeInput.textViewport, false);

        codeHighlight.raycastTarget = false;
        codeHighlight.textWrappingMode = codeInput.textComponent != null
            ? codeInput.textComponent.textWrappingMode
            : TextWrappingModes.NoWrap;
        codeHighlight.overflowMode = TextOverflowModes.Overflow;
        SyncHighlightPosition();
    }

    private void ExpandEditorLayout()
    {
        if (layoutExpanded)
            return;

        RectTransform codeInputRect = codeInput.GetComponent<RectTransform>();
        if (codeInputRect == null)
            return;

        RectTransform codeEditorPanel = codeInputRect.parent as RectTransform;
        RectTransform insidePanel = codeEditorPanel != null ? codeEditorPanel.Find("InsidePanel") as RectTransform : null;

        Vector2 codeSize = codeInputRect.sizeDelta;
        Vector2 codePosition = codeInputRect.anchoredPosition;
        codeSize.y += ExtraEditorHeight;
        codePosition.y -= ExtraEditorHeight * 0.5f;
        codeInputRect.sizeDelta = codeSize;
        codeInputRect.anchoredPosition = codePosition;

        if (insidePanel != null)
        {
            Vector2 infoPosition = insidePanel.anchoredPosition;
            infoPosition.y -= LowerInfoOffset;
            insidePanel.anchoredPosition = infoPosition;
        }

        RectTransform viewport = codeInput.textViewport;
        viewport.anchorMin = new Vector2(0f, 0f);
        viewport.anchorMax = new Vector2(1f, 1f);
        viewport.offsetMin = new Vector2(10f, 8f);
        viewport.offsetMax = new Vector2(-10f, -8f);

        LayoutRebuilder.ForceRebuildLayoutImmediate(codeInputRect);
        Canvas.ForceUpdateCanvases();

        layoutExpanded = true;
    }

    private void SyncHighlightPosition()
    {
        if (inputTextRect == null || highlightRect == null)
            return;

        highlightRect.anchorMin = inputTextRect.anchorMin;
        highlightRect.anchorMax = inputTextRect.anchorMax;
        highlightRect.pivot = inputTextRect.pivot;
        highlightRect.anchoredPosition = inputTextRect.anchoredPosition;
        highlightRect.sizeDelta = inputTextRect.sizeDelta;
        highlightRect.localScale = inputTextRect.localScale;
    }

    /// <summary>
    /// Коды цветов
    /// белый (неопределённое)
    /// #4EC9B0 – голубо-зелёный (команды движения)
    /// #C586C0 – розово-сиреневый (управление: циклы, условия)
    /// #DCDCAA – жёлто-золотой (сенсоры: монета, объект)
    /// #B5CEA8 – светло-зелёный (числа)
    /// #569CD6 – синий (директивы @)
    /// #6A9955 – зелёный (комментарии)
    /// </summary>
    /// <param name="code"></param>
    /// <returns></returns>

    // Публичный статический метод подсветки синтаксиса. Используется и для редактора кода, и для справки.
    public static string HighlightSyntax(string code)
    {
        if (string.IsNullOrEmpty(code)) return "";
        // Экранируем HTML-теги (чтобы не сломать подсветку)
        code = code.Replace("<", "&lt;").Replace(">", "&gt;");

        // Комментарии
        code = Regex.Replace(code, @"(//.*?)$", "<color=#6A9955>$1</color>", RegexOptions.Multiline);
        code = Regex.Replace(code, @"/\*.*?\*/", "<color=#6A9955>$0</color>", RegexOptions.Singleline);
        // Директивы @
        code = Regex.Replace(code, @"(@start|@end|@начало|@конец)", "<color=#569CD6>$1</color>");
        // Команды движения
        code = Regex.Replace(code, @"\b(вперед|forward)\b", "<color=#4EC9B0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(назад|backwards)\b", "<color=#4EC9B0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(влево|left)\b", "<color=#4EC9B0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(вправо|right)\b", "<color=#4EC9B0>$1</color>", RegexOptions.IgnoreCase);
        // Числа
        code = Regex.Replace(code, @"\b(\d+)\b", "<color=#B5CEA8>$1</color>");
        // Циклы и условия
        code = Regex.Replace(code, @"\b(если|if)\b", "<color=#C586C0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(иначе|else)\b", "<color=#C586C0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(пока|while)\b", "<color=#C586C0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(для|for)\b", "<color=#C586C0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(раз|times)\b", "<color=#C586C0>$1</color>", RegexOptions.IgnoreCase);

        code = Regex.Replace(code, @"\b(не|not)\b", "<color=#C586C0>$1</color>", RegexOptions.IgnoreCase);
        // Монета, объект, пусто
        code = Regex.Replace(code, @"\b(монета|coin)\b", "<color=#DCDCAA>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(объект|obj)\b", "<color=#DCDCAA>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(пусто|space)\b", "<color=#DCDCAA>$1</color>", RegexOptions.IgnoreCase);
        return code;
    }
}
