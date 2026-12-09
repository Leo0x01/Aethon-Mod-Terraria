# ESTADO v6.217 — LA REVISIÓN DEL DESARROLLADOR (9 de diciembre de 2026)

La carta: «Actúa como desarrollador/depurador del proyecto. Revisa y corrige la implementación de los siguientes puntos. No modifiques comportamientos que no se solicitan» · «Andar Estelar no tiene el tamaño correcto; revisa también Presencia Estelar» · «Aethon Sellado ejecuta Rayo Concentrado dos veces seguidas (incorrecto): revisa cómo está programado "Ira de un Ser Exterior", ese es el ataque que debe tener» · «al hacer dash la montura solo avanza en esa dirección y no se puede mover ni cambiar de dirección: el dash no debe bloquear el control» · «debe tener vuelo infinito mientras esté activa; si no es posible, 1 hora o hasta que el jugador la desactive» · «deben ser 2 anillos rúnicos solares orbitándola, no pequeños círculos dando vueltas, colocados y orientados igual que en los Soles Rúnicos» · «los minions deben orbitarla continuamente, distribuidos sin huecos, en una única órbita» · «La forma eterna y el aura del vacío no deben afectar ni a Aethon Sellado ni a Aethon Recuerdo: deben ser inmunes a quemadura del vacío»

**Qué no se tocó.** Todo lo que la carta no pidió: la corona estática de las dagas, el abanico quieto de los ojos a pie, los textos de la v6.216, los demás ataques de Aethon Sellado y de los Recuerdos, la mascota y el grimorio. Los minions de los jefes (los ojos del sello y los del Recuerdo) siguen ardiendo como cualquier enemigo: la inmunidad es solo de Aethon Sellado y de Aethon Recuerdo.

## 1 — El tamaño de los iconos de buff

Main.DrawBuffIcon pinta el icono a escala 1 (un píxel de textura = un píxel de pantalla) y el estándar de Terraria es 32×32; el icono de Andar Estelar nació a 22×22, el 69 % de sus vecinos, y Presencia Estelar lo comparte porque los dos buffs leen el mismo archivo AndarEstelarBuff.png. El generador de la casa re-renderizó la receta de la v6.216 (velo violeta, núcleo blanco, estrella de 9 puntas, marco dorado) a 32×32: el marco conserva su peso con 1 píxel de canto sombrío y 2 de dorado. Los otros dos que no medían 32 (JuicioDelAlba.png, 24×24; VastagoDelEternoBuff.png, 30×30) se re-muestrearon con VECINO MÁS CERCANO, el filtro que la medición de scripts/compara_reescalado_v6217.py eligió por conservar la paleta exacta y no dejar niebla ni halos. La auditoría cuenta 20 buffs en el mod, los 20 a 32×32.

## 2 — Un solo Rayo Concentrado por activación

En AethonSelladoMotorDivino.cs el ataque nº 20 (la Sentencia RC2) disparaba el láser dos veces seguidas: la marca _mSentenciaYaFirmada se consumía al pasar el paso 20 y la misma sentencia volvía a firmarse. Ahora la marca vale para todo el estado: se pone en verdadero SOLO cuando el RC2 nace, bloquea cualquier repetición a partir del paso 20 y se reinicia en SiguienteAtaque. Es la ley del ataque que el usuario señaló como modelo — la Ira de un Ser Exterior, cuyo ojo (OjoDelSelloMinion) dispara EXACTAMENTE un RC2 en su ceremonia (t = 150)—: una activación del ataque 20 = UN disparo, el de la piscina o el del umbral, nunca los dos.

## 3 — El dash y el vuelo de la montura

El doble-tap ya no abre un estado que dura para siempre: nace una EMBESTIDA CORTA de 22 t (26 px/t al arrancar, bajando en línea recta hasta el crucero de 9,9) y durante esos 22 t el gancho relee cada tick la dirección pulsada (LeerMando) y re-orienta DashRumbo: se puede girar, dar la diagonal o frenar el rumbo sin esperar a que termine, y la embestida se apaga sola. Se pagan 200 de maná una sola vez, al activarla; tras terminar se puede volver a activar pagando otros 200. El vuelo infinito se asegura por dos vías: UpdateEffects fija cada tick _flyTime = int.MaxValue y _fatigue = 0 (sin fatiga de vuelo) y el buff AndarEstelarBuff re-escribe su reloj a 10 t cada tick, la misma ley de las monturas de vanilla: el buff nunca llega a 0 y la montura no se desactiva sola, dura hasta que el jugador la baje.

