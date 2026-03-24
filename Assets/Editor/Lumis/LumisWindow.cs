// EditorWindow UI for the Lumis chat assistant panel.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Lumis
{
    public class LumisWindow : EditorWindow
    {
        private const string MaxIterationsKey = "Lumis_MaxIterations";

        private LumisHistory _history;
        private LumisClient _client;
        private LumisToolExecutor _executor;
        private Vector2 _scrollPos;
        private string _inputText = string.Empty;
        private bool _isThinking;
        private string _statusText = "Ready";
        private int _maxToolIterations = 5;
        private int _toolIterationCount;
        private List<(string role, string text)> _displayMessages;
        private HashSet<string> _executedToolSignatures;

        private bool _scrollToBottom;
        private int _thinkingDots;
        private bool _isThinkingAnimationActive;
        private double _nextThinkingTick;
        private int _inputControlVersion;

        [MenuItem("Window/Lumis")]
        public static void ShowWindow()
        {
            ShowDocked();
        }

        [MenuItem("Window/Lumis/Open Docked")]
        public static void ShowDocked()
        {
            LumisWindow window = GetWindow<LumisWindow>("Lumis", true, typeof(SceneView));
            window.Show();
        }

        [MenuItem("Window/Lumis/Open Floating")]
        public static void ShowFloating()
        {
            LumisWindow window = CreateInstance<LumisWindow>();
            window.titleContent = new GUIContent("Lumis");
            window.ShowUtility();
        }

        private void OnEnable()
        {
            _history = new LumisHistory();
            _client = new LumisClient();
            _executor = new LumisToolExecutor();
            _displayMessages = new List<(string, string)>();
            _executedToolSignatures = new HashSet<string>(StringComparer.Ordinal);
            _isThinking = false;
            _statusText = "Ready";
            _toolIterationCount = 0;
            StopThinkingAnimation();
            _maxToolIterations = EditorPrefs.GetInt(MaxIterationsKey, 5);

            if (string.IsNullOrEmpty(LumisClient.ApiKey))
            {
                LumisSettingsWindow.Open();
            }
            else
            {
                AddDisplayMessage(
                    "lumis",
                    "Hi, I'm Lumis. Tell me what to build - I can create objects, add physics, write scripts, and more. Try: 'create a player capsule with a rigidbody' to get started.");
            }
        }

        private void OnDisable()
        {
            _isThinkingAnimationActive = false;
        }

        private void OnGUI()
        {
            DrawToolbar();
            DrawChatArea();
            DrawInputArea();
            DrawStatusBar();

            if (_scrollToBottom)
            {
                _scrollPos.y = float.MaxValue;
                _scrollToBottom = false;
                Repaint();
            }
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("Settings", EditorStyles.toolbarButton, GUILayout.Width(70)))
            {
                LumisSettingsWindow.Open();
            }

            if (GUILayout.Button("Clear", EditorStyles.toolbarButton, GUILayout.Width(60)))
            {
                _history.Clear();
                _displayMessages.Clear();
                _statusText = "Ready";
                _scrollToBottom = true;
            }

            if (GUILayout.Button("Undo Last", EditorStyles.toolbarButton, GUILayout.Width(80)))
            {
                Undo.PerformUndo();
            }

            if (GUILayout.Button("Attach Pending Scripts", EditorStyles.toolbarButton, GUILayout.Width(150)))
            {
                TryAttachPendingScript();
            }

            GUILayout.FlexibleSpace();

            Color previous = GUI.color;
            GUI.color = string.IsNullOrEmpty(LumisClient.ApiKey) ? new Color(0.85f, 0.25f, 0.25f) : new Color(0.25f, 0.85f, 0.35f);
            GUILayout.Label("●", EditorStyles.boldLabel, GUILayout.Width(12));
            GUI.color = previous;
            GUILayout.Label("Groq Llama 4 Scout", EditorStyles.miniBoldLabel);

            EditorGUILayout.EndHorizontal();
        }

        private void DrawChatArea()
        {
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.ExpandHeight(true));

            for (int i = 0; i < _displayMessages.Count; i++)
            {
                (string role, string text) entry = _displayMessages[i];
                DrawMessageBubble(entry.role, entry.text);
                GUILayout.Space(4);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawMessageBubble(string role, string text)
        {
            string safeText = text ?? string.Empty;

            if (string.Equals(role, "tool", StringComparison.OrdinalIgnoreCase))
            {
                GUIStyle toolStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    wordWrap = true,
                    richText = true,
                    alignment = TextAnchor.MiddleLeft
                };
                GUILayout.Label("<i>" + EscapeRichText(safeText) + "</i>", toolStyle);
                return;
            }

            GUIStyle labelStyle = new GUIStyle(EditorStyles.wordWrappedLabel)
            {
                richText = true,
                wordWrap = true
            };

            Color bg;
            TextAnchor alignment;
            if (string.Equals(role, "user", StringComparison.OrdinalIgnoreCase))
            {
                bg = new Color(0.74f, 0.86f, 0.98f, 0.45f);
                alignment = TextAnchor.MiddleRight;
                labelStyle.normal.textColor = new Color(0.94f, 0.97f, 1.0f);
            }
            else if (string.Equals(role, "error", StringComparison.OrdinalIgnoreCase))
            {
                bg = new Color(0.95f, 0.4f, 0.4f, 0.35f);
                alignment = TextAnchor.MiddleLeft;
                labelStyle.normal.textColor = new Color(1.0f, 0.9f, 0.9f);
            }
            else
            {
                bg = new Color(0.22f, 0.22f, 0.22f, 0.85f);
                alignment = TextAnchor.MiddleLeft;
                labelStyle.normal.textColor = new Color(0.94f, 0.94f, 0.94f);
            }

            float maxBubbleWidth = Mathf.Max(260f, position.width * 0.74f);
            GUIContent content = new GUIContent(safeText);
            float desiredTextWidth = labelStyle.CalcSize(content).x;
            const float horizontalPadding = 10f;
            const float topPadding = 8f;
            const float bottomPadding = 10f;
            float textWidth = Mathf.Clamp(desiredTextWidth, 120f, maxBubbleWidth - (horizontalPadding * 2f));
            float bubbleWidth = Mathf.Clamp(textWidth + (horizontalPadding * 2f), 140f, maxBubbleWidth);
            float innerWidth = bubbleWidth - (horizontalPadding * 2f);
            float textHeight = labelStyle.CalcHeight(content, innerWidth);
            // Add an extra line-height safety margin because IMGUI font metrics can
            // under-report wrapped label heights on some editor DPI/font settings.
            float bubbleHeight = Mathf.Max(36f, textHeight + topPadding + bottomPadding + EditorGUIUtility.singleLineHeight * 0.6f);

            GUILayout.BeginHorizontal();
            if (alignment == TextAnchor.MiddleRight)
            {
                GUILayout.FlexibleSpace();
            }

            Rect rect = GUILayoutUtility.GetRect(bubbleWidth, bubbleHeight, GUILayout.Width(bubbleWidth), GUILayout.Height(bubbleHeight));
            DrawRoundedRect(rect, bg);
            Rect textRect = new Rect(
                rect.x + horizontalPadding,
                rect.y + topPadding,
                rect.width - (horizontalPadding * 2f),
                rect.height - topPadding - bottomPadding);
            GUI.Label(textRect, safeText, labelStyle);

            if (alignment == TextAnchor.MiddleLeft)
            {
                GUILayout.FlexibleSpace();
            }

            GUILayout.EndHorizontal();
        }

        private void DrawInputArea()
        {
            GUILayout.Space(4);
            EditorGUILayout.BeginVertical(GUI.skin.box);

            string inputControlName = "LumisInput_" + _inputControlVersion;
            GUI.SetNextControlName(inputControlName);
            _inputText = EditorGUILayout.TextArea(_inputText, GUILayout.MinHeight(60));

            Event e = Event.current;
            bool isEnterKey = e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter;
            if (e.type == EventType.KeyDown && isEnterKey && e.shift)
            {
                e.Use();
                if (!_isThinking)
                {
                    SendMessage();
                }
            }

            EditorGUILayout.BeginHorizontal();

            int charCount = string.IsNullOrEmpty(_inputText) ? 0 : _inputText.Length;
            Color prev = GUI.color;
            if (charCount > 2000)
            {
                GUI.color = new Color(0.95f, 0.55f, 0.2f);
            }

            GUILayout.Label(charCount + " chars", EditorStyles.miniLabel);
            GUI.color = prev;

            GUILayout.FlexibleSpace();

            bool hasInput = !string.IsNullOrEmpty(_inputText) && _inputText.Trim().Length > 0;
            EditorGUI.BeginDisabledGroup(_isThinking || !hasInput);
            if (GUILayout.Button("Send", GUILayout.Width(90), GUILayout.Height(24)))
            {
                SendMessage();
            }

            EditorGUI.EndDisabledGroup();

            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
        }

        private void DrawStatusBar()
        {
            int totalChars = 0;
            for (int i = 0; i < _displayMessages.Count; i++)
            {
                totalChars += _displayMessages[i].text != null ? _displayMessages[i].text.Length : 0;
            }

            int tokensEstimate = totalChars / 4;
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox, GUILayout.Height(22));
            GUILayout.Label(_statusText + "  |  ~" + tokensEstimate + " tokens this session", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        private void SendMessage()
        {
            if (_isThinking)
            {
                return;
            }

            string text = (_inputText ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            _inputText = string.Empty;
            _inputControlVersion++;
            GUI.FocusControl(null);
            EditorGUIUtility.editingTextField = false;
            AddDisplayMessage("user", text);
            _history.AddUserMessage(text);

            string ctx = LumisSceneContext.BuildContext();
            _history.SetSystemPrompt(_history.BuildSystemPrompt(ctx));

            _isThinking = true;
            _statusText = "Thinking...";
            _toolIterationCount = 0;
            _executedToolSignatures.Clear();
            _maxToolIterations = EditorPrefs.GetInt(MaxIterationsKey, 5);
            StartThinkingAnimation();

            string tools = LumisTools.GetToolsJson();
            _client.SendMessage(_history.GetMessages(), _history.GetSystemPrompt(), tools, OnResponse, OnError);
        }

        private void OnResponse(LumisResponse response)
        {
            _toolIterationCount++;

            if (response != null && response.HasToolCalls && _toolIterationCount <= _maxToolIterations)
            {
                _executor.BeginUndoGroup("response");
                bool scriptToolExecuted = false;
                for (int i = 0; i < response.ToolCalls.Count; i++)
                {
                    ToolCall tc = response.ToolCalls[i];
                    string signature = BuildToolSignature(tc);
                    string result;

                    if (_executedToolSignatures.Contains(signature))
                    {
                        result = "Skipped duplicate tool call in this request: " + tc.ToolName;
                    }
                    else
                    {
                        _executedToolSignatures.Add(signature);
                        result = _executor.ExecuteTool(tc);
                    }

                    AddDisplayMessage("tool", tc.ToolName + ": " + result);
                    _history.AddToolResult(tc.ToolName, result);

                    if (string.Equals(tc.ToolName, "create_script", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(tc.ToolName, "modify_script", StringComparison.OrdinalIgnoreCase))
                    {
                        scriptToolExecuted = true;
                    }
                }

                if (scriptToolExecuted)
                {
                    const string localSummary = "Script updated. Unity is recompiling; run Attach Pending Scripts after compile if needed.";
                    _history.AddAssistantMessage(localSummary);
                    AddDisplayMessage("lumis", localSummary);
                    _isThinking = false;
                    _statusText = "Ready";
                    _toolIterationCount = 0;
                    StopThinkingAnimation();
                    Repaint();
                    return;
                }

                const string actionSummary = "Done. Applied the requested scene changes.";
                _history.AddAssistantMessage(actionSummary);
                AddDisplayMessage("lumis", actionSummary);
                _isThinking = false;
                _statusText = "Ready";
                _toolIterationCount = 0;
                StopThinkingAnimation();
                Repaint();
                return;
            }

            if (response != null && !string.IsNullOrEmpty(response.TextContent))
            {
                _history.AddAssistantMessage(response.TextContent);
                AddDisplayMessage("lumis", response.TextContent);
            }

            _isThinking = false;
            _statusText = "Ready";
            _toolIterationCount = 0;
            StopThinkingAnimation();
            Repaint();
        }

        private void OnError(string error)
        {
            AddDisplayMessage("error", error);
            _isThinking = false;
            _statusText = "Error";
            _toolIterationCount = 0;
            StopThinkingAnimation();
            Repaint();
        }

        private void StartThinkingAnimation()
        {
            if (_isThinkingAnimationActive)
            {
                return;
            }

            _isThinkingAnimationActive = true;
            _thinkingDots = 1;
            _nextThinkingTick = EditorApplication.timeSinceStartup + 0.5d;
            ScheduleThinkingTick();
        }

        private void StopThinkingAnimation()
        {
            _isThinkingAnimationActive = false;
            _thinkingDots = 0;
        }

        private void ScheduleThinkingTick()
        {
            if (!_isThinkingAnimationActive)
            {
                return;
            }

            EditorApplication.delayCall += () =>
            {
                if (!_isThinkingAnimationActive || !_isThinking)
                {
                    return;
                }

                if (EditorApplication.timeSinceStartup < _nextThinkingTick)
                {
                    ScheduleThinkingTick();
                    return;
                }

                _thinkingDots++;
                if (_thinkingDots > 3)
                {
                    _thinkingDots = 1;
                }

                _statusText = "Lumis is thinking" + new string('.', _thinkingDots);
                _nextThinkingTick = EditorApplication.timeSinceStartup + 0.5d;
                Repaint();
                ScheduleThinkingTick();
            };
        }

        private void TryAttachPendingScript()
        {
            string pending = EditorPrefs.GetString("Lumis_PendingAttach", string.Empty);
            if (string.IsNullOrEmpty(pending))
            {
                return;
            }

            string[] parts = pending.Split(new[] { "|||" }, StringSplitOptions.None);
            if (parts.Length < 2)
            {
                EditorPrefs.DeleteKey("Lumis_PendingAttach");
                AddDisplayMessage("error", "Could not parse pending script attach request.");
                return;
            }

            string scriptName = parts[0];
            string targetName = parts[1];

            GameObject target = GameObject.Find(targetName);
            if (target == null)
            {
                AddDisplayMessage("error", "Attach failed: no GameObject named '" + targetName + "'.");
                EditorPrefs.DeleteKey("Lumis_PendingAttach");
                return;
            }

            Type type = FindTypeByName(scriptName);
            if (type == null)
            {
                AddDisplayMessage("error", "Attach failed: type '" + scriptName + "' not found yet. Wait for compilation and try again.");
                return;
            }

            if (!typeof(MonoBehaviour).IsAssignableFrom(type))
            {
                AddDisplayMessage("error", "Attach failed: '" + scriptName + "' is not a MonoBehaviour.");
                EditorPrefs.DeleteKey("Lumis_PendingAttach");
                return;
            }

            Undo.RecordObject(target, "Lumis: attach pending script");
            target.AddComponent(type);
            EditorUtility.SetDirty(target);
            EditorPrefs.DeleteKey("Lumis_PendingAttach");
            AddDisplayMessage("tool", "Attached '" + scriptName + "' to '" + targetName + "'.");
        }

        private static Type FindTypeByName(string typeName)
        {
            Type direct = Type.GetType(typeName + ", Assembly-CSharp");
            if (direct != null)
            {
                return direct;
            }

            var assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type found = assemblies[i].GetType(typeName);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static string BuildToolSignature(ToolCall toolCall)
        {
            if (toolCall == null)
            {
                return "null";
            }

            var sb = new StringBuilder();
            sb.Append(toolCall.ToolName ?? string.Empty);

            Dictionary<string, object> args = toolCall.Arguments;
            if (args == null || args.Count == 0)
            {
                return sb.ToString();
            }

            List<string> keys = args.Keys.ToList();
            keys.Sort(StringComparer.Ordinal);

            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                object value = args[key];
                sb.Append("|");
                sb.Append(key);
                sb.Append("=");
                sb.Append(value != null ? value.ToString() : "null");
            }

            return sb.ToString();
        }

        private void AddDisplayMessage(string role, string text)
        {
            _displayMessages.Add((role, text ?? string.Empty));
            _scrollToBottom = true;
        }

        private static string EscapeRichText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return text.Replace("<", "&lt;").Replace(">", "&gt;");
        }

        private static void DrawRoundedRect(Rect rect, Color color)
        {
            EditorGUI.DrawRect(rect, color);
        }
    }
}
