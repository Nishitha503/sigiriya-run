# Sigiriya Run

An Ancient Sri Lankan Ruins (**Sigiriya / Polonnaruwa**) Temple Run–style 3D endless runner built in **Unity 6 URP**.

<p align="center">
  <img src="Assets/Textures/AppIcon_SigiriyaRun.png" width="220" alt="Sigiriya Run App Icon" />
</p>

## Key Features

- **3-Lane Endless Runner Core:** Smooth lane switching, jump with coyote time & jump buffer, fast-fall into slide, procedural object-pooled track segments (`TrackManager`), solvable obstacle patterns, and spinning golden **Kahavanu** coins with sparkle bursts.
- **Sri Lankan *Bera* Chase Music & SFX (`AudioManager`):** Built-in synthesized 136 BPM *Yak Bera / Geta Bera* drum loop (*Dom* bass, *Jith* rim slaps, *Thalampata* brass accents, *vattam* rolls), speed-linked tempo ramp, Yakka roar, coin chimes, jump/slide whoosh, and crash impact. Supports custom `.mp3`/`.wav` override clips.
- **Pursuing *Raksha Yakku* Chasers (`YakkaChaser`):** Three horned crimson-and-gold Sri Lankan demon chasers with glowing fiery eyes, ivory fangs, and dark shadow smoke pursuing the player Temple Run–style and lunging on crash.
- **Realistic URP Film Pipeline:**
  - Seamless 1024px procedural PBR **Albedo + Sobel Normal + Ambient Occlusion (`_AO`)** textures (`RealisticPBRTextureGenerator`).
  - Sculpted 3D meshes (`ProceduralSculptedMeshBuilder`): craggy **Sigiriya Lion Rock**, **Pidurangala**, mountain ridges, mossy boulders, feathered arched palm fronds, 12-fluted stone pillars, and beveled carved stone blocks.
  - Reflective **Royal Water Garden** moats, carved ***Sandakada Pahana*** moonstone inlays, overhead arching banyan canopy, flickering torch point lights, golden sunbeams, drifting moat mist, and circling birds.
  - Hollywood adventure film URP post-processing (`ACES` tonemapping, Bloom, Lift/Gamma/Gain, Bokeh Depth of Field, Motion Blur, Film Grain, Chromatic Aberration, Vignette).
- **Character & Asset Swapper (`Sigiriya Run → Realistic Character & Asset Swapper`):**
  - Auto-detects Mixamo FBX characters (`Erika Archer.fbx`), extracts & converts materials cleanly for Unity 6 URP (skin, clothes, alpha-clip eyelashes, glossy cornea `EyeSpec`), and provides built-in biomechanical Humanoid bone animation (`HumanoidRunnerBridge`) when animation clips are absent.
- **Difficulty Levels, Live Audio Sliders & Controls:**
  - **Easy / Normal / Hard** difficulty selector (persisted via `PlayerPrefs`) with speed, obstacle density, and score multipliers.
  - Live **Bera BGM** & **SFX** volume sliders in both **Settings** and **Pause** menus, plus quick HUD mute button.
  - Keyboard (`A/D`, Arrows, `W/Space`, `S`, `P/Esc`), Mouse/Touch swipe (with sensitivity slider), and translucent **On-Screen Control Pad** (`<`, `>`, `JUMP`, `SLIDE`).
- **Universal Android APK Builder (`Sigiriya Run → Android`):**
  - 1-click setup for **Universal ARMv7 + ARM64** APK, Target SDK 34 (Android 14), Min SDK 26 (Android 8.0), `OpenGLES3 + Vulkan`, 60 FPS mobile defaults, and automatic 6-slot Android app icon assignment.

## Controls

| Action | Keyboard (PC) | Touch / Mouse |
| --- | --- | --- |
| Start Run | `Space`, `W`, `Up Arrow`, or `PLAY` | Tap `PLAY` |
| Move Left / Right | `A / D` or `Left / Right Arrow` | Swipe Left/Right or `<` / `>` buttons |
| Jump | `W`, `Up Arrow`, or `Space` | Swipe Up or `JUMP` button |
| Slide / Fast-Fall | `S` or `Down Arrow` | Swipe Down or `SLIDE` button |
| Pause / Resume | `P` or `Escape` | Tap `\|\|` button |

## Unity Editor Quick Menu (`Sigiriya Run/`)

- **`Rebuild Full Realistic Game (World + Character)`** — Regenerates 1024px PBR + AO textures, sculpted meshes, URP scene, UI, Bera audio, Yakku chasers, and auto-applies `Assets/Characters/Erika Archer.fbx`.
- **`Build Complete Prototype Scene`** — Fast rebuild reusing existing textures and meshes.
- **`Realistic Character & Asset Swapper`** — Drop in Mixamo characters/animations or Fab/Asset Store ruins & palms.
- **`Android → Apply Game App Icon`** — Applies `Assets/Textures/AppIcon_SigiriyaRun.png` across all Android icon slots.
- **`Android → 2. Build Android APK (SigiriyaRun.apk)`** — Builds `Builds/SigiriyaRun.apk` (Universal ARMv7 + ARM64).

## Requirements

- **Unity 6 (6000.7.1f1 LTS)** with **Universal Render Pipeline (URP 17.7)**
- For Android builds: **Android Build Support** module (`OpenJDK`, `Android SDK & NDK Tools`) via Unity Hub
