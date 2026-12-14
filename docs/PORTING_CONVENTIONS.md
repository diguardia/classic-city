# Convenciones para traducir el motor C++ a C#

Fuente: `reference/MicropolisCore/packages/micropolis-engine/src` (commit `24fa21f`).
Destino: `unity/Assets/Scripts/Sim/` (C# puro, sin `UnityEngine`; lo compila tanto Unity como
`sim/ClassicCity.Sim.csproj` para correr los golden tests con `dotnet`).

La meta es **reproducir bit a bit** el resultado del WASM original (ver `tools/golden/README.md`). Ante la duda,
fidelidad literal antes que elegancia.

## Estructura

- `namespace ClassicCity.Sim`.
- `public partial class Micropolis`: un archivo C# por archivo C++, mismo nombre en PascalCase
  (`simulate.cpp` → `Simulate.cs`, `micropolis.h` → `Micropolis.Fields.cs`).
- Clases auxiliares en su propio archivo: `Position`, `MapByte1/2/4`, `MapShort8` (de `map_type.h`),
  `ToolEffects`, `BuildingProperties`, `SimSprite`, etc.
- **Nombres idénticos al C++** para campos, métodos, constantes y valores de enum (`doZone`, `mapScan`,
  `totalFunds`, `RESBASE`, `TOOL_ROAD`). Así se puede saltar del C# al C++ con un grep, y los archivos traducidos en
  paralelo se enganchan sin coordinarse. Constantes globales del header → `public const` dentro de `Micropolis`
  (o de la clase donde estaban). Los enums de C++ se traducen como `enum` de C# con los mismos nombres de valores,
  y se usan sin calificar donde el C++ los usaba sin calificar agregando `using static` en cada archivo si hace falta
  (ej. `using static ClassicCity.Sim.EditingTool;`), o como constantes `int` si el código hace aritmética con ellos.
- Lenguaje: **C# 9** como máximo (Unity 6). Sin `record struct`, sin `file`-scoped types, sin `required`, sin
  colecciones `[..]`. API de .NET Standard 2.1.
- Nada de `UnityEngine`, `System.IO` solo en `FileIo.cs` (y por streams/bytes, sin rutas fijas).

## Tipos (el WASM es de 32 bits)

| C++ | C# |
|---|---|
| `short` | `short` (¡no `int`! hay código que depende del desborde a 16 bits) |
| `unsigned short` | `ushort` |
| `int` | `int` |
| `long`, `Quad` | `int` (en wasm32 `long` es de 32 bits) |
| `unsigned long`, `UQuad` | `uint` |
| `Byte`, `unsigned char` | `byte` |
| `char` usado como número | `sbyte` |
| `float`/`double` | igual |
| `bool` | `bool` |
| `MapValue` (`unsigned short`) | `ushort` |
| `MapTile` (`unsigned short`) | `ushort` |
| `std::string` | `string` |
| `std::vector<T>` | `List<T>` |
| `std::map<Position, MapValue>` | `Dictionary<Position, ushort>` pero **ojo con el orden**: si el C++ itera el `std::map`, el orden es por `Position::operator<`; usar `SortedDictionary` con el mismo comparador. |

Reglas aritméticas:
- Todo el proyecto compila con `<CheckForOverflowUnderflow>false</CheckForOverflowUnderflow>`; además envolver en
  `unchecked` donde haya casts que estrechan.
- C# promueve `short + short` a `int`: al asignar a un `short` hay que castear explícitamente (`x = (short)(x + 1)`),
  y eso reproduce el desborde de C++. **No** cambiar el tipo del campo para evitar el cast.
- División y `%` de enteros con negativos: C++ y C# truncan hacia cero igual. Corrimientos `>>` sobre negativos:
  ambos aritméticos. Corrimientos sobre `uint`: lógicos.
- Comparaciones entre `unsigned` y `signed` en C++ convierten a unsigned: reproducir con casts explícitos.
- `abs()` de C → `Math.Abs` (cuidado: `Math.Abs(short.MinValue)` tira excepción; si puede pasar, usar una función
  `absInt`).
- Punteros a arreglos → índice entero + arreglo. Aritmética de punteros sobre el mapa → índices.
- Macros → métodos `static` con `[MethodImpl(MethodImplOptions.AggressiveInlining)]` o constantes.
- `assert` → `Debug.Assert` de `System.Diagnostics`. `NOT_REACHED()` → `throw new InvalidOperationException`.

## El mapa

`map[x][y]` en C++ es `unsigned short map[WORLD_W][WORLD_H]` con `x` mayor (columna por columna). En C#:
`ushort[,] map = new ushort[WORLD_W, WORLD_H]` indexado `map[x, y]`. El hash de los golden tests recorre `x` de 0 a
`WORLD_W-1` y para cada `x`, `y` de 0 a `WORLD_H-1`. Los mapas de resolución reducida de `map_type.h`
(`Map<Byte, 2>`, etc.) se traducen con la misma semántica (`worldGet`, `worldSet`, `get`, `set`).

## Callbacks y efectos externos

- `callback.h` → `interface ISimCallback` con los mismos métodos (sin los parámetros `Micropolis*` ni
  `emscripten::val`). `callback` es un campo; por defecto `NullSimCallback`.
- Todo lo que el C++ hace por `printf`/`EM_ASM`/consola: se descarta o va a `ISimCallback`.
- **Reloj**: `tickCount()` y `randomlySeedRandom()` usan `gettimeofday`. En C# leen `Func<long> clockMs` (milisegundos
  desde epoch, por defecto `DateTimeOffset.UtcNow`) para que los tests lo congelen como el golden (1000 ms).
  `randomlySeedRandom`: `seed = (int)((ms % 1000) * 1000) ^ (int)(ms / 1000)`.
- Archivos (`fileio.cpp`): `loadCity`/`saveCity` sobre `Stream`/`byte[]`; el que llama resuelve rutas.

## Qué no se traduce

`emscripten.cpp`, `js_callback.h`, `callback.cpp` (consola), los `#ifdef` de plataformas viejas, y comentarios
Doxygen largos (dejar una línea con qué hace cada función y, si es útil, `// C++: archivo.cpp`).

## Comentarios

Comentarios en inglés, cortos. Si se encuentra un bug en el C++ original, **se reproduce igual** y se marca con
`// ORIGINAL BUG:` y una explicación: la fidelidad con el golden manda; los arreglos se hacen después, a propósito.
