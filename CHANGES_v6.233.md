# v6.233 — LOS CAMBIOS

Compilada con **0 errores y 0 advertencias** · auditoría de texturas: 0 fallos · paridad de localización es-ES / en-US: 0 fallos · **bancos del arnés: NO ejecutados en esta versión** (ver el informe de continuidad).

## 1. Los proyectiles del grimorio golpean al muñeco de pruebas negro
Nuevo `Projectiles/Grimorio/LineajeDelGrimorio.cs`. Es un proyectil del grimorio el que nace durante el disparo del libro (captura abierta por el ataque), el que se dispara con el libro en la mano o el que nace de otro proyectil del grimorio. Cada uno de ellos, al tocar al `MunecoNegroNPC`, lo golpea con su daño tras un tic de cortesía y repite con una cadencia continua. El muñeco cierra el contacto de vanilla mientras dura ese resguardo, para que el golpe no se cuente dos veces.

## 2. La inteligencia del ataque del grimorio
En la misma sección del Arsenal del Grimorio del libro, la opción «El ataque del grimorio — su inteligencia» se abre al llegar al despertar 120. Tiene dos opciones: **Original** y **Seguir al cursor**.

## 3. La Ira de un Ser Exterior
- **El lazo que no se oía** (`RayoConcentradoLoop.ogg`): la causa se midió en el código. El volumen del lazo seguía al tamaño del conducto y el haz nace con tamaño 0, así que en el tick del disparo sonaba a volumen 0, tardaba 14 ticks en llegar al 100 % y no pasaba de un susurro. Ahora el lazo entra a plena voz con la ignición.
- **El daño disperso**: la silueta del haz es geometría pura (`ElPuntoEstaEnElHaz`): un punto solo hiere si va delante de la boca, no más allá de la punta, en un tramo donde la cola aún se ve, y su distancia al eje no pasa del borde del haz (`KBordeDelHaz = 0.60` por el semiancho del conducto). Sin holguras: el daño no sale del haz.

## 4. Las figuras sin polvo, con estelas y anillos en profundidad
- **Sin polvo**: el cubo, el dodecaedro y el icosaedro ya no sueltan ningún polvo (ni el rastro, ni las brasas del brillo, ni la ráfaga del estallido). Se fueron el `using` de los polvos, sus paletas y sus métodos de rastro.
- **Las estelas** (`VFX/Libreria/SistemaDeEstelas.cs`): cada figura lleva una estela degradada violeta → azul → blanca de 96 px más cuatro capas (humo, línea rugosa, chispas y un núcleo delgado) y runas del abecedario clavadas al camino, cada 34 px, que viven 150 px. Para clavarlas, `EstelaPintada` estrena el `Odometro` (los píxeles recorridos) y `PuntoAlRetroceso`. La estela se apaga cuando la figura se para para estallar.
- **Los anillos rúnicos en 3D**: cada anillo se pinta en dos mitades; la de atrás antes de las caras lejanas y la de adelante después de las cercanas (`LibreriaDeSigilos.SistemaDeAnillosAMitad`, `RenderizadorDeSolRunico.EmitRingSystemHalf`, los tres pintores).

## 5. Los anillos de los soles del ataque básico
Las tres estrellas hijas (magnetar, enana blanca y sol muerto) llevan los aros a su tamaño: 2,1, 2,75 y 3,4 veces el cuerpo, contra los 24/31/38 px fijos de antes. Cada aro se parte en su eje mayor: la mitad de atrás se pinta antes del cuerpo y la de adelante después (`AnillosSolaresHijosGlobalProjectile.DibujarArosDetras`, llamado desde el `PreDraw` de cada hija). **La gigante roja no se toca.**

## 6. El brillo por cara y el estallido nuevo
- **La ola de brillo**: en la fase de brillo, las caras se encienden una a una en una ola que recorre la figura (`GeometriaDelX.EncendidoDeCara`, `EncendidoDe`, `ResplandorDe` en las tres geometrías).
- **El estallido** (`Projectiles/Libreria/EstallidoDeLaFigura.cs`, reescrito sin texturas ni polvo): las caras de la figura salen volando como fragmentos que giran, se encogen y pasan de blanco a azul y violeta; encima van el fogonazo blanco, la flor violeta, una cruz de luz de cuatro brazos, 14 rayos, 46 chispas, 10 runas y dos ondas de choque (la segunda, un eco lento).

