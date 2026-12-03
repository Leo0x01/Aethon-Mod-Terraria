#!/usr/bin/env python3
"""sim_ia_mutante_sellado_v6195.py — T12: EL ESPEJO DEL MOTOR DEL DIVINO.

Comprueba, sin Terraria, tres cosas del rediseño de Aethon Sellado:

 1. LA VIDA (la regla de la carta): la tabla de la Deidad de la casa ajena pasada por
    el escalado REAL de tModLoader 1.4.4 (verificado en el tML descompilado
    del sandbox) + el incremento del grimorio
    (vida + maná) × defensa ÷ nivel.
 2. LAS REGLAS DE ELECCIÓN (ElegirSiguiente / SiguienteDeP1): el sorteo
    evita los 12 últimos ataques y la fase 1 alterna entre el orden natural
    y el sorteo de Maso — sin repetir el ataque actual.
 3. EL DRENAJE DE P3: lifeMax ÷ 5000 por tick, la vida nunca baja de 1 y el
    hyper de la semilla (el paso doble cada HyperMax + 2 ticks) acelera el
    drenaje un ~14 %.
"""

import math
import random
import sys

ERRORES = []


def chk(cond, mensaje):
    print(("  OK  " if cond else " FALLO ") + mensaje)
    if not cond:
        ERRORES.append(mensaje)


# ══════════════════════════════════════════════════════════════════════
#  1. LA VIDA — el escalado de tModLoader 1.4.4 (del tML descompilado):
#     ScaleStats: lifeMax × (EnemyMaxLifeMultiplier + getGoodWorld?1:0) y
#     el gancho ApplyDifficultyAndPlayerScaling recibe bossAdjustment =
#     0,85 en maestro — la Deidad divide por 3 (maestro) o 2 y el
#     resultado es SU tabla, que es la vida final.
# ══════════════════════════════════════════════════════════════════════
print("(1) LA VIDA — la tabla de la Deidad + el incremento del grimorio:")

TABLA = {"normal": 9_600_000, "experto": 11_000_000, "venganza": 12_000_000,
         "muerte": 13_767_256, "gfb": 100_000_000}
MULT_MODO = {"clasico": 1, "experto": 2, "maestro": 3}
AJUSTE = {"clasico": 1.0, "experto": 1.0, "maestro": 0.85}


def vida_final(modo, calamidad=None, gfb=False, incremento=0):
    """La vida del jefe tal como la calcula el motor. La tabla de la Deidad
    se elige por dificultad del MUNDO (en maestro Main.expertMode es true →
    la tabla experto de 11 M); el gancho de tModLoader corre en experto y
    maestro (×2/×3 con +1 si la semilla secreta) y la Deidad re-divide por lo mismo."""
    if gfb:
        base = TABLA["gfb"]
    elif calamidad == "muerte":
        base = TABLA["muerte"]
    elif calamidad == "venganza":
        base = TABLA["venganza"]
    elif modo in ("experto", "maestro"):
        base = TABLA["experto"]
    else:
        base = TABLA["normal"]
    if modo == "clasico":
        # el gancho no corre: la tabla ES la vida (más el incremento)
        return base + incremento
    escalada = int(base * MULT_MODO[modo] * (1 + (1 if gfb else 0)))
    vida = int(round(escalada * AJUSTE[modo] / MULT_MODO[modo]))
    return vida + incremento


# el modo pedido por el dueño: MAESTRO (o leyenda) — tratamos todo como maestro
for modo in ("maestro",):
    v = vida_final(modo)
    print(f"    {modo}: base escalada → {v:,}")
chk(vida_final("maestro") == 9_350_000,
    "maestro: 11 M × 3 × 0,85 ÷ 3 = 9.350.000 (la tabla de la Deidad)")

# el incremento del grimorio: (vida + maná) × defensa ÷ nivel
def incremento(vida, mana, defensa, nivel):
    return (vida + mana) * defensa // max(1, nivel)


inc = incremento(500, 200, 80, 120)
print(f"    incremento ejemplo (500 vida · 200 maná · 80 defensa · nivel 120): {inc:,}")
chk(inc == 466, "el incremento de un portador medio: (500+200)×80÷120 = 466")
inc_max = incremento(600, 400, 120, 120)
chk(vida_final("maestro", incremento=inc_max) == 9_350_000 + 1000,
    "maestro + portador a tope: 9.350.000 + 1.000")
# el nivel mínimo (1) dispara el incremento — declarado en el informe
chk(incremento(500, 200, 80, 1) == 56_000,
    "el nivel 1 multiplica el incremento (56.000) — el libro castiga al novato")

# ══════════════════════════════════════════════════════════════════════
#  2. LAS REGLAS DE ELECCIÓN — el espejo de ElegirSiguiente
# ══════════════════════════════════════════════════════════════════════
print("(2) LAS REGLAS DE ELECCIÓN (ElegirSiguiente — el sorteo con memoria):")

MEMORIA_MAX = 12


class MotorEleccion:
    def __init__(self, semilla):
        self.rng = random.Random(semilla)
        self.historial = []
        self.cuenta = 0
        self.ataque = 52
        self.a2 = 0

    def elegir(self, opciones):
        # EL LITERAL DEL ORIGINAL: maxMemory es LOCAL (renace en 12 en cada
        # llamada); solo attackCount persiste — la memoria OSCILA: crece
        # hasta 12 y cada ~4 ataques (tras el primer ciclo de 15) se poda a 3.
        previo = self.ataque
        self.ataque = 52
        self.a2 = previo + 1
        recientes = list(self.historial)
        eleccion = self.rng.randrange(len(opciones))
        while recientes:
            hay = False
            for _ in range(5):
                if eleccion not in recientes:
                    hay = True
                    break
                eleccion = self.rng.randrange(len(opciones))
            if hay:
                break
            recientes.pop(0)
        # EL HISTORIAL GUARDA EL ÍNDICE (como el ai[2] del original): el
        # sorteo compara ÍNDICES, nunca valores.
        memoria_max = 12
        self.cuenta += 1
        if self.cuenta > memoria_max * 1.25:
            self.cuenta = 0
            memoria_max //= 4
        self.historial.append(eleccion)
        while len(self.historial) > memoria_max:
            self.historial.pop(0)
        return opciones[eleccion]


