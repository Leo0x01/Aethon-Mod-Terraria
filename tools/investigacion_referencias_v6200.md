# LA INVESTIGACIÓN PROFUNDA DE LAS TRES REFERENCIAS — v6.200

> La carta: «la IA que debe usar para ataque sera una combinacion de la
> IA y coreografia de Mutante, con Yharim y con el jefe del mod Meowzers
> boss fight […] has una investigacion profunda de esas 3 referencias».
> Este documento es LA FUENTE de la mezcla: cada patrón de la IA nueva
> cita su origen. Investigado el 2026-12-03.

## REFERENCIA 1 — EL MUTANTE (el jefe supremo del mod de almas)

**Fuente**: la wiki oficial del mod (fargosmods.wiki.gg/wiki/Mutant_(boss)),
consultada completa: 17 ataques + 3 fases documentadas.

**LA ESTRUCTURA**: fase 1 con CICLO FIJO de 6 ataques en orden; al 66,6%
de vida la TRANSICIÓN cinematográfica (limpia TODOS los proyectiles, crea
el gran sello, absorbe partículas, queda con aura ardiente); fase 2 con
POOL ALEATORIO de 17 ataques; a 1 HP la DESESPERACIÓN (invulnerable,
secuencia final fija de 4 ataques: anillos densos, espirales densas, la
espiral de 8 brazos acelerando, el Final Spark de dobles rayos giratorios).

**LOS PATRONES QUE TOMAMOS** (con su mecánica literal):
1. **Predictive Penetrator** — la lanza al punto DONDE ESTARÁS: línea
   fina telegráfica + 2-7 lanzamientos predictivos que dejan esferas
   homing. → nuestro A_LANZA_PREDICTIVA.
2. **Okuu** — espirales de esferas hacia afuera con PUNTOS SEGUROS fijos
   que en fase 2 ROTAN (te obligan a moverte con la espiral).
   → nuestro A_ESPIRAL_SEGURA.
3. **True Eyes of Cthulhu** — 3 ojos-esbirro (6 en f2) repartiendo el
   arsenal: pernos homing, esferas y el rayo. → nuestro A_TRES_OJOS
   (con el Ojo cazador del Arsenal).
4. **Direct Penetrator** — flota DEBAJO del jugador y embiste 5 veces
   seguidas dejando esferas homing por pasada. → nuestro
   A_CINCO_EMBESTIDAS.
5. **Void Rays** — dos anillos de esferas quietas que destruye con un
   rayo mortal telegrafiado por línea. → nuestro A_ANILLO_RAYO (el
   anillo-jaula alrededor de la presa + los dos rayos opuestos que
   barren).
6. **Eye Spiral** — espiral de 4 brazos de ojos; luego la gran espada
   de esferas que ruge y balancea. → la estrella que converge
   (A_ESTRELLA_OCHO) y el latigazo de tentáculos.
7. **La desesperación a 1 HP** — el rayo gigante que PERSIGUE girando.
   → nuestro A_RAYO_GIGANTE.

## REFERENCIA 2 — EL DRAGÓN DE YHARIM (el dragón de la vida renacida, modo Infernum)

**Fuente**: la wiki del mod Infernum (infernummod.wiki.gg/wiki/Yharon,
_Dragon_of_Rebirth) + la guía oficial de estrategia del mod base
(calamitymod.wiki.gg/wiki/Guide:Yharon): las dos consultadas.

**LA ESTRUCTURA**: subfases por vida (75% / 45% / 40% / 15%) donde cada
una AÑADE ataques al pool; la última (15%) es SOLO dashes + bullet hell
en bucle. La intro es cinematográfica: la cámara viaja al jefe lejos,
ruge con onda expansiva y vuelve.

**LOS PATRONES QUE TOMAMOS**:
1. **Dragon Charge / Fast Dragon Charge** — la embestida de gran
   distancia con desaceleración; la rápida telegrafiada POR RUGIDO que
   reajusta el ángulo antes de arrancar. → el telegrafo de nuestras
   A_CINCO_EMBESTIDAS y A_TELEPORT_DASH.
2. **Fireball Burst** — ráfaga rápida de bolas con HOMING DÉBIL.
   → nuestro A_RAFAGA_HOMING (la Esfera del Arsenal con el giro que se
   apaga — el homing débil literal).
