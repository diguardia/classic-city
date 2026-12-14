# Juguetes: el kit de la casa

Lo que comparten todos los juegos de la casa (Los Cocos Tycoon, Pickup and Delivery y los que vengan) para
que **se vean, se sientan y se jueguen como de la misma familia**. Si hay un árbol, es *este* árbol, en todos.

Es un paquete de Unity (UPM), `com.loscocos.juguetes`, con arte **hecho por código**: nada de modelos,
texturas ni sonidos importados. Por eso es liviano, idéntico en todos lados y fácil de mejorar en un solo lugar.

## Qué hay adentro

| Capa | Dónde | Qué |
|---|---|---|
| Identidad | [`Documentation~/BRAND.md`](Documentation~/BRAND.md) | Guía de marca y de UX: la idea, los pilares de juego, la estética "juguete de arcilla", paleta, interfaz, movimiento, sonido, voz de los textos y el checklist para un juego nuevo. |
| Tokens | `Runtime/Paleta/ToyPalette.cs` | Todos los colores del mundo **con nombre** (un material compartido por color). |
| | `Runtime/Piezas/ToyScale.cs` | Escalas de la casa (un auto mide lo mismo en la calle, en un estacionamiento o en otro juego). |
| | `Runtime/UI/UIStyle.cs` | Colores, fuente (Fredoka), tamaños mínimos de texto, radios, sombras y sprites de la interfaz. |
| Piezas | `Runtime/Piezas/ToyParts.cs` | El "Lego": cajas redondeadas, cilindros, esferas y cápsulas con la paleta. |
| | `Runtime/Mallas/` | Mallas procedurales compartidas (`MeshLibrary` las cachea por medida). |
| | `Runtime/Piezas/ToyHash.cs` | Azar con semilla: la misma semilla da siempre el mismo objeto. |
| | `Runtime/Naturaleza/ToyNature.cs` | Árboles (6 de paisaje, ciprés del monte, 2 de plantar) y arbustos. |
| | `Runtime/Vehiculos/VehicleModel.cs` | Autos, camioneta, Fitito, colectivo y colectivo escolar, con ruedas que giran. |
| | `Runtime/UI/` | `UIFactory` (botones de juguete, etiquetas, paneles), `ModalFrame` (modal con fondo y "tocar afuera cierra"), `PressScale` (el botón se hunde), `PanelAnim`. |
| Vitrina | Menú **Juguetes → Vitrina** | Arma una escena con todas las piezas y la fotografía en `Documentation~/vitrina.png`. |

## Cómo se usa en un juego

En `Packages/manifest.json` del juego:

```json
"com.loscocos.juguetes": "file:C:/Users/cguar/repos/juguetes"
```

Ruta **absoluta** a propósito: así la resuelven igual el checkout principal, el worktree de release
(`loscocostycoon-release`) y los worktrees de las sesiones (`.claude/worktrees/...`), que con una ruta relativa
no llegarían. Para una build en otra máquina o en la nube, usar el repo con una versión fija:
`"https://github.com/diguardia/juguetes.git#v0.1.0"` (privado: git tiene que tener acceso).

Después, en el asmdef del juego se referencia `LosCocos.Juguetes` y en
el código `using LosCocos.Juguetes;`:

```csharp
var parts = new ToyParts(ToyPalette.GetRuntimeMaterial, new MeshLibrary());
var holder = new GameObject("Arbol").transform;
ToyNature.Tree(parts, holder, variant: 0, seedX: 3, seedZ: 7);
VehicleModel.BuildTrafficCar(autoTransform, 2, ToyPalette.GetRuntimeMaterial, parts.Meshes);
```

Requisitos: Unity 6000.5, **URP** (los materiales usan *Simple Lit*; en Built-in caen a *Standard* y no se
ven igual) y uGUI. Los botones avisan cada toque por `UIFactory.ButtonClicked`: el juego engancha ahí su sonido.

## Reglas

1. **Si dos juegos lo usan, va al kit.** Si es una regla de un juego (economía, pedidos, etapas), se queda en el juego.
2. **El kit no conoce a ningún juego.** Nada de `using LosCocos.Core` ni nombres de atracciones acá adentro.
   Si una pieza necesita algo del juego, se lo pasa el juego (un parámetro, un `Func`, un evento).
3. **Nada suelto: todo con nombre.** Un color nuevo entra a `ToyPalette`; una medida que se repite, a `ToyScale`
   o `UIStyle`. Un juego nunca escribe un hex ni una escala a mano para algo que ya existe.
4. **Cambiar una pieza cambia todos los juegos.** Antes de tocar una medida, mirar la vitrina y las capturas de
   cada juego. Si un juego necesita algo distinto, es una variante nueva, no un cambio de la existente.
5. **Versiones**: `package.json` sigue *semver*. Lo que rompe la API sube el número mayor; lo que agrega,
   el del medio; un ajuste visual, el último. Anotar todo en `CHANGELOG.md`.

## Qué falta mudar (en orden)

1. Gente (los muñequitos "peg"), perros y zorrito.
2. Casas, faroles, bancos y el resto del mobiliario del pueblo (hoy en `TownBuilder` de Los Cocos).
3. Sonido sintetizado (`GameAudio`/sintetizador) y el "jugo": números flotantes, confeti, pop con rebote.
4. Cámara isométrica con pan e inercia, luz de tarde y postproceso (perfil compartido).
5. Íconos dibujados por código.
6. Pasar Pickup and Delivery a URP y vestirlo con estas piezas.
