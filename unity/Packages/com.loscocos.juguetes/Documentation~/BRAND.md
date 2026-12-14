# Guía de marca — los juegos de Christian Di Guardia

> Qué hace que un juego "sea de la casa". Salió de lo que funcionó en **Los Cocos Tycoon** y
> está escrita en genérico para aplicarla a los próximos. Los valores concretos (hex, medidas,
> tiempos) son los que usa Los Cocos; en otro juego se pueden mover, pero sin romper las reglas.

## 1. La idea en una frase

**Un mundo de juguete, chiquito y cálido, de un lugar real que queremos, que crece con lo que
hacés y se mira con gusto aunque no hagas nada.**

Tres palabras para decidir cualquier duda: **cálido, vivo, nuestro**.

| Palabra | Quiere decir | No quiere decir |
|---|---|---|
| Cálido | Colores pastel tibios, luz de tarde, formas redondas, humor amable. | Neón, gris, violencia, ironía cínica. |
| Vivo | Siempre se mueve algo: gente, perros, autos, humo, banderas. Nada aparece "de golpe". | Escenarios estáticos, menús que tapan el mundo. |
| Nuestro | Un lugar, gente y costumbres reales (Los Cocos, alfajores, el Mástil, Boca). | Fantasía genérica, "pueblo X" sin identidad. |

## 2. Pilares de juego

1. **Crecimiento visible.** Toda compra cambia algo que se ve en el mundo. Si una mejora no se ve,
   no está terminada (una mejora de "velocidad" se nota en la animación; una de "nivel pro", en el
   modelo).
2. **Sesiones de 5 minutos.** Abrir, decidir 2–3 cosas, ver una novedad, cerrar. Cada sesión
   tiene que tener al menos una compra con sentido y algo nuevo (se mide con simulador, ver §9).
3. **Idle primero, toque como premio.** No tocar nunca castiga: lo que no se toca se junta solo
   (más lento). Tocar rinde un poco más y se siente bien.
4. **Volver tiene premio, no volver no tiene castigo.** Nada se rompe, se muere ni se pierde por
   ausencia. Sin rachas que vuelven a cero, sin temporizadores punitivos, sin muros de pago.
5. **Siempre hay algo a la vista para desear.** Lo próximo se ve con su condición ("te faltan 2 ★").
   Los objetivos no se terminan nunca: tras la cadena escrita vienen generados.
6. **Decisiones, no solo plata.** La economía tiene una tensión real (capacidad vs. atractivo vs.
   reputación, ubicación, variedad) para que "comprar lo más caro" no sea siempre la respuesta.
7. **Para toda la familia.** Lo tiene que poder jugar un chico de 10 y disfrutarlo uno de 50. Nada
   de sustos, sangre, apuestas ni compras que saltean el juego.

## 3. Estética visual: "juguete de arcilla"

### 3.1 Formas

- **Todo es un juguete**: piezas simples (cápsulas, esferas, cilindros, cajas con esquinas
  redondeadas) encastradas, como plastilina o madera pintada. Nada de texturas ni detalle fino.
- **Esquinas siempre redondeadas.** Una caja con aristas vivas se ve "de otro juego".
- **Proporciones de juguete**: cabezas grandes, cuerpos tipo "peg" sin brazos, ojos como dos
  puntitos oscuros apenas debajo del centro de la cara. Nada de bocas ni expresiones dibujadas:
  la emoción la da el movimiento (saltitos, squash & stretch).
- **Pocos polígonos, muchas piezas reconocibles.** El objeto se tiene que leer desde la cámara
  isométrica a tamaño de teléfono: siluetas claras > detalles.
- **Lo distintivo, exagerado**: un personaje se reconoce por 1–2 rasgos grandes (camiseta de Boca
  con franja, pelado con barba, sombrero de paja), no por la cara.

### 3.2 Materiales y luz

- Materiales **mate** (suavidad ≈ 0.05), color plano, un material compartido por color de la
  paleta (batching). Sin texturas.
