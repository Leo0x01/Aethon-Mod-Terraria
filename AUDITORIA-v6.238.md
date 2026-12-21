# AUDITORÍA de la v6.238 — Aethon Sellado y el Grimorio del Eterno

Lectura de código, sin ejecutar el juego. Cada hallazgo se marca según quién lo comprobó: **[verificado]** lo releí yo en las líneas citadas; **[revisor]** lo encontró un revisor de código y yo no lo he vuelto a comprobar; **[medido]** lo ejecutó el banco del arnés.

## Cobertura

Leídos completos: la pelea de Aethon Sellado (11 archivos, 9 627 líneas, más 3 de apoyo), el grimorio y sus sistemas (13 archivos, 13 368 líneas), la cadena de entrega de objetos (9 archivos), `EcoRed.cs` y los 22 pares de guardado/carga y red. Muestreados: el resto. El mod tiene 541 archivos y 227 022 líneas: **esto no es una lectura línea a línea de todo el mod**; los proyectiles cósmicos, las armas definitivas, los jefes distintos de Aethon Sellado y la interfaz del libro quedan fuera salvo muestreo.

Los cuatro informes del revisor, con la cita de código de cada hallazgo, están en los anexos `AUDITORIA-anexo-A_sellado.md`, `-B_grimorio.md`, `-C_persistencia.md` y `-D_items.md`.

## 1. La Llegada y la Tinta (lo que motivó esta versión)

| # | Hallazgo | Estado |
| --- | --- | --- |
| 1 | La Tinta de la Llegada solo llegaba dentro de la Bolsa de la Cría, y el kit que la trae se entrega solo en partida de un jugador (`JugadorDePruebas.OnEnterWorld`). En multijugador no llega. | [verificado] Corregido en v6.240 entregándola al entrar |
| 2 | Con el altar, la pendiente queda a 130 px del libro y la ventana de apagado era de ±64 px: sobrevivía a la toma y nacía un libro fantasma. | [medido: 1 fantasma a los 71 ticks en la v6.238; 0 en la v6.240] |
| 3 | El altar solo se intentaba en la columna del punto y hacia arriba. | [medido: falla en escalones en la v6.238; colocado en la v6.240] |
| 4 | El destino de la bruma depende solo de `ai[1]/ai[2]`; si llega a cero, el libro nace en `(0, -81)`, la esquina del mundo. En el servidor del arnés el `ai` llega a cero incluso en un proyectil de vanilla creado por el propio arnés; no determiné la causa y no afirmo que ocurra en el juego real. | [medido en el arnés] Respaldo de posición añadido en v6.240 |
| 5 | En 2 de 6 terrenos naturales al azar el libro llega sin altar. Causa sin determinar. | [medido en la v6.240] Sin corregir |
| 6 | `RegistrarLlegada` no crea un segundo libro si ya hay uno vivo en el mundo, pero `ReconciliarPendientes` puede reengendrar el de otro jugador sobre el mismo altar ≤120 ticks después. | [verificado] Sin corregir |
| 7 | `DispararLlegada` marca al jugador como «ya llegó» aunque `NewProjectile` no encuentre ranura; los caminos automáticos no lo reintentan. | [verificado] Sin corregir |
| 8 | `PuntoDeImpacto` usa la superficie de la columna aunque el jugador esté bajo tierra: la llegada aparece muy por encima de él. | [verificado] Sin corregir |

## 2. La pelea de Aethon Sellado

Sin hallazgos de gravedad alta. El revisor leyó los 11 archivos de la pelea línea a línea y concluye que el jefe siempre termina de morir, ningún ataque lo deja invulnerable y el encierro de la forma definitiva se suelta solo.

