# PROMPT DE LA PRÓXIMA SESIÓN — tras la v6.234

Trabaja en el repositorio `Aethon-Mod-Terraria`, rama `wip/v6.234` (a la par de `main`), con la misma casa de siempre: compilar 0/0 con `bash tools/build_v6189.sh`, auditoría con `python3 tools/audita_texturas_v6209.py`, paridad con `python3 tools/paridad_localizacion_v6227.py` y los bancos del arnés. Hablar en español es regla de la casa, nada de referencias a cosas ajenas al mod, y todo lo que se termina se sube a GitHub en el momento.

## Lo que queda de la v6.234

La versión está terminada, medida y publicada. Solo queda lo que este sandbox no puede hacer:

1. **Ver el ataque definitivo en el juego.** Este sandbox no tiene ventana gráfica ni audio, así que la cámara fija, el ensamblaje del cubo desde seis caras, el Barrido del Universo con su fondo de estrellas y paralaje, la lluvia de runas, la explosión con su onda expansiva y el vaivén del aturdido solo se comprobaron por su lógica. La lista de qué mirar, en orden, está en la sección 11 de `ATAQUE-DEFINITIVO-v6.234.md`.
2. **Si el usuario lo pide**, que el rayo del dios también hiiera hasta los bordes de su haz (el punto 2b que se dejó sin cambiar a propósito). El cambio es una constante: `SemianguloDeColision` de `ConductaIraDelJefe`, en `AethonMod/Content/VFX/Libreria/ConductasDeHaz.cs`. Después hay que volver a correr el banco `densidad` (con 240 s) y ajustar su comprobación del cono, porque ahora mismo exige que el haz siga siendo un cono estrecho.
3. **Los dos nombres nuevos** (la runa orbitante del sello y el haz de la sentencia final) están en los dos idiomas; si el compilador vuelve a añadir claves solo en inglés, la paridad de localización lo dice.

## Lo que YA está hecho y no hay que repetirlo
- Los tres puntos de la carta: la estrella sigue al cursor, el daño de la Ira del grimorio llega a los bordes del haz y el ataque definitivo de diez fases (1680 t).
- El banco `definitivo234` (50 comprobaciones) y seis bancos anteriores (`figuras233`, `recuerdo222`, `guardado`, `red`, `vacio` y `vidadios`), todos en verde sobre el binario entregado (md5 `8d24e7a96645bf6866d9d53ac234380e`). `densidad` pasó (19 de 19) sobre la compilación inmediatamente anterior, que solo se diferencia en los dos nombres de proyectil nuevos; conviene repetirlo una vez sobre el binario entregado: `bash tools/arnes_v6227.sh densidad densidad 240`.
- Los documentos de la versión: `CHANGES_v6.234.md`, `notas_v6.234.md`, `INFORME-CONTINUACION-v6.234.md` y `ATAQUE-DEFINITIVO-v6.234.md`.
