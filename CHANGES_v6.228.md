# Cambios de la v6.228 — «La bolita de luz»

Fecha: 2026-12-15 · Versión anterior: v6.227 · Compilada con tModLoader 2026.09.3.1 (0 errores, 0 avisos)

## Qué cambia para el jugador

- **El cubo del Metrónomo Tardío por fin enseña sus caras.** El pedido en diferido entró en la v6.224, y desde entonces el arma solo mostraba «una bolita de luz», tanto en el cubo 3D como en el plano 2D. La causa estaba en nuestro código: las cuatro texturas del cubo (el espacio, las estrellas, el marco y la superficie solar) se pedían al juego en modo diferido y el juego entregaba, hasta que terminara la carga, un marcador transparente de 1×1 píxel. El cubo guardaba ese marcador durante toda la sesión, así que sus caras no pintaban nada y solo se veía el resplandor (la única textura que sí se cargaba). Ahora las cuatro se piden esperando a que estén cargadas.
- **Si algún día falta una textura, el juego lo dice.** Con el modo diferido un archivo que faltara no producía error ninguno: el cubo se quedaba mudo. Ahora el fallo queda escrito en `client.log` (`[AethonMod] FALLO en MetronomoTardioProyectil: no se pudieron cargar las texturas del cubo`, seguido de la excepción) y el arma sigue funcionando sin dibujar el cubo. Se intenta cargar como máximo tres veces por sesión.
- No cambia nada más: mismo arma, mismos números, misma telemetría y misma tecla F9 que en la v6.227.

## La causa, con la prueba

El `client.log` que mandó el jugador con la v6.227 trae dos líneas que lo dicen todo:

```
[AethonMod] telemetria: CuboTardio/telemetria — ordenes=20 texturas=1x1/1x1/1x1/1x1/64x64 …
[AethonMod] telemetria: CuboTardio/sonda — control=0 ventana=0 marco=0 carasSueltas=0 carasIndexadas=0 sol=0 halos=44987 de 147456 px …
```

Las cinco medidas son, en orden, espacio, estrellas, marco, superficie solar y resplandor. Las cuatro primeras miden 1×1 (el marcador); el resplandor, que se carga por otro camino, mide 64×64. En la sonda pasa lo mismo: todo lo que se dibuja con esas cuatro texturas pinta 0 píxeles y solo los halos pintan (44987 de 147456). La tarjeta del jugador lee el lienzo sin problema; lo que faltaban eran las texturas.

El motivo está en el código de tModLoader (biblioteca ReLogic, clase `Asset<T>`): `Value` devuelve un valor por defecto mientras el recurso no está cargado, y para `Texture2D` ese valor por defecto es una textura transparente de 1×1. `ModContent.Request` solo espera a que termine la carga cuando se le pide en modo `ImmediateLoad`. El mod hace en total 300 peticiones de recursos; después de esta corrección ninguna se pide en diferido y se lee en la misma sentencia, y la auditoría lo comprueba en cada compilación.

## Medido en el arnés (servidor dedicado, sin GPU)

| Banco | Resultado |
| --- | --- |
| metronomo224 | 57 comprobaciones · BIEN 57 · MAL 0 · VERDE |
| armas225 | 9 comprobaciones · BIEN 9 · MAL 0 · VERDE |
| sonda227 | 6 comprobaciones · BIEN 6 · MAL 0 · NO MEDIBLE 4 (la GPU no existe en el servidor) |

Auditoría de texturas: FALLOS 0 (515 pedidos). Paridad de localización: FALLOS 0 (es-ES 2179 claves · en-US 2190). `.tmod`: 39189219 B · md5 `fa6fe25f193117e36ef3d234a1a1d70d`.

## Lo que esta versión NO resuelve

En este entorno no hay pantalla ni GPU, así que el cubo no se ha podido mirar con los ojos: el servidor dedicado no ejecuta el dibujo del arma. Lo que sí está comprobado es que el binario publicado pide las cuatro texturas en modo inmediato. La confirmación final llega con el `client.log` del jugador: la línea `telemetria: CuboTardio/telemetria` debe decir ahora `texturas=256x256/256x256/64x64/256x128/64x64` (las cuatro texturas reales y el resplandor) en lugar de `1x1/1x1/1x1/1x1/64x64`.

## Herramientas del repositorio para esta versión

`tools/audita_texturas_v6209.py` estrena la regla «petición en diferido leída con `.Value` en la misma sentencia»: con el código de la v6.227 marca 4 fallos (los cuatro pedidos del cubo) y con el de la v6.228 marca 0. El arnés (`tools/arnes_v6224/V6224b.cs`) comprueba ahora que el mod dice ser la v6.228. La investigación que pidó el jugador (Wrath of the Gods y Terraria3DKit) está resumida en `INFORME-CONTINUACION-v6.228.md`, sección 6.