| Gravedad | Hallazgo | Dónde | Estado |
| --- | --- | --- | --- |
| MEDIA | Si el jugador muere con el jefe vivo, el jefe entra en su cinemática de muerte (sin presa viva pasa a `EST_MUERTE`). El revisor afirma que esa cinemática entrega la montura `AndarEstelar` al jugador muerto. | `AethonSellado.cs:436-444`, `858-860` | [verificado] el paso a `EST_MUERTE`; [revisor] la entrega de la montura |
| MEDIA | Si el jefe deja de pelear durante el rugido del 33 %, la ondulación de pantalla no se apaga hasta volver a invocarlo o recargar. | `AethonSelladoMotorDivino.cs:363`, `SistemaDeOndas.cs:156` | [revisor] |
| MEDIA | El panel del pilar no se cierra al morir y permite invocar al jefe a un jugador muerto. | `IUPrismaInterior.cs:87-88`, `158-159` | [revisor] |
| MEDIA | Los 15 proyectiles de `SelladoArsenalProjectiles.cs` y los 2 de `SelladoProjectiles.cs` no se lanzan desde ningún punto del código. | `SelladoArsenalProjectiles.cs:30-36` | [revisor] |
| MEDIA | `JefeDeLaForma` no tiene llamadores: el cierre del nivel 120 no se aplica y la victoria solo da la montura. | `DespertarGrimorio.cs:1469-1475` | [revisor] |

Hay además 11 hallazgos de gravedad baja (bucles completos por tick, accesos a `Main.player[NPC.target]` sin acotar, estáticos de diagnóstico sin reinicio, comentarios que no coinciden con el código) en el anexo A.

## 3. El Grimorio del Eterno y sus sistemas

Sin hallazgos de gravedad alta. Se comprobó que el hambre está acotada entre 0 y 1, que el tope de Despertar (120) coincide con sus tablas, que todas las claves de guardado se leen con el mismo nombre y tipo, que los paquetes leen en el mismo orden en que se escriben y que las claves de localización de los 11 archivos existen.

| Gravedad | Hallazgo | Dónde | Estado |
| --- | --- | --- | --- |
| MEDIA | El hambre del libro es un estático por proceso: no se guarda, se comparte entre copias y jugadores, y en servidor dedicado no avanza. | `GrimorioEterno.cs:88-105`, `GrimorioHambriento.cs:606-616` | [revisor] |
| MEDIA | La oleada de hambre se abre por los momentos, pero su probabilidad sale del porcentaje del libro: tras una baja puede mostrarse 90-100 % durante 54 minutos sin que salga ninguna. | `JugadorDeFragmentos.cs:485-490`, `1211`, `1494-1496` | [revisor] |
| MEDIA | Las puertas 105, 109 y 115 del Despertar dicen Duque Fishron ×4, Gólem ×3 y Duque Fishron ×5, pero se pagan con muertes del Señor de la Luna. | `DespertarGrimorio.cs:1524-1529`, `1611-1612` | [revisor] |
| MEDIA | El tramo 113-120 del daño da +4 % por nivel en vez de +10 %: al 120 son +180 % y no +228 %. | `DespertarGrimorio.cs:91`, `143-147`, `552-553`, `572-573` | [revisor] |
| MEDIA | El tooltip promete «N parejas (2N orbes) por disparo» y cada disparo crea una sola estrella. | `GrimorioEterno.cs:1657`, `1689-1690` | [revisor] |
| MEDIA | En multijugador la experiencia se abona a las copias en las ranuras 0-57, pero solo se sincronizan las de la barra rápida (0-9). | `EcoRed.cs:336`, `704`, `753` | [revisor] |
| MEDIA | `if (nivel >= 19)` sin llaves: la llamada a `EcoRed.SincronizarDevoracion(p)` es su cuerpo (la indentación engaña), así que los niveles 1 a 18 no se sincronizan. | `DespertarGrimorioSistema.cs:965-969` | [verificado] |
| MEDIA | La caza propia del grimorio solo ocurre en un jugador o en el anfitrión; nunca en servidor dedicado. | `GrimorioHambrientoNervioso.cs:568-571`, `600-601` | [revisor] |
| MEDIA | El barrido de la Manifestación usa la pantalla de la autoridad, no la vista del portador. | `DespertarGrimorioSistema.cs:987`, `1000-1003` | [revisor] |
| MEDIA | Las coordenadas del altar activo no viajan por red: un cliente sin datos puede colocar un segundo altar y el servidor devora el primero. | `AltarUnicoSistema.cs:89-91`, `211` | [revisor] (dos revisores por separado) |
| MEDIA | Con la bolsa llena, la «vuelta a casa» del libro crea en cada cliente un ítem que el servidor no conoce. | `AlmaEternoGlobalItem.cs:650-656` | [revisor] |

Hay además 13 hallazgos de gravedad baja en el anexo B.

## 4. Persistencia y red

