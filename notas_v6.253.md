# Notas de la versión 6.253

- tModLoader 2026.10.3.1 · rama `main` · versión 6.253
- Archivo entregado: `AethonMod.tmod`, md5 `f563bcf35e227f1f1d5e33fb34ad034e`
- Compilación oficial: 0 errores y 0 avisos
- Bancos de la casa: contra esta compilación, en verde: menu250 35/35 **más su sonda de la carga 3/3** (la puerta, por primera vez probada en la real), carta252 15/15, pelea251 19/19 y definitivo238 80/80; y contra la 0.6.255 de la prueba: menu250 35/35 con la misma sonda 3/3, carta252 15/15, prueba06251 4/4, pelea251 19/19 y definitivo238 80/80.
- Versión de prueba: `AethonModPrueba` 0.6.255 (hereda esta versión), publicada aparte como pre-release
- Publicación en GitHub: etiqueta `v6.253` en la rama `main`, con el `.tmod` y su md5 en el release

## Qué cambia en la versión 6.253

La carta de hoy trae el registro del jugador (`client.log` del 25/12/2026): nueve errores. Seis son
«Excepción silenciosa» seguidas mientras los mods cargaban — cuatro `IndexOutOfRangeException` en
`Item.SetDefaults`, una `KeyNotFoundException` en `UnloadedGlobalItem` y una `NullReferenceException`
en `Main.LoadItem` — y las tres restantes son el error «El espacio de nombres y el nombre de la
carpeta no coinciden» al cargar un «AethonMod v1.0» desde una carpeta local, que desactivó los mods
y marcó la instalación de Steam como corrupta. Las dos familias tienen cura distinta, y las dos
quedan cubiertas.

### La puerta de la carga llega a la versión real

- **El diagnóstico.** Las seis excepciones nacían todas en el mismo sitio: el lector del fondo del
  menú (el que abre los personajes guardados para saber quién posee el grimorio) intentaba abrirlos
  MIENTRAS tModLoader todavía cargaba los mods. El menú se dibuja en el hilo principal y la carga va
  en paralelo: un personaje con objetos de otros mods se abría antes de que esos objetos existieran,
  y tModLoader registra cada excepción que se lanza dentro de `Player.LoadPlayer`, aunque su propio
  código las recoja y el juego siga en pie. El registro lo enseñó con la 6.250 instalada.
- **La cura existía — pero sólo en la versión de prueba.** La 0.6.253 (la de prueba del 25/12)
  estrenó la puerta de la carga: no abrir ningún personaje hasta que la carga termina, con una sonda
  al campo interno `isLoading` de tModLoader y una red de respaldo en el `PostSetupRecipes` del
  sistema. Pero la puerta **nunca se portó a la versión real**: la 6.252 la reclamaba en su LEEME y
  no la traía. Esta versión la porta entera (el `MenuDelEterno.cs` de la real y el de la prueba son
  ahora el mismo archivo): con la real instalada, esas seis excepciones mueren igual que con la
  prueba.
- **La sonda de la carga, en el arnés común.** El banco que prueba la puerta (menu250) gana sus tres
  comprobaciones de sonda también contra la real: durante la carga el lector dice que los mods se
  están cargando; cinco lecturas durante la carga no leen a nadie (nada queda marcado como leído sin
  datos, y el registro de la casa no suma fallos); y tras la carga el personaje guardado jugando se
  lee entero. La sonda pasó de vivir sólo en la variante del arnés de la prueba al arnés común, así
  que las dos versiones la corren.

### El error del espacio de nombres, documentado y con cura

- **Qué pasó.** Al final del registro, un «AethonMod **v1.0**» (¡una versión que no existe en el
  repo: la fuente local de `ModSources\AethonMod` del jugador es una vieja plantilla v1.0!) falló al
  cargar con «El espacio de nombres y el nombre de la carpeta no coinciden». tModLoader desactivó
  los mods y marcó la instalación como corrupta en Steam (se repara con *Verificar archivos*).
- **La cura, a mano.** Nada de esto hace falta para jugar — el `.tmod` de la publicación se copia a
  la carpeta `Mods` y ya está. Para compilar desde el juego: ejecutar `ACTUALIZAR-FUENTE.bat`, que
  borra la carpeta `ModSources\AethonMod` del equipo y copia la del repo (la buena), o borrarla a
  mano y recompilar. La tabla de solución de problemas de `COMPILACION.md` trae ahora esta fila
  con el síntoma exacto, y el `.bat` ya no enseña un número de versión de hace meses como ejemplo.
- **La versión no es culpa del juego.** El jugador tenía la 6.250 instalada mientras la publicación
  más reciente era la 6.252: al actualizar el `.tmod` de la publicación, las seis excepciones del
  menú desaparecen con esta puerta; la del espacio de nombres desaparece con la carpeta limpia.

### Lo que no cambia

Todo lo demás es la 6.252: el ciclo día/noche del menú, las sombras de página de la caza, el velo
centrado, la cinemática única, la bruma de cada ira, los recuerdos cazadores, la visita del juez y
los mensajes a la mente. La 0.6.255 de la prueba hereda esta versión; su código ya traía la puerta
desde la 0.6.253, así que su cambio es sólo la versión, la fila de su historial y esta documentación.

## Cómo se probó

Contra los `.tmod` compilados de esta versión (0 errores y 0 avisos), en el servidor dedicado del
arnés de la casa: la sonda de la carga corrió por primera vez contra la versión real (sus tres
comprobaciones dentro del banco del menú), y los bancos del menú, de la carta, de la pelea y del
definitivo quedaron en verde sobre las dos versiones.
