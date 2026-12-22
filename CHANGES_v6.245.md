# CHANGES v6.245

## Hambre del Grimorio del Eterno
- Dos relojes ligados: el porcentaje de hambre del libro (el que ve el jugador) y una probabilidad interna de oleada atada a él.
- Tabla: de 0 % a 90 %, 1 %; del 91 % al 99 %, 5 % por punto (5 % … 45 %); al 100 %, la oleada salta en ese instante.
- Dado: una vez por momento nuevo (cada 360 s) por debajo del 91 %; una vez por punto nuevo entre 91 % y 99 %; comer baja el libro sin tirar.
- Al 100 % con el mundo ocupado (jefe vivo o invasión) reintenta cada 5 s.
- Fuera la puerta de tiempo de 54 minutos (`MomentosParaFuria` ya no decide la oleada; los momentos solo dan la voz del libro).
- La victoria del festín pone el hambre en 0 % (`PerdonarHambre` limpia también el reloj del hambre): sin bucle de oleadas.
- Un libro saciado (0 %) lee 0 % aunque los momentos estén altos; guardado fuera de la bolsa conserva su hambre.

## Botín de Aethon Sellado
- Cada jugador activo recibe su copia de las tres geometrías, la mascota y la montura Andar Estelar; solo lo que le falte. La montura ya no es una sola para el objetivo del dios.

## Multijugador (auditoría)
- `AUDITORIA-INDEPENDENCIA-v6.245.md`: dónde vive el progreso de cada jugador y qué se sigue compartiendo (oleada única por mundo, mundo interior de un jugador, hambre por jugador y no por copia).

## Código guardado del dios
- Documentados sin uso, para las fases nuevas: `RelojMusical`, `RelojCoreo`, `_musicaT0`, `_slotMusica`, `LimpiarLosProyectilesDivinos`, `RayoSolarSelladoProyectil`, `HazSolarSelladoProyectil`, `A_SENTENCIA_RC2` / `PasoSentenciaRC2`, `A_PAGINA_GIRATORIA`.

## De la v6.244 (no publicada aparte)
- Puerta 120 = dos victorias sobre Aethon Sellado, con contador por jugador. Aethon Recuerdo sin icono de jefe ni barra. Diálogo de ambiente entre dos Eternos.

## Bancos
- Nuevo `hambre245` (`tools/arnes_v6224/V6245.cs`, modo `hambre245`, 81 comprobaciones).
- `cima244` adaptado al botín por jugador (82 comprobaciones).
- Lista de once bancos: `tools/repite_bancos_v6245.sh`.
