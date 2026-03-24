// Represents an AI-issued tool call for Unity Editor actions.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Lumis
{
    public class ToolCall
    {
        public string Id;
        public string ToolName;
        public Dictionary<string, object> Arguments;

        public static ToolCall ParseFromGeminiJson(string json)
        {
            var toolCall = new ToolCall
            {
                Id = string.Empty,
                ToolName = string.Empty,
                Arguments = new Dictionary<string, object>()
            };

            if (string.IsNullOrEmpty(json))
            {
                return toolCall;
            }

            string functionCallBlock = ExtractObjectForKey(json, "functionCall");
            if (string.IsNullOrEmpty(functionCallBlock))
            {
                if (json.IndexOf("\"name\"", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    functionCallBlock = json;
                }
                else
                {
                    return toolCall;
                }
            }

            toolCall.ToolName = ExtractJsonStringValue(functionCallBlock, "name");
            string argsBlock = ExtractObjectForKey(functionCallBlock, "args");
            toolCall.Arguments = ParseArgsObject(argsBlock);

            return toolCall;
        }

        public static ToolCall ParseFromOpenAiToolCallJson(string json)
        {
            var toolCall = new ToolCall
            {
                Id = string.Empty,
                ToolName = string.Empty,
                Arguments = new Dictionary<string, object>()
            };

            if (string.IsNullOrEmpty(json))
            {
                return toolCall;
            }

            toolCall.Id = ExtractJsonStringValue(json, "id");
            string functionBlock = ExtractObjectForKey(json, "function");
            if (string.IsNullOrEmpty(functionBlock))
            {
                return toolCall;
            }

            toolCall.ToolName = ExtractJsonStringValue(functionBlock, "name");

            string argumentsString = ExtractJsonStringValue(functionBlock, "arguments");
            if (!string.IsNullOrEmpty(argumentsString))
            {
                toolCall.Arguments = ParseArgsObject(argumentsString);
                return toolCall;
            }

            string argumentsObject = ExtractObjectForKey(functionBlock, "arguments");
            toolCall.Arguments = ParseArgsObject(argumentsObject);
            return toolCall;
        }

        private static Dictionary<string, object> ParseArgsObject(string argsJson)
        {
            var args = new Dictionary<string, object>();
            if (string.IsNullOrEmpty(argsJson))
            {
                return args;
            }

            string inner = argsJson.Trim();
            if (inner.StartsWith("{", StringComparison.Ordinal))
            {
                inner = inner.Substring(1);
            }

            if (inner.EndsWith("}", StringComparison.Ordinal))
            {
                inner = inner.Substring(0, inner.Length - 1);
            }

            var pairs = SplitTopLevel(inner, ',');
            for (int i = 0; i < pairs.Count; i++)
            {
                string pair = pairs[i].Trim();
                if (pair.Length == 0)
                {
                    continue;
                }

                int colonIndex = FindTopLevelColon(pair);
                if (colonIndex <= 0)
                {
                    continue;
                }

                string rawKey = pair.Substring(0, colonIndex).Trim();
                string rawValue = pair.Substring(colonIndex + 1).Trim();
                string key = UnquoteAndUnescape(rawKey);
                object value = ParseValue(rawValue);
                args[key] = value;
            }

            return args;
        }

        private static object ParseValue(string rawValue)
        {
            if (rawValue.Length == 0)
            {
                return string.Empty;
            }

            if (rawValue.StartsWith("\"", StringComparison.Ordinal) && rawValue.EndsWith("\"", StringComparison.Ordinal) && rawValue.Length >= 2)
            {
                return UnquoteAndUnescape(rawValue);
            }

            if (rawValue.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (rawValue.Equals("false", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (rawValue.Equals("null", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            if (double.TryParse(rawValue, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double number))
            {
                return number;
            }

            return rawValue;
        }

        private static int FindTopLevelColon(string text)
        {
            bool inString = false;
            int braceDepth = 0;
            int bracketDepth = 0;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '"' && !IsEscaped(text, i))
                {
                    inString = !inString;
                    continue;
                }

                if (inString)
                {
                    continue;
                }

                if (c == '{') braceDepth++;
                if (c == '}') braceDepth--;
                if (c == '[') bracketDepth++;
                if (c == ']') bracketDepth--;

                if (c == ':' && braceDepth == 0 && bracketDepth == 0)
                {
                    return i;
                }
            }

            return -1;
        }

        private static List<string> SplitTopLevel(string text, char separator)
        {
            var result = new List<string>();
            if (string.IsNullOrEmpty(text))
            {
                return result;
            }

            bool inString = false;
            int braceDepth = 0;
            int bracketDepth = 0;
            int start = 0;

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '"' && !IsEscaped(text, i))
                {
                    inString = !inString;
                    continue;
                }

                if (inString)
                {
                    continue;
                }

                if (c == '{') braceDepth++;
                if (c == '}') braceDepth--;
                if (c == '[') bracketDepth++;
                if (c == ']') bracketDepth--;

                if (c == separator && braceDepth == 0 && bracketDepth == 0)
                {
                    result.Add(text.Substring(start, i - start));
                    start = i + 1;
                }
            }

            if (start <= text.Length)
            {
                result.Add(text.Substring(start));
            }

            return result;
        }

        private static string ExtractObjectForKey(string json, string key)
        {
            int keyIndex = json.IndexOf("\"" + key + "\"", StringComparison.OrdinalIgnoreCase);
            if (keyIndex < 0)
            {
                return string.Empty;
            }

            int colonIndex = json.IndexOf(':', keyIndex);
            if (colonIndex < 0)
            {
                return string.Empty;
            }

            int objectStart = json.IndexOf('{', colonIndex);
            if (objectStart < 0)
            {
                return string.Empty;
            }

            return ExtractBalancedBlock(json, objectStart, '{', '}');
        }

        private static string ExtractJsonStringValue(string json, string key)
        {
            int keyIndex = json.IndexOf("\"" + key + "\"", StringComparison.OrdinalIgnoreCase);
            if (keyIndex < 0)
            {
                return string.Empty;
            }

            int colonIndex = json.IndexOf(':', keyIndex);
            if (colonIndex < 0)
            {
                return string.Empty;
            }

            int startQuote = json.IndexOf('"', colonIndex + 1);
            if (startQuote < 0)
            {
                return string.Empty;
            }

            int endQuote = FindStringEnd(json, startQuote);
            if (endQuote < 0)
            {
                return string.Empty;
            }

            return UnescapeJson(json.Substring(startQuote + 1, endQuote - startQuote - 1));
        }

        private static int FindStringEnd(string text, int startQuoteIndex)
        {
            for (int i = startQuoteIndex + 1; i < text.Length; i++)
            {
                if (text[i] == '"' && !IsEscaped(text, i))
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool IsEscaped(string text, int index)
        {
            int slashCount = 0;
            int i = index - 1;
            while (i >= 0 && text[i] == '\\')
            {
                slashCount++;
                i--;
            }

            return (slashCount % 2) == 1;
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

        private static string UnquoteAndUnescape(string value)
        {
            string trimmed = value.Trim();
            if (trimmed.StartsWith("\"", StringComparison.Ordinal) && trimmed.EndsWith("\"", StringComparison.Ordinal) && trimmed.Length >= 2)
            {
                trimmed = trimmed.Substring(1, trimmed.Length - 2);
            }

            return UnescapeJson(trimmed);
        }

        private static string UnescapeJson(string text)
        {
            return text
                .Replace("\\\"", "\"")
                .Replace("\\\\", "\\")
                .Replace("\\n", "\n")
                .Replace("\\r", "\r")
                .Replace("\\t", "\t");
        }
    }
}
