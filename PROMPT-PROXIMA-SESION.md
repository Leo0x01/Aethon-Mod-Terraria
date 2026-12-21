# PROMPT DE LA PRÓXIMA SESIÓN — tras la v6.238

Trabaja en el repositorio `Aethon-Mod-Terraria`, rama `wip/v6.238` (a la par de `main`), con la misma casa de siempre: compilar 0/0 con `bash tools/build_v6189.sh`, auditoría con `python3 tools/audita_texturas_v6209.py`, paridad con `python3 tools/paridad_localizacion_v6227.py` (necesita `pip install --target /home/z/my-project/.work/pylibs hjson` si falta) y los bancos del arnés. Hablar en español es regla de la casa, nada de referencias a cosas ajenas al mod (ni en el código ni en sus comentarios), y todo lo que se termina se sube a GitHub en el momento.

**Si el sandbox se recicló y el clon del repositorio desapareció** (esta vez ocurrió): clonar de nuevo con `bash /home/z/my-project/scripts/git_con_token.sh clone https://github.com/Leo0x01/Aethon-Mod-Terraria.git Aethon-Mod-Terraria`, situarse en `wip/v6.238` (o `main`, ya a la par) y restaurar el entorno con `bash tools/restaura_entorno_v6227.sh`.

## Lo que queda de la v6.238

La versión está terminada, medida y publicada. Solo queda lo que este sandbox no puede hacer:

1. **Verlo en el juego** (la lista completa está en la sección 14 de `ATAQUE-DEFINITIVO-v6.238.md`):
   - **el contorno de la Ira**: al encender cada barrido, el universo debe verse solo en los dos bordes del ataque, pegado al borde real de la textura del plasma, sin desfase vertical respecto del ataque: donde nace el ataque, nace su contorno;
   - **el ritmo**: la vuelta larga tarda 5 segundos en dar la vuelta entera y el barrido corto 1,5 en cruzar su cuarto de arco;
   - **el techo de daño**: dentro del aro, ningún golpe quita más del 7 % de la vida máxima (400 de vida → 28); las ondas del grito siguen quitando 11; con menos de 10 de vida, cualquier golpe dentro del aro mata; el daño del haz de la Ira es el de siempre;
   - **la bruma quieta**: en el mundo interior, al empezar una pelea todo el fondo se queda quieto y al terminar retoma sin salto; la tinta, los tentáculos y los efectos siguen moviéndose;
   - **el rendimiento**: en combate el paisaje debe notarse más ligero.
2. **Si algo no gusta a la vista**, son constantes:
   - el contorno: `Efectos.Conducto.KDelPlasma` (1,8 — el filo real queda en 1/K = 55,6 % del semiancho), `NaceLaBanda` (0,42), `MuereLaBanda` (0,75), `FuerzaDeLaBanda` (0 · 0,75 · 1 · 0,75 · 0) y `EstacionesPorBanda` (5);
   - el giro: `BARRIDO_LARGO` (300 t), `FIG_BARRIDO_CORTO` (90 t) y `CargaDelBarrido` (60 t), más `Laser` de cada conducta en `ConductasDelUniverso.cs`;
   - las figuras: `DURACION_DEL_CUBO` (565), `DURACION_DEL_DODECAEDRO` (235), `DURACION_DEL_ICOSAEDRO` (445) y `EntraElBarridoCorto(cubo)` (400);
   - el techo de daño: `JugadorPresoDelDefinitivo.PorcionDeVidaDelTecho` (0,07), `VidaBajoLaCualTodoMata` (10) y `LaIraDelUniversoHiereComoSiempre` (true) — si se quiere leer «vida total» como vida corriente, mover `TechoDeDaño` de `statLifeMax2` a `statLife`;
   - la congelación: `CieloInteriorEterno.RadioDeCombate` (3000 px) y el horneado de las postales (`EscalaDeLaPostal` y su techo de 2 300 000 px);
   - lo de la v6.237 sigue igual: `RADIO_DEL_ARO` (2000 px), las ondas del grito (11 de daño, nunca letales), la ley del aro (respiro 72 px, alcance 2600 px) y las sombras del paisaje.
3. **Si el contorno sigue sin calzar a la vista** (el sandbox no puede verlo), el sitio para mirar es la tabla de estaciones de `Efectos.Conducto.cs`: la fuerza plena debe caer en `FiloDelCuerpo = 1/KDelPlasma`; si la textura del plasma terminara en otra fracción, basta con tocar `KDelPlasma`.
4. **La medición del rendimiento** es la cuenta geométrica de `tools/calc_bruma_v6238.py` (97 % menos de píxeles mezclados a 1080p); medirlo de verdad toca al juego.

## Lo que YA está hecho y no hay que repetirlo
- La Ira del universo remodelada: dos bandas gemelas con la fuerza plena en el filo real de la textura (1/K), la misma matriz que el cuerpo y los mismos vértices de su polilínea.
- El giro a la mitad (vuelta larga 300 t · 1,2°/t; barrido corto 90 t · 1°/t) y las figuras alargadas (565 · 235 · 445; el ataque, 2220 t = 37 s).
- El techo de daño del aro (7 % de la vida máxima, muerte por debajo de 10, la Ira exenta, solo dentro del aro).
- El reloj de la bruma, la consulta de combate y las postales horneadas (un blit por capa en combate; 97 % menos de píxeles).
- Los ocho bancos del arnés en verde sobre el binario entregado (md5 `824e543ef61389585ed13d006af87cae`), con `definitivo238` de 75 comprobaciones (el banco viejo `V6237.cs` se retiró; el nuevo lo genera `/home/z/my-project/scripts/crea_banco_v6238.py`).
- Los documentos de la versión: `CHANGES_v6.238.md`, `notas_v6.238.md`, `INFORME-CONTINUACION-v6.238.md` y `ATAQUE-DEFINITIVO-v6.238.md`.
