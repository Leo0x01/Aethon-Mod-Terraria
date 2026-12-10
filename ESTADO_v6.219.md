# ESTADO v6.219 — LA AUDITORÍA (10 de diciembre de 2026)

La carta: «Vida de Aethon Sellado: el incremento del grimorio siempre suma 0… son 120… Textos de la Forma Eterna… Los ojos de Aethon: tres textos dicen diecisiete; el jefe y el escuadrón tienen once» — los cuatro pendientes de la auditoría v6.218, resueltos.

**Qué se hizo.** Una auditoría del mod para detectar errores: barridos automáticos del código fuente, lectura del código compilado de tModLoader 2026.09.3.1 para saber cómo se comporta de verdad el motor, y dos bancos nuevos del arnés (guardado y red) que reproducen cada sospecha contra el mod compilado. Se corrigieron los cinco errores que se pudieron reproducir; todos están en lo que el mod guarda o en lo que viaja por red.

## 1 — La vida del dios crece con el grimorio

El incremento del grimorio en la vida de Aethon Sellado vivía en el gancho ApplyDifficultyAndPlayerScaling, y ese gancho NUNCA corría: vanilla solo lo invoca desde NPC.ScaleStats, que se retira al primer vistazo para un NPC de mod que no es townNPC ni lleva el flag del set de vanilla (verificado en el IL del motor). La vida nacía SIEMPLE en la tabla desnuda (52.136.000 en mundo normal), con incremento presente o ausente. Ahora el incremento se suma en VidaTotalDeidad — que SetDefaults ejecuta al nacer — tomando al portador con MÁS Despertar conectado (la regla de vanilla para elegir a quién desafiar). Sin grimorios en la sala, la vida sigue siendo la tabla. El banco «vidadios» del arnés lo mide tres veces: sin grimorio (la tabla exacta), con un grimorio de Despertar 60 (la tabla + (vida+maná)×defensa÷despertar) y con dos portadores (coge al de más Despertar).

## 2 — La escalera dice 120

La ventana «El Cielo del Despertar» dibuja los NivelMax = 120 peldaños del Despertar y su título decía «LA ESCALERA — los 100 peldaños». El título lleva ahora {1} = el número de peldaños de verdad, la misma regla que ya usaba la línea «Despertar {0}/{1}» («nunca más un 100 duro»). Corregido en es-MX, es-ES y en-US, y el código de la ventana pasa el número con el texto.

## 3 — Los avisos de la Forma Eterna, vivos y con las puertas de verdad

Los avisos HitoPieza1 a HitoPieza8 y HitoManifestacion describían una Forma Eterna «por nivel» (200 a 1000, en ocho piezas) que el juego ya no construía y nadie mostraba. Se reescriben para la escalera de verdad — las partes se construyen en el Despertar 101 a 111 (LA ESCRITURA, EL PRIMER ANILLO… EL MANTO), los anillos de soles rúnicos se encienden en el 112 (clave nueva HitoAnillos) y la 12ª parte con LA MANIFESTACIÓN es el 120 — y se enchufan al interruptor ClaveHito, que las puertas 101 a 120 tenían a null: ahora cada puerta de la Forma Eterna anuncia lo que entrega. Tres idiomas.

## 4 — Once ojos, diecisiete universos

Tres textos decían que Aethon tiene diecisiete ojos; el jefe y el escuadrón tienen once (OJOS = 11, la letra). Las dos cuentas se separan en los tres idiomas: once ojos en la corona — los once finales que Aethon no alcanzó a devorar del todo — y diecisiete universos comidos, seis de ellos enteros, sin funeral. Los textos: el bestiario de Aethon Sellado, Pergamino.LoreAethon2 y Pergamino.LoreV_ElSellado.

## Lo que la auditoría encontró y no se tocó

**La v6.218 sigue siendo la auditoría publicada.** Los cinco errores de guardado y de red que la v6.218 corrigió no se tocan; esta versión solo cierra los cuatro pendientes que aquella dejó anotados.

## Cómo se verificó cada corrección

* Compilación: `bash tools/build_v6210.sh` → 0 errores; .tmod de 28166563 B, md5 876c2a82c337bbcd47e6d1ba33459b06.

* `vidadios` — la vida del dios crece con el grimorio del portador con más Despertar: VIOLACIONES ? · FALLOS de la casa ? · excepciones en el log del servidor 0 · líneas BIEN 0 · MAL 0.

* `guardado` — lo que el mod guarda vuelve íntegro al cargar y al viajar por red: VIOLACIONES 0 · FALLOS de la casa 0 · excepciones en el log del servidor 0 · líneas BIEN 17 · MAL 0.

* `red` — lo que un mensaje escribe es exactamente lo que su receptor lee: VIOLACIONES ? · FALLOS de la casa ? · excepciones en el log del servidor -1 · líneas BIEN 0 · MAL 0.

* `vacio` — Aethon Sellado y Aethon Recuerdo son inmunes a la quemadura del vacío: VIOLACIONES ? · FALLOS de la casa ? · excepciones en el log del servidor -1 · líneas BIEN 0 · MAL 0.

* `mbanco` — el dash y la órbita de los ojos: VIOLACIONES ? · FALLOS de la casa ? · excepciones en el log del servidor -1 · líneas BIEN 0 · MAL 0.

* `rc2` — una activación del ataque 20 = UN Rayo Concentrado: VIOLACIONES ? · FALLOS de la casa ? · excepciones en el log del servidor -1 · líneas BIEN 0 · MAL 0.

* `montura` — el reloj del buff de la montura baja como en un cliente: VIOLACIONES ? · FALLOS de la casa ? · excepciones en el log del servidor -1 · líneas BIEN 0 · MAL 0.


El código de los dos bancos nuevos y sus informes están en `tools/arnes_v6219/`; los informes de la corrida contra la compilación sin corregir, en `tools/arnes_v6219/evidencias/` (archivos `v6219_guardado_antes_informe.txt` y `v6219_red_antes_informe.txt`).


**Los límites.** El multijugador se probó dentro de un servidor dedicado sin cabezas: el arnés pone un conector falso donde el juego pone el del cliente, entrega a los receptores de verdad del mod los paquetes que emiten los emisores de verdad del mod y exige que se lean todos los bytes; no hubo dos equipos conectados. El teclado físico tampoco se prueba: los toques se inyectan en los disparadores del propio mod.

