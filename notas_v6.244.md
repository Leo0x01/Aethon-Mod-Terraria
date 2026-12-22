# v6.244 — LA CIMA 120 Y EL DIOS SELLADO

Versión cerrada el 22 de diciembre de 2026. Compilada con tModLoader
2026.09.3.1: 0 errores, 0 warnings. Archivo `AethonMod_v6.244.tmod` ·
40.295.069 bytes · md5 `3f19fb1f206bcf514aab1831f4f6714f`.

**Estado de la verificación (leer primero).** Sobre este binario están en
verde el banco nuevo `cima244` (78 comprobaciones, 78 BIEN, 0 MAL, 0
excepciones ajenas), la auditoría de texturas y la paridad de
localización. **Falta correr sobre este mismo binario la lista completa de
diez bancos** (`bash tools/repite_bancos_v6244.sh`, unos 70 minutos); por
eso la Release de GitHub se publica después de esa lista y no antes. Si
algún banco sale rojo, se corrige y el md5 de arriba cambia.

## 1. La cima del despertar (120) se paga con Aethon Sellado

La última puerta del camino del despertar (nivel 120) ya no se paga con el
jefe de Aethon Recuerdo: ahora se abre con **dos victorias sobre Aethon
Sellado**. La puerta 100 (tres victorias sobre Aethon) no cambia.

Para que eso funcione en multijugador, donde los clientes no ejecutan la
muerte de los jefes, cada cazador guarda su propio contador de victorias
sobre el dios (`VecesAethonSellado`, en su archivo de jugador) y el
servidor se lo envía a su dueño tras cada victoria (mensaje 21 de EcoRed).

## 2. El botín del dios

Al morir Aethon Sellado por daño, su botín son las tres **geometrías
solares** (Cubo, Icosaedro y Dodecaedro), la mascota de luz **Pequeño
Recuerdo de Aethon** y la montura **Andar Estelar**.

- Las geometrías y la mascota van a cada jugador presente, **solo lo que le
  falte**: quien ya lleva su Cubo no recibe otro. Quien cayó durante la
  pelea también recibe su parte; le espera donde cayó.
- La montura nace una sola vez por victoria, para el jugador al que el dios
  miraba en el instante del estallido, y solo si no la lleva ya.
- Si la presa cae y el dios se disuelve sin morir, no hay botín: la derrota
  no es una victoria (regla de la v6.241, sin cambios).

## 3. Aethon Recuerdo deja de ser un jefe

El único jefe es Aethon Sellado. Las tres formas de Aethon Recuerdo
(Recuerdo, Recuerdo Completo y Recuerdo Oscuro) ya no muestran icono de
jefe ni barra de vida. Su código, su combate, su botín, su entrada en la
crónica y la puerta 100 siguen intactos: el jefe se guarda en el mod para
usarlo más adelante en otra cosa.

## 4. Dos Eternos se cruzan (solo ambiente)

En multijugador, cuando dos jugadores que llevan un Grimorio Eterno se
acercan a 40 tiles o menos por primera vez en ese mundo, el servidor
escribe en el chat normal de Terraria un pequeño diálogo de cinco líneas
en el que cada uno cuenta su avance: cuántos jefes tiene en su crónica, en
qué nivel de despertar va su libro y cuántos recuerdos ha devorado, más
dos curiosidades (puertas de caza pagadas y victorias sobre el dios
sellado). Cada cifra sale del libro de su propio dueño. **No cambia nada
en el juego**: los grimorios no se sincronizan ni se prestan nada. El
diálogo ocurre una vez por pareja de jugadores y mundo.

## 5. Corrección encontrada por el banco de pruebas

El aviso privado de «has recibido la montura» intentaba hablarle a una
ranura de jugador que ya no tenía conexión y el servidor anotaba una
excepción. Ahora, si el jugador no está conectado, no se intenta el aviso.

## Qué se verificó

- Compilación: 0 errores, 0 warnings.
- Banco nuevo `cima244` (las cinco piezas del botín, el reparto con uno,
  dos y tres jugadores, quien cayó en la pelea, la derrota sin botín, el
  Recuerdo sin corona, los relojes de caza por la red real de mensajes y
  el diálogo de los Eternos con su guardado en el mundo):
  **78 comprobaciones · BIEN 78 · MAL 0 · excepciones ajenas: 0**.
- Auditoría de texturas: FALLOS: 0. Paridad de localización: FALLOS: 0
  (407 claves en español y en inglés).
- **Pendiente sobre este binario:** los nueve bancos de regresión de
  siempre (llegada240, definitivo238, figuras233, recuerdo222, guardado,
  vidadios, red, vacio, densidad).
