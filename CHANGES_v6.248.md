# Cambios de la versión 6.248

Archivo entregado: 40.312.356 bytes, md5 `5d6ae02c7ce4b4600961bcddbb9cb64d`. Compilado con 0 errores y 0 avisos.

## Archivos nuevos

- `AethonMod/Content/Systems/VozDeMuerteSistema.cs` — la burla ante la muerte: cada diez muertes con el
  grimorio a la mano, una burla en una muerte al azar del bloque, por la voz del grimorio, nunca por chat.
- `tools/arnes_v6224/V6248.cs` — el banco de pruebas `burla248` (solo desarrollo).
- `tools/repite_bancos_v6248.sh` — la lista de los quince bancos de la casa.

## Archivos modificados

- `AethonMod/Localization/en-US_Mods.AethonMod.hjson` y `es-ES_Mods.AethonMod.hjson` — las seis frases de
  la burla (`Eco.Burla.Muerte1..6`) en los dos idiomas.
- `AethonMod/build.txt` — versión 6.248.
- `AethonMod/Content/Systems/LaCaidaSistema.cs` — el libro de la llegada nace centrado sobre el altar
  que ya estaba junto al punto de la bruma (antes flotaba a un lado del mueble); ese altar no se
  vuelve a registrar y el altar activo del mundo no cambia.
- `tools/arnes_v6224/Sistema.cs` — el reparto del banco nuevo.
- `tools/arnes_v6224/V6240.cs` — el banco de la llegada comprueba el altar que ya estaba (dos
  comprobaciones nuevas: con el punto de la bruma a tres columnas del altar el libro queda centrado
  sobre él y no se coloca otro; a cinco columnas el altar viejo ya no se usa y queda intacto).

## Lo que NO cambió a propósito

- El mundo interior sigue siendo de un jugador: la petición de un mundo interior por cada jugador en
  multijugador, con aviso por chat al entrar y al salir, no está implementada (ver el informe).

## Comprobaciones

621 comprobaciones en 15 bancos, todas en verde. Texturas: 0 fallos. Localización: 421 claves en inglés y 421 en español, 0 fallos.
