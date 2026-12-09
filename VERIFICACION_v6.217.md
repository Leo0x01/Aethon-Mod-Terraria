# ESTADO DE LA VERIFICACIÓN — v6.217 (lo que el arnés dijo, sin maquillar)

Build verificado: `AethonMod_v6.217.tmod`, 28.167.595 B, md5 `1d462fec62db04836665a532cfcf7045`, compilación con 0 errores.
Cuatro bancos del arnés sin cabezas (`bash scripts/arnes_v6210.sh`). El detalle literal está en `02_arnes_v6217_veredicto.txt`.

## Punto 1 — iconos de buff a 32×32 · VERIFICADO (por números)
20 buffs en el mod, los 20 a 32×32 (`01_auditoria_iconos_buff_v6217.txt`). El icono de Andar Estelar / Presencia Estelar conserva el marco (canto sombrío + 2 px dorados). No se miró en pantalla: se midió píxel a píxel.

## Punto 6 — inmunidad al vacío · VERIFICADO (banco `vacio`, verde: 0 fallos)
Aethon Sellado, Aethon Recuerdo (AethonBoss, Oscuro y Fusionado): `buffImmune` = true, `AddBuff(Quemadura, 300)` rechazado, 0 ticks con marca del aura en 601 ticks de vida, y la quemadura metida a la fuerza en sus ranuras se borró sola (red de seguridad). El ancla del aura vivió los 601 ticks y recorrió su IA 21 veces sin errores. El testigo (limo azul) sí ardió: 69 ticks, vida hasta 4 → el banco ejerció el aura de verdad.

## Punto 3b — vuelo infinito · VERIFICADO con el reloj del cliente emulado (banco `montura`)
Con el reloj del buff bajando cada tick (la ley de `Player.UpdateBuffs`, que en un servidor dedicado no corre para el muñeco) la montura sigue montada a los 4200 t (70 s) con su buff vivo (reloj 9–10 t, repuesto por el mod); el control (Regeneración de 600 t) se apagó solo en el tick 598, así que el reloj sí baja. La bajada a mano (`Dismount` tras 5720 t) la apaga. Límite: una hora real de juego no se corrió; se corrió 70 s.

## Punto 4 — dos anillos rúnicos · VERIFICADO en geometría (banco `montura`)
`RadioDelSistema()` = 54,648 px (0,46 × 540 × 0,22). `SigiloLib.SistemaAnillos` con tier 1/2/3 emite 84/185/303 quads: el tier 2 dibuja exactamente dos anillos. Anillo 1: 88,5 × 30,1 px, −0,55 rad, +0,26 rad/s, 6 runas · anillo 2: 112,6 × 46,2 px, −0,35 rad, −0,305 rad/s, 8 runas (los dos primeros del sistema de los Soles Rúnicos). Los `SelloSolar` ya no existen en `AndarEstelar.cs`. No se vio en pantalla.

## Punto 3a — el dash · PARCIAL: se apaga solo (verificado), el mando NO verificado por el arnés
La embestida se apaga sola a los 22 t (`VueloDash=False` 60 t después de activarla) en los bancos `montura` y `mbanco`. El banco del doble-tap (`mbanco`) falló por montaje del banco, no por el mod: el maná del muñeco se recorta a 20 (el juego lo re-clampa a su máximo viejo) y la activación exige 200, así que la embestida nunca nació y las lecturas de giro no valen. Que se pueda cambiar de dirección durante la embestida está implementado (`LeerMando` re-orienta `DashRumbo` cada tick) pero NO comprobado en ejecución.

## Punto 5 — órbita única · PARCIAL: reparto verificado, giro NO verificado
Con la montura: 6 ojos, hueco mayor de la rueda 62° (el justo es 60°), radios 39,8 ± 0,8 px → una sola órbita, sin huecos. A pie (contraste): 150° de hueco, el abanico de la casa. Pero el giro medido fue 0,000 rad/s cuando el código pide 0,30 (`time * 0.30` con `time = Main.GlobalTimeWrappedHourly`): en el arnés ese reloj parece no avanzar; no se confirmó si es solo del arnés o también ocurre en juego. Queda por comprobar en una partida real.

## Punto 2 — un solo Rayo Concentrado · PARCIAL: el doble dentro del ataque 20 se fue, pero QUEDA UN DOBLE SIN CERRAR
Banco `ai` con el ataque 20 forzado: 3 activaciones, con 1 / 0 / 0 RC2 (la 2.ª y 3.ª eran sentencias de umbral ya firmadas) — ninguna activación con dos disparos, y sin ninguna sin disparo. En el banco `montura`: 4 activaciones, 4 bien. Los ojos de la Ira dispararon una vez cada uno. PERO el contador vio dos RC2 del jefe separados por solo 2 t (4 RC2 en 100 s, donde lo esperado eran 3): queda un caso de «dos seguidos» que no localicé a tiempo ni corregí.

## Otra señal del banco `montura` — SIN INVESTIGAR
La sonda heredada de la v6.216 marcó: «el aliado a 60 px del jinete NUNCA recibió la Presencia Estelar (15 s esperando)». La Presencia Estelar de los aliados no se tocó en esta versión, así que hay dos posibilidades: un efecto de los cambios del banco (v6.217) o una regresión real. Hay que comprobarlo en una partida con dos jugadores antes de dar el punto por bueno.

## Conclusión
No se publicó `main`, ni la etiqueta v6.217 ni el release: el banco marcó un fallo real en el punto 2 y dos puntos quedaron sin verificar en ejecución. El trabajo está respaldado en la rama `wip/v6.217` (commit 8f1e08f7) y en este paquete. Pendientes para la siguiente pasada: (1) encontrar el par de RC2 de 2 t; (2) corregir el maná del muñeco en el banco `mbanco` y repetir el banco del dash; (3) confirmar en cliente el giro de la órbita de los ojos.
