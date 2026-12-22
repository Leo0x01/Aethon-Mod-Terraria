# Aethon, el Grimorio Eterno — notas de la versión 6.246

- Compilado con tModLoader 2026.09.3.1; código en la rama `wip/v6.240`, publicado en `main` con la etiqueta `v6.246`.
- Archivo `AethonMod.tmod`: 40.301.142 bytes, md5 `714b5677ac7c947b7141c8067e9e1033`.
- Auditorías automáticas: texturas sin fallos y localización completa en inglés y español (408 claves en cada idioma).
- Bancos de pruebas: 507 comprobaciones en 12 bancos, todas en verde.

## Qué cambia en la versión 6.246

Hasta la versión 6.245 las tres fases del dios Aethon Sellado cambiaban los ataques y el número de
tentáculos, pero no tenían un momento propio. Ahora cada fase abre con una coreografía distinta y
cada una exige más al jugador que la anterior. Además, Aethon Recuerdo deja de ser solo un jefe:
el dios lo convoca como su minion.

### Fase 1 — la rueda solar (del 100 % al 67 % de la vida)

Cuando la vida del dios baja al 83 %, el dios pide su ataque de firma una sola vez por pelea. No lo
lanza a mitad de otro ataque: espera a que termine el que está haciendo. Entonces se queda quieto,
carga medio segundo (destello dorado en la pantalla y un sonido) y lanza ocho abanicos de cinco rayos
solares, cuarenta rayos en total, que giran de un abanico al siguiente persiguiendo al jugador. Cierra
con dos haces solares seguidos. Al terminar vuelve al ataque que había interrumpido y el ciclo normal
sigue; la rueda no se repite aunque la vida vuelva a bajar.

### Fase 2 — el recuerdo convocado (del 66 % al 34 %)

Al entrar en la fase 2, después del cine de la fase y de que nazcan los tentáculos, el dios frena su
avance, levanta una columna de polvo dorado y trae a un Recuerdo del dios. Ese recuerdo es una copia
pequeña de Aethon Recuerdo con el 8 % de la vida del dios. No es un jefe: no tiene corona ni barra de
jefe, no suelta botín y no cuenta como jefe vencido. Da vueltas alrededor del dios (no persigue al
jugador por su cuenta) y cada dos segundos y medio lanza cinco pernos dorados hacia el jugador.

### Fase 3 — el frenesí y el duelo (del 33 % al final)

Al terminar el rugido de entrada de la fase 3, el dios desata al recuerdo: sus andanadas pasan a
siete pernos cada segundo y medio y apuntan a donde el jugador va a estar, no a donde está. Si el
recuerdo ya había muerto, vuelve a nacer directamente en frenesí. Cuando el jugador lo mata, el dios
lo siente: se detiene tres segundos con la pantalla temblando (el duelo) y luego retoma la pelea. Si
el recuerdo muere mientras el dios ejecuta su ataque definitivo, el dios se espera a que termine ese
ataque y entonces se detiene. Sin el rugido el recuerdo no vuelve a nacer solo, y si el dios muere, el
recuerdo muere con él.

### Lo que no cambia

Todo lo de la versión 6.245 sigue igual: los dos relojes del hambre ligados (el porcentaje que ve el
jugador y el reloj interno de probabilidad, por debajo del 5 % hasta el 90 %, cinco puntos más por
cada punto del 91 al 99 y disparo inmediato al 100 %), la saciedad del libro al ganar una oleada, el
botín de Aethon Sellado para cada jugador, y cada grimorio con su propia hambre, su propia barra y
sus propios requisitos.

## Cómo se probó antes de publicar

Un servidor dedicado sin pantalla peleó contra el dios con un muñeco y midió cada momento, tic por tic.

| Banco de pruebas | Comprobaciones | Bien | Mal | Resultado |
|---|---|---|---|---|
| llegada240 | 118 | 118 | 0 | VERDE |
| definitivo238 | 75 | 75 | 0 | VERDE |
| figuras233 | 47 | 47 | 0 | VERDE |
| recuerdo222 | 23 | 23 | 0 | VERDE |
| guardado | 17 | 17 | 0 | VERDE |
| vidadios | 3 | 3 | 0 | VERDE |
| red | 11 | 11 | 0 | VERDE |
| vacio | 5 | 5 | 0 | VERDE |
| densidad | 19 | 19 | 0 | VERDE |
| cima244 | 82 | 82 | 0 | VERDE |
| hambre245 | 81 | 81 | 0 | VERDE |
| fases246 | 26 | 26 | 0 | VERDE |

El banco `fases246` midió, en este orden: la rueda solar se pide al 80 % de vida y nace al terminar el
ataque en curso; el dios no se mueve durante la rueda; nacen cuarenta rayos y dos haces; después el
ciclo sigue y la rueda ya no se pide; al 60 % entra la fase 2 y nace un solo Recuerdo del dios, sin
corona, con 4.170.880 de vida (el 8 % de un dios de 52.136.000), obediente a ese dios; orbita a unos
223 píxeles del dios y lanza pernos; al 30 % entra la fase 3 y el recuerdo entra en frenesí; su muerte
abre un duelo de 180 t con el dios quieto y sin sumar una victoria al cazador de jefes; sin rugido no
renace; y muere junto al dios. Excepciones del servidor en la lista: 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0.

## Lo que todavía falta

- La prueba real con dos clientes de juego conectados a un mismo servidor no está hecha. Los
  parámetros de arranque ya están confirmados (`-join`, `-player`, `-port`) y el plan está escrito en
  el informe de continuación; falta ejecutarla.
- El equilibrio de daño de las tres coreografías se probó contra un muñeco que no se mueve, no contra
  una persona. Los números (daño de los rayos, vida del recuerdo, duración del duelo) están separados
  en constantes del código para ajustarlos con facilidad.
- Las ondas de cambio de fase todavía no existen: el dios anuncia cada fase con un aviso de pantalla y
  un temblor, pero sin un grito que recorra el mapa. Queda para la versión siguiente.

## Instalación

1. Cierra el juego.
2. Copia `AethonMod.tmod` a la carpeta `Mods` de tModLoader, reemplazando el anterior.
3. Abre el juego y comprueba en la lista de mods que dice la versión 6.246.

En multijugador, el servidor y todos los jugadores deben tener esta misma versión (mismo md5).
