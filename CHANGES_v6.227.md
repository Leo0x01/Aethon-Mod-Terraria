# Cambios de la v6.227 — «El cubo que se mira a sí mismo»

Fecha: 2026-12-15 · Versión anterior: v6.226 · Compilada con tModLoader 2026.09.3.1 (0 errores, 0 avisos)

## Qué cambia para el jugador

- **Telemetría del cubo (una sola línea por sesión).** La primera vez que el Metrónomo Tardío intenta dibujar su cubo 3D, el mod escribe en `client.log` una línea que empieza por `[AethonMod] telemetria: CuboTardio/telemetria —` con las órdenes de dibujo, el tamaño de las texturas, el viewport, el búffer, la caja que ocupa el cubo en pantalla y el nombre de la tarjeta. Es la prueba que faltaba en la v6.226 (0 FALLO y 0 avisos no decían nada sobre el cubo).
- **Sonda del cubo.** Al entrar a un mundo, con el arma en la mano, el mod dibuja en un lienzo oculto de 384×384 un control de sprites y las caras del cubo, y cuenta los píxeles: decide entre MALLA SANA, CARAS INDEXADAS, MALLA CIEGA o NO CONCLUYENTE. Si el cubo no puede pintarse, la malla cae sola al plano 2D (el cubo ya nunca será «una bolita de luz»).
- **Forzador de la vía 2D.** Tecla **F9** (sin Mayús: Mayús+F9 es el cambio de iluminación del juego) alterna entre el cubo 3D y el plano 2D, con un aviso en el chat. También existe la opción de configuración `CuboTardioForzarVia2D`.
- Localización es-ES y en-US con paridad (884 claves).

## Medido en el arnés (servidor dedicado, sin GPU)

| Banco | Resultado |
| --- | --- |
| metronomo224 | 57 comprobaciones · BIEN 57 · MAL 0 · VERDE |
| armas225 | 9 comprobaciones · BIEN 9 · MAL 0 · VERDE |
| sonda227 | 6 comprobaciones · BIEN 6 · MAL 0 · NO MEDIBLE 4 (la GPU no existe en el servidor) |

Auditoría de texturas: FALLOS 0 (515 pedidos). `.tmod`: 39188541 B · md5 `d722776a4c61d582dc55479ccc158ddf`.

## Lo que esta versión NO resuelve

El cubo no se ha podido ver en este entorno: el servidor dedicado no tiene contexto OpenGL de verdad (véase `INFORME-CONTINUACION-v6.227.md`, sección 7). La v6.227 es la versión de diagnóstico: con su `client.log` del equipo del jugador se decide el paso C.

## Herramientas nuevas en el repositorio

`tools/arnes_v6227.sh`, `tools/restaura_arnes_v6227.sh`, `tools/arnes_v6224/V6227.cs`, `tools/prueba_efecto_fna.sh` (+ `tools/prueba_efecto_fna/`), `tools/prueba_gl_sdl.py`, `tools/prueba_cliente_tml.sh`, `tools/publica_github.sh`, `scripts/paridad_localizacion_v6227.py`, `scripts/parche_sonda227_honesta.py`.
