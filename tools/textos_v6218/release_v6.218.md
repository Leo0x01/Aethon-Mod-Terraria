## Qué es la v6.218

La versión de la auditoría. Se revisó el mod entero para detectar errores —barridos automáticos del código, lectura del código compilado del juego y un arnés que prueba el mod sin abrir el juego— y se corrigieron los cinco errores que la revisión pudo reproducir. Los cinco están en dos sitios: lo que el mod guarda y lo que viaja por red en multijugador.

## Los cinco errores corregidos

1. **El aviso del plato arrojado no llegaba al servidor.** Al arrojar algo delante del grimorio, tu cliente avisa al servidor para que marque ese objeto como tuyo. El servidor no sabía qué hacer con ese aviso: leía un byte, dejaba los otros 19 sin leer y el objeto no quedaba marcado.
2. **El poder devorado no llegaba al cliente.** El festín del portador (las esencias corruptas comidas, la experiencia, el despertar y las esencias) viajaba sin el byte del destinatario. El cliente dejaba 80 de 82 bytes sin leer y leía ceros en todo.
3. **La dádiva de la caída reventaba en el cliente.** El receptor leía un byte de más; el registro del mod anotaba una excepción de fin de flujo y la marca de «recibido» no quedaba puesta.
4. **La poción consagrada perdía su doble.** Al consagrar una poción se dobla su vida o su maná y la duración de su efecto, pero al cargar la partida o al recibir la poción por red volvía a ser la de siempre (100 en lugar de 200; 28 800 ticks de efecto en lugar de 57 600).
5. **El aviso de los anillos se repetía en cada partida.** La marca de «ya vio el aviso» de la Forma Eterna se leía al cargar, pero nadie la guardaba; tampoco viajaba por red.

## Lo que la auditoría encontró y no se tocó

- **El incremento del grimorio en la vida del dios siempre suma 0.** Aethon Sellado lo calcula con el jugador que tiene como objetivo en el instante en que nace, y en ese instante aún no tiene objetivo. Corregirlo sube la vida del jefe según tu progreso: es una decisión de balance, así que queda anotada.
- **Tres cosas de texto.** La ventana «El Cielo del Despertar» titula su escalera «los 100 peldaños» y dibuja 120. Quedan en el archivo de textos ocho avisos y un título de la Forma Eterna «por nivel» que el juego ya no muestra. Y tres textos dicen que Aethon tiene diecisiete ojos, mientras el jefe y el escuadrón tienen once.

## Cómo se verificó

- Compilación sin errores. El archivo es `AethonMod_v6.218.tmod`, de {size} bytes, con md5 `{md5}`.
- Seis bancos del arnés contra esa compilación, todos sin violaciones: guardado, red, vacío, dash y órbita, Rayo Concentrado y montura. Los bancos de guardado y de red fallaban contra la compilación sin corregir (7 y 3 violaciones) y pasan con esta.
- Los informes del arnés, antes y después, viajan en el paquete de la versión.

## Los límites

El multijugador se probó dentro de un solo servidor sin cabezas: los paquetes que emite el mod de verdad se entregan a su receptor de verdad, pero no hubo dos equipos conectados. El arnés tampoco prueba el teclado físico.
