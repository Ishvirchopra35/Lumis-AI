// Represents the full response payload returned to Lumis.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Lumis
{
    public class LumisResponse
    {
        public string RawJson;
        public string TextContent;
        public List<ToolCall> ToolCalls;

        public bool HasToolCalls
        {
            get { return ToolCalls != null && ToolCalls.Count > 0; }
        }

        public static LumisResponse ParseFromApiJson(string json)
        {
            if (!string.IsNullOrEmpty(json) && json.IndexOf("\"choices\"", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return ParseFromOpenAiJson(json);
            }

            return ParseFromGeminiJson(json);
        }

        public static LumisResponse ParseFromGeminiJson(string json)
        {
            var response = new LumisResponse
            {
                RawJson = json ?? string.Empty,
                TextContent = string.Empty,
                ToolCalls = new List<ToolCall>()
            };

            if (string.IsNullOrEmpty(json))
            {
                return response;
            }

            string partsArray = ExtractPartsArray(json);
            if (string.IsNullOrEmpty(partsArray))
            {
                return response;
            }

            var parts = SplitTopLevelObjects(partsArray);
            var textParts = new List<string>();

            for (int i = 0; i < parts.Count; i++)
            {
                string part = parts[i];

                if (part.IndexOf("\"text\"", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    string textValue = ExtractJsonStringValue(part, "text");
                    if (!string.IsNullOrEmpty(textValue))
                    {
                        textParts.Add(textValue);
                    }
                }

                if (part.IndexOf("\"functionCall\"", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ToolCall call = ToolCall.ParseFromGeminiJson(part);
                    if (!string.IsNullOrEmpty(call.ToolName))
                    {
                        response.ToolCalls.Add(call);
                    }
                }
            }

            response.TextContent = string.Join("\n", textParts.ToArray());
            return response;
        }

        private static LumisResponse ParseFromOpenAiJson(string json)
        {
            var response = new LumisResponse
            {
                RawJson = json ?? string.Empty,
                TextContent = string.Empty,
                ToolCalls = new List<ToolCall>()
            };

            if (string.IsNullOrEmpty(json))
            {
                return response;
            }

            string choicesArray = ExtractArrayForKey(json, "choices");
            if (string.IsNullOrEmpty(choicesArray))
            {
                return response;
            }

            List<string> choices = SplitTopLevelObjects(choicesArray);
            if (choices.Count == 0)
            {
                return response;
            }

            string firstChoice = choices[0];
            string messageObject = ExtractObjectForKey(firstChoice, "message");
            if (string.IsNullOrEmpty(messageObject))
            {
                return response;
            }

            response.TextContent = ExtractJsonStringValue(messageObject, "content");

            string toolCallsArray = ExtractArrayForKey(messageObject, "tool_calls");
            if (!string.IsNullOrEmpty(toolCallsArray))
            {
                List<string> toolCallObjects = SplitTopLevelObjects(toolCallsArray);
                for (int i = 0; i < toolCallObjects.Count; i++)
                {
                    ToolCall call = ToolCall.ParseFromOpenAiToolCallJson(toolCallObjects[i]);
                    if (!string.IsNullOrEmpty(call.ToolName))
                    {
                        response.ToolCalls.Add(call);
                    }
                }
            }

            return response;
        }

        private static string ExtractArrayForKey(string json, string key)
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

            int arrayStart = json.IndexOf('[', colonIndex);
            if (arrayStart < 0)
            {
                return string.Empty;
            }

            return ExtractBalancedBlock(json, arrayStart, '[', ']');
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

        private static string ExtractPartsArray(string json)
        {
            int partsKeyIndex = json.IndexOf("\"parts\"", StringComparison.OrdinalIgnoreCase);
            if (partsKeyIndex < 0)
            {
                return string.Empty;
            }

            int colonIndex = json.IndexOf(':', partsKeyIndex);
            if (colonIndex < 0)
            {
                return string.Empty;
            }

            int arrayStart = json.IndexOf('[', colonIndex);
            if (arrayStart < 0)
            {
                return string.Empty;
            }

            return ExtractBalancedBlock(json, arrayStart, '[', ']');
        }

        private static List<string> SplitTopLevelObjects(string arrayJson)
        {
            var objects = new List<string>();
            if (string.IsNullOrEmpty(arrayJson) || arrayJson.Length < 2)
            {
                return objects;
            }

            string content = arrayJson.Substring(1, arrayJson.Length - 2);
            bool inString = false;
            int depth = 0;
            int objectStart = -1;

            for (int i = 0; i < content.Length; i++)
            {
                char c = content[i];
                if (c == '"' && !IsEscaped(content, i))
                {
                    inString = !inString;
                    continue;
                }

                if (inString)
                {
                    continue;
                }

                if (c == '{')
                {
                    if (depth == 0)
                    {
                        objectStart = i;
                    }

                    depth++;
                }
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0 && objectStart >= 0)
                    {
                        objects.Add(content.Substring(objectStart, i - objectStart + 1));
                        objectStart = -1;
                    }
                }
            }

            return objects;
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
