// Provides OpenAI-compatible tool declarations for Lumis editor tools.
using System;
using UnityEditor;
using UnityEngine;

namespace Lumis
{
    public static class LumisTools
    {
        public static string GetToolsJson()
        {
            return @"{
  ""tools"": [
    {
      ""type"": ""function"",
      ""function"": {
        ""name"": ""create_gameobject"",
        ""description"": ""Creates a new GameObject in the scene using a Unity primitive type or an empty object, with optional world position values."",
        ""parameters"": {
          ""type"": ""object"",
          ""properties"": {
            ""name"": {""type"": ""string"", ""description"": ""The name to assign to the new GameObject.""},
            ""primitive"": {""type"": ""string"", ""description"": ""Primitive type to create: cube, sphere, capsule, cylinder, plane, quad, or empty.""},
            ""position_x"": {""type"": ""number"", ""description"": ""Optional world X position for the new object. Defaults to 0.""},
            ""position_y"": {""type"": ""number"", ""description"": ""Optional world Y position for the new object. Defaults to 0.""},
            ""position_z"": {""type"": ""number"", ""description"": ""Optional world Z position for the new object. Defaults to 0.""}
          },
          ""required"": [""name"", ""primitive""]
        }
      }
    },
    {
      ""type"": ""function"",
      ""function"": {
        ""name"": ""add_component"",
        ""description"": ""Adds a Unity component to an existing GameObject identified by name."",
        ""parameters"": {
          ""type"": ""object"",
          ""properties"": {
            ""target_name"": {""type"": ""string"", ""description"": ""Name of the existing scene GameObject that will receive the component.""},
            ""component"": {""type"": ""string"", ""description"": ""Component type name to add, such as Rigidbody, BoxCollider, Light, or AudioSource.""}
          },
          ""required"": [""target_name"", ""component""]
        }
      }
    },
    {
      ""type"": ""function"",
      ""function"": {
        ""name"": ""set_transform"",
        ""description"": ""Updates transform position and or local scale values on an existing GameObject; only supplied fields are changed."",
        ""parameters"": {
          ""type"": ""object"",
          ""properties"": {
            ""target_name"": {""type"": ""string"", ""description"": ""Name of the existing GameObject to modify.""},
            ""position_x"": {""type"": ""number"", ""description"": ""Optional new world X position.""},
            ""position_y"": {""type"": ""number"", ""description"": ""Optional new world Y position.""},
            ""position_z"": {""type"": ""number"", ""description"": ""Optional new world Z position.""},
            ""scale_x"": {""type"": ""number"", ""description"": ""Optional new local scale X value.""},
            ""scale_y"": {""type"": ""number"", ""description"": ""Optional new local scale Y value.""},
            ""scale_z"": {""type"": ""number"", ""description"": ""Optional new local scale Z value.""}
          },
          ""required"": [""target_name""]
        }
      }
    },
    {
      ""type"": ""function"",
      ""function"": {
        ""name"": ""set_material_color"",
        ""description"": ""Changes the renderer material color on a target GameObject using normalized RGB values between 0 and 1."",
        ""parameters"": {
          ""type"": ""object"",
          ""properties"": {
            ""target_name"": {""type"": ""string"", ""description"": ""Name of the GameObject whose material color should be changed.""},
            ""r"": {""type"": ""number"", ""description"": ""Red channel value from 0.0 to 1.0.""},
            ""g"": {""type"": ""number"", ""description"": ""Green channel value from 0.0 to 1.0.""},
            ""b"": {""type"": ""number"", ""description"": ""Blue channel value from 0.0 to 1.0.""}
          },
          ""required"": [""target_name"", ""r"", ""g"", ""b""]
        }
      }
    },
    {
      ""type"": ""function"",
      ""function"": {
        ""name"": ""delete_gameobject"",
        ""description"": ""Permanently removes an existing GameObject from the active scene by name."",
        ""parameters"": {
          ""type"": ""object"",
          ""properties"": {
            ""target_name"": {""type"": ""string"", ""description"": ""Name of the GameObject to delete from the scene.""}
          },
          ""required"": [""target_name""]
        }
      }
    },
    {
      ""type"": ""function"",
      ""function"": {
        ""name"": ""create_script"",
        ""description"": ""Creates a new MonoBehaviour C# script file from full source code and can optionally attach it to a named GameObject after compilation."",
        ""parameters"": {
          ""type"": ""object"",
          ""properties"": {
            ""script_name"": {""type"": ""string"", ""description"": ""New script filename without the .cs extension.""},
            ""code"": {""type"": ""string"", ""description"": ""Complete C# source code to write into the new script file.""},
            ""attach_to"": {""type"": ""string"", ""description"": ""Optional GameObject name to attach the compiled script component to.""}
          },
          ""required"": [""script_name"", ""code""]
        }
      }
    },
    {
      ""type"": ""function"",
      ""function"": {
        ""name"": ""modify_script"",
        ""description"": ""Completely replaces the contents of an existing C# script file with provided source code."",
        ""parameters"": {
          ""type"": ""object"",
          ""properties"": {
            ""script_name"": {""type"": ""string"", ""description"": ""Existing script filename without extension that should be overwritten.""},
            ""new_code"": {""type"": ""string"", ""description"": ""Full replacement C# source code for the script file.""}
          },
          ""required"": [""script_name"", ""new_code""]
        }
      }
    },
    {
      ""type"": ""function"",
      ""function"": {
        ""name"": ""find_objects_with_component"",
        ""description"": ""Finds all GameObjects in the active scene that contain the specified component type and returns their names."",
        ""parameters"": {
          ""type"": ""object"",
          ""properties"": {
            ""component"": {""type"": ""string"", ""description"": ""Component type name to search for, such as Light, Camera, or Rigidbody.""}
          },
          ""required"": [""component""]
        }
      }
    },
    {
      ""type"": ""function"",
      ""function"": {
        ""name"": ""rename_gameobject"",
        ""description"": ""Renames an existing GameObject in the active scene from its current name to a new name."",
        ""parameters"": {
          ""type"": ""object"",
          ""properties"": {
            ""current_name"": {""type"": ""string"", ""description"": ""Current name of the existing GameObject.""},
            ""new_name"": {""type"": ""string"", ""description"": ""New name to assign to the GameObject.""}
          },
          ""required"": [""current_name"", ""new_name""]
        }
      }
    }
  ]
}";
        }
    }
}
