// Generates golden reference data from the original Micropolis engine (C++ compiled to WASM).
// The C# port in sim/ must reproduce these values tick by tick.
//
//   node tools/golden/gen.mjs                 -> writes tests/golden/*.json
//   node tools/golden/gen.mjs dump <case> <tick>   -> prints the full map (base64) at that tick
//
// Engine build copied from reference/MicropolisCore/apps/micropolis/src/lib (commit 24fa21f), GPL-3.

import { readFileSync, writeFileSync, mkdirSync, readdirSync } from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { execFileSync } from 'node:child_process';
import initModule from './engine/micropolisengine.js';

// The engine seeds its RNG from gettimeofday() inside loadCity/generateMap (initWillStuff ->
// randomlySeedRandom: seed = tv_usec ^ tv_sec). Freeze the clock so runs are reproducible: with
// Date.now() == FROZEN_MS the seed is (FROZEN_MS % 1000 * 1000) ^ floor(FROZEN_MS / 1000).
export const FROZEN_MS = 1000;
Date.now = () => FROZEN_MS;

const here = path.dirname(fileURLToPath(import.meta.url));
const root = path.resolve(here, '..', '..');
const outDir = path.join(root, 'tests', 'golden');

const callbackNames = [
  'autoGoto', 'didGenerateMap', 'didLoadCity', 'didLoadScenario', 'didLoseGame', 'didSaveCity', 'didTool',
  'didWinGame', 'didntLoadCity', 'didntSaveCity', 'makeSound', 'newGame', 'saveCityAs', 'sendMessage',
  'showBudgetAndWait', 'showZoneStatus', 'simulateRobots', 'simulateChurch', 'startEarthquake', 'startGame',
  'startScenario', 'updateBudget', 'updateCityName', 'updateDate', 'updateDemand', 'updateEvaluation',
  'updateFunds', 'updateGameLevel', 'updateHistory', 'updateMap', 'updateOptions', 'updatePasses', 'updatePaused',
  'updateSpeed', 'updateTaxRate',
];
// Events worth comparing (the rest are UI refresh notifications).
const recorded = new Set([
  'autoGoto', 'didLoseGame', 'didWinGame', 'makeSound', 'sendMessage', 'showZoneStatus', 'startEarthquake',
  'updateDemand', 'updateDate',
]);

const engineDir = path.join(here, 'engine');
const engine = await initModule({
  print: () => {}, printErr: () => {}, setStatus: () => {},
  locateFile: (f) => path.join(engineDir, f),
  wasmBinary: readFileSync(path.join(engineDir, 'micropolisengine.wasm')),
  getPreloadedPackage: () => {
    const b = readFileSync(path.join(engineDir, 'micropolisengine.data'));
    return b.buffer.slice(b.byteOffset, b.byteOffset + b.byteLength);
  },
});

const WORLD_W = engine.WORLD_W, WORLD_H = engine.WORLD_H;

let events = [];
function makeCallback() {
  const impl = {};
  for (const name of callbackNames) {
    impl[name] = (...args) => {
      if (!recorded.has(name)) return;
      // args[0] = micropolis, args[1] = callbackVal
      const rest = args.slice(2).map((a) => (typeof a === 'number' ? (Number.isInteger(a) ? a : Math.round(a * 1e4) / 1e4) : a));
      events.push([name, ...rest]);
    };
  }
  return new engine.JSCallback(impl);
}

function newSim() {
  const m = new engine.Micropolis();
  m.setCallback(makeCallback(), {});
  m.init();
  return m;
}

function mapView(m) {
  const heap = engine.HEAPU16 ?? new Uint16Array(engine.wasmMemory.buffer);
  const addr = m.getMapAddress();
  return new Uint16Array(heap.buffer, addr, WORLD_W * WORLD_H).slice();
}

// FNV-1a 32 over the uint16 map in engine memory order (map[x][y], x major).
function hashMap(map) {
  let h = 0x811c9dc5;
  for (let i = 0; i < map.length; i++) {
    h ^= map[i] & 0xff; h = Math.imul(h, 0x01000193) >>> 0;
    h ^= map[i] >>> 8; h = Math.imul(h, 0x01000193) >>> 0;
  }
  return h >>> 0;
}

function b64(map) {
  return Buffer.from(map.buffer, map.byteOffset, map.byteLength).toString('base64');
}

