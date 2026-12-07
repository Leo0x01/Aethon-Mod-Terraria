# ESTADO DE LA v6.214 — EL CIERRE DE LA MONTURA CURADO DE VERDAD · LA SENTENCIA SE RETIRA · LA FLOR DEL RECUERDO AL ENTRAR

Fecha: 2026-12-07 · Repositorio: `Leo0x01/Aethon-Mod-Terraria` (rama `main`)

## LO QUE PASÓ

La carta, en tres partes:

1. «hay un error fatal cuando uso la montura» (dos `client.log` y una imagen del error).
2. «tambien elimina el arma sentencia del amanecer».
3. «al jugador debes darle el arma la flor del recuerdo».

## LA CORRECCIÓN HONESTA DE LA v6.213

La v6.213 se dio por curada y no lo estaba. Dos errores de esta casa:

- **La cura estaba mal.** En la v6.212 `MountData.playerYOffsets` no existía y el juego
  moría con `NullReference`. La v6.213 lo creó con `new int[MountData.totalFrames]`, pero
  escrita ENCIMA de la línea donde `totalFrames` se pone en 2: el arreglo se creó de largo 0.
  Al montar, el juego pidió `playerYOffsets[0]` y murió con `IndexOutOfRangeException`.
- **La verificación afirmó de más.** La prueba de la v6.213 montó al muñeco y peleó en
  servidor, pero nunca pasó por el sitio del cierre (`PlayerDrawSet.BoringSetup`, que solo
  corre en el cliente al dibujar). «0 excepciones» era cierto y no probaba nada.

## EL CIERRE DE LA v6.213 (lo que dicen los dos logs del usuario)

```
IndexOutOfRangeException · Terraria.Mount.get_PlayerOffset (Mount.cs:255)
  ← Terraria.Player.get_HeightOffsetVisual (Player.cs:2230)
  ← Terraria.DataStructures.PlayerDrawSet.BoringSetup_2 (PlayerDrawSet.cs:297)
FATAL: Main engine crash
```

Se dispara en cuanto el jugador monta la estrella: el juego dibuja al jinete y pregunta
dónde sentarlo. La imagen del error se leyó por OCR (este agente no ve imágenes).

## LA CURA DE LA v6.214 (`Content/Mounts/AndarEstelar.cs`)

1. `playerYOffsets` se crea **después** de fijar `totalFrames = 2`, con una entrada por frame (4 px).
2. El cuerpo: **una tira vertical** `AndarEstelar_Montura_Back.png` (100×200). tModLoader
   dibuja la montura de un mod con el archivo `{Texture}_Back`; antes ese archivo no existía
   (había dos archivos de un frame con otro nombre que el juego nunca leía), así que **la
   estrella nunca llegó a verse**. `textureWidth = 100`, `textureHeight = 200`.
3. El juego corta cada frame con el alto de la imagen entre `totalFrames`, el ancho de
   `textureWidth`, y le quita las dos últimas filas (98 de 100 px): para la estrella, que va
   centrada, no se nota.

## EL FRENO

- **La puerta del build** (`tools/audita_texturas_v6209.py`): cada montura debe traer su
  `_Back`, sus medidas deben cuadrar con `MountData` y `playerYOffsets` debe medir al menos
  `totalFrames`. La v6.213 no pasa esta puerta (4 fallos); la v6.214 sí (0).
- **La sonda del arnés**: recorre con las funciones del juego el camino del cierre — la
  estructura de `MountData`, los getters del offset frame por frame, `PlayerDrawSet.BoringSetup`
  y `Mount.Draw` (los cuatro tipos de dibujo, el rectángulo que corta y sus píxeles).

## LO DEMÁS DE LA CARTA

- **La Sentencia del Amanecer se retiró**: clase, textos de los tres idiomas y entrega al
  entrar al mundo. En una partida guardada que ya la tenga aparecerá como objeto sin cargar
  (no se borra de los cofres guardados).
- **La Flor del Recuerdo se entrega al entrar al mundo** (`TestingPlayer.OnEnterWorld`): una
  por jugador, si no la lleva; nace a sus pies y la recoge el propio juego, con un aviso en el chat.

## VERIFICACIÓN

| Prueba | Resultado |
| --- | --- |
| Build v6.214 (tModLoader 2026.10.3.1) | 0 errores / 0 avisos · auditoría de la fuente 0 fallos · auditoría del `.tmod` 0 fallos |
| Arnés ROJO — `.tmod` de la v6.213 (el que tenía el usuario) | ROJO: `IndexOutOfRange` en `Mount.get_PlayerOffset` → `Player.get_HeightOffsetVisual` → `PlayerDrawSet.BoringSetup_2` (el sitio exacto del cierre) · 7 fallos de montura · 3 de entregas |
| Arnés VERDE — modo montura, 30 s | VERDE: sonda 30 pasadas · 510 comprobaciones · 0 fallos · 0 excepciones · 0 NaN · 0 violaciones |
| Arnés VERDE — modo ai, 100 s | VERDE: 0 excepciones · 0 NaN · 0 violaciones |

Lo que la v6.214 demostró en la prueba verde, con las funciones del juego:

- `totalFrames=2 · playerYOffsets=2 · textureWidth×textureHeight=100×200 · cuerpo «_Back»: cargado`.
- Los getters del juego en los dos frames: `PlayerOffset=4 · PlayerOffsetHitbox=10 · HeightOffsetVisual=4`.
- `PlayerDrawSet.BoringSetup` **pasa el sitio del cierre** (su línea 297) y sigue hasta la
  carga del pelo de vanilla.
- `Mount.Draw` produce el cuerpo en los dos frames: rectángulo 100×98, 7 259 y 7 024 píxeles con alfa.
- La Sentencia ya no existe; al entrar nace 1 Flor, el juego la deja en el inventario y
  entrar otra vez no duplica.

**Lo que este arnés NO puede probar** (corre en servidor dedicado, sin pantalla):

- El dibujo real en la pantalla del cliente. El servidor no carga las texturas de vanilla
  (la cadena de dibujo se detiene después del cierre, en la del pelo) ni tiene motor de luz.
  La prueba pidió prestados esos valores (`Main.gameMenu`, `Main.netMode`) y leyó los
  píxeles de los bytes subidos, no de la pantalla.
- El aspecto de la estrella detrás del jinete (posición y tamaño) y el frame del dash en movimiento.
- El sonido del dash y el rastro de partículas en pantalla.

**Falta la prueba del usuario**: montar la estrella en su partida, moverse, hacer el dash
con SHIFT y usar el grimorio montado.

## ARCHIVOS DE LA v6.214 EN download/

- `v6.214/AethonMod_v6.214.tmod` — el mod compilado (28 163 532 bytes · md5 `855027bd8cc7b37ce659dacf6607a0b2`).
- `v6.214/v6214_verde_montura_informe.txt` — la prueba verde del modo montura.
- `v6.214/v6214_verde_ia_informe.txt` — la prueba verde del modo ai.
- `v6.214/v6214_roja_montura_informe.txt` — la prueba roja sobre la v6.213.
- `v6.214/build_v6214.log` — el build verificado.
