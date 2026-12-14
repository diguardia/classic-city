# Classic City: diseño del port a Unity

> Estado: propuesta para revisar (2026-12-14). Nada de esto está construido todavía.

## 0. Qué es la referencia

En `reference/` hay dos clones, solo para leer (no se compilan ni se incluyen en el juego):

| Carpeta | Qué es | Para qué la usamos |
|---|---|---|
| `reference/MicropolisCore` | Repo actual de Don Hopkins (commit `24fa21f`, 2026-12-12). Motor C++ limpio en `packages/micropolis-engine/src`, compilado a WebAssembly (`apps/micropolis/src/lib/micropolisengine.wasm`) con una CLI de node. Contenido en `content/micropolis/` (ciudades, escenarios, sonidos, `images/tiles.png`). | **Fuente principal del port** y generador de resultados de referencia ("golden"). |
| `reference/micropolis` | Repo histórico: el C original de 1989/OLPC (`micropolis-activity/src/sim`), la primera versión C++ y un cliente WinForms en C# (`MicropolisCore/src/csMicropolis`, solo interfaz, sin motor). | Consulta cuando el C++ nuevo tenga dudas de comportamiento original. |

El motor de simulación son ~13.000 líneas de C++ (sin contar `emscripten.cpp` y los comentarios de `micropolis.h`):
`simulate.cpp` (ciclo de 16 fases), `zone.cpp` (crecimiento R/C/I), `traffic.cpp`, `power.cpp`, `scan.cpp`
(polución, crimen, valor del suelo), `evaluate.cpp`, `budget.cpp`, `disasters.cpp`, `sprite.cpp` (tren, helicóptero,
avión, barco, monstruo, tornado), `tool.cpp` + `connect.cpp` (construir y autoconectar rutas/cables), `generate.cpp`
(terreno), `fileio.cpp` (`.cty`), `random.cpp`. El mapa es 120×100 celdas de 16 bits (10 bits de tile + 6 de flags:
energía, conducción, quemable, demolible, zona, animado); 960 tiles de 16 px en `tiles.png` (256×960).

Es determinista: un LCG propio (`nextRandom = nextRandom * 1103515245 + 12345`). Eso es lo que hace viable el
plan de pruebas de abajo.

## 1. Licencia y nombre (condiciona todo lo demás)

- El código es **GPL‑3.0** con términos adicionales de EA: **prohibido usar "SimCity"**, prohibido decir que tiene
  relación con EA/Maxis, y hay que marcar que es una versión modificada. Hay que conservar el aviso de copyright.
- "**Micropolis**" es marca de Micropolis GmbH: uso solo no comercial, con atribución, y nunca más destacado que
  nuestro nombre. Propuesta: el juego se llama **Classic City** (o el nombre que elijas) y en créditos va
  "Basado en Micropolis (GPL‑3), originalmente SimCity de Will Wright / Maxis".
- **Consecuencia GPL**: el APK es una obra derivada, así que **todo el código que va dentro tiene que publicarse
  bajo GPL‑3** (o compatible), incluido lo que usemos del kit `juguetes`. Opciones para el kit:
  1. Publicar `juguetes` con una licencia compatible (MIT/Apache‑2.0 o GPL). Lo más simple.
  2. Copiar al proyecto solo las piezas que usemos y publicarlas acá bajo GPL.
- Google Play acepta apps GPL; hay que poner el enlace al repo público con el código en la ficha y en créditos.
- Assets: usamos **solo** `content/micropolis/images/tiles.png` y los sonidos de `content/micropolis/sounds`, que
  vienen de la liberación GPL. **No** usamos `content/micropolis/tilesets/*` (`classic95`, `wildwest`,
  `mooncolony`, ...): son de SimCity Classic para Windows y su licencia no está clara.
- Las ciudades y los 8 escenarios (`.cty`) son parte de la liberación y se pueden incluir.

## 2. Estrategia de port: C# puro, validado contra el WASM

### Opciones consideradas