const scalarNames = [
  'totalFunds', 'cityTime', 'cityYear', 'cityMonth', 'cityPop', 'cityScore', 'cityClass', 'resPop', 'comPop',
  'indPop', 'totalPop', 'totalZonePop', 'roadTotal', 'railTotal', 'hospitalPop', 'churchPop', 'stadiumPop',
  'policeStationPop', 'fireStationPop', 'seaportPop', 'airportPop', 'coalPowerPop', 'nuclearPowerPop',
  'resValve', 'comValve', 'indValve', 'resCap', 'comCap', 'indCap', 'crimeAverage', 'pollutionAverage',
  'landValueAverage', 'trafficAverage', 'poweredZoneCount', 'unpoweredZoneCount', 'simCycle', 'phaseCycle',
  'cityTax', 'cashFlow', 'roadEffect', 'policeEffect', 'fireEffect', 'cityAssessedValue', 'disasterEvent',
  'disasterWait', 'cityCenterX', 'cityCenterY', 'crimeRamp', 'pollutionRamp', 'externalMarket', 'cityYes',
];

function snapshot(m, tick, withMap) {
  const map = mapView(m);
  const s = { tick, mapHash: hashMap(map) };
  for (const n of scalarNames) {
    const v = m[n];
    s[n] = typeof v === 'number' && !Number.isInteger(v) ? Math.round(v * 1e4) / 1e4 : v;
  }
  const sprites = m.getActiveSprites();
  s.sprites = [];
  for (let i = 0; i < sprites.length; i++) {
    const sp = sprites[i];
    s.sprites.push([sp.type, sp.frame, sp.x, sp.y]);
  }
  s.events = events; events = [];
  if (withMap) s.map = b64(map);
  return s;
}

// --- cases ---------------------------------------------------------------

function citiesCases() {
  const dir = path.join(root, 'reference', 'MicropolisCore', 'content', 'micropolis', 'cities');
  return readdirSync(dir).filter((f) => f.endsWith('.cty')).map((f) => ({
    name: 'city_' + f.replace('.cty', ''),
    setup: { city: '/cities/' + f },
    ticks: 600,
  }));
}

const cases = [
  ...citiesCases(),
  { name: 'gen_seed_1234', setup: { generate: 1234 }, ticks: 50 },
  { name: 'gen_seed_42', setup: { generate: 42 }, ticks: 50 },
  { name: 'long_tokyo', setup: { city: '/cities/scenario_tokyo.cty' }, ticks: 4000 },
  { name: 'long_kobe', setup: { city: '/cities/kobe.cty' }, ticks: 4000 },
  { name: 'tools_build_city', setup: { generate: 7, script: 'buildCity' }, ticks: 800 },
];

function applySetup(m, c) {
  if (c.setup.city) {
    if (!m.loadCity(c.setup.city)) throw new Error('loadCity failed ' + c.setup.city);
  } else if (c.setup.generate !== undefined) {
    m.generateMap(c.setup.generate);
  }
  m.setSpeed(3);
  m.setPasses(1);
  m.seedRandom(12345);
  if (c.setup.script === 'buildCity') buildCity(m);
}

// Deterministic tool sequence exercising tool.cpp/connect.cpp; replayed identically by the C# test.
// Tool ids (tool.h EditingTool): 0 res,1 com,2 ind,3 fire,4 police,5 query,6 wire,7 bulldozer,8 rail,9 road,
// 10 stadium,11 park,12 seaport,13 coal,14 nuclear,15 airport,16 network,17 water,18 land,19 forest
export const buildScript = (() => {
  const s = [];
  const cx = 60, cy = 50;
  for (let x = cx - 20; x <= cx + 20; x++) s.push([7, x, cy], [9, x, cy]);
  for (let y = cy - 15; y <= cy + 15; y++) s.push([7, cx, y], [9, cx, y]);
  for (let i = 0; i < 6; i++) {
    s.push([7, cx - 18 + i * 3 + 1, cy - 2], [0, cx - 18 + i * 3 + 1, cy - 2]);
    s.push([7, cx + 3 + i * 3 + 1, cy + 2], [1, cx + 3 + i * 3 + 1, cy + 2]);
  }
  for (let i = 0; i < 3; i++) s.push([7, cx + 3 + i * 3 + 1, cy - 2], [2, cx + 3 + i * 3 + 1, cy - 2]);
  s.push([7, cx - 6, cy + 6], [13, cx - 6, cy + 6]);
  for (let y = cy + 1; y <= cy + 6; y++) s.push([6, cx - 3, y]);
  for (let x = cx - 18; x <= cx + 14; x++) s.push([6, x, cy - 4]);
  s.push([7, cx + 6, cy + 8], [4, cx + 6, cy + 8], [3, cx - 12, cy + 4], [11, cx - 10, cy + 8]);
  for (let x = cx - 3; x <= cx + 14; x++) s.push([6, x, cy + 4]);
  for (let x = cx - 20; x <= cx + 20; x++) s.push([8, x, cy + 12]);
  return s;
})();