- Brillo solo en lo que de verdad emite luz (pantallas, faroles, neones, vitrales) y va al bloom.
- **Sol de tarde cálido** (luz `#FFDDB0`, intensidad 1.2, sombras suaves al 72 %), cielo `#BFE3F5`.
- Postproceso suave: tonemapping, contraste +12, saturación +14, bloom (umbral 1.4, intensidad
  0.55, tinte crema), viñeta 0.2, balance de blancos apenas cálido. Debe verse como una foto de
  maqueta en un día lindo.
- Sombras: solo los cuerpos grandes proyectan; los chiches chicos no (rendimiento).

### 3.3 Cámara

- **Isométrica ortográfica fija** (yaw 45°, pitch 30°): diorama/maqueta. El jugador nunca ve el
  borde del mundo: el terreno sigue más allá y el fondo tiene relieve (sierras).
- Pan con inercia que "agarra el suelo" y zoom hacia el dedo/cursor. Un toque corto nunca mueve la
  cámara: es para seleccionar.

## 4. Paleta

Pasteles cálidos sobre una base crema. Ningún negro puro ni blanco puro: el "negro" es un marrón o
azul muy oscuro, el "blanco" es crema.

### 4.1 Mundo

| Rol | Colores |
|---|---|
| Suelo | Pasto `#A3CF7E`, césped del parque `#C6E49A`, ripio `#D0B484`, vereda `#EADFCB` |
| Calles | Asfalto `#7A7F96`, líneas `#F6EDD3` |
| Paredes | Blanco `#FBF7EF`, crema `#FFF2D9`, durazno `#FFD5BA`, menta `#CFEBD9`, cielo `#D2E5F7`, lila `#E5D6F2`, manteca `#FFF0AE` |
| Techos | Terracota `#E07A5F`, teja `#C9634E`, coral `#F6A08A`, verde agua `#72B8B5`, azul `#82A6DA`, ciruela `#B78DCB` |
| Toldos y acentos | Rojo `#FF7F7F`, celeste `#7FC6F5`, amarillo `#FFC860`, verde `#9BDB8F` |
| Paisaje | Sierras doradas `#CDBB78` `#BDB673` `#D6C487`, cerco `#FFF6E6`, agua `#82D3EA` |
| Juguetes | Rojo `#F2636B`, azul `#4F8EE8`, amarillo `#FFC84A`, oro `#E8B23C` |
| Gente | Pieles `#F7D5B5` `#E8B48C` `#CF9670` `#9E6A4A`; pelos `#4B3B36` `#8B5D3D` `#E6C676` `#DAD6CF` |

Regla: **un color nuevo entra a la paleta con nombre** (`ToyPalette`), nunca suelto en el código.
Así el mundo entero comparte ~100 materiales y se mantiene coherente.

### 4.2 Interfaz

| Rol | Color |
|---|---|
| Fondo de paneles | Crema `#FFF6E6` (95 % opaco: el mundo se intuye detrás), tarjeta `#FFFDF8` |
| Texto | Tinta marrón `#4A3A2E`; secundario `#7D6858` |
| Acento / títulos | Coral `#E0704A` |
| Confirmar / plata que entra | Verde `#7BA05B` (oscuro `#55803A`, texto de ingreso `#3C6827`) |
| Premio / estrellas / monedas | Oro `#E8B84A` (oscuro `#9A6B12`) |
| Peligro / no alcanza | Ladrillo `#C4553A` |
| Deshabilitado | `#DCD2C4` con texto `#9D8E80` |
| Texto sobre color | `#FFFBF2` |

## 5. Interfaz

- **Botones de juguete**: esquinas de 24, "labio" inferior de 8 más oscuro (el mismo color 26 %
  más oscuro), brillo apenas arriba, se hunden al tocarlos. Borde fino de 2 en paneles.
- **Táctil primero**: blanco de toque ≥ 120 unidades de referencia (1920×1080); el área de toque
  puede ser más grande que el dibujo. Texto nunca menor a 22.
- **El mundo manda**: HUD en los bordes, paneles contextuales chicos al lado de lo tocado, modales
  solo para cosas importantes (bienvenida, resumen al volver, tarjetas). Tocar afuera cierra.