| Opción | Pros | Contras |
|---|---|---|
| **A. Traducir el C++ a C# (recomendada)** | Corre igual en Editor, Mono e IL2CPP; se debuggea en Unity; tests EditMode rápidos; sin NDK. | ~13k líneas a traducir con cuidado (desbordes de `short`, aritmética de 16 bits). |
| B. Compilar el C++ como plugin nativo (`.so` arm64 + `.dll`) y P/Invoke | Comportamiento idéntico de entrada. | Toolchain NDK + MSVC, dos binarios, crashes nativos sin stack de Unity, cada cambio de reglas es C++. La skin "de la casa" va a querer tocar reglas. |
| C. Partir de micropolisJS (port JS de Graeme McCutcheon) | Ya es orientado a objetos. | Es GPL igual, se aparta del original en detalles, y no ahorra mucho frente a A. |

### Cómo garantizamos que la traducción es fiel

1. **Golden tests desde el WASM**: un script de node (`tools/golden/`) carga el `micropolisengine.wasm` de la
   referencia, abre cada ciudad de `content/micropolis/cities` con semilla fija, simula N ticks y vuelca: hash del
   mapa, fondos, población R/C/I, demanda, evaluación, posición de sprites. Se guarda en `Tests/Golden/*.json`.
2. **El port C# corre lo mismo** en un test EditMode y compara tick a tick. Si diverge, el test dice en qué tick y
   qué celda: eso apunta directo a la función mal traducida.
3. Orden de traducción guiado por los tests: RNG → mapa y tiles → `fileio` (cargar `.cty`) → `power` → `scan` →
   `zone` → `traffic` → `simulate` → `budget`/`evaluate` → `tool`/`connect` → `sprite`/`disasters` → `generate`.

Reglas de traducción: `short` → `short` (no `int`) donde el original desborda; todo con `unchecked`; nombres
iguales al C++ (`doZone`, `mapScan`, ...) para poder ir y volver entre los dos; un archivo C# por archivo C++.

## 3. Arquitectura en Unity

Unity 6000.5.6f1 + URP, igual que Los Cocos Tycoon y Reparto Express.

```
Assets/
  Scripts/
    Sim/            ClassicCity.Sim.asmdef    — C# puro, sin UnityEngine (noEngineReferences)
      Micropolis.cs (estado), Simulate.cs, Zone.cs, Traffic.cs, Power.cs, Scan.cs, ...
      ISimListener.cs  — reemplaza a callback.h (sonidos, mensajes, fondos, fecha, desastres)
      Tools/           — ToolResult Apply(tool, x, y) usado por la UI
    Game/           ClassicCity.Game.asmdef   — puente con Unity
      SimRunner.cs     — corre simTick() a la velocidad elegida, en el hilo principal (es barato: 12k celdas)
      SaveSystem.cs    — .cty original + autosave
      Input/           — cámara, toques, arrastre de herramientas (rutas, cables, zonas)
    Skins/
      ISkin.cs         — contrato que implementa cada skin
      Classic/         ClassicCity.Skin.Classic.asmdef
      Casa/            ClassicCity.Skin.Casa.asmdef (depende de com.loscocos.juguetes)
  Tests/
    EditMode/  Golden/  — comparación contra el WASM
```

### El contrato de skin

La simulación no sabe nada de cómo se ve. Cada skin implementa:

- `IMapView`: recibe "estas celdas cambiaron" (el motor ya marca tiles sucios) y dibuja. Recibe sprites
  (tren, helicóptero, tornado, ...) con posición y frame.
- `IHud`: fondos, fecha, demanda R/C/I, mensajes, paneles (presupuesto, evaluación, gráficos, mapas de
  superposición), barra de herramientas.
- `ISoundBank`: nombres de sonido del motor (`"HonkHonkHigh"`, `"Siren"`, ...) → audio.
- `ITextBank`: textos del motor (`content/micropolis/data/*.xml`, `stri.*.txt`) → idioma/voz de la skin.