const TOOL_NAMES = ['TOOL_RESIDENTIAL', 'TOOL_COMMERCIAL', 'TOOL_INDUSTRIAL', 'TOOL_FIRESTATION',
  'TOOL_POLICESTATION', 'TOOL_QUERY', 'TOOL_WIRE', 'TOOL_BULLDOZER', 'TOOL_RAILROAD', 'TOOL_ROAD', 'TOOL_STADIUM',
  'TOOL_PARK', 'TOOL_SEAPORT', 'TOOL_COALPOWER', 'TOOL_NUCLEARPOWER', 'TOOL_AIRPORT', 'TOOL_NETWORK', 'TOOL_WATER',
  'TOOL_LAND', 'TOOL_FOREST'];

function buildCity(m) {
  // Flatten the build area to dirt (tile 0) so every placement is legal.
  for (let x = 30; x < 90; x++) for (let y = 30; y < 70; y++) m.setTile(x, y, 0);
  m.setFunds(100000);
  const results = [];
  for (const [tool, x, y] of buildScript) {
    const r = m.doTool(engine.EditingTool[TOOL_NAMES[tool]], x, y);
    results.push(typeof r === 'object' && r !== null ? r.value : r);
  }
  events.push(['toolResults', results.join(',')]);
}

function runCase(c, onSnapshot, dumpTick = -1) {
  events = [];
  const m = newSim();
  try {
    applySetup(m, c);
    onSnapshot(snapshot(m, 0, true));
    for (let t = 1; t <= c.ticks; t++) {
      m.simTick();
      if (m.doAnimation) m.animateTiles();
      onSnapshot(snapshot(m, t, t === dumpTick));
    }
  } finally {
    // m.delete() frees the callback too and breaks the next setCallback; leak instead (few MB per case).
  }
}

function rngCase() {
  const m = newSim();
  const out = { seeds: [] };
  for (const seed of [1, 12345, 987654321]) {
    m.seedRandom(seed);
    const vals = [];
    for (let i = 0; i < 64; i++) vals.push(m.simRandom());
    for (let i = 0; i < 32; i++) vals.push(m.getRandom(100));
    for (let i = 0; i < 32; i++) vals.push(m.getRandom16());
    for (let i = 0; i < 32; i++) vals.push(m.getRandom16Signed());
    for (let i = 0; i < 32; i++) vals.push(m.getERandom(50));
    out.seeds.push({ seed, vals });
  }
  // see runCase
  return out;
}

// --- main ----------------------------------------------------------------

// Micropolis::setCallback deletes the previous (uninitialized) callback pointer, so only the first engine
// instance per process is safe: every case runs in its own node process.
const args = process.argv.slice(2);
if (args[0] === 'dump') {
  const c = cases.find((k) => k.name === args[1]);
  const tick = Number(args[2]);
  runCase({ ...c, ticks: Math.max(tick, 0) }, (s) => { if (s.tick === tick) console.log(JSON.stringify(s)); }, tick);
} else if (args[0] === 'rng') {
  writeFileSync(path.join(outDir, 'rng.json'), JSON.stringify(rngCase()));
} else if (args[0] === 'case') {
  const c = cases.find((k) => k.name === args[1]);
  const frames = [];
  let crash = null;
  try {
    runCase(c, (s) => frames.push(s));
  } catch (e) {
    // The original engine itself traps on some inputs (out-of-bounds in C++). Keep the frames up to the crash.
    crash = { afterTick: frames.length - 1, error: String(e.message ?? e) };
    console.log(c.name.padEnd(28), 'ENGINE CRASH after tick', crash.afterTick, crash.error);
  }
  writeFileSync(path.join(outDir, c.name + '.json'), JSON.stringify({ name: c.name, setup: c.setup, crash, frames }));
  const last = frames[frames.length - 1];
  console.log(c.name.padEnd(28), 'ticks', c.ticks, 'pop', last.cityPop, 'funds', last.totalFunds, 'sprites', last.sprites.length, 'hash', last.mapHash.toString(16));
} else {
  mkdirSync(outDir, { recursive: true });
  writeFileSync(path.join(outDir, 'build_script.json'), JSON.stringify(buildScript));
  const self = fileURLToPath(import.meta.url);
  execFileSync(process.execPath, [self, 'rng'], { stdio: 'inherit' });
  const only = args[0];
  for (const c of cases) {
    if (only && !c.name.includes(only)) continue;
    try { execFileSync(process.execPath, [self, 'case', c.name], { stdio: 'inherit' }); } catch { console.log(c.name, 'FAILED'); }
  }
}
