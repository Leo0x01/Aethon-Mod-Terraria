# AVANCE v6.215 — la montura Andar Estelar (trabajo a medio hacer)

**Estado: INCOMPLETO.** No hay paquete nuevo, `build.txt` sigue en 6.214 y nada está subido a
GitHub. El clon del mod tiene cambios sin confirmar en un solo archivo:
`AethonMod/Content/Mounts/AndarEstelar.cs`. Esos cambios **compilan** (build del 8-12-2026,
salida 0, auditor de texturas con 0 fallos, `.tmod` reconstruido en la carpeta Mods del juego),
pero **todavía no se probaron en juego**: el archivo reconstruido no está verificado.

## Lo que el usuario pidió (mensaje del 8-12-2026)

1. La montura debe funcionar igual que la **escoba de bruja** de Terraria.
2. La montura no debe ser el sprite de una estrella: debe ser **un destello de luz** igual a la
   mascota «Pequeño Fragmento de Aethon», con **brillitos de soles rúnicos**.
3. Al usar la montura **el jugador desaparece** (se convierte en la montura) y el grimorio eterno
   entra en **modo montura**: orbita al jugador o se queda a su lado.
4. Subir a GitHub.

## Hecho y comprobado

- **Identificación correcta**: la escoba de bruja es la montura **23** (`MountID.WitchBroom`,
   bendición `BuffID.WitchBroom = 230`). En un mensaje anterior se dijo «número 49»: era un error;
   la 49 es el tiburón de lava.
- **Datos reales de la escoba**, leídos del `Mount.Initialize` del juego (IL):
  `heightBoost 0 · runSpeed 9 · dashSpeed 9 · acceleration 0,16 · jumpHeight 10 · jumpSpeed 4 ·
  blockExtraJumps true · fallDamage 0 · usesHover true · flightTimeMax 320 · fatigueMax 320 ·
  6 fotogramas`.
- **Banco de vuelo** en el servidor de pruebas del arnés (modo `banco`): el muñeco se monta una
  vez en el aire y el juego solo lo actualiza durante 19 fases con distintos controles.
  Informes guardados en `banco/` dentro de esta carpeta:
  - `banco_escoba_v6215_informe.txt` — la escoba real (19 fases de 60 ticks).
  - `banco_escoba_rampa_v6215_informe.txt` — la escoba real con la última fase de 180 ticks
    (cruza la rampa).
  - `banco_escoba_v6215_servidor.log` — la bitácora del servidor de esa corrida.
- **Cómo vuela la escoba de verdad** (medido): subir con salto acelera 0,16 por tick hasta
  −8; sin controles frena 0,16 por tick; bajar acelera hasta 8; en el suelo se queda quieta
  (velocidad vertical 0); al correr en el suelo llega a 9 y frena a 0,10 por tick; nunca se cansa.
- **Causa raíz de que la montura no flotara**: `AndarEstelarMount.UpdateFrame` devolvía `false`,
  lo que congela el estado de animación en 0 («parada»). `Mount.Hover` solo trabaja en el aire
  (estados 2 y 4), así que la montura nunca entraba en vuelo.

## Hecho pero SIN comprobar (cambios en el código, sin prueba todavía)

En `AethonMod/Content/Mounts/AndarEstelar.cs`:

1. `SetStaticDefaults`: copiados los datos de la escoba (arriba). El tiempo de vuelo y la fatiga
   valen `1000000000` en lugar de 320.
2. `UpdateFrame`: ahora devuelve `true`; el estado de animación lo mantiene el juego.
3. Nuevo `AndarEstelarPlayer.PreUpdateMovement`: resta la gravedad que `Mount.Hover` suma a las
   monturas que no están en la lista de exentas del juego.

**Pendiente de verificación obligatoria:** comparar el banco de la escoba con el banco de la
montura del mod, tick por tick (la compilación ya pasó):

```
ARNES_MONTURA=mod bash /home/z/my-project/scripts/arnes_v6210.sh v6215_banco_mod banco 20
```

El terreno del mundo de prueba cambia en cada corrida (el juego genera un mundo nuevo), así que
las fases en el aire (0 a 3) se comparan directamente; las de suelo solo son comparables si antes
se aplana el terreno alrededor del punto de aparición (pendiente en el arnés).

## Dos diferencias que una montura de mod NO puede copiar de la escoba

- **La exención de fatiga**: el juego exime de fatiga a sus monturas por número
  (`Mount.DoesHoverIgnoresFatigue`: 7, 8, 12, 23, 44, 49). Se reproduce con el tiempo de vuelo
  casi infinito y la resta de gravedad descrita arriba.
- **El paso por rampas y bloques a media altura**: en `Player.Update` (IL_7E3A) el juego fuerza
  para esas monturas, también por número, una colisión especial en canales. Una montura de mod no
  puede heredarla. En la rampa la montura del mod puede portarse distinto que la escoba. La escoba
  en la rampa todavía no se midió con un terreno fijo.

## No empezado

- El cuerpo de luz (destello igual a la mascota `AethonMenorPet.cs` + soles rúnicos de
  `SigiloLib.SelloSolar`).
- Ocultar al jugador y la textura vanilla de la montura (`HideDrawLayers`; en esta versión de
  tModLoader `hideEntirePlayer` no lo lee nada).
- La capa de dibujo del grimorio en modo montura.
- La textura `_Back`, el auditor de texturas, el generador y el QA.
- `build.txt` a 6.215, `CHANGES.md`, `ESTADO_v6.215.md`, el paquete, el commit y la subida.

## El dash de SHIFT

La carta anterior pide un dash con SHIFT. Se conserva como extra y no interfiere mientras no se
aprieta SHIFT. Si debe quitarse para que la montura sea idéntica a la escoba, hay que decirlo.