Cambiar de skin = destruir la vista y crear la otra sobre el **mismo** estado de simulación: se puede hacer en
caliente desde opciones.

## 4. Fases

### Fase 1 — Referencia (hecha)
Clones en `reference/`. Sugerencia: dejar `reference/` fuera de git (`.gitignore`) y documentar el commit usado.

### Fase 2 — Port jugable con skin original (en PC)
1. Proyecto Unity + asmdefs + script de golden tests en node. Hito: test del RNG y carga de `.cty` en verde.
2. Traducción del motor por módulos, cada uno con su golden. Hito: 32 ciudades × 2.000 ticks idénticas al WASM.
3. Skin **Clásica**: vista 2D cenital con `tiles.png` como atlas, mapa por chunks de 16×16 celdas (un mesh por
   chunk, se rehace solo el chunk sucio); sprites desde las hojas originales; UI con el estilo de la versión de
   1989 (paneles grises, iconos de herramientas originales de `micropolis-activity/images`); sonidos originales.
4. Herramientas completas, presupuesto, evaluación, gráficos, mapas de superposición, desastres, escenarios,
   guardar/cargar. Hito: se juega un escenario entero (por ejemplo Dullsville) de punta a punta.

### Fase 3 — Android
- Horizontal, 4:3 a 21:9, zona segura.
- Controles táctiles: un dedo arrastra cámara; herramienta seleccionada → arrastrar dibuja rutas/cables/zonas con
  fantasma verde/rojo y costo, se confirma al soltar (como en Los Cocos). Pellizco para zoom. Toque largo =
  consultar celda.
- Guardado al pausar/salir. Sin conexión.
- Builds: Mono para pruebas rápidas en el teléfono, IL2CPP ARM64 para release; mismo `BuildScript` y
  `tools/publish.ps1` que Los Cocos (paquete nuevo, por ejemplo `com.loscocos.classiccity`).
- Hito: APK instalado en tu teléfono, un escenario jugado entero.

### Fase 4 — Skin "de la casa" (juguete de arcilla)
Aplica `juguetes/Documentation~/BRAND.md`:
- **Vista 3D isométrica** ortográfica (yaw 45°, pitch 30°), luz de tarde, postproceso de `ToyLook`/`ToyRendering`.
- **Tile → pieza**: tabla que mapea rangos de tile del motor a piezas procedurales del kit. Ejemplos: residencial
  baja densidad → casitas de `TownBuilder` (que se están mudando al kit); comercio → locales con toldos;
  industria → galpones con chimenea y humo; rutas/rieles/cables con autoconexión según los bits de vecinos;
  agua, bosque y sierras doradas de `ToyNature`. Instanciado por chunk con `Graphics.RenderMeshInstanced`
  (12.000 celdas no pueden ser 12.000 GameObjects).
- **Vivo**: los autos del modelo de tráfico se ven circulando (densidad de tráfico del motor → cantidad de
  autitos), gente en las veredas según población, humo según polución. Lo ambiental nunca toca la simulación.
- **Nada de golpe**: cuando el motor cambia un tile (una zona crece), la pieza nueva hace "pop".
- **Nuestro**: textos en rioplatense con voseo; el terreno generado con sierras de fondo; escenarios propios
  ambientados en lugares reales de Córdoba además de los 8 originales.
- UI con `UIFactory`/`UIStyle`/`ModalFrame`; íconos por código; sonido sintetizado.
- Lo que **no** cambia: las reglas del motor. La skin es solo presentación (si después querés un modo "idle" o
  reglas más amables, va como opción aparte, no dentro de la skin).

## 5. Riesgos

