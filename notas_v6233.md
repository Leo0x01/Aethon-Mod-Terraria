# v6.233 — EL ARSENAL DEL GRIMORIO Y LAS TRES FIGURAS EN PROFUNDIDAD

**Todos los proyectiles del grimorio golpean al muñeco de pruebas negro**, también los que nazcan de las armas asentadas en el arsenal.

**El ataque del grimorio elige su inteligencia**: en el Arsenal del Grimorio del libro, a partir del despertar 120, se elige entre **Original** y **Seguir al cursor**.

**La Ira de un Ser Exterior** se oye al disparar: el lazo `RayoConcentradoLoop.ogg` entra a plena voz con la ignición (antes nacía mudo y tardaba en subir). Su daño queda dentro del haz, hasta su borde, y no sale de él.

**El Cubo Solar, el Dodecaedro Solar y el Icosaedro Solar**:
- ya no sueltan polvo: su efecto es una estela violeta, azul y blanca con humo, chispas y runas clavadas al camino;
- sus anillos rúnicos abrazan la figura, con una mitad detrás y la otra delante;
- al brillar, el brillo recorre la figura cara por cara, y el estallido lanza las caras como fragmentos, con rayos, chispas, runas y una segunda onda;
- las tres se colocan en cualquiera de las tres ranuras del Arsenal del Grimorio desde el altar, y su texto lo dice.

**Los soles del ataque básico** (magnetar, enana blanca y sol muerto) llevan sus aros más grandes y a mitades, detrás y delante del sol. La gigante roja no cambia.

**El atril del grimorio pasa a llamarse Arsenal del Grimorio.**

## ESTADO FINAL — 16 de diciembre de 2026, 12:20

**Compilación definitiva:** `Compilation finished with 0 errors and 0 warnings` · 40.264.352 B · md5 `aead71599e1c206cafb551179185f03e`.
**Auditorías:** texturas `FALLOS: 0` · paridad de localización `FALLOS: 0` (403 claves en los dos idiomas).

**El arnés (servidor sin gráficos) sobre esta compilación:**

| Banco | Resultado |
| --- | --- |
| `figuras233` (el nuevo: las figuras, el Arsenal, el linaje y la Ira) | 44 comprobaciones · 44 bien · 0 mal · VERDE |
| `cubosolar224` | 60 · 60 · 0 · VERDE |
| `dodecaedro230` | 23 · 23 · 0 · VERDE |
| `icosaedro231` | 20 · 20 · 0 · VERDE |
| `runas222` | 7 · 7 · 0 · VERDE |
| `estelar224` | 12 · 12 · 0 · VERDE |
| `armas225` | 9 de 11 al correrlo; sus dos expectativas viejas ya se actualizaron en el banco (17 estelas registradas y resueltas; el consejo nuevo de la carta) y falta volver a correrlo |
| `estelas` | 94 de 98: sus cuatro rojas esperan las 27 clases de la v6.220 y desde la v6.225 el registro tiene 17 (las diez armas retiradas); el banco no se actualizó en esta versión |

Excepciones ajenas a la sonda: 0 en todos los bancos verdes.

**Lo que el arnés NO puede ver:** este sandbox no tiene gráficos ni audio. Los anillos a media profundidad, las estelas en cinco capas, el brillo por cara, el estallido y el lazo `RayoConcentradoLoop.ogg` solo se comprueban por sus números y su código; hay que verlos y oírlos en el juego.

**Lo que pasó con el sandbox:** el clon se recicló a mitad del trabajo y se perdió todo lo que no estaba publicado. La versión se reconstruyó desde los scripts guardados en `/home/z/my-project/scripts/` (`renombra_arsenal_v6233.py`, `ola_de_caras_v6233.py`, `sin_polvo_figuras_v6233.py`, `ira_v6233.py`, `arsenal_v6233.py`, `repara_tooltips_v6233.py`, `anillos_a_mitad_v6233.py`, `estelas_figuras_v6233.py`, `lineaje_v6233.py`, `arnes_v6233.py`, `arnes_v6233_viejos.py` y las copias de `scripts/nuevos_v6233/`), que es la forma de volver a levantarla si vuelve a pasar: sobre la v6.232 limpia, en la rama `wip/v6.233`, con `build.txt` en 6.233.

**Regla para la próxima sesión:** después de cada tramo, `bash /home/z/my-project/scripts/copia_seguridad_v6233.sh <etiqueta>` (guarda las fuentes fuera del clon, en `/home/z/my-project/.work/copia_v6233/`), y publicar en cuanto el arnés esté en verde.

**Pendiente de esta versión:** el informe del punto 10 (qué hace divertidos a los mods populares e ideas para Aethon) no se terminó; las notas de las fuentes abiertas quedaron en `/home/z/my-project/download/notas_mods_populares_v6233.md` para escribirlo.