- **Íconos dibujados por código**, con la misma paleta, redondos y gorditos.
- **Números legibles**: `$1.250`, `$3,4M`, por minuto con `/min`. Metas redondeadas a 2 cifras.
- Respetar la zona segura (notch) y funcionar de 4:3 a 21:9.

## 6. Movimiento y "jugo"

- **Nada aparece ni desaparece de golpe**: las cosas nuevas hacen "pop" (escala con rebote), la
  gente llega caminando desde una puerta, un auto o el borde del mapa, y se va igual.
- **Squash & stretch** en todo lo que salta: personas al caminar, monedas, perros.
- **Recompensa en capas**: número flotante + sonido + vibración corta + (en hitos) confeti y
  fanfarria. Cuanto más grande el logro, más capas.
- **Las animaciones cuentan la economía**: si una instalación rinde más, se ve más gente usándola;
  si hay cola, se ve la cola. El jugador entiende el juego mirando.
- **Vida ambiente siempre**: perros que pasean y olfatean, autos, colectivo, humo, banderas,
  pájaros. Lo ambiental nunca toca la economía.

## 7. Sonido

- **Todo sintetizado por código** (sin archivos de audio): tonos suaves, marimba/xilofón, clicks
  de madera, campanitas. Nada estridente.
- Música alegre y liviana que se acelera en los momentos de euforia (hora pico).
- Cada acción tiene su sonido corto y distinguible; los hitos tienen fanfarria.

## 8. Personas y lugares reales

- El juego pasa en **un lugar real** (Los Cocos): sus hitos se ven en el mapa y al tocarlos hay una
  tarjeta que cuenta qué son ("Lugares de Los Cocos").
- **Gente real como personajes** ("Gente de Los Cocos"): cada uno con un muñequito propio que se
  distingue a la vista y una tarjeta al tocarlo (nombre, edad, apodo, una línea con humor). Aparecen
  de vez en cuando entre los visitantes, nunca dos copias a la vez. Hoy: **Valentín** (13, volante
  creativo, camiseta de Boca) y **Christian** (50, genio incomprendido, pelado y con barba).
- Créditos con nombre y apellido de quienes lo hicieron y lo probaron.
- **Voz del texto**: castellano rioplatense con voseo ("Construí", "Juntá", "¡Qué lindo!"), frases
  cortas, cálido y con un guiño. Nunca en mayúsculas gritonas ni con signos de más.

## 9. Cómo se construye (principios técnicos)

- **Todo procedural**: modelos, íconos, sonidos, música y escena se generan por código. Cero
  assets comprados: el estilo es coherente por construcción y el repo es liviano.
- **Núcleo determinista sin motor** (Core): reglas y economía testeables, azar siempre con semilla.
  La vista solo representa lo que pasa en el núcleo.
- **Simulador de jugador**: un jugador simulado juega la primera sesión y la primera semana para
  medir ritmo (decisiones, esperas, novedades) antes de tocar números a mano.
- **Guardado versionado** con migración; nunca perder una partida.
- **Móvil primero**: medir en un teléfono real; pocos materiales, objetos combinados, pooling,
  sombras solo donde importan.
- Tests de todo lo que se pueda (EditMode para reglas y modelos, PlayMode para gestos y flujo).

## 10. Checklist para un juego nuevo de la casa

- [ ] ¿Pasa en un lugar real, con hitos y gente que lo hacen "nuestro"?
- [ ] ¿Se ve como una maqueta de juguete con la paleta pastel cálida y luz de tarde?
- [ ] ¿Toda compra cambia algo visible? ¿Nada aparece de golpe?
- [ ] ¿Se juega en sesiones de 5 minutos con algo nuevo cada vez?
- [ ] ¿No tocar nunca castiga? ¿Volver tiene premio y no volver no tiene castigo?
- [ ] ¿Hay siempre una meta a la vista y nunca se acaban?
- [ ] ¿Lo disfrutan un chico de 10 y un adulto de 50?
- [ ] ¿Textos en voseo, cortos y cálidos? ¿Botones grandes y redondos?
- [ ] ¿Modelos, íconos y sonido hechos por código, con la paleta con nombre?
- [ ] ¿Núcleo testeable, simulador de jugador y guardado versionado desde el día uno?
