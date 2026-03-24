// Configures Lumis editor settings including Groq connectivity.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Lumis
{
    public class LumisSettingsWindow : EditorWindow
    {
        private const string MaxIterationsKey = "Lumis_MaxIterations";

        private string _apiKey = string.Empty;
        private int _maxToolIterations = 5;

        public static void Open()
        {
            var w = GetWindow<LumisSettingsWindow>(true, "Lumis Settings");
            w.minSize = w.maxSize = new Vector2(400, 240);
        }

        private void OnEnable()
        {
            _apiKey = LumisClient.ApiKey ?? string.Empty;
            _maxToolIterations = EditorPrefs.GetInt(MaxIterationsKey, 5);
        }

        private void OnGUI()
        {
            GUILayout.Space(6);
            GUILayout.Label("Lumis Settings", EditorStyles.boldLabel);
            GUILayout.Space(6);

            EditorGUILayout.LabelField("Groq API Key", EditorStyles.label);
            _apiKey = EditorGUILayout.PasswordField(_apiKey);

            GUILayout.Space(8);
            EditorGUILayout.LabelField("Max tool iterations", EditorStyles.label);
            _maxToolIterations = EditorGUILayout.IntSlider(_maxToolIterations, 1, 10);

            GUILayout.Space(8);
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Test Connection", GUILayout.Height(24)))
            {
                TestConnection();
            }

            if (GUILayout.Button("Save & Close", GUILayout.Height(24)))
            {
                SaveSettings();
                Close();
            }

            EditorGUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();
            EditorGUILayout.HelpBox(
                "Get a Groq API key at console.groq.com and paste it here.",
                MessageType.Info);
        }

        private void SaveSettings()
        {
            LumisClient.ApiKey = _apiKey != null ? _apiKey.Trim() : string.Empty;
            EditorPrefs.SetInt(MaxIterationsKey, Mathf.Clamp(_maxToolIterations, 1, 10));
        }

        private void TestConnection()
        {
            SaveSettings();

            var client = new LumisClient();
            var history = new List<ChatMessage>
            {
                new ChatMessage(Role.User, "Reply with only the word: OK")
            };

            client.SendMessage(
                history,
                string.Empty,
                "{}",
                response =>
                {
                    string text = response != null ? response.TextContent : string.Empty;
                    EditorUtility.DisplayDialog("Lumis", "Connection successful! Groq responded: " + text, "OK");
                },
                error =>
                {
                    EditorUtility.DisplayDialog("Lumis - Connection Failed", error, "OK");
                });
        }
    }
}
