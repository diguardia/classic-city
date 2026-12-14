# Publicar en Google Play

Igual que Los Cocos Tycoon: un comando compila, firma, sube y actualiza la ficha.

```powershell
powershell -ExecutionPolicy Bypass -File tools\play\publish.ps1 -VersionName 1.0.0
```

1. Escribir las notas en `store/release-notes/X.Y.Z/es-419.txt` y `en-US.txt` (hasta 500 caracteres) y
   commitearlas con el código.
2. Correr el comando. Por defecto va a la pista **internal** (prueba interna); `-Track production` cuando
   esté probada.

El script revisa todo antes de compilar: notas, textos de la ficha (largos, que no diga "SimCity"), ícono,
imagen destacada, capturas, la cuenta de servicio y el código de versión (el mayor que Play ya tiene + 1).
Después pone `../classic_city-release` en el commit (por defecto `HEAD`, rama `release/X.Y.Z`; lo que haya
quedado ahí va a un stash), compila el AAB firmado ahí, lo sube con las notas y los símbolos nativos,
actualiza la ficha en los dos idiomas y confirma. El worktree aparte deja compilar aunque Unity esté
abierto en esta copia, y garantiza que entra solo lo commiteado.

Opciones: `-DryRun` hace todo menos confirmar (Play valida y se descarta); `-Aab <ruta>` sube un AAB ya
compilado; `-SkipListing` no toca la ficha; `-Ref <commit>` compila otro commit.

Mientras la app sea un borrador en Play (nunca publicada), Google solo acepta versiones en borrador: el
script la sube así y avisa. Esa primera vez hay que lanzarla a mano en Play Console.

## Configuración de una sola vez

Las claves son las de Los Cocos Tycoon y viven fuera del repo, en `%USERPROFILE%\keys\`:

| Archivo | Qué es |
|---|---|
| `loscocos-upload.jks` | Clave de subida (la misma para todos los juegos; Play App Signing firma lo que llega a los teléfonos) |
| `loscocos-signing.xml` | Sus contraseñas, cifradas para tu usuario de Windows (`tools\play\save-signing-passwords.ps1`) |
| `loscocos-play-publisher.json` | Cuenta de servicio `play-publisher@los-cocos-tycoon.iam.gserviceaccount.com` para la API de Play |

Pasos en Play Console (a mano, una vez):

1. **Crear la app**: nombre *Classic City*, idioma predeterminado **Español (Latinoamérica) – es-419**,
   juego, gratis. El paquete `com.loscocos.classiccity` queda fijado con la primera subida.
2. **Usuarios y permisos** → la cuenta de servicio → *Permisos de la app* → agregar *Classic City* con
   "Publicar en pistas de prueba" y "Publicar en producción…".
3. **Contenido de la app**:
   - Política de privacidad: `https://github.com/diguardia/classic-city/blob/main/PRIVACY.md`.
   - Anuncios: no. Acceso: no requiere cuenta. Seguridad de los datos: no recolecta ni comparte datos.
   - Clasificación (IARC): sin violencia realista, sin apuestas, sin interacción entre usuarios ni compras.
     Hay desastres (incendios, inundaciones, un monstruo) en tono de caricatura.
   - Público objetivo: elegirlo. Si incluye menores de 13 aplica la Política para Familias, que el juego
     ya cumple (sin red, sin anuncios, sin SDKs).
4. Probar: `tools\play\publish.ps1 -VersionName 1.0.0 -DryRun`.

## Recursos gráficos

Todo sale del juego, así se rehace cuando cambia el arte o la interfaz:

- **Ícono de la app** (adaptativo, redondo y legacy) e ícono de 512 de la ficha (`store/play-icon-512.png`):
  menú **Classic City → Generar ícono de la app** (`StoreArt.GenerateIcons`). Un centrito de juguete sobre
  una isla con playa. Escribe las capas en `unity/Assets/Art/Icon/` y las asigna en Player Settings.
- **Capturas** 1920×1080 en `store/screenshots/es-419/` y `en-US/`, e **imagen destacada** 1024×500
  (`store/feature.png`): test de PlayMode `StoreCaptureTests` (categoría `StoreCapture`):
  `Unity.exe -batchmode -projectPath unity -runTests -testPlatform PlayMode -testCategory StoreCapture -testResults r.xml`.
  Volver a correrlo cuando cambie la interfaz.
- **Textos**: `store/listing/<idioma>/title.txt` (≤ 30), `short.txt` (≤ 80), `full.txt` (≤ 4000).
  Nunca "SimCity" (marca de EA) ni "Micropolis" (su licencia de nombre no permite usarlo en material de
  promoción); los créditos del juego y el repo dan la atribución.

## Build de release a mano

```powershell
powershell -ExecutionPolicy Bypass -File tools\play\build-release.ps1 -VersionName 1.0.0 -VersionCode 1
```

Sale `Builds/Android/ClassicCity-<versión>-<código>.aab` (más el `.zip` de símbolos), IL2CPP Release,
ARM64 + ARMv7, target API 36 (`BuildScript.TargetSdk`, revisar cada agosto), mínimo API 26.