## 4 — Los anillos rúnicos solares

Murieron los 16 SelloSolar (los círculos pequeños que giraban alrededor del cuerpo). En su lugar se dibuja SigiloLib.SistemaAnillos(centro, R, t, semilla, tier 2, rg 0, vida 0, alfa 0,80): el MISMO sistema de los Soles Rúnicos, con su misma semilla (whoAmI·7 + 5) y su mismo R relativo al cuerpo (0,46 × 540 × 0,22 = 54,65 px). En el tier 2 son dos anillos: nº 1 de semiejes 88,5 × 30,1 px, inclinación −0,55 rad, giro +0,26 rad/s y 6 runas; nº 2 de 112,6 × 46,2 px, inclinación −0,35 rad, giro −0,305 rad/s y 8 runas. Son los dos primeros anillos del halo del dueño en los Soles Rúnicos: misma ubicación, misma orientación y misma escala relativa.

## 5 — La órbita de los minions

OjoEternoMinion ya no forma el abanico quieto de la casa cuando el dueño lleva la montura: con OrbitaDeLaMontura(dueño) los ojos toman ángulos 2π/n · i + t·0,30 (una sola órbita, repartidos sin huecos, girando a 0,30 rad/s, una vuelta cada 20,9 s) al radio de siempre máx(40, 6,2·n). El abanico quieto sigue existiendo a pie, como contraste; la corona estática de las dagas no se tocó, porque no se pidió.

## 6 — La inmunidad al vacío

AethonSellado y AethonBoss (con sus formas Oscura y Fusionada) declaran en SetDefaults buffImmune[QuemaduraVacioExterior] = true. NPC.AddBuff rechaza al inmune, así que ni el Aura del Vacío ni la Forma Eterna (el ítem que la porta) pueden pegársela; el ancla del aura además se salta a los inmunes (VacioGlobalNPC.InmuneAlVacio) y la propia quemadura se apaga en el acto si un inmune la recibiera por otra vía (red de seguridad en Update(NPC, ref int)).

## Cómo se verificó cada corrección

* Compilación: `bash tools/build_v6210.sh` → 0 errores; .tmod de 28167595 B, md5 1d462fec62db04836665a532cfcf7045.

* Iconos (punto 1): `scripts/iconos_buff_32_v6217.py` mide tamaño 32×32, el marco píxel a píxel, el centro de la estrella y la opacidad; `scripts/audita_buffs_v6217.py` cuenta los 20 buffs del mod (01_auditoria_iconos_buff_v6217.txt en el paquete).

* Puntos 2, 3, 4, 5 y 6: el arnés sin cabezas (`bash scripts/arnes_v6210.sh`), cuatro bancos: `v6217_rc2 ai 100 "20"` (cada RC2 que nace queda anotado por un contador sobre RayoConcentradoDelDiosProjectile.Spawn; cada activación del ataque 20 debe tener UN disparo), `v6217_montura montura 100` (el reloj del buff baja cada tick como en un cliente real, con un buff testigo de 600 t que debe apagarse solo; la montura debe seguir viva a los 4200 t y apagarse al bajarla a mano; los anillos se miden en quads), `v6217_mbanco mbanco 13` (el doble-tap, el giro durante la embestida, el pago único, la reactivación y la órbita de 6 ojos contra el abanico a pie) y `v6217_vacio vacio 14` (los cuatro jefes y un limo testigo dentro del aura). El veredicto literal está en 02_arnes_v6217_veredicto.txt.


**Lo que el arnés no puede probar.** El teclado físico: los toques se inyectan en los gatillos del propio mod, no en un teclado. El reloj de los buffs: en un servidor dedicado nadie le baja el reloj al buff de un muñeco, así que el arnés emula la ley del cliente. El aspecto final en pantalla: los iconos y los anillos se midieron con números, no a ojo.

