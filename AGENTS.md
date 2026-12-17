# AGENTS.md

Project rules for AI coding agents working in `zombie-diner` (Unity 6).

## 1. Never Build UI or Scene Objects in C# at Runtime
- **Do not** generate `Canvas`, `Panel`, `Image`, `Button`, `TextMeshProUGUI`, `TextMeshPro`, or `GameObject.CreatePrimitive()` hierarchies in `Awake()`/`Start()` or helper `Build()` methods.
- Build real **Prefabs** (`.prefab`) and **Scene GameObjects** in the Unity Hierarchy (using the Unity Editor via `unity` CLI when an Editor is running) so layout, styling, transforms, and components can be inspected and edited visually.
- Scripts should only hold `[SerializeField]` references to existing scene objects or prefabs and drive their behavior.
- When creating materials for prefabs or scene objects, save them as real `.mat` assets in the project—never leave unsaved in-memory `new Material(...)` instances serialized on prefabs or scenes.

## 2. Fail Fast—Never Silently Swallow Missing Infrastructure
- **Do not** wrap required `[SerializeField]` references, core singletons (`GameManager.Instance`, `OrderManager.Instance`, `EventSystem.current`), or required UI elements in silent `if (x != null)` checks or `?.` operators that hide broken scene wiring.
- If core infrastructure is missing, let it throw immediately (or throw explicitly) so the broken setup is caught right away instead of silently doing nothing.
- Only null-check genuinely optional fields (e.g., an optional `AudioClip` or optional particle prefab).

## 3. No Self-Healing Runtime Fallbacks
- **Do not** add `if (field == null) field = FindAnyObjectByType<T>()`, `GetComponentInChildren<T>()`, or `gameObject.AddComponent<T>()` fallbacks for dependencies that belong wired in the Inspector or Prefab.
- **Do not** auto-spawn missing managers or UI canvases in `Start()` (e.g., `if (FindAnyObjectByType<X>() == null) new GameObject(...).AddComponent<X>()`). Put them in the scene and wire them properly.

## 4. Keep Separation of Concerns Clean (No Test-Scene Hacks in Production Code)
- Keep gameplay scripts focused on gameplay logic, state properties, and C# events—**do not** mix `Animator`, `Renderer`/`MaterialPropertyBlock`, VFX, UI, or `AudioClip` playback into core gameplay components.
- Put visuals, audio, and UI in separate sibling components that reference the gameplay component via `[SerializeField]`, subscribe to its events, and read its state (follow the `Pan` / `PanAudio` / `PanProgressBar` and `ZombieAI` / `ZombieVisuals` pattern).
- Keep components focused on one responsibility without baking standalone/test-scene bypasses into gameplay scripts (e.g., no "free if `GameManager.Instance == null`" shop fallbacks, no "auto-start unless `UseGameManagerControl()` is called" toggles).
- Remove temporary debug GameObjects (`DebugTools`, `// TEMP` test scripts) from playable scenes like `HalfwayDemo.unity`.

## 5. General Conventions
- **Microcopy:** Keep UI labels and text crisp and user-first. Do not add filler taglines or unnecessary explanations.
- **Comments:** Leave unrelated existing comments untouched. Do not leave stale `// TODO` or `// TEMP` comments after replacing the underlying system.
- **Unity CLI:** When a Unity Editor is open, use `unity` CLI (`unity recompile`, `unity command`) to verify zero compile/console errors after edits.
