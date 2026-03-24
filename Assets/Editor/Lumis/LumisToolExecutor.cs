// Executes AI tool calls as Unity Editor scene and asset actions.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lumis
{
    public class LumisToolExecutor
    {
        private static readonly Dictionary<string, Type> ComponentMap = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
        {
            { "Rigidbody", typeof(Rigidbody) },
            { "BoxCollider", typeof(BoxCollider) },
            { "SphereCollider", typeof(SphereCollider) },
            { "CapsuleCollider", typeof(CapsuleCollider) },
            { "MeshCollider", typeof(MeshCollider) },
            { "CharacterController", typeof(CharacterController) },
            { "Light", typeof(Light) },
            { "Camera", typeof(Camera) },
            { "AudioSource", typeof(AudioSource) },
            { "AudioListener", typeof(AudioListener) },
            { "Animator", typeof(Animator) },
            { "NavMeshAgent", typeof(NavMeshAgent) },
            { "ParticleSystem", typeof(ParticleSystem) },
            { "Canvas", typeof(Canvas) },
            { "Image", typeof(Image) },
            { "Button", typeof(Button) }
        };

        public void BeginUndoGroup(string label)
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Lumis: " + label);
        }

        public string ExecuteTool(ToolCall toolCall)
        {
            try
            {
                if (toolCall == null)
                {
                    return "Error: Tool call is null.";
                }

                string toolName = (toolCall.ToolName ?? string.Empty).Trim();
                Dictionary<string, object> args = toolCall.Arguments ?? new Dictionary<string, object>();

                switch (toolName)
                {
                    case "create_gameobject":
                        return ExecuteCreateGameObject(args);
                    case "add_component":
                        return ExecuteAddComponent(args);
                    case "set_transform":
                        return ExecuteSetTransform(args);
                    case "set_material_color":
                        return ExecuteSetMaterialColor(args);
                    case "delete_gameobject":
                        return ExecuteDeleteGameObject(args);
                    case "create_script":
                        return ExecuteCreateScript(args);
                    case "modify_script":
                        return ExecuteModifyScript(args);
                    case "find_objects_with_component":
                        return ExecuteFindObjectsWithComponent(args);
                    case "rename_gameobject":
                        return ExecuteRenameGameObject(args);
                    default:
                        return "Error: Unknown tool '" + toolName + "'.";
                }
            }
            catch (Exception e)
            {
                string safeTool = toolCall != null ? toolCall.ToolName : "unknown";
                return "Error in " + safeTool + ": " + e.Message;
            }
        }

        private static string ExecuteCreateGameObject(Dictionary<string, object> args)
        {
            string name = GetStringArg(args, "name");
            if (string.IsNullOrEmpty(name))
            {
                name = "GameObject";
            }

            GameObject existing = GameObject.Find(name);
            if (existing != null)
            {
                return "Skipped create_gameobject: GameObject named '" + name + "' already exists.";
            }

            string primitive = GetStringArg(args, "primitive").ToLowerInvariant();
            float x = GetFloatArg(args, "position_x", 0f);
            float y = GetFloatArg(args, "position_y", 0f);
            float z = GetFloatArg(args, "position_z", 0f);

            GameObject go;
            if (primitive == "empty")
            {
                go = new GameObject(name);
            }
            else
            {
                PrimitiveType primitiveType = MapPrimitiveType(primitive);
                go = GameObject.CreatePrimitive(primitiveType);
                go.name = name;
            }

            go.transform.position = new Vector3(x, y, z);
            Undo.RegisterCreatedObjectUndo(go, "Lumis: create object");
            EditorUtility.SetDirty(go);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            return "Created " + primitive + " named '" + name + "' at position (" + x + ", " + y + ", " + z + ")";
        }

        private static string ExecuteAddComponent(Dictionary<string, object> args)
        {
            string targetName = GetStringArg(args, "target_name");
            GameObject target = GameObject.Find(targetName);
            if (target == null)
            {
                return MissingTargetError(targetName);
            }

            string componentName = GetStringArg(args, "component");
            Type componentType = ResolveComponentType(componentName);
            if (componentType == null)
            {
                return "Error: Unsupported component '" + componentName + "'.";
            }

            Undo.RecordObject(target, "Lumis: add component");
            target.AddComponent(componentType);
            EditorUtility.SetDirty(target);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            return "Added " + componentName + " to '" + targetName + "'";
        }

        private static string ExecuteSetTransform(Dictionary<string, object> args)
        {
            string targetName = GetStringArg(args, "target_name");
            GameObject target = GameObject.Find(targetName);
            if (target == null)
            {
                return MissingTargetError(targetName);
            }

            Transform transform = target.transform;
            Undo.RecordObject(transform, "Lumis: set transform");

            Vector3 position = transform.position;
            if (TryGetFloatArg(args, "position_x", out float px)) position.x = px;
            if (TryGetFloatArg(args, "position_y", out float py)) position.y = py;
            if (TryGetFloatArg(args, "position_z", out float pz)) position.z = pz;
            transform.position = position;

            Vector3 scale = transform.localScale;
            if (TryGetFloatArg(args, "scale_x", out float sx)) scale.x = sx;
            if (TryGetFloatArg(args, "scale_y", out float sy)) scale.y = sy;
            if (TryGetFloatArg(args, "scale_z", out float sz)) scale.z = sz;
            transform.localScale = scale;

            EditorUtility.SetDirty(transform);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            return "Updated transform on '" + targetName + "'";
        }

        private static string ExecuteSetMaterialColor(Dictionary<string, object> args)
        {
            string targetName = GetStringArg(args, "target_name");
            GameObject target = GameObject.Find(targetName);
            if (target == null)
            {
                return MissingTargetError(targetName);
            }

            MeshRenderer renderer = target.GetComponent<MeshRenderer>();
            if (renderer == null || renderer.sharedMaterial == null)
            {
                return "Error: GameObject '" + targetName + "' has no MeshRenderer with a material.";
            }

            float r = GetFloatArg(args, "r", 0f);
            float g = GetFloatArg(args, "g", 0f);
            float b = GetFloatArg(args, "b", 0f);

            // Never use renderer.material in edit mode because Unity auto-instantiates
            // and warns about leaking materials. Instead, explicitly clone and assign
            // only when the renderer still references a project asset material.
            Material material = GetOrCreateEditableMaterialInstance(renderer);
            if (material == null)
            {
                return "Error: Could not create editable material for '" + targetName + "'.";
            }

            Undo.RecordObject(material, "Lumis: set color");
            material.color = new Color(r, g, b);
            EditorUtility.SetDirty(material);
            EditorUtility.SetDirty(renderer);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            return "Set color on '" + targetName + "' to RGB(" + r + ", " + g + ", " + b + ")";
        }

        private static Material GetOrCreateEditableMaterialInstance(Renderer renderer)
        {
            Material current = renderer.sharedMaterial;
            if (current == null)
            {
                return null;
            }

            // If this is a project asset, clone it so this renderer gets its own instance.
            if (AssetDatabase.Contains(current))
            {
                Material cloned = new Material(current)
                {
                    name = current.name + " (Lumis Instance)"
                };

                Undo.RecordObject(renderer, "Lumis: assign material instance");
                renderer.sharedMaterial = cloned;
                return cloned;
            }

            return current;
        }

        private static string ExecuteDeleteGameObject(Dictionary<string, object> args)
        {
            string targetName = GetStringArg(args, "target_name");
            GameObject target = GameObject.Find(targetName);
            if (target == null)
            {
                return MissingTargetError(targetName);
            }

            Undo.DestroyObjectImmediate(target);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return "Deleted '" + targetName + "' from scene";
        }

        private static string ExecuteCreateScript(Dictionary<string, object> args)
        {
            string rawScriptName = GetStringArg(args, "script_name");
            string scriptName = SanitizeScriptName(rawScriptName);
            string code = StripMarkdownCodeFences(GetStringArg(args, "code"));

            if (string.IsNullOrEmpty(scriptName))
            {
                scriptName = "NewLumisScript";
            }

            if (code.IndexOf(": MonoBehaviour", StringComparison.Ordinal) < 0)
            {
                code = WrapAsMonoBehaviour(scriptName, code);
            }

            string scriptsDir = Path.Combine(Application.dataPath, "Scripts");
            Directory.CreateDirectory(scriptsDir);

            string filePath = Path.Combine(scriptsDir, scriptName + ".cs");
            File.WriteAllText(filePath, code);
            AssetDatabase.Refresh();

            string attachTo = GetStringArg(args, "attach_to");
            if (!string.IsNullOrEmpty(attachTo))
            {
                EditorPrefs.SetString("Lumis_PendingAttach", scriptName + "|||" + attachTo);
                return "Created script '" + scriptName + ".cs'. Unity is recompiling - once done, use the 'Attach Pending Scripts' button to attach it to '" + attachTo + "'.";
            }

            return "Created script '" + scriptName + ".cs'. Unity is recompiling - once done, use the 'Attach Pending Scripts' button to attach it to ''.";
        }

        private static string ExecuteModifyScript(Dictionary<string, object> args)
        {
            string rawScriptName = GetStringArg(args, "script_name");
            string scriptName = SanitizeScriptName(rawScriptName);
            if (string.IsNullOrEmpty(scriptName))
            {
                return "Error: script_name is required.";
            }

            string code = StripMarkdownCodeFences(GetStringArg(args, "new_code"));
            string filePath = Path.Combine(Application.dataPath, "Scripts", scriptName + ".cs");
            File.WriteAllText(filePath, code);
            AssetDatabase.Refresh();

            return "Updated '" + scriptName + ".cs' - Unity is recompiling.";
        }

        private static string ExecuteFindObjectsWithComponent(Dictionary<string, object> args)
        {
            string componentName = GetStringArg(args, "component");
            Type componentType = ResolveComponentType(componentName);
            if (componentType == null)
            {
                return "Error: Unsupported component '" + componentName + "'.";
            }

            UnityEngine.Object[] found = UnityEngine.Object.FindObjectsByType(componentType, FindObjectsSortMode.None);
            var names = new List<string>();

            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] is Component component)
                {
                    names.Add(component.gameObject.name);
                }
                else if (found[i] is GameObject gameObject)
                {
                    names.Add(gameObject.name);
                }
            }

            string joinedNames = names.Count > 0 ? string.Join(", ", names.ToArray()) : "none";
            return "Found " + names.Count + " objects with " + componentName + ": " + joinedNames;
        }

        private static string ExecuteRenameGameObject(Dictionary<string, object> args)
        {
            string currentName = GetStringArg(args, "current_name");
            string newName = GetStringArg(args, "new_name");

            GameObject target = GameObject.Find(currentName);
            if (target == null)
            {
                return MissingTargetError(currentName);
            }

            Undo.RecordObject(target, "Lumis: rename");
            target.name = newName;
            EditorUtility.SetDirty(target);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            return "Renamed '" + currentName + "' to '" + newName + "'";
        }

        private static PrimitiveType MapPrimitiveType(string primitive)
        {
            switch (primitive)
            {
                case "cube":
                    return PrimitiveType.Cube;
                case "sphere":
                    return PrimitiveType.Sphere;
                case "capsule":
                    return PrimitiveType.Capsule;
                case "cylinder":
                    return PrimitiveType.Cylinder;
                case "plane":
                    return PrimitiveType.Plane;
                case "quad":
                    return PrimitiveType.Quad;
                default:
                    return PrimitiveType.Cube;
            }
        }

        private static Type ResolveComponentType(string componentName)
        {
            if (string.IsNullOrEmpty(componentName))
            {
                return null;
            }

            if (ComponentMap.TryGetValue(componentName, out Type mapped))
            {
                return mapped;
            }

            Type unityType = Type.GetType("UnityEngine." + componentName + ", UnityEngine");
            if (unityType != null)
            {
                return unityType;
            }

            Type uiType = Type.GetType("UnityEngine.UI." + componentName + ", UnityEngine.UI");
            if (uiType != null)
            {
                return uiType;
            }

            Type aiType = Type.GetType("UnityEngine.AI." + componentName + ", UnityEngine.AIModule");
            return aiType;
        }

        private static string GetStringArg(Dictionary<string, object> args, string key)
        {
            if (args != null && args.TryGetValue(key, out object value) && value != null)
            {
                return value.ToString();
            }

            return string.Empty;
        }

        private static float GetFloatArg(Dictionary<string, object> args, string key, float defaultValue)
        {
            if (TryGetFloatArg(args, key, out float value))
            {
                return value;
            }

            return defaultValue;
        }

        private static bool TryGetFloatArg(Dictionary<string, object> args, string key, out float value)
        {
            value = 0f;
            if (args == null || !args.ContainsKey(key) || args[key] == null)
            {
                return false;
            }

            object raw = args[key];
            if (raw is float f)
            {
                value = f;
                return true;
            }

            if (raw is double d)
            {
                value = (float)d;
                return true;
            }

            if (raw is int i)
            {
                value = i;
                return true;
            }

            return float.TryParse(raw.ToString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out value);
        }

        private static string SanitizeScriptName(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return string.Empty;
            }

            string withoutExt = raw.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)
                ? raw.Substring(0, raw.Length - 3)
                : raw;

            var sb = new StringBuilder(withoutExt.Length);
            for (int i = 0; i < withoutExt.Length; i++)
            {
                char c = withoutExt[i];
                if (char.IsLetterOrDigit(c) || c == '_')
                {
                    sb.Append(c);
                }
                else
                {
                    sb.Append('_');
                }
            }

            return sb.ToString();
        }

        private static string StripMarkdownCodeFences(string code)
        {
            if (string.IsNullOrEmpty(code))
            {
                return string.Empty;
            }

            string cleaned = code.Replace("```csharp", string.Empty)
                .Replace("```cs", string.Empty)
                .Replace("```", string.Empty);

            return cleaned.Trim();
        }

        private static string WrapAsMonoBehaviour(string scriptName, string body)
        {
            string indentedBody = string.Empty;
            if (!string.IsNullOrEmpty(body))
            {
                string[] lines = body.Replace("\r\n", "\n").Split('\n');
                for (int i = 0; i < lines.Length; i++)
                {
                    indentedBody += "    " + lines[i] + "\n";
                }
            }

            return "using UnityEngine;\n\npublic class " + scriptName + " : MonoBehaviour\n{\n" + indentedBody + "}";
        }

        private static string MissingTargetError(string name)
        {
            return "Error: No GameObject named '" + name + "' in the current scene.";
        }
    }
}