22 pares escritor/lector revisados: 21 simétricos. `EcoRed.cs`: 14 tipos de mensaje, los 14 simétricos en orden y tipo.

| Gravedad | Hallazgo | Dónde | Estado |
| --- | --- | --- | --- |
| MEDIA | El receptor del mensaje de cambio de horario escribe `Main.dayTime` y `Main.time` sin comprobar el modo de red: un cliente podría fijar la hora del mundo en el servidor. | `EcoRed.cs:550-558` | [verificado] el receptor sin guarda; [revisor] que un cliente puede enviarlo |
| MEDIA | La marca de «ya recibió su tomo» solo se anota en la máquina del jugador: en multijugador se entrega otro Tomo de Hechizos en cada reconexión. | `RegaloDeEntradaSistema.cs:55-63` | [revisor] (dos revisores por separado) |
| MEDIA | `OnWorldLoad` crea el muñeco en todas las máquinas: cada cliente remoto tendría dos copias. | `MunecoPersistenteSistema.cs:57-65` | [revisor], confianza media |
| MEDIA | El mensaje del tiro usa el número de jugador que va dentro del paquete y no el remitente real. | `EcoRed.cs:567-575` | [revisor] |
| MEDIA | El servidor no comprueba que quien pide la llegada lleve o use la tinta. | `EcoRed.cs:610-617` | [revisor] |
| MEDIA | `JugadorCazaJefes` lee `eolLegado`, una clave que su `SaveData` nunca escribe. | `JugadorCazaJefes.cs:261` | [revisor] |

Sin confirmar (serían de gravedad alta si se confirman): la ofrenda del altar en multijugador (`IUAltarDeOfrendas.cs`, el arma ofrendada es un estático de cada máquina) y si la migración del legado (`JugadorDeFragmentos.cs:1905-1917`) se repite en cada inicio de sesión.

## 5. Entrega de objetos e inventario

El revisón encontró 59 bucles sobre el inventario con límite 50 o mayor (las ranuras 50-53 son monedas y 54-57 munición). De ellos, escriben objetos y pueden caer en monedas o munición: `BolsaCategoria.cs:158`, `BolsaDeLaCria.cs:105`, `JugadorDePruebas.cs:337`, `IUAltarDeOfrendas.cs:691` y `ElCronista.cs:750`.

| Gravedad | Hallazgo | Dónde | Estado |
| --- | --- | --- | --- |
| MEDIA | Con las 50 ranuras llenas, las bolsas y el kit guardan el objeto en monedas o munición. | los cinco sitios de arriba | [revisor] |
| MEDIA | `Tiene` y `HasItem` miran la papelera y no lo equipado: reabrir la bolsa duplica accesorios y alas de pila 1. | `BolsaCategoria.cs`, `JugadorDePruebas.cs` | [revisor] |
| MEDIA | El kit de pruebas solo se entrega en partida de un jugador. | `JugadorDePruebas.OnEnterWorld` | [verificado] |
| MEDIA | `PlaceInWorld` del altar calcula el origen con un desfase respecto a su comentario; de confirmarse, el altar activo se destruye sin soltar el ítem. | `AltarDeOfrendasBloque.cs` | [revisor], depende de internals del juego |
| MEDIA | Picar el altar activo puede volver a registrarlo a sí mismo y provocar que el resto sea devorado sin botín. | `AltarUnicoSistema.cs` | [revisor], depende de internals del juego |
| MEDIA | El índice de destinatario `ai[1]` del libro caduca: otro jugador que ocupe la misma ranura pasa a ser el destinatario. | `GrimorioDormido.cs` | [revisor] |
| MEDIA | En multijugador las bolsas escriben ranuras a mano sin sincronización explícita. | bolsas | [revisor], confianza baja |

Hay además 6 hallazgos de gravedad baja en el anexo D.

## Corrección de afirmaciones mías de la v6.239

- Dije que el `ai` «no viaja en servidores dedicados». Lo observado es solo que en el servidor del arnés `NewProjectile` devuelve el `ai` a cero, también para un proyectil de vanilla. No conozco la causa y no lo afirmo del juego real.
- Dije que la pendiente sobrevivía a la toma por una observación del arnés. Ahora está confirmado en el código: 130 px de distancia frente a una ventana de ±64 px.
