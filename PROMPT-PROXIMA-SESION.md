# PROMPT DE LA PRÓXIMA SESIÓN — tras la v6.235

Trabaja en el repositorio `Aethon-Mod-Terraria`, rama `wip/v6.235` (a la par de `main`), con la misma casa de siempre: compilar 0/0 con `bash tools/build_v6189.sh`, auditoría con `python3 tools/audita_texturas_v6209.py`, paridad con `python3 tools/paridad_localizacion_v6227.py` (necesita `pip install --target /home/z/my-project/.work/pylibs hjson` si falta) y los bancos del arnés. Hablar en español es regla de la casa, nada de referencias a cosas ajenas al mod, y todo lo que se termina se sube a GitHub en el momento.

## Lo que queda de la v6.235

La versión está terminada, medida y publicada. Solo queda lo que este sandbox no puede hacer:

1. **Verlo en el juego** (la lista completa está en la sección 11 de `ATAQUE-DEFINITIVO-v6.235.md`):
   - la atracción: al cruzar el 33 % (tras el rugido), las sombras de la página bajan en espiral, te abrazan y te arrastran hasta debajo del dios antes de que la cámara se fije;
   - la carga de la estela: cuando cada figura brilla, el barrido del universo nace con su línea de radar, la pantalla tiembla creciendo y suena la campanilla; después enciende y barre;
   - el rayo del nacimiento en la fase de los ojos (antes la fase fallaba 77 veces por sesión y no se dibujaba);
   - las cuatro armas con las texturas de la casa (Tres Casas, La Última Palabra, Corona de Plumas y Derrame de Tinta).
2. **Si las armas se ven raras** con las texturas de la casa, es arte puro: cambiar `CirculoDeResplandorBlanco`, `AnilloMagico`, `DestelloDeEstrella`, `OrbeDeResplandorBlanco` o `EstelaDeResplandor` por otras del mod, o hacer texturas nuevas con esos nombres.
3. **Si el arrastre de la atracción resulta demasiado fuerte o débil**, es una constante de `JugadorPresoDelDefinitivo.PreUpdateMovement` (el paso de hasta 24 px/t y los frenos 0,4 / 0,1).

## Lo que YA está hecho y no hay que repetirlo
- Los dos errores del `client.log` (el rayo del nacimiento dibujando en un lote cerrado y las seis texturas con nombre ajeno que nunca existieron).
- La estela lanzada con la animación de la Ira (carga de 60 t; enciende donde encendía).
- El cinematográfico entero en fase 3 (el 66 % ya no sentencia nada; máximo uno por pelea).
- La fase de atracción con las sombras de la página (150 t, abrazo en el 60, arrastre hasta debajo del dios).
- El banco `definitivo234` reescrito (37 comprobaciones en verde) y los siete bancos anteriores en verde sobre el binario entregado (md5 `186f47458b79fe01570906618f38b9de`).
- Los documentos de la versión: `CHANGES_v6.235.md`, `notas_v6.235.md`, `INFORME-CONTINUACION-v6.235.md` y `ATAQUE-DEFINITIVO-v6.235.md`.