3. **Dragon's Breath and Detonating Flares** — el cono de llamas + las
   bengalas que suben con gravedad, NO dañan al inicio, se inclinan
   hacia la posición PREDICHA y estallan. → nuestro A_ALIENTO_BENGALAS
   (el cono + la Bomba del Arsenal con el arco que cae sobre el futuro).
4. **El bullet hell de estrella** — se teleporta SOBRE la presa,
   desaparece en un círculo, se vuelve INVULNERABLE y suelta anillos en
   patrón de estrella. → nuestro A_BULLET_ESTRELLA (invulnerable
   literal: dontTakeDamage mientras llueve).
5. **Los big flare rings** — 3 anillos MASIVOS de bolas que hacen homing
   a tu posición TRAS UN DELAY. → nuestro A_ANILLOS_MASIVOS (los 3
   anillos con el homing que llega tarde).
6. **Teleport + dash** — en las subfases tardías se teleporta a una
   diagonal al azar antes de embestir. → nuestro A_TELEPORT_DASH.
7. **El final al 15%** — solo teleport-dash y bullet hell para siempre,
   todo más rápido. → LA DESESPERACIÓN de nuestra fase 3.

## REFERENCIA 3 — EL JEFE DEL MOD MEOWZERS BOSS FIGHT

**Fuente**: la página del Workshop de Steam (id 3823322489, de
Lunziestella, encargo original de Zenovia) + búsquedas de gameplay.
**LO HONESTO**: la información pública es mínima — la descripción
oficial dice: "A small singular extremely difficult boss mod called
meowzers. It is also post moonlord and a weapon with multiple modes!
The boss is post moonlord" + música de DM Dokuro. NO hay wiki con la
lista de ataques y los videos no tienen transcripción accesible. Lo que
SÍ se sabe del autor (creador de los jefes divinos de su mod principal,
como la diosa del Green Sun — 255.000 HP post-Luna, jefes
cinematográficos con presentación elegante): su FIRMA es la pelea
singular, extremadamente difícil, con presentación pulida.

**LO QUE TOMAMOS** (documentado con esta limitación):
1. **LA PRESENTACIÓN CINEMATOGRÁFICA** — cada fase y ataque se anuncia
   con elegancia (la cámara, el texto, el rugido): nuestro reposo que
   respira antes de cada ataque + los cines de fase con cámara.
2. **EL RITMO EXTREMO** — "extremely difficult": sin respiro entre
   ataques (nuestro reposo dura solo 66 t en f1, 40 en f3).
3. **EL JEFE ÚNICO** — un solo cuerpo, sin clones ni minions de relleno
   (nuestros ojos-esbirro son proyectiles del Arsenal, no NPCs).

## LA MEZCLA (la IA única de Aethon Sellado)

| Fase | Umbral | La estructura | Los ataques |
| --- | --- | --- | --- |
| 1 | 100→66% | EL CICLO FIJO (ref 1) | lanza predictiva → ráfaga homing (ref 2) → espiral segura (ref 1) → 3 ojos (ref 1) → aliento+bengalas (ref 2) → 5 embestidas (ambas) → anillo+rayo (ref 1) → reposo (ref 3) |
| 2 | 66→33% | EL POOL ALEATORIO (ref 1) + LOS TENTÁCULOS (la carta) | los 7 de la fase 1 + bullet estrella (ref 2) + tentáculos que cierran (la carta) + estrella de 8 (ref 1) + anillos masivos (ref 2) + teleport dash (ref 2) |
| 3 | 33→0% | LA DESESPERACIÓN (refs 1+2) — tras el RUGIDO de 3 s de la carta | teleport dash, bullet estrella, anillos masivos, rayo gigante, tentáculos, 7 embestidas — TODO más rápido |

**Los colores**: negro y morado (la carta) — el Arsenal ya dibuja con el
tinte violáceo del dios, los tentáculos con la tinta negra y el morado
vivo de la casa, la bruma en tres tonos.

**Las herramientas de la casa** (todo regenerado/propio, nada prestado):
el Arsenal Divino (ProyectilDivinoProjectile con sus familias Esfera,
EsferaChica, Lanza, Rayo, RayoGigante, Ojo, Marca, Bomba), los
tentáculos propios (TentaculoSelladoProjectile — la cuerda de tinta
ColumnaViva de SombrasLib), la cámara de cine (CamaraCine), la bruma
(SombrasLib.Bruma) y las ondas (OndaSystem).
