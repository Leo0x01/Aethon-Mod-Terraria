# Cambios de la versión 6.247

Archivo entregado: 40.307.421 bytes, md5 `9ca039d38e99f950eca686d3ed036660`. Compilado con 0 errores y 0 avisos.

## Archivos nuevos

- `AethonMod/Content/Systems/VocesDeEventoSistema.cs` — el sistema que detecta el arranque de cada
  evento de Terraria y hace hablar al grimorio (una frase por evento, espaciadas un segundo).
- `AethonMod/Content/VFX/GritoDeFase.cs` — el grito de cambio de fase: ondas expansivas que recorren
  todo el mapa, con relámpagos, polvo dorado, sacudida y viñeta.
- `tools/arnes_v6224/V6247.cs` — los bancos de pruebas `eventos247` y `grito247` (solo desarrollo).
- `tools/repite_bancos_v6247.sh` — la lista de los catorce bancos de la casa.

## Archivos modificados

- `AethonMod/Content/NPCs/AethonSelladoMotorDivino.cs` — el motor del dios: el grito se dispara al
  entrar en cada fase y también cuando un jugador recibe por red una fase ya avanzada.
- `AethonMod/Content/NPCs/AethonSellado.cs` — el dios pide el primer grito al nacer.
- `AethonMod/Localization/en-US_Mods.AethonMod.hjson` y `es-ES_Mods.AethonMod.hjson` — las veintiocho
  frases de evento en los dos idiomas.
- `AethonMod/build.txt` — versión 6.247.
- `tools/arnes_v6224/Sistema.cs` — el reparto de los dos bancos nuevos.

## Comprobaciones

598 comprobaciones en 14 bancos, todas en verde. Texturas: 0 fallos. Localización: sin leer claves en inglés y sin leer en español, 0 fallos.
