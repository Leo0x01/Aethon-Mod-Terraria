# Informe de continuación — versión 6.249

Fecha: 23 de diciembre de 2026. Archivo entregado: 40.327.751 bytes, md5 `979254b0afccd58bcf2d41871b57b46d`.

## 1. Lo pedido y su estado

| Petición | Estado | Dónde está |
|---|---|---|
| Aethon Recuerdo se usa en la cinemática de las geometrías, con las versiones de luz por código, y desaparece dentro del jefe al terminar | Hecho | `RecuerdoDelDios.cs`, `RecuerdoDelDiosDibujo.cs`, `AethonSelladoDefinitivo.cs` |
| El destello de fase sin texturas rectangulares: dibujado por código | Hecho | `GritoDeFase.cs` |
| Sin temblor en la pelea; solo uno, rápido y corto, en cada cambio de fase | Hecho | `PantallaLib.cs`, `AethonSellado.DejaTemblar` |
| El shader de universo en todo el cono de la estela de la Ira, con solo el contorno | Hecho | biblioteca de haces (`ConductasDelUniverso`, `PerfilDeHaz`) |
| Investigar cómo otros mods cambian de mundo en multijugador (Wrath of the Gods) | Hecho | Sección 4 y `Investigacion-mundos-en-multijugador-v6.249.docx` (con copia en PDF) |
| El mundo interior de verdad en multijugador | No hecho: exige Subworld Library | Sección 4 |
| La salida acordada: en multijugador la puerta llama a Aethon Sellado al mundo de Terraria, con las 1000 esencias y el despertar 119 | Hecho y probado con muñecos en servidor dedicado | `SubmundoGrimorio.cs`, `AethonSellado.cs`; banco `altar249` |
| La llegada con su aparato: el tiempo corre hasta el día nuevo, el sol en el centro de la pantalla, el bioma de las oleadas de hambre y el dios entre nubes de bruma | Hecho (el reloj, la luna, el ambiente y la bruma, probados; el sol del centro solo por sus números) | `LlegadaDelDiosSistema.cs`, `BrumaDeLaInvocacionProyectil.cs`, `AmbienteOleadaSistema.cs`; banco `altar249` |
| La cuenta de quién está dentro no falla con un hueco de red sin cliente de verdad | Hecho y probado | `BolsilloInterior.cs`; bancos `burla248` y `altar249` |
| Subir todo a `main` | hecho al publicar | Etiqueta `v6.249` |
| La prueba real con dos clientes en multijugador | Pendiente | Sección 5 |

## 2. Las pruebas

655 comprobaciones en 16 bancos, todas en verde:

| Banco | Comprobaciones | Bien | Mal |
|---|---|---|---|
| llegada240 — la caída del cometa y la entrega del grimorio | 120 | 120 | 0 |
| definitivo238 — el ataque definitivo del dios | 75 | 75 | 0 |
| figuras233 — las tres figuras solares | 47 | 47 | 0 |
| recuerdo222 — Aethon Recuerdo como jefe | 23 | 23 | 0 |
| guardado — lo guardado vuelve intacto | 17 | 17 | 0 |
| vidadios — la vida del dios según el grimorio | 3 | 3 | 0 |
| red — lo escrito por red es lo leído | 11 | 11 | 0 |
| vacio — el mundo sin datos previos | 5 | 5 | 0 |
| densidad — la densidad de proyectiles | 19 | 19 | 0 |
| cima244 — la cima 120, el crédito y el botín por jugador | 82 | 82 | 0 |
| hambre245 — los dos relojes del hambre | 81 | 81 | 0 |
| fases246 — las tres fases y su coreografía | 32 | 32 | 0 |
| eventos247 — las voces del grimorio en los eventos de Terraria | 81 | 81 | 0 |
| grito247 — el grito de cambio de fase y sus ondas | 10 | 10 | 0 |
| burla248 — la burla del grimorio ante la muerte | 21 | 21 | 0 |
| altar249 — la puerta y la llegada del dios en un servidor | 28 | 28 | 0 |

## 3. Decisiones tomadas sin preguntar

- En multijugador la puerta no cambia de mundo: despierta a Aethon Sellado en el mundo de Terraria, con
  toda la escena de la llegada (el tiempo corre, el sol del centro, el ambiente del festín y la bruma).
