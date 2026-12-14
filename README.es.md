# Classic City

[English](README.md) · **Español**

Port a Unity (Android) del simulador de ciudades Micropolis (GPL‑3), la versión libre del SimCity original de
1989 de Will Wright. Dos skins: la original y la de la casa (juguete de arcilla).

- Diseño del port y estado: [docs/PORT_DESIGN.md](docs/PORT_DESIGN.md)
- Reglas de traducción C++ → C#: [docs/PORTING_CONVENTIONS.md](docs/PORTING_CONVENTIONS.md)

| Clásica | De la casa |
|---|---|
| ![Clásica](docs/images/classic-tokyo.png) | ![Juguete](docs/images/toy-tokyo.png) |
| ![Mapa de contaminación](docs/images/classic-overlay-pollution.png) | ![Gráficos](docs/images/toy-graphs.png) |
|  | ![En inglés](docs/images/toy-english.png) |

## Cómo se trabaja

- Abrir `unity/` con Unity 6000.5.6f1. Si es la primera vez: menú **Classic City → Configurar proyecto**.
- El juego está en español e inglés: arranca en el idioma del teléfono y se cambia desde **Menú → Idioma · Language**.
  Los textos se escriben en español en el código y las traducciones van en `Game/LocTables.cs`; la prueba
  `EverythingIsTranslated` recorre todas las pantallas en inglés y falla si queda algún texto sin traducir.
- Escena `Assets/Scenes/Game.unity`. Arranca con el aspecto de la casa ("Juguete"); se cambia desde **Menú → Cambiar aspecto** y la elección queda guardada.
- Golden tests del motor (sin Unity): `dotnet run --project tools/GoldenRunner` (regenerar los datos:
  `node tools/golden/gen.mjs`, ver `tools/golden/README.md`).
- Pruebas de juego y capturas: Test Runner → PlayMode (las capturas quedan en `docs/images`).
- Versión para Google Play (compila, firma, sube y actualiza la ficha con un comando): `tools\play\publish.ps1 -VersionName X.Y.Z`, ver [docs/PLAY_STORE.md](docs/PLAY_STORE.md). Política de privacidad: [PRIVACY.md](PRIVACY.md).
- APK de prueba: `Unity.exe -batchmode -quit -projectPath unity -buildTarget Android -executeMethod ClassicCity.EditorTools.BuildScript.BuildAndroidDev`
  → `Builds/Android/ClassicCity-dev.apk`. Ese APK de prueba trae ayudas para medir sin tocar el teléfono
  (no se guarda nada mientras tanto): `adb shell am start -n com.loscocos.classiccity/com.unity3d.player.UnityPlayerGameActivity -e city haight -e zoom 7 -e speed 3`
  y `adb logcat -s Unity` muestra los cuadros por segundo cada 10 s.
- El kit de la casa está copiado en `unity/Packages/com.loscocos.juguetes` (MIT) para que el código fuente
  publicado esté completo; se actualiza copiando una versión nueva del repo `juguetes`.
- Código de referencia (solo lectura, no se compila): `reference/MicropolisCore` (motor C++ actual, commit
  `24fa21f`) y `reference/micropolis` (C original e históricos, commit `c98f6b0`).

Micropolis es marca registrada de Micropolis Corporation (Micropolis GmbH) y se menciona por cortesía de su dueño.
Este proyecto no tiene relación con Electronic Arts ni usa la marca SimCity.
