#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
AUDITORÍA DE LAS ESTADÍSTICAS DEL NIVEL NORMAL DEL GRIMORIO DEL ETERNO — v6.189
=====================================================================================
La letra del dueño: «hacer una auditoria completa de todos los aumentos de
estadisticas del nivel normal del grimorio, para ver como funcionan exactamente
y para poder modificarlo mas tarde, dame el informe completo con los primeros
5000 niveles y dime que se aumenta con eso, la frecuencia y todos los datos
necesarios».

QUÉ HACE (solo LEE el mod — no toca ningún archivo del mod):
  1. Lee los .cs y EXTRAE cada constante por regex (nada hardcodeado sin
     fuente: cada constante se imprime con su archivo:línea de origen).
  2. Reproduce 1:1 cada fórmula en Python: float de 32 bits (np.float32)
     donde el C# usa `float`, aritmética entera (truncamiento) donde usa `int`.
  3. Calcula los niveles 1..5000 (y el 0 como referencia para los Δ).
  4. Verifica el espejo: 12 niveles contra el razonamiento a mano
     (ESPERADO_A_MANO) y, si hay `dotnet`, contra un mini-programa C#.
  5. Escribe el CSV completo y un JSON con todo (para el libro Excel y el
     informe Word) e imprime la tabla resumen por pantalla.

SUPUESTOS para aislar el NIVEL NORMAL (todo lo demás en cero):
  despertar = 0 · festín de armas = 0 · esencias del portador = 0 ·
  maná lleno (bonus por maná faltante = 0) · libro EN LA MANO (factor 1,0) ·
  sin equipo del jugador.
