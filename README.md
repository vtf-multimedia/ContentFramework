
## 1. Overview

**The Content Framework** is a robust, data-driven architecture designed for Unity projects that require rapid iteration. It decouples content (Text, Media, Audio) from the codebase, allowing developers and designers to update game assets instantly without recompiling or restarting the game.

### **Key Features**

* **🔥 Hot Reloading:** Modify `content.json` in your text editor and see changes appear instantly in the Unity Editor or Standalone builds.
* **🛡️ Memory Safety:** Automatic management of native resources. Textures and AudioClips are explicitly unloaded when replaced to prevent memory leaks.
* **⚡ Async-First:** Built on `UniTask` to ensure zero-stutter loading on the main thread.
* **🔌 Drag-and-Drop Binders:** Pre-built components for `Text`, `Image`, `Audio`, and `Video`—no coding required for standard UI implementation.
* **📦 Zero-Dependency Coupling:** UI elements do not know about the data source; they simply request data by ID.

---

## 2. Installation

### **Method A: Local Package (Recommended)**

1. Create a folder named `com.vtf.contentframework` in your project's `Packages` directory (or anywhere on disk).
2. Paste the `package.json` and the `Runtime/` source code into this folder.
3. Open Unity **Package Manager** > **(+)** > **Add package from disk...** and select the `package.json`.

### **Method B: Direct Source**

Simply copy the scripts into your `Assets/Scripts/ContentFramework` folder.

### **Dependencies**

This framework relies on the following packages. If installing via `package.json`, these are added automatically.

* **UniTask** (`com.cysharp.unitask`)
* **Newtonsoft Json** (`com.unity.nuget.newtonsoft-json`)
* **TextMeshPro** (Standard Unity Package)

---

## 3. Getting Started

### **Step 1: The Content File**

Create a file named `content.json` inside your **`Assets/StreamingAssets/`** folder.
*If the folder does not exist, create it.*

**Example `StreamingAssets/content.json`:**

```json
{
  "resources": {
    "menu.title": { 
      "type": "Text", 
      "value": "KINETIC PROTOCOL" 
    },
    "menu.bg": { 
      "type": "Image", 
      "value": "UI/Backgrounds/main_menu.png" 
    },
    "music.intro": { 
      "type": "Audio", 
      "value": "Audio/Music/intro_theme.mp3" 
    },
    "video.splash": {
      "type": "Video", 
      "value": "Video/splash_screen.mp4" 
    }
  }
}

```

> **Note:** File paths in `value` are relative to `StreamingAssets`.

### **Step 2: Scene Setup**

1. Create an Empty GameObject in your first scene.
2. Name it `[ContentManager]`.
3. Attach the `ContentManager` script.
4. *Optional:* This object marks itself `DontDestroyOnLoad`, so it will persist across scenes.

### **Step 3: Using Binders**

Binders connect your Unity UI components to the JSON data.

| Component | Binder Script | Target Unity Component |
| --- | --- | --- |
| **Text** | `TextBinder` | `TextMeshPro - Text (UI)` |
| **Image** | `ImageBinder` | `RawImage` |
| **Audio** | `AudioBinder` | `AudioSource` |
| **Video** | `VideoBinder` | `VideoPlayer` |

**How to use:**

1. Select a GameObject (e.g., your Title Text).
2. Add the relevant Binder component (e.g., `TextBinder`).
3. In the **Content Id** field, type the key from your JSON (e.g., `menu.title`).
4. Press **Play**.

---

## 4. Architecture & JSON Schema

### **Supported Types**

| Type | JSON Value Format | Description |
| --- | --- | --- |
| `"Text"` | String | The raw text to display. |
| `"Image"` | File Path | Loads as `Texture2D`. Memory is managed automatically. |
| `"Audio"` | File Path | Loads as `AudioClip`. Supports `.wav`, `.mp3`, `.ogg`. |
| `"Video"` | File Path | Streams via `VideoPlayer`. Supports `.mp4`, `.webm`. |

### **Hot Reload Workflow**

1. Enter **Play Mode** in the Unity Editor.
2. Open `StreamingAssets/content.json` in VS Code or Notepad.
3. Change a value (e.g., change `"Kinetic Protocol"` to `"Kinetic Protocol v2"`).
4. **Save the file (Ctrl+S).**
5. Watch the Unity Game View. The UI will update instantly without restarting the game.

---

## 5. Scripting API (Advanced)

If you need to access content from your own C# scripts (e.g., for game logic rather than UI), use the `ContentManager` singleton.

```csharp
using ContentFramework;

public class PlayerStats : MonoBehaviour
{
    void Start()
    {
        // Get Text
        string heroName = ContentManager.Instance.GetText("hero.name");

        // Get Path (for custom loading logic)
        string iconPath = ContentManager.Instance.GetPath("hero.icon", ContentType.Image);
    }

    void OnEnable()
    {
        // Subscribe to Hot Reload events
        ContentManager.Instance.OnContentRefreshed += HandleContentUpdate;
    }

    void HandleContentUpdate()
    {
        Debug.Log("Content was updated!");
    }
}

```