- La llegada siempre acaba en la MAÑANA DEL DÍA NUEVO: si es de noche, hasta el amanecer; si es de día,
  transcurriendo una noche completa (la luna madura con la noche que pasa y el amanecer lava la sangre).
- El paso del reloj se mide para que el viaje dure unos tres segundos, y la hora viaja por red cada
  diez tics: todas las pantallas ven el tiempo correr.
- El ambiente del festín viste el mundo durante la llegada y mientras viva el dios; se disuelve con su
  muerte. El día nuevo clavado por la llegada se queda.
- Los requisitos los comprueba el lado del jugador (el cliente sabe cuánto consagró en el altar y qué
  grimorio lleva); el servidor atiende la petición.
- El despertar se lee del grimorio activo (el ítem), que es donde vive desde la versión 6.51.6, no del
  campo antiguo del jugador.
- Solo un Aethon Sellado por servidor y una llegada a la vez; el dios persigue al jugador vivo más
  cercano.
- El motor del bolsillo por jugador queda en el código, apagado, por si se retoma con otra base.

## 4. La investigación: cómo cambian de mundo otros mods en multijugador

Un servidor de Terraria solo tiene un mundo cargado: no existe una orden de red que diga «este
jugador está ahora en otro mundo». Los mods que cambian de verdad de mundo en multijugador lo hacen con la
biblioteca **Subworld Library**, que es la que usa Wrath of the Gods para su Jardín Eterno. Esa biblioteca
no cambia el mundo del servidor: **abre otro proceso de servidor** por cada submundo ocupado. A cada
jugador que entra lo desconecta del servidor principal y lo vuelve a conectar al mismo servidor, que
desde entonces retransmite sus paquetes al servidor del submundo; los dos servidores se hablan por
tuberías con nombre. Los jugadores que están en mundos distintos no comparten mundo y no se ven. En
partida de un jugador hace otra cosa: cambia el archivo de mundo real.

Adoptar esa biblioteca habría significado una dependencia obligatoria para el servidor y para todos los
jugadores, un proceso de servidor más por cada submundo ocupado, una desconexión y reconexión en cada
entrada y salida, y un alojamiento que deje al servidor lanzar procesos. Además, la comunidad publicó
dos añadidos de multijugador para Wrath of the Gods: uno arregla el botón que invoca a Marte y, según
un comentario de su página, el error que dejaba bloqueada la partida entera en multijugador; el otro se
presenta como lo que hace que toda la campaña funcione en multijugador. Hay también una guía de Steam
que advierte de problemas graves con los submundos en multijugador. Estos indicios se conocen solo por
su título y por el fragmento que muestra el buscador, pero apuntan en la misma dirección: ni con la
biblioteca el cambio de mundo en multijugador es una cosa limpia.

El camino intentado antes, un «bolsillo» estampado en el cielo del propio mundo del servidor para cada
jugador, se retiró: no devolvía el cielo al salir (quedaba estampado tras la partida) y obligaba a
imponer la noche en el servidor entero mientras hubiera alguien dentro. Ese motor sigue en el código del
mod pero ningún camino lo enciende.

Las fuentes son el código fuente de Subworld Library (repositorio `jjohnsnaill/SubworldLibrary`) y el de
Wrath of the Gods (`TheFifthCircle/WrathOfTheGodsPublic`); los enlaces y los fragmentos concretos están en
el documento `Investigacion-mundos-en-multijugador-v6.249.docx` y en su copia en PDF.

## 5. Lo que falta

- La prueba real con dos clientes de juego conectados a un mismo servidor: no se pudo hacer en el
  sandbox. Todo lo de red se probó dentro de un solo servidor dedicado con muñecos.
- El aspecto en pantalla (el destello de fase, el cono de universo, el sol de código de Aethon Recuerdo,
  el sol del centro de la llegada y sus nubes de bruma) no se pudo ver: el servidor de pruebas no tiene
  pantalla.
- El mundo interior de verdad en multijugador: queda como trabajo futuro y pasa por adoptar Subworld
  Library o por escribir un mecanismo equivalente (un segundo proceso de servidor y reconexión).