"""
import csv
import json
import math
import os
import re
import shutil
import subprocess
import sys
import time

import numpy as np

REPO = "/home/z/my-project/mod"
CONT = REPO + "/AethonMod/Content"
F_WS = CONT + "/Systems/WeaponScaling.cs"
F_GE = CONT + "/Weapons/GrimoireEternal.cs"
F_OJO = CONT + "/Projectiles/OjoEternoMinion.cs"
F_ALMA = CONT + "/Globals/AlmaEternoGlobalItem.cs"
F_SLI = CONT + "/Globals/ShardLevelItem.cs"
F_SLS = CONT + "/Systems/ShardLevelSystem.cs"
F_FAU = CONT + "/Globals/FaucesGlobalNPC.cs"
F_DES = CONT + "/Systems/DespertarGrimorio.cs"
F_SP = CONT + "/Players/ShardPlayer.cs"

SALIDA_CSV = "/home/z/my-project/download/Auditoria_Estadisticas_Grimorio_Nivel_1-5000_v6.189.csv"
SALIDA_JSON = "/home/z/my-project/scripts/auditoria_v6189_datos.json"
NIVEL_MAX = 5000
NIVELES_VERIFICACION = [1, 2, 10, 25, 50, 75, 100, 250, 500, 1000, 2500, 5000]

f32 = np.float32
PROV = {}      # nombre de constante -> "archivo:línea"
TEXTO = {}


# ----------------------------------------------------------------------------
# LECTURA ROBUSTA (el sandbox devuelve ENOENT intermitente según la forma de
# la ruta): absoluta -> relativa al repo -> openat(dirfd) -> git show.
# ----------------------------------------------------------------------------
def leer(ruta, rondas=30, espera=1.0):
    rel = os.path.relpath(ruta, REPO)
    cwd0 = os.getcwd()
    for _ in range(rondas):
        try:
            with open(ruta, "rb") as f:
                return f.read().decode("utf-8")
        except OSError:
            pass
        try:
            os.chdir(REPO)
            with open(rel, "rb") as f:
                return f.read().decode("utf-8")
        except OSError:
            pass
        finally:
            os.chdir(cwd0)
        try:
            d = os.open(os.path.dirname(ruta), os.O_RDONLY | os.O_DIRECTORY)
            try:
                fd = os.open(os.path.basename(ruta), os.O_RDONLY, dir_fd=d)
                try:
                    trozos = b""
                    while True:
                        t = os.read(fd, 1 << 20)
                        if not t:
                            break
                        trozos += t
                    return trozos.decode("utf-8")
                finally:
                    os.close(fd)
            finally:
                os.close(d)
        except OSError:
            pass
        try:
            return subprocess.run(["git", "-C", REPO, "show", f"HEAD:{rel}"],
                                  capture_output=True, check=True, timeout=60).stdout.decode("utf-8")
        except Exception:
            pass
        time.sleep(espera)
    raise SystemExit(f"NO SE PUDO LEER {ruta}")


def corto(ruta):
    return ruta.replace(CONT + "/", "")


def cargar(ruta):
    TEXTO[ruta] = leer(ruta)
    return TEXTO[ruta]


def en_funcion(ruta, nombre):
    """Devuelve (desde, hasta) del cuerpo de una función estática (para
    buscar constantes DENTRO de ella y no confundir con otra función)."""
    t = TEXTO[ruta]
    m = re.search(r"public static [^\n]*\b" + re.escape(nombre) + r"\(", t)
    if not m:
        raise SystemExit(f"No encontré la función {nombre} en {ruta}")
    n = re.search(r"\n\s*(public|private|internal) (static|override|const|readonly) ", t[m.end():])
    fin = m.end() + n.start() if n else len(t)
    return m.start(), fin


def constante(ruta, nombre, patron, desde=0, hasta=None, grupo=1, tipo=float, banderas=0):
    """Extrae UNA constante del código con su archivo:línea. Muere si falta."""
    t = TEXTO[ruta]
    fin = len(t) if hasta is None else hasta
    m = re.compile(patron, banderas).search(t, desde, fin)
    if not m:
        raise SystemExit(f"FALTA la constante '{nombre}' en {corto(ruta)} con el patrón {patron!r}")
    linea = t.count("\n", 0, m.start()) + 1
    PROV[nombre] = f"{corto(ruta)}:{linea}"
    # Los patrones de "afirmación" (sin grupo de captura) devuelven el texto completo.
    g = grupo if m.re.groups >= grupo else 0
    return tipo(m.group(g)), linea


# ----------------------------------------------------------------------------
# 1) EXTRACCIÓN DE CONSTANTES DEL .CS
# ----------------------------------------------------------------------------
def extraer():
    for f in (F_WS, F_GE, F_OJO, F_ALMA, F_SLI, F_SLS, F_FAU, F_DES, F_SP):
        cargar(f)
    C = {}

    def k(nombre, ruta, patron, **kw):
        C[nombre] = constante(ruta, nombre, patron, **kw)[0]

    # --- WeaponScaling.cs: constantes de clase ---
    k("MagicDamagePerLevel", F_WS, r"public const float MagicDamagePerLevel = ([0-9.]+)f;")
    k("SummonDamagePerLevel", F_WS, r"public const float SummonDamagePerLevel = ([0-9.]+)f;")
    k("CritPerLevel", F_WS, r"public const float CritPerLevel = ([0-9.]+)f;")
    k("UseSpeedPerLevel", F_WS, r"public const float UseSpeedPerLevel = ([0-9.]+)f;")
    k("EscuadronEterno", F_WS, r"public const int EscuadronEterno = (\d+);", tipo=int)

    # --- dentro de funciones (para no confundir patrones repetidos) ---
    d, h = en_funcion(F_WS, "MagicDamageMult")
    k("MagicBase1", F_WS, r"=> 1f \+ level \* MagicDamagePerLevel", desde=d, hasta=h, tipo=str)
    d, h = en_funcion(F_WS, "CritBonus")
    k("CritX100", F_WS, r"float crit = level \* CritPerLevel \* ([0-9.]+)f;", desde=d, hasta=h)
    k("CritTope", F_WS, r"if \(crit > ([0-9.]+)f\)", desde=d, hasta=h)
    d, h = en_funcion(F_WS, "ArmorPenBonus")
    k("PenDiv", F_WS, r"float pen = \(level / (\d+)\) \* ([0-9.]+)f;", desde=d, hasta=h, tipo=int)
    k("PenPorEscalon", F_WS, r"float pen = \(level / \d+\) \* ([0-9.]+)f;", desde=d, hasta=h)
    k("PenTope", F_WS, r"if \(pen > ([0-9.]+)f\)", desde=d, hasta=h)
    d, h = en_funcion(F_WS, "UseSpeedMult")
    k("VelRedTope", F_WS, r"if \(reduction > ([0-9.]+)f\) reduction", desde=d, hasta=h)
    d, h = en_funcion(F_WS, "MinionManaCost")
    k("ManaCostBase", F_WS, r"int cost = (\d+) \+ level;", desde=d, hasta=h, tipo=int)
    k("ManaCostTope", F_WS, r"if \(cost > (\d+)\)", desde=d, hasta=h, tipo=int)
    k("ManaDiv", F_WS, r"BonusMana\(int level\) => level / (\d+);", tipo=int)
    k("VidaDiv", F_WS, r"BonusLife\(int level\) => \(level / (\d+)\) \* (\d+);", tipo=int)
    k("VidaPorEscalon", F_WS, r"BonusLife\(int level\) => \(level / \d+\) \* (\d+);", tipo=int)
    d, h = en_funcion(F_WS, "TechoOjosEterno")
    k("OjosPrimerUmbral", F_WS, r"if \(nivel < (\d+)\) return 0;", desde=d, hasta=h, tipo=int)
    k("OjosSegundoUmbral", F_WS, r"if \(nivel < (\d+)\) return 1;", desde=d, hasta=h, tipo=int)
    k("OjosBase", F_WS, r"int ojos = (\d+) \+ \(nivel - \d+\) / \d+;", desde=d, hasta=h, tipo=int)
    k("OjosDesdeNivel", F_WS, r"int ojos = \d+ \+ \(nivel - (\d+)\) / \d+;", desde=d, hasta=h, tipo=int)
    k("OjosCada", F_WS, r"int ojos = \d+ \+ \(nivel - \d+\) / (\d+);", desde=d, hasta=h, tipo=int)
    d, h = en_funcion(F_WS, "KnockbackMult")
    k("RetroDiv", F_WS, r"float bonus = \(level / (\d+)\) \* ([0-9.]+)f;", desde=d, hasta=h, tipo=int)
    k("RetroPorEscalon", F_WS, r"float bonus = \(level / \d+\) \* ([0-9.]+)f;", desde=d, hasta=h)
    k("RetroTope", F_WS, r"if \(bonus > ([0-9.]+)f\) bonus", desde=d, hasta=h)
    d, h = en_funcion(F_WS, "ManaRegen")
    k("RegenManaDiv", F_WS, r"int regen = level / (\d+);", desde=d, hasta=h, tipo=int)
    k("RegenManaTope", F_WS, r"if \(regen > (\d+)\)", desde=d, hasta=h, tipo=int)
    d, h = en_funcion(F_WS, "LifeRegen")
    k("RegenVidaDiv", F_WS, r"float regen = \(level / (\d+)\) \* ([0-9.]+)f;", desde=d, hasta=h, tipo=int)
    k("RegenVidaPorEscalon", F_WS, r"float regen = \(level / \d+\) \* ([0-9.]+)f;", desde=d, hasta=h)
    k("RegenVidaTope", F_WS, r"if \(regen > ([0-9.]+)f\) regen", desde=d, hasta=h)
    d, h = en_funcion(F_WS, "DamageReduction")
    k("RedDiv", F_WS, r"float reduction = \(level / (\d+)\) \* ([0-9.]+)f;", desde=d, hasta=h, tipo=int)
    k("RedPorEscalon", F_WS, r"float reduction = \(level / \d+\) \* ([0-9.]+)f;", desde=d, hasta=h)
    k("RedTope", F_WS, r"if \(reduction > ([0-9.]+)f\) reduction", desde=d, hasta=h)
    d, h = en_funcion(F_WS, "LifestealPercent")
    k("RoboDesde", F_WS, r"if \(level < (\d+)\) return 0f;", desde=d, hasta=h, tipo=int)
    k("RoboDiv", F_WS, r"return \(level / (\d+)\) \* ([0-9.]+)f;", desde=d, hasta=h, tipo=int)
    k("RoboPorEscalon", F_WS, r"return \(level / \d+\) \* ([0-9.]+)f;", desde=d, hasta=h)
    d, h = en_funcion(F_WS, "ExtraProjectiles")
    k("ExtraDesde", F_WS, r"if \(level < (\d+)\) return 0;", desde=d, hasta=h, tipo=int)
    k("ExtraCada", F_WS, r"return level / (\d+);", desde=d, hasta=h, tipo=int)
    d, h = en_funcion(F_WS, "BoltAreaDamage")
    k("AreaTope", F_WS, r"if \(area > (\d+)\) area", desde=d, hasta=h, tipo=int)
    d, h = en_funcion(F_WS, "MinionHitCooldown")
    k("CooldownMin", F_WS, r"Math.Max\((\d+), (\d+) - level / (\d+)\)", desde=d, hasta=h, tipo=int)
    k("CooldownBase", F_WS, r"Math.Max\(\d+, (\d+) - level / \d+\)", desde=d, hasta=h, tipo=int)
    k("CooldownDiv", F_WS, r"Math.Max\(\d+, \d+ - level / (\d+)\)", desde=d, hasta=h, tipo=int)
    d, h = en_funcion(F_WS, "MinionContactDamageMult")
    k("ContactoDiv", F_WS, r"float bonus = \(level / (\d+)\) \* ([0-9.]+)f;", desde=d, hasta=h, tipo=int)
    k("ContactoPorEscalon", F_WS, r"float bonus = \(level / \d+\) \* ([0-9.]+)f;", desde=d, hasta=h)
    k("ContactoTope", F_WS, r"if \(bonus > ([0-9.]+)f\) bonus", desde=d, hasta=h)
    d, h = en_funcion(F_WS, "MinionSpeedMult")
    k("VelOjoDiv", F_WS, r"float bonus = \(level / (\d+)\) \* ([0-9.]+)f;", desde=d, hasta=h, tipo=int)
    k("VelOjoPorEscalon", F_WS, r"float bonus = \(level / \d+\) \* ([0-9.]+)f;", desde=d, hasta=h)
    k("VelOjoTope", F_WS, r"if \(bonus > ([0-9.]+)f\) bonus", desde=d, hasta=h)
    d, h = en_funcion(F_WS, "MinionDetectionRange")
    k("RangoBase", F_WS, r"float range = ([0-9.]+)f \+ \(level / (\d+)\) \* ([0-9.]+)f;", desde=d, hasta=h)
    k("RangoDiv", F_WS, r"float range = [0-9.]+f \+ \(level / (\d+)\) \* ([0-9.]+)f;", desde=d, hasta=h, tipo=int)
    k("RangoPorEscalon", F_WS, r"float range = [0-9.]+f \+ \(level / \d+\) \* ([0-9.]+)f;", desde=d, hasta=h)
    k("RangoTope", F_WS, r"if \(range > ([0-9.]+)f\) range", desde=d, hasta=h)
    d, h = en_funcion(F_WS, "MinionChainCount")
    k("CadenaCada", F_WS, r"int extra = level / (\d+);", desde=d, hasta=h, tipo=int)
    k("CadenaTopeExtra", F_WS, r"if \(extra > (\d+)\) extra", desde=d, hasta=h, tipo=int)
    k("CadenaBase", F_WS, r"return (\d+) \+ extra;", desde=d, hasta=h, tipo=int)
    d, h = en_funcion(F_WS, "HomingAcel")
    k("HomingDesde", F_WS, r"if \(nivel <= (\d+)\) return 1f;", desde=d, hasta=h, tipo=int)
    k("HomingResta", F_WS, r"double t = \(nivel - (\d+)\) / ([0-9.]+);", desde=d, hasta=h, tipo=int)
    k("HomingRango", F_WS, r"double t = \(nivel - \d+\) / ([0-9.]+);", desde=d, hasta=h)
    k("HomingAcelTope", F_WS, r"return 1f \+ ([0-9.]+)f \* \(float\)System.Math.Sqrt\(t\);", desde=d, hasta=h)
    d, h = en_funcion(F_WS, "HomingTope")
    k("HomingVelTope", F_WS, r"return 1f \+ ([0-9.]+)f \* \(float\)System.Math.Sqrt\(t\);", desde=d, hasta=h)
    d, h = en_funcion(F_WS, "LowManaDamageMult")
    k("ManaBajoPor", F_WS, r"return 1f \+ missing \* ([0-9.]+)f;", desde=d, hasta=h)

    # --- GrimoireEternal.cs: base del arma, tope de ticks y LA REFORJA VIVA ---
    k("DanoBase", F_GE, r"Item\.damage = (\d+);", tipo=int)
    k("UseTimeBase", F_GE, r"Item\.useTime = (\d+);", tipo=int)
    k("UseAnimBase", F_GE, r"Item\.useAnimation = (\d+);", tipo=int)
    k("RetroBase", F_GE, r"Item\.knockBack = ([0-9.]+)f;")
    k("VelProyectil", F_GE, r"Item\.shootSpeed = ([0-9.]+)f;")
    k("MinTicksUso", F_GE, r"public const int MinTicksUso = (\d+);", tipo=int)
    k("TicksMaxMult", F_GE, r"if \(ticks > baseTicks \* (\d+)\) ticks", tipo=int)
    k("ValorBaseLibro", F_GE, r"Item\.value = \(int\)\((\d+)L \* \(1f \+ LaReforja\[idxEtiqueta\]\.Valor\)\);", tipo=int)
    k("RitmoCadencia", F_OJO, r"CADENCIA_BASE = (\d+)", tipo=int)
    k("RitmoMin", F_OJO, r"Math.Max\((\d+), \(int\)\(CADENCIA_BASE / \(VelocidadNivel \* RitmoPropio\)\)\)", tipo=int)
    k("RitmoVelPor", F_OJO, r"1f \+ ([0-9.]+)f \* Math.Min\(Level - (\d+), (\d+)\) / (\d+)f;")
    k("RitmoVelResta", F_OJO, r"1f \+ [0-9.]+f \* Math.Min\(Level - (\d+), (\d+)\) / (\d+)f;", tipo=int, grupo=1)
    k("RitmoVelTope", F_OJO, r"1f \+ [0-9.]+f \* Math.Min\(Level - \d+, (\d+)\) / (\d+)f;", tipo=int, grupo=1)
    k("RitmoVelDiv", F_OJO, r"1f \+ [0-9.]+f \* Math.Min\(Level - \d+, \d+\) / (\d+)f;", tipo=int, grupo=1)
    k("RitmoPropioBase", F_OJO, r"([0-9.]+)f \+ ([0-9.]+)f \* VFXCore.Hash01\(Projectile.whoAmI, 577, 131\)")
    k("RitmoPropioRango", F_OJO, r"[0-9.]+f \+ ([0-9.]+)f \* VFXCore.Hash01\(Projectile.whoAmI, 577, 131\)")
    k("OjoVmaxOrbita", F_OJO, r"float vmax = ([0-9.]+)f \* WeaponScaling.MinionSpeedMult\(nivel\);")
    k("SombrasBase", F_ALMA, r"public int SombrasCap => (\d+) \+ NivelDespertar / (\d+) \+ _nivelLibroCap / (\d+);", tipo=int)
    k("SombrasDespertarDiv", F_ALMA, r"public int SombrasCap => \d+ \+ NivelDespertar / (\d+) \+ _nivelLibroCap / (\d+);", tipo=int, grupo=1)
    k("SombrasNivelDiv", F_ALMA, r"public int SombrasCap => \d+ \+ NivelDespertar / \d+ \+ _nivelLibroCap / (\d+);", tipo=int)
    k("NivelInicial", F_SLI, r"public int Level = (\d+);", tipo=int)
    k("XPBase", F_SLI, r"return \(int\)\((\d+) \* System.Math.Pow\(Level, ([0-9.]+)\)\);", tipo=int)
    k("XPExponente", F_SLI, r"return \(int\)\(\d+ \* System.Math.Pow\(Level, ([0-9.]+)\)\);")
    k("HitoCada", F_SLI, r"if \(Level % (\d+) == 0\) \{ cruzoHito", tipo=int)
    k("XPJefeMult", F_SLS, r"int terminoNivel = \(int\)\(([0-9.]+)f \* nivelGrimorio \* (\d+)\);")
    k("XPJefeSuma", F_SLS, r"int terminoNivel = \(int\)\([0-9.]+f \* nivelGrimorio \* (\d+)\);", tipo=int)
    k("FaucesBase", F_FAU, r"int n = (\d+) \+ nivel / (\d+) \+ despertar / (\d+);", tipo=int)
    k("FaucesCada", F_FAU, r"int n = \d+ \+ nivel / (\d+) \+ despertar / \d+;", tipo=int)
    k("FaucesTope", F_FAU, r"return Math.Max\(1, Math.Min\((\d+), n\)\);", tipo=int)
    k("DespertarNivelMax", F_DES, r"public const int NivelMax = (\d+);", tipo=int)

    # Factor de presencia (AlmaEternoGlobalItem.FactorDelLibro): 1,0 en la mano · 0,25 en la bolsa
    d, h = None, None
    t = TEXTO[F_ALMA]
    m = re.search(r"public static float FactorDelLibro\(Player p\)", t)
    fin = t.find("\n        public ", m.end())
    cuerpo = t[m.start():fin if fin > 0 else len(t)]
    vals = re.findall(r"return ([0-9.]+)f;", cuerpo)
    if len(set(vals)) < 2:
        raise SystemExit("No pude leer el factor de presencia (FactorDelLibro)")
    C["FactorMano"] = float(vals[0])
    C["FactorBolsa"] = float([v for v in vals if v != vals[0]][0])
    PROV["FactorPresencia"] = f"{corto(F_ALMA)}:{t.count(chr(10), 0, m.start()) + 1}"

    # LA ESCALERA DE LA REFORJA (14 peldaños)
    t = TEXTO[F_GE]
    C["Reforja"] = []
    for m in re.finditer(r'new PeldanoReforja\("([^"]+)",\s*(\d+),\s*([-+0-9.]+)f,\s*([-+0-9.]+)f,\s*([-+0-9.]+)f,\s*([-+0-9.]+)f,\s*([-+0-9.]+)f,\s*([-+]\d+),\s*([-+0-9.]+)f\)', t):
        g = m.groups()
        C["Reforja"].append(dict(nombre=g[0], nivel=int(g[1]), dano=float(g[2]), velocidad=float(g[3]),
                                 critico=float(g[4]), mana=float(g[5]), retroceso=float(g[6]),
                                 tier=int(g[7]), valor=float(g[8]),
                                 linea=f"{corto(F_GE)}:{t.count(chr(10), 0, m.start()) + 1}"))
    if len(C["Reforja"]) != 14:
        raise SystemExit(f"La escalera de la reforja debería tener 14 peldaños y leí {len(C['Reforja'])}")
    return C


# ----------------------------------------------------------------------------
# 2) EL ESPEJO 1:1 DE LAS FÓRMULAS (float32 donde el C# usa float)
# ----------------------------------------------------------------------------
class Espejo:
    def __init__(self, C):
        self.C = C

    # WeaponScaling.cs:40  MagicDamageMult
    def mult_magico(self, n):
        return f32(1.0) + f32(n) * f32(self.C["MagicDamagePerLevel"])

    # WeaponScaling.cs:47  SummonDamageMult
    def mult_invocacion(self, n):
        return f32(1.0) + f32(n) * f32(self.C["SummonDamagePerLevel"])

    # WeaponScaling.cs:53  CritBonus
    def crit(self, n):
        c = f32(n) * f32(self.C["CritPerLevel"]) * f32(self.C["CritX100"])
        if c > f32(self.C["CritTope"]):
            c = f32(self.C["CritTope"])
        return c

    # WeaponScaling.cs:61  ArmorPenBonus
    def penetracion(self, n):
        p = f32((n // self.C["PenDiv"]) * self.C["PenPorEscalon"])
        if p > f32(self.C["PenTope"]):
            p = f32(self.C["PenTope"])
        return p

    # WeaponScaling.cs:75  UseSpeedMult (con su redondeo a ticks enteros)
    def velocidad_nivel(self, n, base):
        if base <= 0:
            return f32(1.0), base
        red = f32(n) * f32(self.C["UseSpeedPerLevel"])
        if red > f32(self.C["VelRedTope"]):
            red = f32(self.C["VelRedTope"])
        eff = int(f32(base) * (f32(1.0) - red))
        if eff < 1:
            eff = 1
        return f32(eff) / f32(base), eff

    # GrimoireEternal.cs:267 IndiceEtiqueta · :277 PeldanoDe
    def peldano(self, n):
        idx = 0
        for i, p in enumerate(self.C["Reforja"]):
            if n >= p["nivel"]:
                idx = i
        return idx

    # GrimoireEternal.cs:628 FactorVelocidadTotal (nivel × reforja, tope 7 ticks)
    def factor_velocidad(self, n, base=None):
        base = self.C["UseTimeBase"] if base is None else base
        factor, eff_nivel = self.velocidad_nivel(n, base)
        factor = factor * (f32(1.0) - f32(self.C["Reforja"][self.peldano(n)]["velocidad"]))
        ticks = int(math.floor(f32(base) * factor))
        if ticks < self.C["MinTicksUso"]:
            ticks = self.C["MinTicksUso"]
        if ticks > base * self.C["TicksMaxMult"]:
            ticks = base * self.C["TicksMaxMult"]
        return f32(ticks) / f32(base), ticks, eff_nivel

    # WeaponScaling.cs:259 KnockbackMult × GrimoireEternal.cs:574 (columna Retroceso)
    def retroceso(self, n):
        b = f32((n // self.C["RetroDiv"]) * self.C["RetroPorEscalon"])
        if b > f32(self.C["RetroTope"]):
            b = f32(self.C["RetroTope"])
        mult_nivel = f32(1.0) + b
        total = mult_nivel * (f32(1.0) + f32(self.C["Reforja"][self.peldano(n)]["retroceso"]))
        return mult_nivel, total, f32(self.C["RetroBase"]) * total

    # WeaponScaling.cs:99 MinionManaCost · GrimoireEternal.cs:707 (× maná del peldaño)
    def coste_mana(self, n):
        c = self.C["ManaCostBase"] + n
        if c > self.C["ManaCostTope"]:
            c = self.C["ManaCostTope"]
        con_reforja = int(math.ceil(f32(c) * (f32(1.0) + f32(self.C["Reforja"][self.peldano(n)]["mana"]))))
        return c, con_reforja

    # WeaponScaling.cs:125 BonusMana · :128 BonusLife
    def mana_max(self, n):
        return n // self.C["ManaDiv"]

    def vida_max(self, n):
        return (n // self.C["VidaDiv"]) * self.C["VidaPorEscalon"]

    # WeaponScaling.cs:271 ManaRegen · :279 LifeRegen · :291 DamageReduction
    def regen_mana(self, n):
        r = n // self.C["RegenManaDiv"]
        return min(r, self.C["RegenManaTope"])

    def regen_vida(self, n):
        r = f32((n // self.C["RegenVidaDiv"]) * self.C["RegenVidaPorEscalon"])
        return min(r, f32(self.C["RegenVidaTope"]))

    def reduccion(self, n):
        r = f32((n // self.C["RedDiv"]) * self.C["RedPorEscalon"])
        return min(r, f32(self.C["RedTope"]))

    # WeaponScaling.cs:302 LifestealPercent
    def robo_vida(self, n):
        if n < self.C["RoboDesde"]:
            return f32(0.0)
        return f32((n // self.C["RoboDiv"]) * self.C["RoboPorEscalon"])

    # WeaponScaling.cs:338 ExtraProjectiles · :349 BoltAreaDamage · :361 MinionHitCooldown
    def extra_proyectiles(self, n):
        return 0 if n < self.C["ExtraDesde"] else n // self.C["ExtraCada"]

    def area_px(self, n):
        return min(n, self.C["AreaTope"])

    def cooldown_golpe(self, n):
        return max(self.C["CooldownMin"], self.C["CooldownBase"] - n // self.C["CooldownDiv"])

    # WeaponScaling.cs:364 MinionContactDamageMult · :372 MinionSpeedMult · :380 MinionDetectionRange
    def dano_rayo(self, n):
        b = f32((n // self.C["ContactoDiv"]) * self.C["ContactoPorEscalon"])
        return f32(1.0) + min(b, f32(self.C["ContactoTope"]))

    def velocidad_ojo(self, n):
        b = f32((n // self.C["VelOjoDiv"]) * self.C["VelOjoPorEscalon"])
        return f32(1.0) + min(b, f32(self.C["VelOjoTope"]))

    def rango(self, n):
        r = f32(self.C["RangoBase"]) + f32((n // self.C["RangoDiv"]) * self.C["RangoPorEscalon"])
        return min(r, f32(self.C["RangoTope"]))

    # WeaponScaling.cs:394 MinionChainCount
    def cadena(self, n):
        return self.C["CadenaBase"] + min(n // self.C["CadenaCada"], self.C["CadenaTopeExtra"])

    # WeaponScaling.cs:427 HomingAcel · :439 HomingTope
    def _homing_t(self, n):
        if n <= self.C["HomingDesde"]:
            return None
        return min((n - self.C["HomingResta"]) / self.C["HomingRango"], 1.0)

    def homing_acel(self, n):
        t = self._homing_t(n)
        return f32(1.0) if t is None else f32(1.0) + f32(self.C["HomingAcelTope"]) * f32(math.sqrt(t))

    def homing_tope(self, n):
        t = self._homing_t(n)
        return f32(1.0) if t is None else f32(1.0) + f32(self.C["HomingVelTope"]) * f32(math.sqrt(t))

    # WeaponScaling.cs:163 TechoOjosEterno · ShardPlayer.cs:678 (× factor de presencia)
    def ojos(self, n):
        if n < self.C["OjosPrimerUmbral"]:
            return 0
        if n < self.C["OjosSegundoUmbral"]:
            return 1
        return min(self.C["EscuadronEterno"], self.C["OjosBase"] + (n - self.C["OjosDesdeNivel"]) // self.C["OjosCada"])

    # OjoEternoMinion.cs:287 VelocidadNivel · :298 CadenciaPersonal (RitmoPropio = 1)
    def ritmo_vel(self, n):
        return f32(1.0) + f32(self.C["RitmoVelPor"]) * f32(min(n - self.C["RitmoVelResta"], self.C["RitmoVelTope"])) / f32(self.C["RitmoVelDiv"])

    def cadencia(self, n):
        return max(self.C["RitmoMin"], int(f32(self.C["RitmoCadencia"]) / (self.ritmo_vel(n) * f32(1.0))))

    # AlmaEternoGlobalItem.cs:114 SombrasCap · FaucesGlobalNPC.cs:502
    def sombras_cap(self, n):
        return self.C["SombrasBase"] + n // self.C["SombrasNivelDiv"]

    def fauces(self, n):
        return max(1, min(self.C["FaucesTope"], self.C["FaucesBase"] + n // self.C["FaucesCada"]))

    # ShardLevelItem.cs:87 XPForNextLevel · ShardLevelSystem.cs:139 (término de nivel del jefe)
    def xp_siguiente(self, n):
        return int(self.C["XPBase"] * math.pow(n, self.C["XPExponente"]))

    def xp_jefe_termino(self, n):
        return int(f32(self.C["XPJefeMult"]) * f32(max(1, n)) * f32(self.C["XPJefeSuma"]))

    # GrimoireEternal.cs:498 (precio del libro) · WeaponScaling.cs:210 DanoOjosDelEterno (despertar 0, festín 0)
    def valor_libro(self, n):
        p = self.C["Reforja"][self.peldano(n)]
        return int(f32(self.C["ValorBaseLibro"]) * (f32(1.0) + f32(p["valor"])))

    def dano_ojo(self, n):
        d = f32(self.C["DanoBase"]) * self.mult_invocacion(max(0, n))
        d = d * (f32(1.0) + f32(0.0))                 # despertar 0
        d = d * (f32(1.0) + f32(self.C["Reforja"][self.peldano(n)]["dano"]))
        d = d + f32(0.70) * f32(0)                    # AtaqueBaseEstrella(0) = 0
        return max(1, int(d))


# Valores razonados A MANO sobre el código (para verificar el espejo)
ESPERADO_A_MANO = {
    # nivel: (ticks solo nivel (WeaponScaling:75), % mágico, % crítico, % retroceso nivel, ojos, saltos cadena)
    1:    (21, 2.2,   0.2,  0.0, 0, 2),
    2:    (21, 4.4,   0.4,  0.0, 0, 2),
    10:   (21, 22.0,  2.0, 10.0, 2, 2),
    25:   (20, 55.0,  5.0, 20.0, 3, 3),
    50:   (18, 110.0, 10.0, 50.0, 6, 4),
    75:   (17, 165.0, 15.0, 70.0, 8, 5),
    100:  (15, 220.0, 20.0, 100.0, 11, 7),
    250:  (12, 550.0, 50.0, 100.0, 11, 7),
    500:  (12, 1100.0, 100.0, 100.0, 11, 7),
    1000: (12, 2200.0, 100.0, 100.0, 11, 7),
    2500: (12, 5500.0, 100.0, 100.0, 11, 7),
    5000: (12, 11000.0, 100.0, 100.0, 11, 7),
}


# ----------------------------------------------------------------------------
# 3) LA TABLA: una fila por nivel
# ----------------------------------------------------------------------------
COLUMNAS_BASE = [  # (clave, encabezado, unidad)
    ("xp_siguiente", "XP para el siguiente nivel", "XP"),
    ("pct_magico", "Daño mágico +", "%"),
    ("pct_invocacion", "Daño de invocación +", "%"),
    ("reforza_idx", "Peldaño de reforja (índice)", "0-13"),
    ("reforza_nombre", "Reforja (modificador)", "—"),
    ("reforza_dano", "Reforja: daño", "%"),
    ("reforza_vel", "Reforja: velocidad", "%"),
    ("reforza_crit", "Reforja: crítico", "%"),
    ("reforza_mana", "Reforja: coste de maná", "%"),
    ("reforza_retro", "Reforja: retroceso", "%"),
    ("mult_dano_nivel", "Multiplicador de daño total del nivel", "×"),
    ("dano_libro", "Daño del libro (base × multiplicador)", "daño"),
    ("dano_ojo", "Daño de nacimiento de un ojo", "daño"),
    ("crit_total", "Probabilidad de crítico mágico +", "%"),
    ("penetracion", "Penetración de armadura mágica +", "%"),
    ("ticks_nivel", "useTime solo nivel (WeaponScaling)", "ticks"),
    ("ticks_total", "useTime efectivo (nivel × reforja)", "ticks"),
    ("ticks_tml", "useTime que aplica tML: (int)(22 × factor)", "ticks"),
    ("vel_factor", "Factor de velocidad total", "×"),
    ("vel_pct", "Velocidad de uso +", "%"),
    ("retro_mult_nivel", "Multiplicador de retroceso (solo nivel)", "×"),
    ("retro_mult_total", "Multiplicador de retroceso total", "×"),
    ("retro_abs", "Retroceso absoluto (3 × multiplicador)", "knockback"),
    ("mana_max", "Maná máximo +", "maná"),
    ("vida_max", "Vida máxima +", "vida"),
    ("regen_mana", "Regeneración de maná +", "maná/s"),
    ("regen_vida", "Regeneración de vida +", "vida/s"),
    ("reduccion", "Daño recibido −", "%"),
    ("robo_vida", "Robo de vida", "%"),
    ("ojos", "Ojos del escuadrón (tope)", "ojos"),
    ("ojos_bolsa", "Ojos con el libro en la bolsa (×0,25)", "ojos"),
    ("coste_mana", "Coste de maná del ojo (solo nivel)", "maná"),
    ("coste_mana_reforza", "Coste de maná del ojo con reforja (CanUseItem)", "maná"),
    ("extra_proyectiles", "Proyectiles extra (solo tooltip)", "proyectiles"),
    ("area_px", "Radio de daño en área", "px"),
    ("dano_rayo", "Daño del rayo de los ojos +", "%"),
    ("vel_ojo", "Velocidad de los ojos +", "%"),
    ("rango", "Rango de detección de los ojos", "px"),
    ("cadena", "Saltos del rayo en cadena", "enemigos"),
    ("ritmo_vel_pct", "Velocidad de ataque de los ojos +", "%"),
    ("cadencia", "Cadencia de disparo del ojo (ritmo propio = 1)", "ticks"),
    ("cooldown_golpe", "Hit cooldown del ojo (SIN call sites)", "ticks"),
    ("homing_acel", "Seguimiento: aceleración", "×"),
    ("homing_tope", "Seguimiento: tope de velocidad", "×"),
    ("sombras_cap", "Sombras de la página (tope)", "sombras"),
    ("fauces", "FaucesGlobalNPC: n", "—"),
    ("valor_libro", "Precio del libro", "monedas de cobre"),
    ("xp_jefe_termino", "XP de jefe: término de nivel", "XP"),
    ("hito_anunciado", "Hito anunciado (múltiplo de 50)", "0/1"),
]
COLUMNAS_TEXTO = {"reforza_nombre"}
COLUMNAS_ENTERO = {"xp_siguiente", "reforza_idx", "dano_libro", "dano_ojo", "ticks_nivel", "ticks_total", "ticks_tml",
                   "mana_max", "vida_max", "regen_mana", "ojos", "ojos_bolsa", "coste_mana", "coste_mana_reforza",
                   "extra_proyectiles", "area_px", "cadena", "cadencia", "cooldown_golpe", "sombras_cap", "fauces",
                   "valor_libro", "xp_jefe_termino", "hito_anunciado"}


def fila(E, n, base=22):
    p = E.C["Reforja"][E.peldano(n)]
    f_total, ticks_total, ticks_nivel = E.factor_velocidad(n, base)
    ticks_tml = int(f32(base) * f_total)
    retro_nivel, retro_total, retro_abs = E.retroceso(n)
    r = {
        "xp_siguiente": E.xp_siguiente(n),
        "pct_magico": float((E.mult_magico(n) - f32(1.0)) * f32(100)),
        "pct_invocacion": float((E.mult_invocacion(n) - f32(1.0)) * f32(100)),
        "reforza_idx": E.peldano(n), "reforza_nombre": p["nombre"],
        "reforza_dano": p["dano"] * 100, "reforza_vel": p["velocidad"] * 100,
        "reforza_crit": p["critico"] * 100, "reforza_mana": p["mana"] * 100, "reforza_retro": p["retroceso"] * 100,
        "mult_dano_nivel": float(E.mult_magico(n) * (f32(1.0) + f32(p["dano"]))),
        "dano_libro": int(f32(E.C["DanoBase"]) * E.mult_magico(n) * (f32(1.0) + f32(p["dano"]))),
        "dano_ojo": E.dano_ojo(n),
        "crit_total": float(E.crit(n) + f32(p["critico"]) * f32(100)),
        "penetracion": float(E.penetracion(n)),
        "ticks_nivel": ticks_nivel, "ticks_total": ticks_total, "ticks_tml": ticks_tml,
        "vel_factor": float(f_total),
        "vel_pct": float((f32(1.0) - f_total) * f32(100)),
        "retro_mult_nivel": float(retro_nivel), "retro_mult_total": float(retro_total), "retro_abs": float(retro_abs),
        "mana_max": E.mana_max(n), "vida_max": E.vida_max(n),
        "regen_mana": E.regen_mana(n), "regen_vida": float(E.regen_vida(n)),
        "reduccion": float(E.reduccion(n) * f32(100)),
        "robo_vida": float(E.robo_vida(n) * f32(100)),
        "ojos": E.ojos(n), "ojos_bolsa": int(f32(E.ojos(n)) * f32(E.C["FactorBolsa"])),
        "coste_mana": E.coste_mana(n)[0], "coste_mana_reforza": E.coste_mana(n)[1],
        "extra_proyectiles": E.extra_proyectiles(n), "area_px": E.area_px(n),
        "dano_rayo": float((E.dano_rayo(n) - f32(1.0)) * f32(100)),
        "vel_ojo": float((E.velocidad_ojo(n) - f32(1.0)) * f32(100)),
        "rango": float(E.rango(n)), "cadena": E.cadena(n),
        "ritmo_vel_pct": float((E.ritmo_vel(n) - f32(1.0)) * f32(100)),
        "cadencia": E.cadencia(n), "cooldown_golpe": E.cooldown_golpe(n),
        "homing_acel": float(E.homing_acel(n)), "homing_tope": float(E.homing_tope(n)),
        "sombras_cap": E.sombras_cap(n), "fauces": E.fauces(n),
        "valor_libro": E.valor_libro(n), "xp_jefe_termino": E.xp_jefe_termino(n),
        "hito_anunciado": 1 if n % E.C["HitoCada"] == 0 else 0,
    }
    return r


# Estadísticas DISCRETAS: cuando alguna cambia, el nivel es un HITO
DISCRETAS = ["reforza_idx", "ticks_total", "ojos", "cadena", "mana_max", "vida_max", "regen_mana", "regen_vida",
             "reduccion", "robo_vida", "extra_proyectiles", "cadencia", "cooldown_golpe", "sombras_cap", "fauces",
             "dano_rayo", "vel_ojo", "rango", "coste_mana_reforza", "ritmo_vel_pct", "homing_acel"]
NOMBRES_BONITOS = {
    "reforza_idx": "Reforza", "ticks_total": "useTime", "ojos": "Ojos del escuadrón", "cadena": "Saltos de cadena",
    "mana_max": "Maná máximo", "vida_max": "Vida máxima", "regen_mana": "Regen. de maná", "regen_vida": "Regen. de vida",
    "reduccion": "Reducción de daño", "robo_vida": "Robo de vida", "extra_proyectiles": "Proyectiles extra (solo tooltip)",
    "cadencia": "Cadencia del ojo", "cooldown_golpe": "Hit cooldown (sin call sites)", "sombras_cap": "Sombras de página",
    "fauces": "FaucesGlobalNPC n", "dano_rayo": "Daño del rayo", "vel_ojo": "Velocidad de ojos", "rango": "Rango de detección",
    "coste_mana_reforza": "Coste de maná (CanUseItem)", "ritmo_vel_pct": "Ritmo de los ojos", "homing_acel": "Seguimiento",
}


def construir_tabla(E):
    filas = [fila(E, n) for n in range(0, NIVEL_MAX + 1)]
    prev = filas[0]
    for n in range(1, NIVEL_MAX + 1):
        r = filas[n]
        r["cambios"] = []
        for c in DISCRETAS:
            a, b = prev[c], r[c]
            if c == "ritmo_vel_pct" and n <= 100:
                continue  # crece cada nivel (continua hasta 100): no es escalón
            if c == "homing_acel" and n > 100:
                continue  # crece cada nivel (raíz): no es escalón
            if a != b:
                if c == "reforza_idx":
                    p = E.C["Reforja"][b]
                    r["cambios"].append(f"REFORZA → ({p['nombre']}): daño {p['dano']:+.0%} · velocidad {p['velocidad']:+.0%} · "
                                        f"crítico {p['critico']:+.0%} · maná {p['mana']:+.0%} · retroceso {p['retroceso']:+.0%}")
                elif c == "robo_vida":
                    r["cambios"].append(f"Robo de vida: {b:.1f} % ({b - a:+.1f} %)" if a == 0 else f"Robo de vida {b:.1f} % ({b - a:+.1f} %)")
                else:
                    r["cambios"].append(f"{NOMBRES_BONITOS.get(c, c)}: {a} → {b} ({b - a:+g})")
        r["es_hito"] = 1 if r["cambios"] else 0
        prev = r
    filas[0]["cambios"] = []
    filas[0]["es_hito"] = 0
    return filas


# ----------------------------------------------------------------------------
# 4) VERIFICACIÓN DEL ESPEJO
# ----------------------------------------------------------------------------
def verificar_a_mano(E):
    ok = True
    print("\n=== VERIFICACIÓN DEL ESPEJO CONTRA EL RAZONAMIENTO A MANO (WeaponScaling.cs) ===")
    print("nivel | ticks solo nivel esp/mir | ticks con reforja | %mágico esp/mir | %crít esp/mir | %retro esp/mir | ojos | cadena")
    for n in NIVELES_VERIFICACION:
        ticks, pm, pc, pr, ojos, cad = ESPERADO_A_MANO[n]
        # El 2º valor es el useTime total (nivel × reforja, tope 7 ticks); el 3º es el useTime SOLO del nivel
        # (WeaponScaling.cs:75), que es lo que recoge la tabla ESPERADO_A_MANO.
        _, ticks_total, eff = E.factor_velocidad(n)
        m_pct = float((E.mult_magico(n) - f32(1)) * f32(100))
        m_crit = float(E.crit(n))
        m_retro = float((E.retroceso(n)[0] - f32(1)) * f32(100))
        m_ojos, m_cad = E.ojos(n), E.cadena(n)
        bien = (eff == ticks and abs(m_pct - pm) < 1e-3 and abs(m_crit - pc) < 1e-3
                and abs(m_retro - pr) < 1e-3 and m_ojos == ojos and m_cad == cad)
        ok &= bien
        print(f"{n:5d} | {ticks:3d}/{eff:3d} | {ticks_total:3d} | {pm:8.1f}/{m_pct:8.1f} | {pc:6.1f}/{m_crit:6.1f} | {pr:6.1f}/{m_retro:6.1f} | {m_ojos:2d}/{m_ojos:2d} | {m_cad}/{m_cad}  {'OK' if bien else 'FALLA'}")
    print("RESULTADO:", "ESPEJO VERIFICADO A MANO" if ok else "DISCREPANCIA")
    return ok


def verificar_dotnet(E, filas):
    """Mini-programa C# opcional: reproduce las MISMAS fórmulas con float de C#."""
    dotnet = shutil.which("dotnet")
    if not dotnet and os.path.exists("/tmp/sdk/dotnet") and os.access("/tmp/sdk/dotnet", os.X_OK):
        dotnet = "/tmp/sdk/dotnet"   # SDK portable del sandbox (8.0.404), no está en PATH
    if not dotnet:
        print("\n[dotnet] No está disponible en este sandbox: la verificación en C# real queda pendiente (espejo verificado a mano).")
        return None
    # Sin red: telemetría fuera y sin mensajes de primera ejecución
    entorno = dict(os.environ, DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1", DOTNET_SKIP_FIRST_TIME_EXPERIENCE="1")
    C, R = E.C, E.C["Reforja"]
    dirp = "/home/z/my-project/scripts/dotnet_espejo_v6189"
    os.makedirs(dirp, exist_ok=True)
    # El CLI no debe tocar los dotfiles del home: su "home" y su caché de paquetes van junto al proyecto.
    entorno["DOTNET_CLI_HOME"] = dirp + "/home"
    entorno["NUGET_PACKAGES"] = dirp + "/home/nuget/packages"
    with open(dirp + "/espejo.csproj", "w") as f:
        f.write('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
                '<TargetFramework>net8.0</TargetFramework><Nullable>disable</Nullable><ImplicitUsings>disable</ImplicitUsings></PropertyGroup></Project>')
    clases = []
    for i, p in enumerate(R):
        clases.append(f'reforna[{i}] = ("{p["nombre"]}", {p["nivel"]}, {p["dano"]}f, {p["velocidad"]}f, {p["critico"]}f, {p["mana"]}f, {p["retroceso"]}f);')
    codigo = f'''
using System;
public static class Programa {{
    public static (string, int, float, float, float, float, float)[] reforna = new (string, int, float, float, float, float, float)[14];
    public static int Indice(int n) {{ int idx = 0; for (int i = 0; i < 14; i++) if (n >= reforna[i].Item2) idx = i; return idx; }}
    public static float Magic(int l) => 1f + l * {C["MagicDamagePerLevel"]}f;
    public static float Summon(int l) => 1f + l * {C["SummonDamagePerLevel"]}f;
    public static float Crit(int l) {{ float c = l * {C["CritPerLevel"]}f * {C["CritX100"]}f; if (c > {C["CritTope"]}f) c = {C["CritTope"]}f; return c; }}
    public static float Pen(int l) {{ float p = (l / {C["PenDiv"]}) * {C["PenPorEscalon"]}f; if (p > {C["PenTope"]}f) p = {C["PenTope"]}f; return p; }}
    public static (float, int) Vel(int l, int b) {{ float r = l * {C["UseSpeedPerLevel"]}f; if (r > {C["VelRedTope"]}f) r = {C["VelRedTope"]}f; int e = (int)(b * (1f - r)); if (e < 1) e = 1; return ((float)e / b, e); }}
    public static (float, int) Factor(int n, int b) {{ float f = Vel(n, b).Item1; f *= 1f - reforna[Indice(n)].Item4; int t = (int)Math.Floor(b * f); if (t < {C["MinTicksUso"]}) t = {C["MinTicksUso"]}; if (t > b * {C["TicksMaxMult"]}) t = b * {C["TicksMaxMult"]}; return ((float)t / b, t); }}
    public static float Retro(int l) {{ float b = (l / {C["RetroDiv"]}) * {C["RetroPorEscalon"]}f; if (b > {C["RetroTope"]}f) b = {C["RetroTope"]}f; return 1f + b; }}
    public static float Ritmo(int l) => 1f + {C["RitmoVelPor"]}f * Math.Min(l - {C["RitmoVelResta"]}, {C["RitmoVelTope"]}) / {C["RitmoVelDiv"]}f;
    public static int Cadencia(int l) => Math.Max({C["RitmoMin"]}, (int)({C["RitmoCadencia"]} / (Ritmo(l) * 1f)));
    public static float Homing(int n) {{ if (n <= {C["HomingDesde"]}) return 1f; double t = (n - {C["HomingResta"]}) / {C["HomingRango"]}; if (t > 1.0) t = 1.0; return 1f + {C["HomingAcelTope"]}f * (float)Math.Sqrt(t); }}
    public static int Ojo(int l) {{ float d = {C["DanoBase"]} * Summon(Math.Max(0, l)); d *= 1f + reforna[Indice(l)].Item3; return Math.Max(1, (int)d); }}
    public static void Main() {{
        {chr(10).join("        " + c for c in clases)}
        foreach (int n in new int[] {{ {", ".join(str(x) for x in NIVELES_VERIFICACION)} }})
            Console.WriteLine("{{0}};{{1:R}};{{2:R}};{{3:R}};{{4}};{{5:R}};{{6}};{{7:R}};{{8}};{{9:R}};{{10}}", n, Magic(n), Crit(n), Pen(n), Factor(n, {C["UseTimeBase"]}).Item2, Retro(n), Ojo(n), Ritmo(n), Cadencia(n), Homing(n), Vel(n, {C["UseTimeBase"]}).Item2);
    }}
}}
'''
    with open(dirp + "/Program.cs", "w") as f:
        f.write(codigo)
    try:
        r = subprocess.run([dotnet, "run", "--project", dirp + "/espejo.csproj", "-c", "Release"],
                           capture_output=True, text=True, timeout=420, env=entorno)
        out = [l for l in r.stdout.splitlines() if re.match(r"^\d+;", l)]
        if not out:
            print("\n[dotnet] No produjo salida:", r.stderr[-600:])
            return None
        print("\n=== VERIFICACIÓN DEL ESPEJO CONTRA C# REAL (dotnet, float de 32 bits) ===")
        print("nivel | Magic C#/py | Crit C#/py | Pen C#/py | ticks C#/py | Retro C#/py | Ojo C#/py | Ritmo C#/py | Cadencia | Homing C#/py")
        ok = True
        for l in out:
            v = l.split(";")
            n = int(v[0])
            f = filas[n]
            cs = dict(magic=float(v[1]), crit=float(v[2]), pen=float(v[3]), ticks=int(v[4]), retro=float(v[5]),
                      ojo=int(v[6]), ritmo=float(v[7]), cad=int(v[8]), homing=float(v[9]), vel=int(v[10]))
            py = dict(magic=float(E.mult_magico(n)), crit=float(E.crit(n)), pen=float(E.penetracion(n)),
                      ticks=f["ticks_total"], retro=float(E.retroceso(n)[0]), ojo=f["dano_ojo"],
                      ritmo=float(E.ritmo_vel(n)), cad=f["cadencia"], homing=f["homing_acel"], vel=f["ticks_nivel"])
            dif = [k for k in cs if (abs(cs[k] - py[k]) > 1e-6 if isinstance(cs[k], float) else cs[k] != py[k])]
            ok &= not dif
            print(f"{n:5d} | {cs['magic']:.6g}/{py['magic']:.6g} | {cs['crit']:.4g}/{py['crit']:.4g} | {cs['pen']:.3g}/{py['pen']:.3g} | {cs['ticks']}/{py['ticks']} | "
                  f"{cs['retro']:.4g}/{py['retro']:.4g} | {cs['ojo']}/{py['ojo']} | {cs['ritmo']:.6g}/{py['ritmo']:.6g} | {cs['cad']}/{py['cad']} | {cs['homing']:.5g}/{py['homing']:.5g}  {'OK' if not dif else 'FALLA ' + str(dif)}")
        print("RESULTADO:", "ESPEJO == C# REAL" if ok else "DISCREPANCIA")
        return ok
    except Exception as e:
        print("\n[dotnet] Falló la compilación/ejecución:", repr(e)[:300])
        return None


# ----------------------------------------------------------------------------
# 5) MAIN
# ----------------------------------------------------------------------------
def main():
    C = extraer()
    E = Espejo(C)
    filas = construir_tabla(E)

    print("=== CONSTANTES LEÍDAS DEL .CS (archivo:línea) ===")
    for k, v in PROV.items():
        print(f"  {k:22s} = {v}")
    print("  Reforza (peldaños):", ", ".join(f"{p['nivel']}→{p['nombre']} @{p['linea']}" for p in C["Reforja"]))

    ok_mano = verificar_a_mano(E)
    ok_dotnet = verificar_dotnet(E, filas)

    # Tabla resumen por pantalla
    print("\n=== TABLA RESUMEN (nivel normal puro: despertar 0, sin festín, libro en la mano) ===")
    claves = ["xp_siguiente", "pct_magico", "pct_invocacion", "reforza_nombre", "dano_libro", "dano_ojo", "crit_total",
              "penetracion", "ticks_total", "retro_mult_total", "mana_max", "vida_max", "regen_mana", "regen_vida",
              "reduccion", "robo_vida", "ojos", "coste_mana", "dano_rayo", "vel_ojo", "rango", "cadena", "cadencia",
              "homing_acel", "sombras_cap", "fauces", "valor_libro"]
    print("nivel | " + " | ".join(claves))
    for n in NIVELES_VERIFICACION:
        f = filas[n]
        print(f"{n:5d} | " + " | ".join(str(f[c]) for c in claves))

    # Saturaciones: primer nivel donde la estadística llega a su tope y ya no se mueve
    saturan = []
    for c in ["crit_total", "penetracion", "ticks_nivel", "retro_mult_nivel", "regen_mana", "regen_vida", "reduccion",
              "ojos", "coste_mana", "area_px", "dano_rayo", "vel_ojo", "rango", "cadena", "cadencia", "homing_acel",
              "sombras_cap", "fauces", "ritmo_vel_pct", "reforza_idx"]:
        final = filas[NIVEL_MAX][c]
        primero = next(n for n in range(1, NIVEL_MAX + 1) if filas[n][c] == final and all(filas[m][c] == final for m in range(n, NIVEL_MAX + 1, 1)))
        if primero > 1 or c == "reforza_idx":
            saturan.append(dict(estadistica=c, tope=final, nivel=primero))

    hitos = [filas[n] for n in range(1, NIVEL_MAX + 1) if filas[n]["es_hito"]]
    muertos = sum(1 for n in range(1, NIVEL_MAX + 1) if not filas[n]["es_hito"])
    desajuste_ticks = [n for n in range(1, NIVEL_MAX + 1) if filas[n]["ticks_tml"] != filas[n]["ticks_total"]]
    print(f"\nHitos (niveles con algún escalón): {len(hitos)} · niveles sin escalón (solo crece el % continuo): {muertos}")
    print("Saturaciones:", ", ".join(f"{s['estadistica']}→tope {s['tope']} en nivel {s['nivel']}" for s in saturan))
    print("Niveles donde (int)(22×factor) de tML no coincide con el tope interno:", desajuste_ticks[:20], "… total", len(desajuste_ticks))

    # CSV
    os.makedirs(os.path.dirname(SALIDA_CSV), exist_ok=True)
    cols = [c for c, _, _ in COLUMNAS_BASE]
    with open(SALIDA_CSV, "w", newline="", encoding="utf-8") as f:
        w = csv.writer(f, delimiter=";")
        enc = ["Nivel"] + [h for _, h, _ in COLUMNAS_BASE] + [f"Δ {h} (vs nivel anterior)" for c, h, _ in COLUMNAS_BASE if c not in COLUMNAS_TEXTO] + ["Es hito (0/1)", "Qué cambia en este nivel"]
        w.writerow(enc)
        for n in range(1, NIVEL_MAX + 1):
            r, p = filas[n], filas[n - 1]
            deltas = []
            for c in cols:
                if c in COLUMNAS_TEXTO:
                    continue
                a, b = p[c], r[c]
                deltas.append("" if (c == "xp_siguiente" and n == 1) else (b - a if isinstance(b, (int, float)) else ""))
            w.writerow([n] + [r[c] for c in cols] + deltas + [r["es_hito"], " | ".join(r["cambios"])])

    # JSON para el libro Excel y el informe Word
    datos = dict(
        constantes={k: v for k, v in C.items() if k != "Reforja"}, reforza=C["Reforja"], provenencia=PROV,
        columnas=[dict(clave=c, encabezado=h, unidad=u, entero=c in COLUMNAS_ENTERO, texto=c in COLUMNAS_TEXTO) for c, h, u in COLUMNAS_BASE],
        discretas=DISCRETAS, nombres_bonitos=NOMBRES_BONITOS, niveles_verificacion=NIVELES_VERIFICACION,
        filas=[filas[n] for n in range(1, NIVEL_MAX + 1)], fila0=filas[0],
        saturaciones=saturan, n_hitos=len(hitos), n_muertos=muertos, desajuste_ticks=desajuste_ticks,
        verificado_mano=ok_mano, verificado_dotnet=ok_dotnet,
    )
    with open(SALIDA_JSON, "w", encoding="utf-8") as f:
        json.dump(datos, f, ensure_ascii=False)
    print(f"\nCSV  → {SALIDA_CSV}  ({NIVEL_MAX} filas × {len(enc)} columnas)")
    print(f"JSON → {SALIDA_JSON}")


if __name__ == "__main__":
    main()