| Riesgo | Mitigación |
|---|---|
| Diferencias sutiles C++ → C# (desbordes, división entera con negativos, orden de evaluación) | Golden tests tick a tick desde el día 1. |
| El kit `juguetes` no tiene casas/comercios/industrias todavía | Se diseñan como piezas del kit (no del juego) para que sirvan también a Los Cocos. |
| Rendimiento 3D en teléfonos medios con 12k celdas | Instanciado por chunk, LOD (lejos = bloque simple), sombras solo en edificios grandes. |
| Licencia del kit dentro de un APK GPL | Decidirlo antes de la fase 4 (ver §1). |
| Interfaz del original pensada para mouse | La skin clásica mantiene el look pero con los controles táctiles de la fase 3. |

## 6. Decisiones (2026-12-14)

1. Nombre: **Classic City**. Créditos: "Basado en Micropolis (GPL‑3), originalmente SimCity de Will Wright / Maxis".
2. Kit `juguetes`: se publicará con una licencia compatible con GPL (MIT) antes de la fase 4. Hasta entonces no se
   toca el repo del kit.
3. Destino: Google Play, con el código publicado en un repo público (cuando se publique; nada se sube sin OK).

## 7. Estado (2026-12-14)

| Fase | Estado |
|---|---|
| 1 Referencia | Hecha. |
| 2 Port + skin clásica | Motor portado completo a C# (`unity/Assets/Scripts/Sim`, ~12k líneas), idéntico al WASM: 38 casos golden en verde (32 ciudades × 600 ticks, dos mapas generados, una ciudad construida con todas las herramientas × 800 ticks, Tokio y Kobe × 4.000 ticks). Skin clásica jugable: herramientas, presupuesto, evaluación, consulta, escenarios, ciudades de ejemplo, desastres, guardado automático, gráficos históricos (10 y 120 años) y mapas de información (densidad, tránsito, contaminación, delito, valor del suelo, crecimiento, bomberos, policía, luz). Prueba de punta a punta: Dullsville se juega entero (1900–1930) hasta el veredicto del motor. |
| 3 Android | APK de prueba IL2CPP ARM64 (`Builds/Android/ClassicCity-dev.apk`, ~22 MB) generado por `BuildScript.BuildAndroidDev`, probado en un teléfono (pantalla completa, guardado). Falta la firma de release y `tools/publish.ps1`. |
| Idiomas | Español e inglés (`Game/Loc.cs`, tablas en `Game/LocTables.cs`). El texto en español escrito en el código es la clave; los widgets de las skins traducen lo que muestran y los textos con números pasan por `Loc.F`. Arranca en el idioma del teléfono; Menú → Idioma · Language lo cambia y rearma la skin. La prueba `EverythingIsTranslated` abre todas las pantallas de las dos skins en inglés y falla si algún texto no tiene traducción. |
| 4 Skin de la casa | Jugable y por defecto ("Juguete"; la clásica se elige en Menú → Cambiar aspecto). Kit con licencia MIT e incluido como paquete embebido en `unity/Packages/com.loscocos.juguetes` (copia de juguetes 0.3.2). Mapa por bloques de 20×20 combinados por material (no `RenderMeshInstanced`: menos draw calls), modelos propios por código, fuego/humo animados, un rayo grande sobre el techo de cada zona sin luz, costas redondeadas con playa de arena (solo sobre pasto, árboles y agua; calles y edificios siguen en su casilla), vehículos y desastres de juguete, íconos fotografiados de los modelos, sonidos sintetizados. Autitos que circulan por la derecha y vecinos en las veredas (guardan distancia, ceden el paso en los cruces y aparecen y se van creciendo y achicándose, sin superponerse), cuántos según los mapas de tránsito y densidad del motor, alrededor de lo que mira la cámara; nubecita de arcilla cuando cambia un edificio. Falta: escenarios cordobeses. |

Notas de diseño que cambiaron respecto de §4:
- Los árboles y autos del mapa son versiones low-poly con las siluetas y colores del kit: los del kit, multiplicados por miles, llevaban una ciudad densa a 6 M de vértices. Hoy Haight (la más densa) son ~1,7 M en total, de los que se ve una parte.
- Al cargar una partida el motor original hace un barrido inicial que puede hacer crecer o achicar zonas; es comportamiento original, no un error del guardado.

