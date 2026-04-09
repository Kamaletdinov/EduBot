using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public class GigaChatAPI : MonoBehaviour
{
    [Header("Auth Settings")]
    [SerializeField] private string authorizationKey = "MDE5ZDZmMmMtMjVmYS03M2U3LWI2NWItODUyMDAzODM4Mzk3OjBlNDEwZDhlLThhNGMtNDU2My05YjEyLTZjZmRlYzRhMDg2ZQ==";
    
    [Header("Endpoints")]
    [SerializeField] private string authURL = "https://ngw.devices.sberbank.ru:9443/api/v2/oauth";
    [SerializeField] private string chatURL = "https://gigachat.devices.sberbank.ru/api/v1/chat/completions";

    private string accessToken;
    private bool isAuthenticating = false;

    public IEnumerator GetToken(Action onSuccess, Action<string> onError = null)
    {
        if (isAuthenticating) yield break;
        isAuthenticating = true;

        WWWForm form = new WWWForm();
        form.AddField("scope", "GIGACHAT_API_PERS");

        using (UnityWebRequest request = UnityWebRequest.Post(authURL, form))
        {
            request.SetRequestHeader("Authorization", "Basic " + authorizationKey);
            request.SetRequestHeader("RqUID", Guid.NewGuid().ToString());
            request.SetRequestHeader("Accept", "application/json");
            request.certificateHandler = new CertificateBypass();

            yield return request.SendWebRequest();

            isAuthenticating = false;

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string responseText = request.downloadHandler?.text;
                    if (string.IsNullOrEmpty(responseText))
                    {
                        HandleError("Пустой ответ от сервера авторизации", onError);
                        yield break;
                    }

                    var token = JsonUtility.FromJson<TokenResponse>(responseText);
                    
                    if (token == null || string.IsNullOrEmpty(token.access_token))
                    {
                        HandleError($"Не удалось получить токен. Ответ: {responseText}", onError);
                        yield break;
                    }

                    accessToken = token.access_token;
                    Debug.Log("[GigaChat] Токен получен");
                    
                    onSuccess?.Invoke();
                }
                catch (Exception ex)
                {
                    HandleError($"Ошибка парсинга токена: {ex.Message}", onError);
                }
            }
            else
            {
                string errorMsg = $"Auth error: {request.error} | Response: {request.downloadHandler?.text}";
                HandleError(errorMsg, onError);
            }
        }
    }

    public IEnumerator SendAlgorithm(string algorithm, Action<string> onSuccess, Action<string> onError = null)
    {
        if (string.IsNullOrEmpty(accessToken))
        {
            yield return GetToken(
                () => StartCoroutine(ProceedWithAlgorithm(algorithm, onSuccess, onError)),
                onError
            );
            yield break;
        }

        yield return ProceedWithAlgorithm(algorithm, onSuccess, onError);
    }

    private IEnumerator ProceedWithAlgorithm(string algorithm, Action<string> onSuccess, Action<string> onError)
    {
        string systemPrompt = @"Ты — эксперт по оценке алгоритмов для образовательной игры с роботом.
Проанализируй код и верни ответ СТРОГО в следующем формате:

SCORE: X/10
PROBLEMS:
- проблема 1
- проблема 2
OPTIMIZATIONS:
- совет 1
- совет 2
COMMENT: краткий общий комментарий";

        string userContent = $"Algorithm to evaluate:\n```\n{algorithm}\n```";

        string json = $@"{{
  ""model"": ""GigaChat"",
  ""messages"": [
    {{
      ""role"": ""system"",
      ""content"": {EscapeJson(systemPrompt)}
    }},
    {{
      ""role"": ""user"", 
      ""content"": {EscapeJson(userContent)}
    }}
  ],
  ""temperature"": 0.3
}}";

        byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

        using (UnityWebRequest request = new UnityWebRequest(chatURL, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", "Bearer " + accessToken);
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Accept", "application/json");
            request.certificateHandler = new CertificateBypass();

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    string response = ParseGigaChatResponse(request.downloadHandler?.text);
                    Debug.Log("[GigaChat] Ответ:\n" + response);
                    onSuccess?.Invoke(response);
                }
                catch (Exception ex)
                {
                    HandleError($"Ошибка парсинга ответа: {ex.Message}", onError);
                }
            }
            else
            {
                string errorMsg = $"API error: {request.error} | Response: {request.downloadHandler?.text}";
                HandleError(errorMsg, onError);
            }
        }
    }

    private string ParseGigaChatResponse(string jsonResponse)
    {
        if (string.IsNullOrEmpty(jsonResponse)) return "Ошибка: пустой ответ";
        
        int contentStart = jsonResponse.IndexOf("\"content\":\"", StringComparison.Ordinal);
        if (contentStart == -1) return jsonResponse;
        
        contentStart += "\"content\":\"".Length;
        int contentEnd = jsonResponse.IndexOf("\"", contentStart, StringComparison.Ordinal);
        if (contentEnd == -1) return jsonResponse;
        
        string content = jsonResponse.Substring(contentStart, contentEnd - contentStart);
        return content.Replace("\\n", "\n").Replace("\\\"", "\"").Replace("\\\\", "\\");
    }

    private string EscapeJson(string input)
    {
        if (string.IsNullOrEmpty(input)) return "\"\"";
        return "\"" + input
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"")
            .Replace("\n", "\\n")
            .Replace("\r", "\\r")
            .Replace("\t", "\\t") + "\"";
    }

    private void HandleError(string message, Action<string> onError)
    {
        Debug.LogError($"[GigaChat] {message}");
        onError?.Invoke(message);
    }
}

[Serializable]
public class TokenResponse
{
    public string access_token;
    public int expires_at;
}