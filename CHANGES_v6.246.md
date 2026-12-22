# Cambios de la versión 6.246

Archivo entregado: 40.301.142 bytes, md5 `714b5677ac7c947b7141c8067e9e1033`. Compilado con 0 errores y 0 avisos.

## Archivos nuevos

- `AethonMod/Content/NPCs/RecuerdoDelDios.cs` — el minion del dios: el Recuerdo del dios. Vida al 8 %
  de la del dios, sin corona ni barra de jefe, sin botín, sin música; gira alrededor del dios y lanza
  pernos; en frenesí lanza más y mejor apuntados; muere solo cuando el dios ya no está y avisa al dios
  cuando cae.
- `AethonMod/Content/Projectiles/PernoDeRecuerdoProyectil.cs` — el perno dorado del minion; se apaga
  si su minion ya no vive.
- `tools/arnes_v6224/V6246.cs` — el banco de pruebas `fases246` (solo para el desarrollo; nunca se
  publica).
- `tools/repite_bancos_v6246.sh` — la lista de los doce bancos de la casa.

## Archivos modificados

- `AethonMod/Content/NPCs/AethonSelladoMotorDivino.cs` — el motor del dios: ataque de firma de la fase
  1 (la rueda solar, id 22), convocatoria en la fase 2 (id 24), desate del recuerdo al final del rugido
  de la fase 3, el duelo de 180 t, y los cinco datos nuevos que viajan por red para que el cliente vea
  lo mismo que el servidor.
- `AethonMod/Localization/en-US_Mods.AethonMod.hjson` y `es-ES_Mods.AethonMod.hjson` — nombre y ficha
  del mejor amigo del bestiario para el Recuerdo del dios, y el nombre del perno en los dos idiomas
  («Perno del recuerdo» y «Memory Bolt»).
- `AethonMod/build.txt` — versión 6.246.
- `tools/arnes_v6224/Sistema.cs` — el reparto del banco nuevo.

## Comprobaciones

507 comprobaciones en 12 bancos, todas en verde. Texturas: 0 fallos. Localización: 408 claves en
inglés y 408 en español, 0 fallos.
