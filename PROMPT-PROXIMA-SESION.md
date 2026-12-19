# PROMPT DE LA PRÓXIMA SESIÓN — tras la v6.236

Trabaja en el repositorio `Aethon-Mod-Terraria`, rama `wip/v6.236` (a la par de `main`), con la misma casa de siempre: compilar 0/0 con `bash tools/build_v6189.sh`, auditoría con `python3 tools/audita_texturas_v6209.py`, paridad con `python3 tools/paridad_localizacion_v6227.py` (necesita `pip install --target /home/z/my-project/.work/pylibs hjson` si falta) y los bancos del arnés. Hablar en español es regla de la casa, nada de referencias a cosas ajenas al mod (ni en el código ni en sus comentarios), y todo lo que se termina se sube a GitHub en el momento.

## Lo que queda de la v6.236

La versión está terminada, medida y publicada. Solo queda lo que este sandbox no puede hacer:

1. **Verlo en el juego** (la lista completa está en la sección 12 de `ATAQUE-DEFINITIVO-v6.236.md`):
   - **la sala**: al cruzar el 33 % (tras el rugido y la atracción de las sombras) nacen cuatro muros finos y dorados con estrellas dentro, cada uno desde una esquina (con su corona rúnica) hasta la opuesta, dejando margen hasta el borde de la pantalla;
   - **el velo**: fuera de los muros el mundo queda oscurecido, con un degradado suave al ras de cada muro;
   - **el muro**: caminando contra él no se pasa, el impulso muere y, al primer roce, saltan chispas doradas y la pantalla tiembla un poco;
   - **el tirón**: si quedas fuera al cerrarse la sala, entras arrastrado en menos de medio segundo y los muros arden mientras tanto;
   - **la estela**: al encender cada barrido se ve con el cuerpo de plasma de la Ira de un Ser Exterior, en ámbar con venas naranjas, sobre el fondo de universo;
   - **las sombras del telón**: en el mundo interior quedan como máximo once, sin tramos que se repitan.
2. **Si algo no gusta a la vista**, son constantes:
   - el tamaño de la sala: `FRACCION_DE_LA_SALA` (0,84) y los topes 820/460 y 1000/560 de `AethonSelladoDefinitivo.MedidasDelCerco`;
   - el grosor y la luz de los muros: `PerfilDeHaz.MuroDelUniverso()` (grosor 0,011; bruma 4,20; resplandores 2,60 y 1,80; alma 1,00; núcleo 0,30);
   - el velo: `SalaDelUniverso.AlfaDelVelo` (0,62) y `GradienteDelVelo` (240 px);
   - la ley de la sala: `JugadorPresoDelDefinitivo.RespiroDelCerco` (72 px), `AlcanceDelCerco` (2600 px) y el tirón (`TirónDelCerco` 0,20, `SueloDelTirón` 8, `TechoDelTirón` 64);
   - el color de la estela: `Plasma` en `PerfilDeHaz.Universo()` (255, 240, 60);
   - las sombras del telón: `CieloInteriorEterno.MAXIMO_DE_SOMBRAS` (11).
   Si el respiro del cerco baja de 72, mirar antes la silueta del muro: respira hasta 45 px y con el radio del jugador llega a 66 px del eje.
3. **El shader de la casa (`HazConcentrado`) no se recompiló** en esta versión: su herramienta no estaba en el entorno. Si hace falta cambiar sus fórmulas de color, hay que recuperar esa herramienta primero.

## Lo que YA está hecho y no hay que repetirlo
- El estudio de cómo encierran al jugador los mods conocidos (solo lectura; las técnicas se reescribieron desde cero; los enlaces viven en los documentos, no en el mod).
- La sala del universo (84 % de la mitad de la pantalla, muros finos nacidos en las esquinas, velo, ley con alcance y tirón, muro que no hiere dentro).
- La estela con las capas de la Ira de un Ser Exterior y el plasma ámbar sobre el fondo de universo.
- Las sombras del telón del mundo interior con máximo once.
- El banco `definitivo234` con 49 comprobaciones en verde y los siete bancos anteriores en verde sobre el binario entregado (md5 `d62b8534beada9935a3c92b9a8d7b4da`).
- Los documentos de la versión: `CHANGES_v6.236.md`, `notas_v6.236.md`, `INFORME-CONTINUACION-v6.236.md` y `ATAQUE-DEFINITIVO-v6.236.md`.
