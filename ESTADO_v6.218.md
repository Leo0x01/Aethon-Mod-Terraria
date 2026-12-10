# ESTADO v6.218 — LA AUDITORÍA (10 de diciembre de 2026)

La carta: «Continua con el proyecto y termina el trabajo para subir a github y has una auditoria para detectar errores, además dame ideas de como se podría continuar o que se podría agregar siguiendo el contexto del proyecto y lore del mismo»

**Qué se hizo.** Una auditoría del mod para detectar errores: barridos automáticos del código fuente, lectura del código compilado de tModLoader 2026.09.3.1 para saber cómo se comporta de verdad el motor, y dos bancos nuevos del arnés (guardado y red) que reproducen cada sospecha contra el mod compilado. Se corrigieron los cinco errores que se pudieron reproducir; todos están en lo que el mod guarda o en lo que viaja por red.

## 1 — El aviso del plato arrojado llega al servidor

Cuando el portador arroja algo delante del grimorio, su cliente avisa al servidor con el mensaje MsgTiro para que el servidor marque ese objeto como arrojado por el jugador. El repartidor de mensajes del mod (ShardSyncSystem.HandlePacket) no tenía caso para ese mensaje: el servidor leía el byte del destinatario, no sabía qué hacer con el resto y dejaba 19 de los 20 bytes sin leer; el objeto no quedaba marcado. Ahora el repartidor entrega el mensaje a EcoRed.Recibir, igual que a los demás.

## 2 — El poder devorado llega al cliente

El festín del portador (MsgDevoracion: las esencias corruptas comidas, la experiencia, el despertar y las esencias) viajaba del servidor al cliente sin el byte del destinatario que la doble puerta del receptor lee siempre. El cliente gastaba en esa puerta el primer byte de los datos y luego intentaba leer lo que ya no estaba: quedaban 80 de 82 bytes sin leer y el poder leído era 0 (también la experiencia, el despertar y las esencias). Ahora el emisor escribe el número del portador antes de los datos.

## 3 — La dádiva de la caída ya no revienta en el cliente

El receptor de MsgTomarCaida volvía a leer un byte de destinatario que la doble puerta ya había consumido. Con un paquete de 2 bytes (tipo y destinatario) el cliente intentaba leer un tercero: el registro del mod anotaba una excepción de fin de flujo (EndOfStreamException) y la marca de libro recibido (CaidaRecibida) no quedaba puesta. Se quitó esa lectura de más.

## 4 — La poción consagrada conserva su doble

Al consagrar una poción en el Altar de la Consagración el mod dobla su vida o su maná y la duración de su efecto. Ese doble no forma parte de lo que el juego guarda en el ítem: al cargar la partida y al recibir el ítem por red, la poción volvía a ser la de siempre (100 de vida en lugar de 200, 100 de maná en lugar de 200 y 28 800 ticks de efecto en lugar de 57 600). Ahora, al cargar y al recibir por red, el mod vuelve a doblar la poción consagrada.

## 5 — El aviso de los anillos no se repite en cada partida

La marca de «ya vio el aviso de los anillos» de la Forma Eterna se leía al cargar la partida, pero nadie la guardaba, así que el aviso volvía a salir en cada partida; tampoco viajaba por red. Ahora se guarda con el estado del Grimorio del Eterno (clave almaAnillosAviso) y viaja en la versión 6 de su mensaje.

## Lo que la auditoría encontró y no se tocó

**El incremento del grimorio en la vida del dios.** AethonSelladoMotorDivino.ApplyDifficultyAndPlayerScaling suma a la vida máxima del dios el incremento que da el grimorio del jugador que el dios tiene como objetivo. Lo hace al nacer, y en ese instante el dios aún no tiene objetivo (su objetivo es el número 255, el de «nadie»): el incremento siempre suma 0. La función que calcula la vida total devuelve 52 136 000, 55 860 000 o 292 600 000 según la dificultad, y en los tres casos sin ese incremento. Corregirlo sube la vida del jefe según el progreso del jugador: es una decisión de balance y queda para una letra siguiente.

**Tres cosas de texto.** (1) La ventana «El Cielo del Despertar» titula su escalera «LA ESCALERA — los 100 peldaños» y dibuja 120 filas (DespertarGrimorio.NivelMax = 120); el propio código de la ventana anota que ese número nunca más debe ir fijo en el texto. (2) Los avisos Despertar.HitoPieza1 a HitoPieza8 y HitoManifestacion describen la Forma Eterna construida por nivel (de 200 a 1000, en ocho piezas); el juego ya no los muestra: la Forma Eterna se construye en el Despertar 101 a 120, en doce partes. (3) Tres textos dicen que Aethon tiene diecisiete ojos (el bestiario de Aethon Sellado, Pergamino.LoreAethon2 y Pergamino.LoreV_ElSellado); el jefe y el escuadrón tienen once (AethonSellado.OJOS = 11, CetroDagasEterno.TechoOjos = 11) y otros cuatro textos dicen «once ojos». Los tres son decisiones de letra, no de código.

## Cómo se verificó cada corrección

* Compilación: `bash tools/build_v6210.sh` → 0 errores; .tmod de 28165811 B, md5 f9990bfe94d9bb3fd1b6e995f5d0a831.

* `guardado` — lo que el mod guarda vuelve íntegro al cargar y al viajar por red: VIOLACIONES 0 · FALLOS de la casa 0 · excepciones en el log del servidor 0 · líneas BIEN 17 · MAL 0.

* `red` — lo que un mensaje escribe es exactamente lo que su receptor lee: VIOLACIONES 0 · FALLOS de la casa 0 · excepciones en el log del servidor 0 · líneas BIEN 11 · MAL 0.

* `vacio` — Aethon Sellado y Aethon Recuerdo son inmunes a la quemadura del vacío: VIOLACIONES 0 · FALLOS de la casa 0 · excepciones en el log del servidor 0 · líneas BIEN 0 · MAL 0.

* `mbanco` — el dash y la órbita de los ojos: VIOLACIONES 0 · FALLOS de la casa 0 · excepciones en el log del servidor 0 · líneas BIEN 0 · MAL 0.

* `rc2` — una activación del ataque 20 = UN Rayo Concentrado: VIOLACIONES 0 · FALLOS de la casa 0 · excepciones en el log del servidor 0 · líneas BIEN 0 · MAL 0.

* `montura` — el reloj del buff de la montura baja como en un cliente: VIOLACIONES 0 · FALLOS de la casa 0 · excepciones en el log del servidor 0 · líneas BIEN 0 · MAL 0.


El código de los dos bancos nuevos y sus informes están en `tools/arnes_v6218/`; los informes de la corrida contra la compilación sin corregir, en `tools/arnes_v6218/evidencias/` (archivos `v6218_guardado_antes_informe.txt` y `v6218_red_antes_informe.txt`).


**Los límites.** El multijugador se probó dentro de un servidor dedicado sin cabezas: el arnés pone un conector falso donde el juego pone el del cliente, entrega a los receptores de verdad del mod los paquetes que emiten los emisores de verdad del mod y exige que se lean todos los bytes; no hubo dos equipos conectados. El teclado físico tampoco se prueba: los toques se inyectan en los disparadores del propio mod.

