// Captures the current Unity scene state for Lumis context payloads.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lumis
{
    public class LumisSceneContext
    {
        private const int MaxContextLength = 3000;
        private const int NameOnlyThreshold = 50;

        public static string BuildContext()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            string sceneName = string.IsNullOrEmpty(activeScene.name) ? "Untitled" : activeScene.name;
            GameObject[] objects = UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);

            var sb = new StringBuilder(2048);
            sb.Append("=== Lumis Scene Snapshot: ");
            sb.Append(sceneName);
            sb.AppendLine(" ===");

            if (objects == null || objects.Length == 0)
            {
                sb.Append("Scene is empty");
                return TrimToMaxLength(sb.ToString(), MaxContextLength);
            }

            sb.Append("Objects (");
            sb.Append(objects.Length);
            sb.AppendLine("):");

            bool namesOnly = objects.Length > NameOnlyThreshold;
            for (int i = 0; i < objects.Length; i++)
            {
                GameObject gameObject = objects[i];
                if (gameObject == null)
                {
                    continue;
                }

                if (namesOnly)
                {
                    sb.Append("- ");
                    sb.AppendLine(gameObject.name);
                    continue;
                }

                string componentList = BuildComponentList(gameObject);
                Vector3 position = gameObject.transform.position;

                sb.Append("- ");
                sb.Append(gameObject.name);
                sb.Append("  [");
                sb.Append(componentList);
                sb.Append("]  pos(");
                sb.Append(FormatNumber(position.x));
                sb.Append(", ");
                sb.Append(FormatNumber(position.y));
                sb.Append(", ");
                sb.Append(FormatNumber(position.z));
                sb.Append(")  ");
                sb.AppendLine(gameObject.activeInHierarchy ? "active" : "inactive");
            }

            return TrimToMaxLength(sb.ToString(), MaxContextLength);
        }

        private static string BuildComponentList(GameObject gameObject)
        {
            Component[] components = gameObject.GetComponents<Component>();
            var names = new List<string>();

            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component == null)
                {
                    continue;
                }

                string typeName = component.GetType().Name;
                if (typeName == nameof(Transform))
                {
                    continue;
                }

                names.Add(typeName);
            }

            return names.Count == 0 ? "None" : string.Join(", ", names.ToArray());
        }

        private static string FormatNumber(float value)
        {
            return Math.Round(value, 2).ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string TrimToMaxLength(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
            {
                return value;
            }

            const string suffix = "\n... (truncated)";
            int allowedLength = maxLength - suffix.Length;
            if (allowedLength <= 0)
            {
                return value.Substring(0, maxLength);
            }

            return value.Substring(0, allowedLength) + suffix;
        }
    }
}
