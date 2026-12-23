# Cambios de la versión 6.249

Archivo entregado: 40.327.751 bytes, md5 `979254b0afccd58bcf2d41871b57b46d`.

## Archivos nuevos

- `AethonMod/Content/NPCs/RecuerdoDelDiosDibujo.cs` — las versiones de luz de Aethon Recuerdo dibujadas
  solo con código para la cinemática de las geometrías.
- `AethonMod/Content/Systems/LlegadaDelDiosSistema.cs` — la llegada de Aethon Sellado en multijugador:
  el reloj del mundo corre hasta la mañana del día nuevo (con su difusión por red), el sol del centro,
  el ambiente de las oleadas durante la llegada y mientras viva el dios, y el nacimiento en el pico de
  la bruma.
- `AethonMod/Content/Projectiles/BrumaDeLaInvocacionProyectil.cs` — el mar de bruma violeta y negra que
  cubre el nacimiento del dios (hermana mayor de la bruma de la llegada del libro).
- `AethonMod/Content/Systems/BolsilloInterior.cs` y `AethonMod/Content/Tiles/BordeDelBolsilloBloque.cs` —
  el motor del bolsillo por jugador dentro del servidor. Se retiró de juego (no devolvía el cielo al
  salir); el código queda compilado pero ningún camino lo enciende. La pregunta «¿quién está dentro?»
  (`EstadoDe`) salta los jugadores de hueco que no traen los datos de los mods, en vez de caerse.

## Archivos modificados

- `tools/arnes_v6224/V6249.cs`, `Sistema.cs` y `tools/repite_bancos_v6249.sh` (solo desarrollo) — el
  banco de esta versión pasó de `bolsillo249` a `altar249` y mide la escena completa de la llegada:
  los requisitos de la puerta, el tiempo corriendo hasta la mañana (de noche y de día), la luna que
  madura, el ambiente del festín, la bruma sobre el punto, el dios único en el pico de la bruma, la
  segunda petición, el ambiente que se va con la muerte y la pelea que sigue.
- `tools/arnes_v6224/V6246.cs` (solo desarrollo) — el banco `fases246` reescrito para la coreografía
  nueva de Aethon Recuerdo: sin convocatoria en la fase 2, nace en el cubo de la cinemática, lanza
  pernos sobre las tres figuras y se apaga dentro del dios al estallar el icosaedro; al final un segundo
  dios cae en medio de la cinemática y su recuerdo se desvanece.
- `tools/arnes_v6224/V6238.cs` (solo desarrollo) — dos medidas del banco `definitivo238` pasaron de las
  bandas gemelas del contorno a la regla nueva de la estela de la Ira: una ventana por sección, desde el
  −75 % hasta el +75 % del semiancho, pasando por los dos filos.
- `AethonMod/Content/Systems/SubmundoGrimorio.cs` — la puerta pregunta «¿quién está dentro?»; en un
  cliente de multijugador exige las 1000 esencias y el despertar 119 (`RequisitosDeLlamada`) y en el
  servidor, en vez de abrir un mundo, desata la llegada (`LlegadaDelDiosSistema.PedirLlegada`).
- `AethonMod/Content/NPCs/AethonSellado.cs` — `InvocarDesdeLaPuerta` y `NacerEnElMundo` (la cuna
  común de las dos puertas); la invocación es ahora el remate de la llegada, en el pico de la bruma;
  la rama de los bolsillos solo corre mientras quede alguno abierto.
- `AethonMod/Content/Systems/AmbienteOleadaSistema.cs` — el ambiente del festín también viste el mundo
  durante la llegada del dios y mientras este viva (`LlegadaDelDiosSistema.Ambientada`), y «sin
  pantalla» pasa a ser `Main.dedServ`: el anfitrión de una partida alojada también ve el ambiente.
- `AethonMod/Content/Systems/EcoRed.cs` y `SistemaDeSincronizacionDeFragmentos.cs` — dos paquetes
  nuevos (`MsgCorrerTiempo`: la hora que corre hacia el día nuevo; `MsgLlegadaDelDios`: la fase de la
  llegada) y el guardia «sin cable no hay paquete» para los paquetes dirigidos.
- `AethonMod/Content/Systems/RegaloDeEntradaSistema.cs` — el mismo guardia para la respuesta del tomo.
- `AethonMod/Content/NPCs/AethonSelladoDefinitivo.cs`, `AethonSelladoMotorDivino.cs`, `RecuerdoDelDios.cs`,
  `AethonMod/Content/VFX/GritoDeFase.cs`, `PantallaLib.cs` y la biblioteca de haces — Aethon Recuerdo
  en la cinemática de las geometrías (la fase 2 ya no lo convoca como jefe aparte: nace dentro de esa
  cinemática, en `DefConvocarAlRecuerdo`), el destello de fase dibujado por código, el temblor solo en el
  cambio de fase y el universo en todo el cono de la estela de la Ira.
- `AethonSelladoDefinitivoBruma.cs`, `ProyectilesDelSello.cs` y `SelladoArsenalProjectiles.cs` — sin
  sus llamadas antiguas al temblor de pantalla (el temblor de fase sale ahora del grito de fase).
- Los sistemas que leían «el mundo entero es el interior» (voces, eco, muerte, cielo, bruma, biomas,
  altar, ítems de invocación, el préstamo de la noche a los jefes) leen ahora «quién está dentro».
- `AethonMod/Content/Systems/SistemaDeSincronizacionDeFragmentos.cs` — reparto de los paquetes del
  bolsillo.
- `AethonMod/Content/Items/Llamados/MundoInteriorEterno.cs` y
  `AethonMod/Localization/en-US_Mods.AethonMod.hjson`, `es-ES_Mods.AethonMod.hjson` — la línea de ayuda
  de la puerta, los avisos de la puerta de multijugador y los del bolsillo; se retira el aviso de
  «solo en un jugador».
- `AethonMod/build.txt` — versión 6.249.

## Comprobaciones

655 comprobaciones en 16 bancos, todas en verde. Localización: 430 claves en inglés y 430 en español, 0 fallos. Texturas: el
guardián antiguo de texturas termina en rojo por 15 clases y 61 imágenes anteriores a esta versión, cuya
textura no encuentra por el nombre de la clase; ninguna clase ni imagen de esta versión está en esas
listas (el detalle está en las notas).
