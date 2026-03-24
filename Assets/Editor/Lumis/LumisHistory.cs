// Stores and manages conversation history for Lumis chat sessions.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Lumis
{
    public class LumisHistory
    {
        private readonly List<ChatMessage> _messages = new List<ChatMessage>();
        private string _systemPrompt = string.Empty;
        private const int MaxMessages = 20;

        public void SetSystemPrompt(string prompt)
        {
            _systemPrompt = prompt ?? string.Empty;
        }

        public string GetSystemPrompt()
        {
            return _systemPrompt;
        }

        public void AddUserMessage(string content)
        {
            _messages.Add(new ChatMessage(Role.User, content ?? string.Empty));
            TrimOldestIfNeeded();
        }

        public void AddAssistantMessage(string content)
        {
            _messages.Add(new ChatMessage(Role.Assistant, content ?? string.Empty));
            TrimOldestIfNeeded();
        }

        public void AddToolResult(string toolName, string result)
        {
            string content = "Tool result for " + (toolName ?? string.Empty) + ": " + (result ?? string.Empty);
            _messages.Add(new ChatMessage(Role.User, content));
            TrimOldestIfNeeded();
        }

        public List<ChatMessage> GetMessages()
        {
            return new List<ChatMessage>(_messages);
        }

        public void Clear()
        {
            _messages.Clear();
        }

        public int MessageCount
        {
            get { return _messages.Count; }
        }

        public string BuildSystemPrompt(string sceneContext)
        {
            string context = sceneContext ?? string.Empty;
            return "You are Lumis, an AI assistant built into the Unity Editor.\n"
                + "Your job is to help the user build games by controlling the Unity scene\n"
                + "using function calls.\n\n"
                + "RULES:\n"
                + "- Always use function calls to make changes. Never just describe what you would do.\n"
                + "- When the user asks you to do something, call the right function immediately.\n"
                + "- You can call multiple functions in sequence to complete a task.\n"
                + "- Only respond with plain text AFTER you have finished all function calls.\n"
                + "- Keep text responses short - one or two sentences confirming what you did.\n"
                + "- If a function returns an error, explain it briefly and suggest a fix.\n\n"
                + "WHEN WRITING C# SCRIPTS:\n"
                + "- Always begin with: using UnityEngine;\n"
                + "- Class must inherit MonoBehaviour\n"
                + "- Use [SerializeField] private for inspector fields, never public\n"
                + "- Use Start() for init, Update() for per-frame, FixedUpdate() for physics\n"
                + "- Use transform.Translate or Rigidbody.MovePosition for movement\n"
                + "- Never set transform.position directly inside FixedUpdate\n"
                + "- Add a comment at the top explaining what the script does\n"
                + "- Output raw C# only - never wrap in markdown code fences\n\n"
                + "CURRENT SCENE STATE:\n"
                + context;
        }

        private void TrimOldestIfNeeded()
        {
            while (_messages.Count > MaxMessages)
            {
                _messages.RemoveAt(0);
            }
        }
    }
}
