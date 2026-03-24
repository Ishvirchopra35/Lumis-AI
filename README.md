# Lumis

A native Unity Editor AI assistant that turns natural language prompts into direct scene actions.

Instead of just chatting about what to do, Lumis actually does it: creating objects, adding components, editing transforms, changing materials, and writing scripts inside your project.

## Overview

Lumis is built as a Unity Editor extension for Unity 2022 LTS. It lives inside a dockable EditorWindow and connects to Groq (OpenAI-compatible API) for tool-calling behavior.

The core loop is:

1. You describe a task in plain English.
2. The model selects tool calls.
3. Lumis executes those tools in the Unity Editor.
4. You get a concise result summary in chat.

## Screenshots

<div align="center">

**Main Lumis Panel (Docked/Floating)**

<img width="1280" alt="Lumis main panel" src="https://github.com/user-attachments/assets/replace-main-panel" />

*Primary chat interface embedded in Unity Editor UI*

**Object Creation + Material Change Flow**

<img width="1280" alt="Create object flow" src="https://github.com/user-attachments/assets/replace-create-flow" />

*Prompt to action: create object, then apply visual changes*

**Tool Execution Trace in Chat**

<img width="1280" alt="Tool execution trace" src="https://github.com/user-attachments/assets/replace-tools-trace" />

*Transparent tool-level feedback for each scene operation*

**Script Generation + Recompile Handling**

<img width="1280" alt="Script generation" src="https://github.com/user-attachments/assets/replace-script-flow" />

*Creates scripts in Assets/Scripts and supports attach-after-compile workflow*

**Lumis Settings Window**

<img width="800" alt="Settings window" src="https://github.com/user-attachments/assets/replace-settings" />

*Groq API key setup, max tool iterations, and connection test*

</div>

Tip: replace each placeholder image URL above with your actual screenshot URL (or local repo paths like `docs/main.png`).

## Features

- **Native Unity Integration** - dockable panel under `Window > Lumis`
- **Natural Language Scene Editing** - prompt-driven scene manipulation
- **Tool Calling System** - model chooses from a constrained tool registry
- **Scene Context Snapshot** - scene state is summarized and sent each request
- **Conversation History** - rolling short-term context for reliable follow-up prompts
- **Undo-Friendly Operations** - most actions are recorded with Unity Undo
- **Script Authoring Tools** - create and modify scripts directly from chat
- **Attach Pending Scripts Flow** - attach generated MonoBehaviours after compile
- **Execution Guardrails** - duplicate call suppression and safer material handling
- **Groq Backend** - OpenAI-compatible Chat Completions with tool calls

## Demo Prompts

- "Create a blue cube called PlayerCore at 0,1,0"
- "Add a Rigidbody and BoxCollider to PlayerCore"
- "Create a ground plane called ArenaFloor"
- "Scale ArenaFloor to 8,1,8"
- "Create a script called RotateTest and attach it to PlayerCore"

## Tech Stack

- **Engine:** Unity 2022 LTS
- **Language:** C#
- **UI:** Unity EditorWindow + IMGUI
- **Editor APIs:** Undo, EditorPrefs, AssetDatabase, EditorSceneManager
- **AI API:** Groq OpenAI-compatible endpoint
- **Model:** `meta-llama/llama-4-scout-17b-16e-instruct`

## Architecture

```text
User Prompt
  -> LumisWindow (Editor UI)
  -> LumisHistory + LumisSceneContext
  -> LumisClient (Groq chat completions)
  -> LumisResponse (tool/text parsing)
  -> LumisToolExecutor (Unity actions)
  -> Scene / Assets updated
```

## Project Structure

```text
Assets/Editor/Lumis/
  LumisWindow.cs
  LumisSettingsWindow.cs
  LumisClient.cs
  LumisTools.cs
  LumisToolExecutor.cs
  LumisSceneContext.cs
  LumisHistory.cs
  Models/
    ChatMessage.cs
    ToolCall.cs
    LumisResponse.cs
```

## Getting Started

### Prerequisites

- Unity 2022 LTS
- Groq API key from `console.groq.com`

### Setup

1. Open project in Unity.
2. Open Lumis from `Window > Lumis`.
3. Click `Settings`.
4. Paste Groq API key.
5. Optionally tune max tool iterations.

### First Run

Try:

```text
Create a green cube called TestCube at 0,0,0
```

## For Judges (Quick Start)

1. Install Unity 2022 LTS.
2. Clone this repository.
3. Open the project in Unity Hub.
4. Open Lumis from `Window > Lumis`.
5. Click `Settings` and paste a Groq API key.
6. In Lumis, run this prompt:

```text
Create a green cube called DemoCube at 0,0,0
```

7. Then run this prompt:

```text
Add a Rigidbody to DemoCube
```

### Expected Result

- A cube named `DemoCube` appears in the scene.
- The cube receives a `Rigidbody` component.
- Tool execution lines appear in the Lumis chat (for example `create_gameobject`, `add_component`).

### Troubleshooting

- **Send button disabled:** click inside the input box and type non-empty text.
- **API/auth error:** verify your key at `console.groq.com` and re-save in Lumis Settings.
- **Script attach does not happen immediately:** wait for Unity compilation, then click `Attach Pending Scripts`.
- **No visible scene change:** ensure the active scene is loaded and check the Hierarchy panel for created objects.

## Built-In Tools

- `create_gameobject`
- `add_component`
- `set_transform`
- `set_material_color`
- `delete_gameobject`
- `create_script`
- `modify_script`
- `find_objects_with_component`
- `rename_gameobject`

## Notes for Unity Projects

- Lumis code is under `Assets/Editor`, so it is Editor-only and excluded from game builds.
- Generated scripts are written to `Assets/Scripts`.
- A root-level `README.md` is completely safe in Unity projects and does not affect runtime/build behavior.

## Known Limitations

- Quality depends on model tool-call reliability.
- Very large prompts are better broken into smaller steps.
- Script operations may require recompilation before attach actions are available.

## Roadmap

- [ ] Better auto-summaries after multi-tool operations
- [ ] Prompt templates for common Unity tasks
- [ ] Optional operation preview before execution
- [ ] Structured operation logs export
- [ ] Scene diff view between tool calls

## Hackathon Pitch (Short)

Lumis brings action-first AI to Unity: you describe what to build, and the editor performs the scene operations directly through controlled tools.

## License

MIT (or update to your preferred license)

## Author

Ishvir Singh Chopra
