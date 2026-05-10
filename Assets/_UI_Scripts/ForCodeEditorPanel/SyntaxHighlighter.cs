using UnityEngine;
using TMPro;
using System.Text.RegularExpressions;

public class NewMonoBehaviourScript : MonoBehaviour
{
    public TMP_InputField codeInput;      // поле ввода
    public TextMeshProUGUI codeHighlight; // поле отображени€ (highlight)
    
    void Start()
    {
        codeInput.onValueChanged.AddListener(OnCodeChanged);
        OnCodeChanged(codeInput.text);
    }

    void OnCodeChanged(string newText)
    {
        //будем преобразовывать в цветной полученый текст
        string highlighted = HighlightSyntax(newText);
        codeHighlight.text = highlighted;
    }
    /// <summary>
    ///  оды цветов
    /// белый (неопределЄнное)
    /// #4EC9B0 Ц голубо-зелЄный (команды движени€)
    /// #C586C0 Ц розово-сиреневый (управление: циклы, услови€)
    /// #DCDCAA Ц жЄлто-золотой (сенсоры: монета, объект)
    /// #B5CEA8 Ц светло-зелЄный (числа)
    /// #569CD6 Ц синий (директивы @)
    /// #6A9955 Ц зелЄный (комментарии)
    /// </summary>
    /// <param name="code"></param>
    /// <returns></returns>
    
    private string HighlightSyntax(string code)
    {
        if (string.IsNullOrEmpty(code)) return "";
        // Ёкранируем HTML-теги (чтобы не сломать подсветку)
        code = code.Replace("<", "&lt;").Replace(">", "&gt;");

        //  омментарии
        code = Regex.Replace(code, @"(//.*?)$", "<color=#6A9955>$1</color>", RegexOptions.Multiline);
        code = Regex.Replace(code, @"/\*.*?\*/", "<color=#6A9955>$0</color>", RegexOptions.Singleline);
        // ƒирективы @
        code = Regex.Replace(code, @"(@\w+)", "<color=#569CD6>$1</color>");
        //  оманды движени€
        code = Regex.Replace(code, @"\b(вперед|forward)\b", "<color=#4EC9B0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(назад|backward)\b", "<color=#4EC9B0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(влево|left)\b", "<color=#4EC9B0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(вправо|right)\b", "<color=#4EC9B0>$1</color>", RegexOptions.IgnoreCase);
        // „исла
        code = Regex.Replace(code, @"\b(\d+)\b", "<color=#B5CEA8>$1</color>");
        // ÷иклы и услови€
        code = Regex.Replace(code, @"\b(повтори|конец)\b", "<color=#C586C0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(если|иначе|то)\b", "<color=#C586C0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(пока|дл€)\b", "<color=#C586C0>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(while|for|if|else)\b", "<color=#C586C0>$1</color>", RegexOptions.IgnoreCase);

        code = Regex.Replace(code, @"\b(не|not)\b", "<color=#C586C0>$1</color>", RegexOptions.IgnoreCase);
        // ћонета, объект, пусто
        code = Regex.Replace(code, @"\b(монета|coin)\b", "<color=#DCDCAA>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(объект|object|obj)\b", "<color=#DCDCAA>$1</color>", RegexOptions.IgnoreCase);
        code = Regex.Replace(code, @"\b(пусто|space)\b", "<color=#DCDCAA>$1</color>", RegexOptions.IgnoreCase);
        return code;
    }
}