## 7, 8 y 9. El Arsenal del Grimorio
- Las tres figuras entran en cualquiera de las tres ranuras del arsenal sin necesidad de consagración (`ArsenalDelGrimorio.EsArmaDelArsenal`). Los demás requisitos de las ranuras no cambian.
- Su texto es solo: «Una estrella encerrada con el poder de una entidad desconocida.» y, en la línea siguiente, «Colócalo en el Arsenal del Grimorio desde el altar» (en inglés: «A star enclosed with the power of an unknown entity.» / «Place it in the Grimoire's Arsenal from the altar»).
- En el altar la sección se llama **Arsenal del Grimorio**. Se borró toda mención a «atril» del código y de la localización.
- Renombres internos (no cambian los guardados): la clase `AtrilDelGrimorio` pasa a `ArsenalDelGrimorio`, el campo del alma `Atril` pasa a `Arsenal`. Las claves de guardado son las mismas de antes.

## Arreglos de paso
- `SistemaDeEstelas.Unload` descarga también los recursos del pintor del icosaedro.
- La receta nueva `Efectos.Recetas.EstelaDeRampa` construye una estela degradada a partir de su rampa de colores.

## Lista completa de archivos (git)
- `AethonMod/build.txt` — modificado (6.233)
- `AethonMod/Content/Globals/AlmaEternoGlobalItem.cs` — modificado
- `AethonMod/Content/Globals/AnillosSolaresHijosGlobalProjectile.cs` — modificado
- `AethonMod/Content/Projectiles/Cosmic/EnanaBlancaProyectil.cs` — modificado
- `AethonMod/Content/Projectiles/Cosmic/EstrellaMuertaProyectil.cs` — modificado
- `AethonMod/Content/Projectiles/Cosmic/MagnetarProyectil.cs` — modificado
- `AethonMod/Content/Projectiles/Definitivas/DibujoDelHazDeLaIra.cs` — modificado
- `AethonMod/Content/Projectiles/Definitivas/HazDeLaIraDeUnSerExteriorProyectil.cs` — modificado
- `AethonMod/Content/Projectiles/Grimorio/LineajeDelGrimorio.cs` — nuevo
- `AethonMod/Content/Projectiles/Grimorio/TrioGuiado.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/CuboSolarProyectil.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/DodecaedroSolarProyectil.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/EstallidoDeLaFigura.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/GeometriaDelCuboSolar.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/GeometriaDelDodecaedro.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/GeometriaDelIcosaedro.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/IcosaedroSolarProyectil.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/PintorDelCuboSolar.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/PintorDelDodecaedro.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/PintorDelIcosaedro.cs` — modificado
- `AethonMod/Content/Projectiles/Libreria/ProyectilDeLaLibreria.cs` — modificado
- `AethonMod/Content/Systems/AtaquesCombinadosSistema.cs` — modificado
- `AethonMod/Content/Systems/DiagnosticoPersistenciaSistema.cs` — modificado
- `AethonMod/Content/UI/IUAltarDeOfrendas.cs` — modificado
- `AethonMod/Content/UI/IULibroDelEterno.cs` — modificado
- `AethonMod/Content/VFX/Libreria/Efectos.Recetas.cs` — modificado
- `AethonMod/Content/VFX/Libreria/EstelaPintada.cs` — modificado
- `AethonMod/Content/VFX/Libreria/SistemaDeEstelas.cs` — modificado
- `AethonMod/Content/VFX/LibreriaDeSigilos.cs` — modificado
- `AethonMod/Content/VFX/RenderizadorDeSolRunico.cs` — modificado
- `AethonMod/Content/Weapons/GrimorioEterno.cs` — modificado
- `AethonMod/Content/Weapons/Investigaciones/AtrilDelGrimorio.cs` — renombrado a `ArsenalDelGrimorio.cs`
- `AethonMod/Localization/en-US_Mods.AethonMod.hjson` — modificado
- `AethonMod/Localization/es-ES_Mods.AethonMod.hjson` — modificado
- `CHANGES_v6.233.md` — nuevo
- `INFORME-CONTINUACION-v6.233.md` — nuevo
- `notas_v6233.md` — nuevo (borrador de la nota del release; se publica cuando el arnés esté en verde)
- `PROMPT-PROXIMA-SESION.md` — modificado
- Fuera del repositorio (el espacio de trabajo): `scripts/ola_de_caras_v6233.py`, `scripts/renombra_arsenal_v6233.py`, `scripts/sin_polvo_figuras_v6233.py`, `scripts/comentarios_anillos_v6233.py`, `scripts/il_sobrecargas_v6233.py`, `scripts/il_tipo_v6233.py`.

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
