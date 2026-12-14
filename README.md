# Classic City

**English** · [Español](README.es.md)

A Unity (Android) port of Micropolis (GPL-3), the free version of Will Wright's original 1989 city simulator.
Two looks: the original one and a clay-toy one.

The game speaks English and Spanish. It starts in the phone's language; change it from **Menu → Idioma · Language**.

- Port design and status (in Spanish): [docs/PORT_DESIGN.md](docs/PORT_DESIGN.md)
- C++ → C# translation rules (in Spanish): [docs/PORTING_CONVENTIONS.md](docs/PORTING_CONVENTIONS.md)

| Classic | Toy |
|---|---|
| ![Classic](docs/images/classic-tokyo.png) | ![Toy](docs/images/toy-tokyo.png) |
| ![Pollution map](docs/images/classic-overlay-pollution.png) | ![In English](docs/images/toy-english.png) |

## Working on it

- Open `unity/` with Unity 6000.5.6f1. The first time, run **Classic City → Configurar proyecto** from the menu.
- Scene `Assets/Scenes/Game.unity`. It starts with the toy look; switch it from **Menu → Change look** (the choice is kept).
- Languages: texts are written in Spanish in the code (it is the lookup key) and translations live in
  `unity/Assets/Scripts/Game/LocTables.cs`. To add a language, add it to `Language` and add a table with the
  same keys. The PlayMode test `EverythingIsTranslated` walks every screen in English and fails on any untranslated text.
- Engine golden tests (no Unity needed): `dotnet run --project tools/GoldenRunner` (to regenerate the data:
  `node tools/golden/gen.mjs`, see `tools/golden/README.md`).
- Gameplay tests and screenshots: Test Runner → PlayMode (screenshots are written to `docs/images`).
- Google Play release (build, sign, upload, store listing in one command): `tools\play\publish.ps1 -VersionName X.Y.Z`, see [docs/PLAY_STORE.md](docs/PLAY_STORE.md) (in Spanish). Privacy policy: [PRIVACY.md](PRIVACY.md).
- Test APK: `Unity.exe -batchmode -quit -projectPath unity -buildTarget Android -executeMethod ClassicCity.EditorTools.BuildScript.BuildAndroidDev`
  → `Builds/Android/ClassicCity-dev.apk`. That build has helpers for measuring without touching the phone
  (nothing is saved meanwhile): `adb shell am start -n com.loscocos.classiccity/com.unity3d.player.UnityPlayerGameActivity -e city haight -e zoom 7 -e speed 3`,
  and `adb logcat -s Unity` prints frames per second every 10 s.
- The toy UI kit is vendored in `unity/Packages/com.loscocos.juguetes` (MIT) so the published source is complete.
- Reference code (read-only, not compiled): `reference/MicropolisCore` (current C++ engine, commit `24fa21f`)
  and `reference/micropolis` (original C and history, commit `c98f6b0`).

## License

GPL-3 (see `LICENSE`, including the additional terms from the Micropolis release). Micropolis is a registered
trademark of Micropolis Corporation (Micropolis GmbH) and is mentioned courtesy of its owner. This project is not
affiliated with Electronic Arts and does not use the SimCity trademark.
