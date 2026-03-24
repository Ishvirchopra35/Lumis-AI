// Handles HTTP communication between Lumis and the Groq API.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace Lumis
{
    public class LumisClient
    {
        public static string ApiKey
        {
            get => EditorPrefs.GetString("Lumis_GroqKey");
            set => EditorPrefs.SetString("Lumis_GroqKey", value);
        }

        private const string Model = "meta-llama/llama-4-scout-17b-16e-instruct";
        private const string Endpoint = "https://api.groq.com/openai/v1/chat/completions";

        public void SendMessage(
            List<ChatMessage> history,
            string systemPrompt,
            string toolsJson,
            Action<LumisResponse> onComplete,
            Action<string> onError)
        {
            if (string.IsNullOrEmpty(ApiKey))
            {
                onError?.Invoke("No Groq API key set. Open Lumis Settings to add one.");
                return;
            }

            string body = BuildRequestBody(history, systemPrompt, toolsJson);
            string url = Endpoint;

            var request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST);
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = 30;
            request.SetRequestHeader("content-type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + ApiKey);

            UnityWebRequestAsyncOperation operation = request.SendWebRequest();

            EditorApplication.CallbackFunction poll = null;
            poll = () =>
            {
                if (!operation.isDone)
                {
                    return;
                }

                EditorApplication.update -= poll;

                try
                {
                    string responseText = request.downloadHandler != null ? request.downloadHandler.text : string.Empty;
                    long code = request.responseCode;

                    if (request.result != UnityWebRequest.Result.Success || code != 200)
                    {
                        if (request.result == UnityWebRequest.Result.ConnectionError &&
                            !string.IsNullOrEmpty(request.error) &&
                            request.error.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            onError?.Invoke("Request timed out after 30s. Check your network and try again.");
                            return;
                        }

                        if (code == 400)
                        {
                            if (!string.IsNullOrEmpty(responseText) &&
                                responseText.IndexOf("tool_use_failed", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                onError?.Invoke("Groq could not execute a generated tool call (tool_use_failed). Try rephrasing or asking in smaller steps. Raw: " + Truncate(responseText, 300));
                                return;
                            }

                            onError?.Invoke("Bad request - likely a JSON formatting error. Raw: " + Truncate(responseText, 300));
                            return;
                        }

                        if (code == 403)
                        {
                            onError?.Invoke("Invalid API key. Check your key at console.groq.com");
                            return;
                        }

                        if (code == 429)
                        {
                            onError?.Invoke("Rate limit hit. Wait a moment and try again.");
                            return;
                        }

                        onError?.Invoke("Groq API error " + code + ": " + responseText);
                        return;
                    }

                    LumisResponse parsed;
                    try
                    {
                        parsed = LumisResponse.ParseFromApiJson(responseText);
                    }
                    catch
                    {
                        onError?.Invoke("Could not parse model response. Raw: " + Truncate(responseText, 300));
                        return;
                    }

                    if (parsed == null)
                    {
                        onError?.Invoke("Could not parse model response. Raw: " + Truncate(responseText, 300));
                        return;
                    }

                    onComplete?.Invoke(parsed);
                }
                finally
                {
                    request.Dispose();
                }
            };

            EditorApplication.update += poll;
        }

        private static string BuildRequestBody(List<ChatMessage> history, string systemPrompt, string toolsJson)
        {
            var sb = new StringBuilder(4096);
            sb.Append("{");
            sb.Append("\"model\": \"");
            sb.Append(EscapeJson(Model));
            sb.Append("\",");

            sb.Append("\"messages\": [");
            sb.Append("{\"role\": \"system\", \"content\": \"");
            sb.Append(EscapeJson(systemPrompt ?? string.Empty));
            sb.Append("\"}");
            AppendMessages(sb, history);
            sb.Append("],");

            sb.Append("\"tools\": ");
            sb.Append(ExtractToolsArray(toolsJson));
            sb.Append(",");

            sb.Append("\"tool_choice\": \"auto\",");
            sb.Append("\"max_tokens\": 4096");
            sb.Append("}");

            return sb.ToString();
        }

        private static void AppendMessages(StringBuilder sb, List<ChatMessage> history)
        {
            if (history == null || history.Count == 0)
            {
                return;
            }

            for (int i = 0; i < history.Count; i++)
            {
                ChatMessage message = history[i];
                if (message == null)
                {
                    continue;
                }

                sb.Append(",");

                string role = MapToOpenAiRole(message.Role);
                string content = NormalizeContentForGroq(message);

                sb.Append("{\"role\": \"");
                sb.Append(role);
                sb.Append("\", \"content\": \"");
                sb.Append(EscapeJson(content));
                sb.Append("\"}");
            }
        }

        private static string NormalizeContentForGroq(ChatMessage message)
        {
            if (message == null)
            {
                return string.Empty;
            }

            string content = message.Content ?? string.Empty;
            if (string.IsNullOrEmpty(content))
            {
                return string.Empty;
            }

            int separator = content.IndexOf("|||", StringComparison.Ordinal);
            if (separator > 0)
            {
                string toolName = content.Substring(0, separator).Trim();
                string result = content.Substring(separator + 3).Trim();
                if (string.IsNullOrEmpty(toolName))
                {
                    toolName = "tool";
                }

                return "Tool result for " + toolName + ": " + result;
            }

            return content;
        }

        private static string MapToOpenAiRole(string role)
        {
            if (string.Equals(role, "assistant", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(role, "model", StringComparison.OrdinalIgnoreCase))
            {
                return "assistant";
            }

            if (string.Equals(role, "tool", StringComparison.OrdinalIgnoreCase))
            {
                return "user";
            }

            return "user";
        }

        private static string ExtractToolsArray(string toolsJson)
        {
            if (string.IsNullOrEmpty(toolsJson))
            {
                return "[]";
            }

            int toolsKey = toolsJson.IndexOf("\"tools\"", StringComparison.OrdinalIgnoreCase);
            if (toolsKey < 0)
            {
                string trimmed = toolsJson.Trim();
                return trimmed.StartsWith("[", StringComparison.Ordinal) ? trimmed : "[]";
            }

            int colon = toolsJson.IndexOf(':', toolsKey);
            if (colon < 0)
            {
                return "[]";
            }

            int arrayStart = toolsJson.IndexOf('[', colon);
            if (arrayStart < 0)
            {
                return "[]";
            }

            string block = ExtractBalancedBlock(toolsJson, arrayStart, '[', ']');
            return string.IsNullOrEmpty(block) ? "[]" : block;
        }

        private static string ExtractBalancedBlock(string text, int startIndex, char openChar, char closeChar)
        {
            bool inString = false;
            int depth = 0;

            for (int i = startIndex; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '"' && !IsEscaped(text, i))
                {
                    inString = !inString;
                }

                if (inString)
                {
                    continue;
                }

                if (c == openChar)
                {
                    depth++;
                }
                else if (c == closeChar)
                {
                    depth--;
                    if (depth == 0)
                    {
                        return text.Substring(startIndex, i - startIndex + 1);
                    }
                }
            }

            return string.Empty;
        }

        private static bool IsEscaped(string text, int index)
        {
            int slashCount = 0;
            for (int i = index - 1; i >= 0 && text[i] == '\\'; i--)
            {
                slashCount++;
            }

            return (slashCount % 2) == 1;
        }

        private static string EscapeJson(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var sb = new StringBuilder(value.Length + 16);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '\\':
                        sb.Append("\\\\");
                        break;
                    case '"':
                        sb.Append("\\\"");
                        break;
                    case '\n':
                        sb.Append("\\n");
                        break;
                    case '\r':
                        sb.Append("\\r");
                        break;
                    case '\t':
                        sb.Append("\\t");
                        break;
                    default:
                        if (c < 32)
                        {
                            sb.Append("\\u");
                            sb.Append(((int)c).ToString("x4"));
                        }
                        else
                        {
                            sb.Append(c);
                        }

                        break;
                }
            }

            return sb.ToString();
        }

        private static string Truncate(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            {
                return text;
            }

            return text.Substring(0, maxLength);
        }
    }
}
