#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sombra_brazos_v6189_fase2.py — T6 · EL LATIGAZO ES RÍGIDO (complemento de
sombra_brazos_v6189.py): al estirarse, la cadena se ALINEA con el tajo (acero,
no látigo: el brazo del Doctor NO curva al golpear). Con el jugador en marcha
(8 px/t) la cadena curvada se quedaba a 296 px; alineándola llega al objetivo.
Aplica la MISMA aritmética al .cs y al espejo tools/sim_sombra_brazos_v6189.py.
Uso: python tools/sombra_brazos_v6189_fase2.py
"""
import os

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P_PRO = "AethonMod/Content/Projectiles/Sombras/SombraPaginaProjectile.cs"
P_CIR = "tools/sombra_brazos_v6189.py"
P_SIM = "tools/sim_sombra_brazos_v6189.py"


def rw(rel, pares):
    p = os.path.join(RAIZ, rel)
    s = open(p, encoding="utf-8").read()
    for viejo, nuevo in pares:
        assert s.count(viejo) == 1, f"[{rel}] patrón {s.count(viejo)} veces: {viejo[:70]!r}"
        s = s.replace(viejo, nuevo, 1)
    open(p, "w", encoding="utf-8", newline="").write(s)


CS = [
    ("            float suaviza = SuavizaGuardia;\n            float segmento = SegmentoBrazo;\n            if (_latigazoActivo)\n",
     "            float suaviza = SuavizaGuardia;\n            float segmento = SegmentoBrazo;\n"
     "            float rigidez = 0f;                        // la campana del latigazo: 0 = sigue-al-líder libre\n"
     "            Vector2 rumboLatigo = Vector2.UnitX;\n"
     "            if (_latigazoActivo)\n"),
    ("                suaviza = SuavizaLatigo;\n",
     "                suaviza = SuavizaLatigo;\n                rumboLatigo = dir;\n"),
    ("                    float ext = MathF.Sqrt(MathF.Sin(MathF.PI * p));   // campana plana: más ticks a tope\n",
     "                    float ext = MathF.Sqrt(MathF.Sin(MathF.PI * p));   // campana plana: más ticks a tope\n"
     "                    rigidez = ext;\n"),
    ("            for (int k = NodosBrazo - 2; k >= 1; k--)\n"
     "                _nodo[k] = _nodo[k + 1] + (_nodo[k] - _nodo[k + 1]).SafeNormalize(Vector2.UnitY) * segmento;\n",
     "            for (int k = NodosBrazo - 2; k >= 1; k--)\n"
     "            {\n"
     "                Vector2 d = (_nodo[k] - _nodo[k + 1]).SafeNormalize(Vector2.UnitY);\n"
     "                // EL LATIGAZO ES RÍGIDO: al estirarse la cadena se ALINEA con el tajo\n"
     "                //     (acero, no látigo: el brazo del Doctor NO curva al golpear)\n"
     "                if (rigidez > 0f) d = Vector2.Lerp(d, -rumboLatigo, rigidez).SafeNormalize(Vector2.UnitY);\n"
     "                _nodo[k] = _nodo[k + 1] + d * segmento;\n"
     "            }\n"),
]
rw(P_PRO, CS)
rw(P_CIR, CS)
print("✔ .cs + cirugía: el latigazo rígido")

PY = [
    ("        suav, seg = SUAV_GUARDIA, SEGMENTO\n        if self.latiga:\n",
     "        suav, seg = SUAV_GUARDIA, SEGMENTO\n        rigidez, rumbo_l = 0.0, (1.0, 0.0)\n        if self.latiga:\n"),
    ("            suav = SUAV_LATIGO\n",
     "            suav = SUAV_LATIGO\n            rumbo_l = (math.cos(ang2), math.sin(ang2))\n"),
    ("                ext = math.sqrt(math.sin(math.pi * p))\n",
     "                ext = math.sqrt(math.sin(math.pi * p))\n                rigidez = ext\n"),
    ("        for k in range(NODOS - 2, 0, -1):\n"
     "            d = norm((self.nodo[k][0] - self.nodo[k + 1][0], self.nodo[k][1] - self.nodo[k + 1][1]), (0.0, 1.0))\n",
     "        for k in range(NODOS - 2, 0, -1):\n"
     "            d = norm((self.nodo[k][0] - self.nodo[k + 1][0], self.nodo[k][1] - self.nodo[k + 1][1]), (0.0, 1.0))\n"
     "            if rigidez > 0.0:   # EL LATIGAZO ES RÍGIDO: la cadena se alinea con el tajo\n"
     "                d = norm((lerp(d[0], -rumbo_l[0], rigidez), lerp(d[1], -rumbo_l[1], rigidez)), (0.0, 1.0))\n"),
]
rw(P_SIM, PY)
print("✔ sim: el latigazo rígido (espejo)")
