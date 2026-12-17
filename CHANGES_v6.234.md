# v6.234 — LOS CAMBIOS

Compilada con **0 errores y 0 advertencias** (con los fuentes definitivos de esta versión). **El banco del arnés de esta versión NO está escrito ni corrido** (ver el informe de continuidad): es lo que falta antes de publicar la Release.

La carta de esta versión trajo tres puntos: la estrella del libro no seguía al cursor, el daño de la Ira no llegaba a los bordes del haz, y la Ira de un Ser Exterior de Aethon Sellado debía ser un **ataque definitivo** con las geometrías y una animación propia.

## 1. La estrella del libro obedece al cursor
La inteligencia del grimorio («Seguir al cursor», que se elige en el altar y se abre al despertar 120) manda ahora sobre la estrella básica. El guía de proyectiles (`TrioGuiado`) solo abrazaba proyectiles «friendly» y la estrella del libro nace sin esa marca a propósito (su daño es 100 % manual), así que quedaba suelta; además su propia IA seguía cazando a la presa y peleaba contra el puntero. Ahora el guía deja pasar a la estrella del libro, la estrella deja de cazar mientras vuela al cursor (le pregunta el albedrío a su guía) y el puntero manda.

## 2. El daño de la Ira llega a los bordes del haz
Una sola regla para el haz del grimorio (`ActividadDelLaser`: una curva para las siete capas y para la colisión):
- el daño cubre el **cuerpo entero** del plasma que se dibuja (el 100 % del semiancho de la tira; la v6.233 lo había recortado al 60 %);
- sin holguras: el haz hiere a la caja del enemigo que **lo toca** (la caja proyectada sobre los ejes del haz), no al centro ni a un círculo holgado;
- el largo que hiere es el mismo con el que se dibuja.

**Pendiente (punto 2b):** aplicar la misma regla de borde a la Ira de los jefes por librería (`ConductaIraDelJefe` todavía hiere con un cono de 0,28 rad) y re-correr el banco `densidad`.

## 3. EL ATAQUE DEFINITIVO DE AETHON SELLADO
La Ira de un Ser Exterior ya no es un rayo suelto al cambiar de fase: es **un ataque definitivo de diez fases** (`AethonSelladoDefinitivo.cs`), con las tres geometrías dentro. Sale en los umbrales de vida (66 % y 33 %), **como máximo dos por pelea** y con **1500 ticks (25 s) de enfriamiento** entre uno y otro; si toca en mal momento, espera su hueco. La Ira suelta del umbral y las dos Iras del rebaño murieron.

| Fase | Duración | Lo que pasa |
| --- | --- | --- |
| Preparación | 90 t | Aethon se coloca en el centro; la cámara queda fija en él. |
| Cerco | 60 t | Cuatro haces nacen en los bordes de la pantalla y encierran al jugador (no puede salir del rectángulo). |
| Ojos | 150 t | Los once ojos miran hacia abajo, disparan sus rayos y crean el cubo con una animación; hieren donde convergen. |
| Cubo · Dodecaedro · Icosaedro | 370 t cada una | La figura rota en el centro, Aethon se oculta detrás y llueven runas en órbita horaria (3 cada 6 t) que obligan a volar alrededor; la figura brilla, hace un barrido largo horario (360° en 150 t) y otro corto al revés (90° en 45 t), y implosiona en la siguiente. |
| Explosión | 150 t | Al empezar salen cuatro haces especiales que giran dos a dos en sentidos opuestos; a los 90 t estalla del todo y desaparecen todos los haces y runas. |
| Cámara | 45 t | La cámara vuelve a la normalidad. |
| Grimorio | 210 t | El grimorio persigue al jugador, las sombras de la página lo aprisionan y le lanza una Ira que lo deja en 1 de vida (nunca lo mata). |
| Aturdido | 120 t | Los 2 segundos de la carta: el dios vuelve a sangrar y luego sigue la coreografía normal. |

Cada fase dura exactamente su constante (el reloj de cada fase va de 0 a duración − 1): el definitivo completo dura 1845 ticks (30,75 s).

- **El haz nuevo — el Barrido del Universo** (`VFX/Libreria/ConductasDelUniverso.cs`, `PerfilDeHaz.Universo()`): su fondo es el mismo universo de las caras de las figuras (el espacio y las estrellas, con su paralaje), pintado por `Efectos.Conducto.CapaUniverso`. Son cuatro conductas: la vuelta larga, la vuelta corta, el cerco y el estallido.
- **La lluvia**: `RunaOrbitanteDelSelloProyectil`, runas del sello que giran en sentido horario alejándose del centro.
- **La Ira final** (`HazDeLaSentenciaFinalProyectil`): se dibuja como la Ira del jefe pero no puede herir (al jugador ya lo dejó en 1 de vida el encendido).
- **El jugador preso** (`Players/JugadorPresoDelDefinitivo.cs`): mientras vive el cerco no sale del rectángulo, y durante el aprisionamiento apenas se mueve.
- **En red**: la fase, el reloj, los usos, el ancla, el cerco y la sentencia pendiente viajan en `SendExtraAI`; los clientes guardan el daño de contacto del dios y lo devuelven al acabar (el daño de contacto no viaja en la red de Terraria).
- **El dios es de hierro** durante todo el definitivo; solo aturdido vuelve a recibir daño.
