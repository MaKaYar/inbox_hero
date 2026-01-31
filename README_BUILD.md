# Inbox Hero — Windows build

Step-by-step instructions to produce and run a Windows (Win64) build.

## Prerequisites

- **Unity 2022 LTS** or newer (project uses Unity 2022.3).
- Project opened in Unity Editor at least once so libraries are imported.

## Build steps

1. **Open the project** in Unity (open the folder that contains `Assets`, `ProjectSettings`, etc.).

2. **Optional — avoid magenta UI in build:**  
   Ensure **UI/Default** is in **Always Include Shaders** so runtime-created UI is not pink/magenta:
   - **Edit → Project Settings → Graphics**
   - Under **Always Include Shaders**, add **UI/Default** if missing,  
   - or run **Inbox Hero → Ensure UI Shader in Build** once.

3. **Create the build:**
   - **InboxHero → Build Win64 (Prototype)**  
   - Or: **File → Build Settings** → Platform **PC, Mac & Linux** → **Build** (and choose a folder), after adding **Run** scene to **Scenes In Build**.

   The menu build writes to: **`Builds/Win64/InboxHero.exe`** (and a `InboxHero_Data` folder beside it).

4. **Run the game:**  
   Double-click **`Builds/Win64/InboxHero.exe`**.  
   Content (tasks, cards, perks, bosses, `run_config.json`) loads from the **StreamingAssets** folder next to the exe (Unity copies `Assets/StreamingAssets` into the build automatically).

## StreamingAssets

Files under **`Assets/StreamingAssets/`** are included in the build and appear next to the executable at runtime. The game loads:

- `tasks.json`, `cards.json`, `perks.json`, `bosses.json`, `run_config.json`

from `Application.streamingAssetsPath`. No extra step is needed for them to be in the build.

## PlayerSettings (optional)

- **Edit → Project Settings → Player**: set **Company Name**, **Product Name**, **Default Icon** if desired.
- **Resolution / fullscreen**: default window size can be changed under **Resolution and Presentation**.

## Troubleshooting

- **Magenta/pink UI in build:** Add **UI/Default** to **Always Include Shaders** (see step 2) and rebuild.
- **Content not loading:** Ensure you run the exe from the folder that contains both `InboxHero.exe` and `InboxHero_Data` (do not move the exe alone).
- **Build fails:** Fix any Console errors in the Editor, then try **Assets → Reimport All** and build again.
