# Golden data

`node tools/golden/gen.mjs` corre el motor original (C++ compilado a WASM, copiado de
`reference/MicropolisCore`, commit `24fa21f`, GPL-3) y escribe `tests/golden/*.json`:

- `rng.json`: secuencias del generador de números al azar para varias semillas.
- `city_*.json`: cada ciudad de `content/micropolis/cities`, cargada y simulada 600 ticks.
- `gen_seed_*.json`: terreno generado con semilla fija.
- `tools_build_city.json`: terreno generado, se construye con `build_script.json` y se simula.

Cada frame tiene el hash del mapa (FNV-1a sobre los `uint16` en orden `map[x][y]`), variables del motor, sprites
activos y los eventos que el motor mandó a la interfaz. El frame 0 incluye el mapa completo en base64.

Detalles para reproducir:
- El reloj está congelado (`Date.now() = 1000`): el motor siembra el azar con `gettimeofday` al cargar.
- Después de cargar: `setSpeed(3)`, `setPasses(1)`, `seedRandom(12345)`.
- Por tick: `simTick()` y, si `doAnimation`, `animateTiles()`.
- Cada caso corre en su propio proceso: `Micropolis::setCallback` borra un puntero sin inicializar y solo la primera
  instancia por proceso es segura.

`node tools/golden/gen.mjs dump <caso> <tick>` imprime el frame de ese tick con el mapa completo, para depurar una
divergencia.
