// Represents a single message in the Lumis conversation.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Lumis
{
    public enum Role
    {
        System,
        User,
        Assistant,
        Tool
    }

    public class ChatMessage
    {
        public string Content;
        public string Role;

        public ChatMessage(global::Lumis.Role role, string content)
        {
            Content = content ?? string.Empty;
            Role = ToGeminiRole(role);
        }

        public string ToGeminiDict()
        {
            return "{\"role\": \"" + Role + "\", \"parts\": [{\"text\": \"" + EscapeJson(Content) + "\"}]}";
        }

        private static string ToGeminiRole(global::Lumis.Role role)
        {
            switch (role)
            {
                case global::Lumis.Role.Assistant:
                    return "model";
                case global::Lumis.Role.User:
                    return "user";
                case global::Lumis.Role.System:
                    return "user";
                case global::Lumis.Role.Tool:
                    return "user";
                default:
                    return "user";
            }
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
    }
}
