# Classic City

Port a Unity (Android) del simulador de ciudades Micropolis (GPL‑3), la versión libre del SimCity original de
1989 de Will Wright. Dos skins: la original y la de la casa (juguete de arcilla).

- Diseño del port y estado: [docs/PORT_DESIGN.md](docs/PORT_DESIGN.md)
- Reglas de traducción C++ → C#: [docs/PORTING_CONVENTIONS.md](docs/PORTING_CONVENTIONS.md)

| Clásica | De la casa |
|---|---|
| ![Clásica](docs/images/classic-tokyo.png) | ![Juguete](docs/images/toy-tokyo.png) |

## Cómo se trabaja

- Abrir `unity/` con Unity 6000.5.6f1. Si es la primera vez: menú **Classic City → Configurar proyecto**.
- Escena `Assets/Scenes/Game.unity`. Arranca con el aspecto de la casa ("Juguete"); se cambia desde **Menú → Cambiar aspecto** y la elección queda guardada.
- Golden tests del motor (sin Unity): `dotnet run --project tools/GoldenRunner` (regenerar los datos:
  `node tools/golden/gen.mjs`, ver `tools/golden/README.md`).
- Pruebas de juego y capturas: Test Runner → PlayMode (las capturas quedan en `docs/images`).
- APK de prueba: `Unity.exe -batchmode -quit -projectPath unity -buildTarget Android -executeMethod ClassicCity.EditorTools.BuildScript.BuildAndroidDev`
  → `Builds/Android/ClassicCity-dev.apk`.
- El kit de la casa está copiado en `unity/Packages/com.loscocos.juguetes` (MIT) para que el código fuente
  publicado esté completo; se actualiza copiando una versión nueva del repo `juguetes`.
- Código de referencia (solo lectura, no se compila): `reference/MicropolisCore` (motor C++ actual, commit
  `24fa21f`) y `reference/micropolis` (C original e históricos, commit `c98f6b0`).

Micropolis es marca registrada de Micropolis Corporation (Micropolis GmbH) y se menciona por cortesía de su dueño.
Este proyecto no tiene relación con Electronic Arts ni usa la marca SimCity.