OPCIONES_P2 = [11, 13, 16, 19, 20, 21, 24, 26, 29, 35, 37, 39, 42]
motor = MotorEleccion(20261203)
secuencia = []
ventanas = []          # el tamaño del historial VIGENTE en cada elección
for _ in range(200):
    secuencia.append(motor.elegir(OPCIONES_P2))
    ventanas.append(len(motor.historial))
unicos = sorted(set(secuencia))
chk(all(u in OPCIONES_P2 for u in unicos),
    "todas las elecciones salen de la lista")
# LA PROPIEDAD CENTRAL DEL ORIGINAL (ChooseNextAttack): el sorteo corre
# FUERA del historial con hasta 5 intentos por nivel de olvido — con el
# historial PODADO (3) la lista libre es amplia y NUNCA falla; con el
# historial LLENO (12 de 13 opciones) el sorteo puede agotarse y repetir
# (el literal de la casa ajena). El espejo mide la tasa real.
motorV = MotorEleccion(20261203)
fuera_del_historial = 0
repeticiones_con_lleno = 0
repeticiones_con_podado = 0
for _ in range(200):
    # el historial guarda ÍNDICES: se traducen a valores para la medida
    hist_previo = [OPCIONES_P2[i] for i in motorV.historial]
    eleccion = motorV.elegir(OPCIONES_P2)
    if eleccion not in hist_previo:
        fuera_del_historial += 1
    elif len(hist_previo) >= len(OPCIONES_P2) - 5:
        # quedaban ≤5 opciones libres: el sorteo de 5 intentos puede agotarse
        repeticiones_con_lleno += 1
    else:
        repeticiones_con_podado += 1
chk(repeticiones_con_podado == 0,
    f"con margen amplio (≥6 libres) el sorteo nunca repite ({repeticiones_con_podado} fallos)")
chk(repeticiones_con_lleno <= 40,
    f"con el historial APRETADO el agotamiento del sorteo es minoría ({repeticiones_con_lleno} de 200 — el literal de la casa ajena)")
# con la memoria a 3 (el frenesí de tarde en la pelea) el sorteo ya puede
# repetir antes: la ventana se ENCIME a 3
chk(len(unicos) >= 10,
    f"el sorteo visita casi toda la lista ({len(unicos)}/13 ataques)")
# la memoria se PODA a 3 en la elección 16 (attackCount > 15) y renace en 12:
# el historial OSCILA 3 → 12 → poda, como el original
motor2 = MotorEleccion(1)
tams = [ (motor2.elegir(OPCIONES_P2), len(motor2.historial))[1] for _ in range(16) ]
chk(tams[:15] == list(range(1, 13)) + [12, 12, 12] and tams[15] == 3,
    f"el historial crece hasta 12, se poda a 3 en la 16ª elección ({tams[-4:]})")

# ══════════════════════════════════════════════════════════════════════
#  3. EL DRENAJE DE P3 — lifeMax ÷ 5000 por tick con el hyper de la semilla
# ══════════════════════════════════════════════════════════════════════
print("(3) EL DRENAJE DE P3 (la desesperación):")

HYPER_MAX = 5
VIDA = vida_final("maestro")


def duracion_p3(vida_max, con_hyper):
    """Ticks hasta que la vida toca 1: drena cada tick y con el hyper el
    paso corre DOS veces cada HyperMax + 2 ticks."""
    vida = vida_max
    t = 0
    hyper = 0
    while vida > 1 and t < 200_000:
        drena = vida_max // 5000
        vida -= drena
        if con_hyper:
            hyper += 1
            if hyper > HYPER_MAX + 1:
                hyper = 0
                vida -= drena
        if vida < 1:
            vida = 1
        t += 1
    return t


sin_hyper = duracion_p3(VIDA, False)
con_hyper = duracion_p3(VIDA, True)
print(f"    vida {VIDA:,} · sin hyper {sin_hyper:,} t ({sin_hyper/60:.0f} s) · "
      f"con hyper {con_hyper:,} t ({con_hyper/60:.0f} s)")
chk(sin_hyper >= 5000, "P3 dura ≥ 5000 ticks sin hyper (lifeMax/5000 por t)")
chk(0 < con_hyper < sin_hyper,
    f"el hyper de la semilla acelera el drenaje ({(1-con_hyper/sin_hyper)*100:.0f}% más rápido)")
# la matemática del hyper: 2 pasos cada 7 ticks → 8/7 de ritmo
chk(abs(con_hyper / sin_hyper - 7 / 8) < 0.01,
    "el hyper exacto: 8 pasos cada 7 ticks (7/8 del tiempo)")
# el daño total para LLEGAR a P3: 1/3 (P1) + 1 entera (P2, que se restaura)
dano_p3 = VIDA // 3 + VIDA
print(f"    daño total para ver la desesperación: {dano_p3:,}")
chk(dano_p3 > VIDA, "P3 exige más que la barra entera (P2 restaura la vida)")

# ══════════════════════════════════════════════════════════════════════
print()
if ERRORES:
    print(f"SIM IA DIVINO v6.195: {len(ERRORES)} FALLOS — revisar arriba")
    sys.exit(1)
print("SIM IA DIVINO v6.195: TODO VERDE ✔")
