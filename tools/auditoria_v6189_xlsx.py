#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Generador del libro Excel de la auditoría de estadísticas del Grimorio Eterno (v6.189).
Entrada : /home/z/my-project/scripts/auditoria_v6189_datos.json  (producido por auditoria_estadisticas_v6189.py)
Salida  : /home/z/my-project/download/Auditoria_Estadisticas_Grimorio_Nivel_1-5000_v6.189.xlsx

Hojas: «Cómo funciona» · «Niveles 1–5000» · «Hitos» · «Resumen» (+ gráfica nativa de líneas, eje X logarítmico).
No toca ningún archivo del mod: solo lee el JSON.
"""
import json, sys, os, time

XLSX_SKILL_DIR = "/home/z/my-project/skills/xlsx"
for sub in (XLSX_SKILL_DIR, XLSX_SKILL_DIR + "/templates"):
    if sub not in sys.path:
        sys.path.insert(0, sub)
import base                      # tokens de diseño (paleta, fuentes, estilos)
from base import (setup_sheet, style_header_row, style_data_row, style_total_row, font_body, font_caption,
                  font_subheader, fill_total, border_total, align_number, align_text, align_header,
                  PRIMARY, NEUTRAL_900, NEUTRAL_600, SECONDARY, CHART_COLORS, auto_fit_columns, make_chart_title,
                  apply_chart_colors)
from openpyxl import Workbook
from openpyxl.utils import get_column_letter
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.chart import ScatterChart, Reference, Series
from openpyxl.chart.marker import Marker
from openpyxl.formatting.rule import FormulaRule

# Documento en español: la fuente CJK que resuelve base.py en Linux no hace falta aquí.
base.FONT_NAME = "Calibri"
base.HEADER_BOLD = True

ENTRADA = "/home/z/my-project/scripts/auditoria_v6189_datos.json"
SALIDA = "/home/z/my-project/download/Auditoria_Estadisticas_Grimorio_Nivel_1-5000_v6.189.xlsx"
NIVELES_MUESTRA = [1, 10, 50, 100, 250, 500, 1000, 2500, 5000]
NIVEL_MAX = 5000

t0 = time.time()
D = json.load(open(ENTRADA, encoding="utf-8"))
C, PROV, REF = D["constantes"], D["provenencia"], D["reforza"]
FILAS, FILA0, COLUMNAS = D["filas"], D["fila0"], D["columnas"]
COL = {c["clave"]: c for c in COLUMNAS}
assert len(FILAS) == NIVEL_MAX and D["verificado_mano"] and D["verificado_dotnet"]


def L(k):
    """archivo:línea de una constante (tal como lo extrajo el script del .cs)."""
    return PROV[k]


def fx(v, nd=4):
    """Recorta el ruido de float32 para presentar (2.1999955 → 2.2)."""
    if isinstance(v, float):
        return round(v, nd)
    return v


def primera_aparicion(clave):
    """Primer nivel en el que la columna deja de valer lo mismo que en el nivel 0."""
    base_v = FILA0[clave]
    for n in range(1, NIVEL_MAX + 1):
        if fx(FILAS[n - 1][clave]) != fx(base_v):
            return n
    return None


def nivel_tope(clave):
    """Primer nivel a partir del cual la columna ya no cambia nunca más (None si sigue creciendo)."""
    final = fx(FILAS[-1][clave])
    if fx(FILAS[0][clave]) == final:
        return None
    n = NIVEL_MAX
    while n > 1 and fx(FILAS[n - 2][clave]) == final:
        n -= 1
    return n


# ----------------------------------------------------------------------------
# HOJA 1 · CÓMO FUNCIONA
# ----------------------------------------------------------------------------
# (estadística, columnas, claves de proveniencia, fórmula tal cual, en palabras, frecuencia, tope, unidad)
ws_linea = L("MagicBase1").split(":")[0]
ESTADISTICAS = [
    dict(nombre="Daño mágico", cols=["pct_magico", "mult_dano_nivel"], prov=["MagicBase1", "MagicDamagePerLevel"],
         formula=f"1f + level * MagicDamagePerLevel   (MagicDamagePerLevel = {C['MagicDamagePerLevel']}f)",
         palabras="Multiplicador de daño mágico del libro: 1 + nivel × 0,022. La columna «Daño mágico +» es (multiplicador − 1) × 100.",
         frecuencia="Cada nivel (+2,2 % por nivel)", tope="Sin tope (+11 000 % al nivel 5000)", unidad="%"),
    dict(nombre="Daño de invocación", cols=["pct_invocacion"], prov=["SummonDamagePerLevel"],
         formula=f"1f + level * SummonDamagePerLevel   (SummonDamagePerLevel = {C['SummonDamagePerLevel']}f)",
         palabras="Multiplicador de daño de invocación (ojos, escuadrón): 1 + nivel × 0,015.",
         frecuencia="Cada nivel (+1,5 % por nivel)", tope="Sin tope (+7 500 % al nivel 5000)", unidad="%"),
    dict(nombre="Probabilidad de crítico mágico", cols=["crit_total"], prov=["CritX100", "CritTope", "CritPerLevel"],
         formula=f"float crit = level * CritPerLevel * {C['CritX100']:g}f;  if (crit > {C['CritTope']:g}f) crit = {C['CritTope']:g}f;",
         palabras="Crítico del nivel = nivel × 0,2 %. La columna «Probabilidad de crítico mágico +» suma además el crítico del peldaño de reforja (Supremo: +15 %).",
         frecuencia="Cada nivel (+0,2 % por nivel)", tope="100 % al nivel 500 (115 % con el peldaño Supremo)", unidad="%"),
    dict(nombre="Penetración de armadura mágica", cols=["penetracion"], prov=["PenDiv", "PenPorEscalon", "PenTope"],
         formula=f"float pen = (level / {C['PenDiv']}) * {C['PenPorEscalon']:g}f;  if (pen > {C['PenTope']:g}f) pen = {C['PenTope']:g}f;",
         palabras="División entera: solo cuenta cada 5 niveles completos.",
         frecuencia=f"Cada {C['PenDiv']} niveles (+{C['PenPorEscalon']:g} %)", tope=f"{C['PenTope']:g} % al nivel 125", unidad="%"),
    dict(nombre="Velocidad de uso (useTime)", cols=["ticks_nivel", "ticks_total", "ticks_tml", "vel_factor", "vel_pct"],
         prov=["VelRedTope", "UseSpeedPerLevel", "MinTicksUso", "TicksMaxMult"],
         formula=f"float reduction = level * {C['UseSpeedPerLevel']}f; if (reduction > {C['VelRedTope']:g}f) reduction = {C['VelRedTope']:g}f;  "
                 f"int eff = (int)({C['UseTimeBase']} * (1f - reduction));  → total = floor({C['UseTimeBase']} × factor × (1 − velocidad del peldaño)), "
                 f"mínimo {C['MinTicksUso']} ticks",
         palabras="Reducción lineal del tiempo de uso (base 22 ticks). Al truncar a entero se pierde 1 tick cada ~15 niveles; con la reforja el mínimo es 7 ticks.",
         frecuencia="Cada nivel reduce el factor; 1 tick menos cada ~15 niveles", tope=f"−45 % al nivel 150 ({C['UseTimeBase']}×0,55 ≈ 12 ticks); 7 ticks mín. con reforja", unidad="ticks"),
    dict(nombre="Maná máximo", cols=["mana_max"], prov=["ManaDiv"],
         formula=f"BonusMana(int level) => level / {C['ManaDiv']};",
         palabras="División entera: +1 de maná máximo por cada 4 niveles.",
         frecuencia=f"Cada {C['ManaDiv']} niveles (+1)", tope="Sin tope (+1250 al nivel 5000)", unidad="maná"),
    dict(nombre="Vida máxima", cols=["vida_max"], prov=["VidaDiv", "VidaPorEscalon"],
         formula=f"BonusLife(int level) => (level / {C['VidaDiv']}) * {C['VidaPorEscalon']};",
         palabras="División entera: +2 de vida máxima por cada 20 niveles.",
         frecuencia=f"Cada {C['VidaDiv']} niveles (+{C['VidaPorEscalon']})", tope="Sin tope (+500 al nivel 5000)", unidad="vida"),
    dict(nombre="Retroceso (knockback)", cols=["retro_mult_nivel", "retro_mult_total", "retro_abs"], prov=["RetroDiv", "RetroPorEscalon", "RetroTope"],
         formula=f"float bonus = (level / {C['RetroDiv']}) * {C['RetroPorEscalon']:g}f;  if (bonus > {C['RetroTope']:g}f) bonus = {C['RetroTope']:g}f;  return 1f + bonus;",
         palabras="Multiplicador del retroceso base del libro (3,0). El total multiplica además por (1 + retroceso del peldaño de reforja).",
         frecuencia=f"Cada {C['RetroDiv']} niveles (+{C['RetroPorEscalon']*100:g} %)", tope=f"+{C['RetroTope']*100:g} % (×2,0) al nivel 100", unidad="× / %"),
    dict(nombre="Regeneración de maná", cols=["regen_mana"], prov=["RegenManaDiv", "RegenManaTope"],
         formula=f"int regen = level / {C['RegenManaDiv']};  if (regen > {C['RegenManaTope']}) regen = {C['RegenManaTope']};",
         palabras="División entera con tope.",
         frecuencia=f"Cada {C['RegenManaDiv']} niveles (+1)", tope=f"{C['RegenManaTope']} al nivel {C['RegenManaTope']*C['RegenManaDiv']}", unidad="maná/s"),
    dict(nombre="Regeneración de vida", cols=["regen_vida"], prov=["RegenVidaDiv", "RegenVidaPorEscalon", "RegenVidaTope"],
         formula=f"float regen = (level / {C['RegenVidaDiv']}) * {C['RegenVidaPorEscalon']:g}f;  if (regen > {C['RegenVidaTope']:g}f) regen = {C['RegenVidaTope']:g}f;",
         palabras="División entera con tope.",
         frecuencia=f"Cada {C['RegenVidaDiv']} niveles (+{C['RegenVidaPorEscalon']:g})", tope=f"{C['RegenVidaTope']:g} al nivel 200", unidad="vida/s"),
    dict(nombre="Reducción de daño recibido", cols=["reduccion"], prov=["RedDiv", "RedPorEscalon", "RedTope"],
         formula=f"float reduction = (level / {C['RedDiv']}) * {C['RedPorEscalon']:g}f;  if (reduction > {C['RedTope']:g}f) reduction = {C['RedTope']:g}f;",
         palabras="División entera: −1 % del daño recibido por cada 100 niveles.",
         frecuencia=f"Cada {C['RedDiv']} niveles (−{C['RedPorEscalon']*100:g} %)", tope=f"{C['RedTope']*100:g} % al nivel 1000", unidad="%"),
    dict(nombre="Robo de vida (lifesteal)", cols=["robo_vida"], prov=["RoboDesde", "RoboDiv", "RoboPorEscalon"],
         formula=f"if (level < {C['RoboDesde']}) return 0f;  return (level / {C['RoboDiv']}) * {C['RoboPorEscalon']:g}f;",
         palabras="Nada por debajo del nivel 7; después +0,1 % por cada 7 niveles completos. Sin tope.",
         frecuencia=f"Cada {C['RoboDiv']} niveles desde el {C['RoboDesde']} (+{C['RoboPorEscalon']*100:g} %)", tope="Sin tope (71,4 % al nivel 5000)", unidad="%"),
    dict(nombre="Coste de maná del ojo", cols=["coste_mana", "coste_mana_reforza"], prov=["ManaCostBase", "ManaCostTope"],
         formula=f"int cost = {C['ManaCostBase']} + level;  if (cost > {C['ManaCostTope']}) cost = {C['ManaCostTope']};   (CanUseItem: ceil(cost × (1 + maná del peldaño)))",
         palabras="Coste de maná por ojo invocado. Con el libro en la mano se aplica el modificador de maná del peldaño de reforja.",
         frecuencia="Cada nivel (+1)", tope=f"{C['ManaCostTope']} al nivel {C['ManaCostTope']-C['ManaCostBase']}", unidad="maná"),
    dict(nombre="Ojos del escuadrón", cols=["ojos", "ojos_bolsa"], prov=["OjosPrimerUmbral", "OjosSegundoUmbral", "OjosBase", "OjosDesdeNivel", "OjosCada", "EscuadronEterno"],
         formula=f"TechoOjosEterno: if (nivel < {C['OjosPrimerUmbral']}) return 0; if (nivel < {C['OjosSegundoUmbral']}) return 1;  "
                 f"ojos = {C['OjosBase']} + (nivel - {C['OjosDesdeNivel']}) / {C['OjosCada']}, tope EscuadronEterno = {C['EscuadronEterno']}",
         palabras="Número máximo de ojos invocables. Con el libro en la bolsa se multiplica por 0,25 (truncando).",
         frecuencia=f"1 ojo al nivel {C['OjosPrimerUmbral']}; +1 cada {C['OjosCada']} niveles desde el {C['OjosDesdeNivel']}", tope=f"{C['EscuadronEterno']} ojos al nivel 100", unidad="ojos"),
    dict(nombre="Daño del rayo / contacto de los ojos", cols=["dano_rayo"], prov=["ContactoDiv", "ContactoPorEscalon", "ContactoTope"],
         formula=f"MinionContactDamageMult: float bonus = (level / {C['ContactoDiv']}) * {C['ContactoPorEscalon']:g}f;  if (bonus > {C['ContactoTope']:g}f) bonus = {C['ContactoTope']:g}f;  return 1f + bonus;",
         palabras="Multiplicador de daño de los ojos (rayo en cadena y contacto). La columna muestra (multiplicador − 1) × 100.",
         frecuencia=f"Cada {C['ContactoDiv']} niveles (+{C['ContactoPorEscalon']*100:g} %)", tope=f"+{C['ContactoTope']*100:g} % al nivel {int(C['ContactoTope']/C['ContactoPorEscalon']*C['ContactoDiv'])}", unidad="%"),
    dict(nombre="Velocidad de los ojos", cols=["vel_ojo"], prov=["VelOjoDiv", "VelOjoPorEscalon", "VelOjoTope"],
         formula=f"MinionSpeedMult: float bonus = (level / {C['VelOjoDiv']}) * {C['VelOjoPorEscalon']:g}f;  if (bonus > {C['VelOjoTope']:g}f) bonus = {C['VelOjoTope']:g}f;  return 1f + bonus;",
         palabras="Velocidad máxima de desplazamiento de los ojos (6 y 13 px × multiplicador).",
         frecuencia=f"Cada {C['VelOjoDiv']} niveles (+{C['VelOjoPorEscalon']*100:g} %)", tope=f"+{C['VelOjoTope']*100:g} % al nivel {int(C['VelOjoTope']/C['VelOjoPorEscalon']*C['VelOjoDiv'])}", unidad="%"),
    dict(nombre="Rango de detección de los ojos", cols=["rango"], prov=["RangoBase", "RangoDiv", "RangoPorEscalon", "RangoTope"],
         formula=f"MinionDetectionRange: float range = {C['RangoBase']:g}f + (level / {C['RangoDiv']}) * {C['RangoPorEscalon']:g}f;  if (range > {C['RangoTope']:g}f) range = {C['RangoTope']:g}f;",
         palabras="Distancia a la que los ojos detectan enemigos, en píxeles.",
         frecuencia=f"Cada {C['RangoDiv']} niveles (+{C['RangoPorEscalon']:g} px)", tope=f"{C['RangoTope']:g} px al nivel {int((C['RangoTope']-C['RangoBase'])/C['RangoPorEscalon']*C['RangoDiv'])}", unidad="px"),
    dict(nombre="Saltos del rayo en cadena", cols=["cadena"], prov=["CadenaBase", "CadenaCada", "CadenaTopeExtra"],
         formula=f"MinionChainCount: int extra = level / {C['CadenaCada']};  if (extra > {C['CadenaTopeExtra']}) extra = {C['CadenaTopeExtra']};  return {C['CadenaBase']} + extra;",
         palabras="Enemigos adicionales que alcanza el rayo al rebotar.",
         frecuencia=f"Cada {C['CadenaCada']} niveles (+1)", tope=f"{C['CadenaBase']+C['CadenaTopeExtra']} al nivel {C['CadenaTopeExtra']*C['CadenaCada']}", unidad="enemigos"),
    dict(nombre="Ritmo de los ojos (velocidad de ataque)", cols=["ritmo_vel_pct", "cadencia"], prov=["RitmoVelPor", "RitmoMin", "RitmoCadencia", "RitmoPropioBase"],
         formula=f"VelocidadNivel = 1f + {C['RitmoVelPor']:g}f * Math.Min(Level - {C['RitmoVelResta']}, {C['RitmoVelTope']}) / {C['RitmoVelDiv']}f;  "
                 f"CadenciaPersonal = Math.Max({C['RitmoMin']}, (int)(CADENCIA_BASE / (VelocidadNivel × RitmoPropio)))  (CADENCIA_BASE = {C['RitmoCadencia']})",
         palabras="Cada ojo tiene un ritmo propio 0,85–1,15 según su whoAmI; la columna «Cadencia» lo fija en 1. Ticks entre disparos.",
         frecuencia="Cada nivel (+0,505 %) hasta el 100", tope=f"+50 % al nivel 100; cadencia mínima {C['RitmoMin']} ticks (73 con ritmo propio 1)", unidad="% / ticks"),
    dict(nombre="Seguimiento (homing)", cols=["homing_acel", "homing_tope"], prov=["HomingDesde", "HomingResta", "HomingRango", "HomingAcelTope", "HomingVelTope"],
         formula=f"HomingAcel: if (nivel <= {C['HomingDesde']}) return 1f;  double t = (nivel - {C['HomingResta']}) / {C['HomingRango']:g};  if (t > 1.0) t = 1.0;  return 1f + {C['HomingAcelTope']:g}f × (float)Math.Sqrt(t);"
                 f"   HomingTope: 1f + {C['HomingVelTope']:g}f × √t",
         palabras="A partir del nivel 101 el seguimiento crece con la raíz cuadrada; tarda 900 niveles en llegar al tope.",
         frecuencia=f"Cada nivel desde el {C['HomingDesde']+1} (raíz cuadrada)", tope=f"×{1+C['HomingAcelTope']:g} aceleración y ×{1+C['HomingVelTope']:g} velocidad al nivel {C['HomingResta']+int(C['HomingRango'])}", unidad="×"),
    dict(nombre="Área de daño en área", cols=["area_px"], prov=["AreaTope"],
         formula=f"BoltAreaDamage: if (area > {C['AreaTope']}) area = {C['AreaTope']};   (area = nivel en px)",
         palabras="Radio en píxeles del daño en área del rayo.",
         frecuencia="Cada nivel (+1 px)", tope=f"{C['AreaTope']} px al nivel {C['AreaTope']}", unidad="px"),
    dict(nombre="Sombras de la página", cols=["sombras_cap"], prov=["SombrasBase", "SombrasNivelDiv", "SombrasDespertarDiv"],
         formula=f"SombrasCap => {C['SombrasBase']} + NivelDespertar / {C['SombrasDespertarDiv']} + _nivelLibroCap / {C['SombrasNivelDiv']};   (Despertar 0 en esta auditoría)",
         palabras="Tope de sombras invocadas por la página. El Despertar (sistema aparte) también suma.",
         frecuencia=f"Cada {C['SombrasNivelDiv']} niveles (+1)", tope="Sin tope (51 al nivel 5000)", unidad="sombras"),
    dict(nombre="FaucesGlobalNPC (n)", cols=["fauces"], prov=["FaucesBase", "FaucesCada", "FaucesTope"],
         formula=f"int n = {C['FaucesBase']} + nivel / {C['FaucesCada']} + despertar / …;  return Math.Max(1, Math.Min({C['FaucesTope']}, n));",
         palabras="Contador n que usa el NPC global de Fauces (mínimo 1).",
         frecuencia=f"Cada {C['FaucesCada']} niveles (+1)", tope=f"{C['FaucesTope']} al nivel {(C['FaucesTope']-C['FaucesBase'])*C['FaucesCada']}", unidad="—"),
    dict(nombre="Proyectiles extra (SOLO tooltip)", cols=["extra_proyectiles"], prov=["ExtraDesde", "ExtraCada"],
         formula=f"ExtraProjectiles: if (level < {C['ExtraDesde']}) return 0;  return level / {C['ExtraCada']};",
         palabras="Código heredado: el valor solo se lee para el texto del tooltip, no cambia el disparo.",
         frecuencia=f"Cada {C['ExtraCada']} niveles desde el {C['ExtraDesde']}", tope="Sin tope (solo texto)", unidad="proyectiles"),
    dict(nombre="Hit cooldown del ojo (SIN call sites)", cols=["cooldown_golpe"], prov=["CooldownMin", "CooldownBase", "CooldownDiv"],
         formula=f"MinionHitCooldown: Math.Max({C['CooldownMin']}, {C['CooldownBase']} - level / {C['CooldownDiv']});",
         palabras="Código muerto: ningún punto del mod llama a esta función.",
         frecuencia=f"Cada {C['CooldownDiv']} niveles (−1)", tope=f"{C['CooldownMin']} ticks", unidad="ticks"),
    dict(nombre="XP para el siguiente nivel", cols=["xp_siguiente"], prov=["XPBase", "XPExponente"],
         formula=f"XPForNextLevel: (int)({C['XPBase']} * Math.Pow(Level, {C['XPExponente']}))",
         palabras="Curva de experiencia del grimorio (no es un aumento de estadística, marca el ritmo).",
         frecuencia="Cada nivel", tope="Sin tope (35 355 339 XP para pasar del 5000)", unidad="XP"),
    dict(nombre="XP de jefe: término de nivel", cols=["xp_jefe_termino"], prov=["XPJefeMult", "XPJefeSuma"],
         formula=f"int terminoNivel = (int)({C['XPJefeMult']:g}f * nivelGrimorio * {C['XPJefeSuma']});",
         palabras="Parte de la XP que da un jefe y que depende del nivel del grimorio.",
         frecuencia="Cada nivel", tope="Sin tope", unidad="XP"),
    dict(nombre="Reforja (peldaño del libro)", cols=["reforza_idx", "reforza_nombre", "reforza_dano", "reforza_vel", "reforza_crit", "reforza_mana", "reforza_retro"],
         prov=["DanoBase", "UseTimeBase", "MinTicksUso"],
         formula="LaReforja[] = new PeldanoReforja(nombre, nivel, daño, velocidad, crítico, maná, retroceso, tier, valor) × 14 peldaños",
         palabras="Escalera de 14 modificadores que se aplican por encima del nivel (daño, velocidad, crítico, coste de maná, retroceso, precio).",
         frecuencia="En los niveles 1, 33, 66, 99, 132, 165, 198, 231, 264, 297, 330, 363, 400 y 500", tope="Peldaño 14 (Legendario Supremo) desde el 500", unidad="% / ×"),
    dict(nombre="Daño del libro y daño de un ojo", cols=["dano_libro", "dano_ojo"], prov=["DanoBase"],
         formula=f"libro: (int)(Item.damage × MagicDamageMult × (1 + daño del peldaño));  ojo: max(1, (int)(Item.damage × SummonDamageMult × (1 + daño del peldaño)))   (Item.damage = {C['DanoBase']})",
         palabras="Resultado final en puntos de daño (despertar 0, sin festín).",
         frecuencia="Cada nivel", tope="Sin tope", unidad="daño"),
    dict(nombre="Precio del libro", cols=["valor_libro"], prov=["ValorBaseLibro"],
         formula=f"Item.value = (int)({C['ValorBaseLibro']}L × (1f + LaReforja[idxEtiqueta].Valor));",
         palabras="Valor de venta del grimorio según el peldaño.",
         frecuencia="Solo cambia con la reforja", tope="—", unidad="cobre"),
]


def escribir_hoja_como(wb):
    ws = wb.active
    ws.title = "Cómo funciona"
    cabeceras = ["#", "Estadística", "Dónde (archivo:línea)", "Fórmula en el código (C#)", "Qué hace", "Frecuencia",
                 "Tope", "Unidad", "Primera vez que aparece (nivel)", "Se satura en el nivel", "Columnas en «Niveles 1–5000»"]
    last = len(cabeceras) + 1
    setup_sheet(ws, title="Cómo funciona cada estadística del nivel normal del Grimorio Eterno (v6.189) — fuente: código C#", last_col=last)
    for i, h in enumerate(cabeceras, start=2):
        ws.cell(row=4, column=i, value=h)
    style_header_row(ws, 4, 2, last)
    anchos = [5, 26, 30, 62, 48, 24, 28, 10, 14, 14, 26]
    for i, w in enumerate(anchos, start=2):
        ws.column_dimensions[get_column_letter(i)].width = w
    r = 5
    for k, e in enumerate(ESTADISTICAS, start=1):
        donde = " · ".join(f"{L(p)}" for p in e["prov"])
        aparece = ", ".join(str(primera_aparicion(c)) for c in e["cols"][:1])
        sat = nivel_tope(e["cols"][0])
        vals = [k, e["nombre"], donde, e["formula"], e["palabras"], e["frecuencia"], e["tope"], e["unidad"],
                aparece, (str(sat) if sat and sat > 1 else "No se satura"), "; ".join(f"{COL[c]['encabezado']} [{COL[c]['unidad']}]" for c in e["cols"])]
        for i, v in enumerate(vals, start=2):
            cell = ws.cell(row=r, column=i, value=v)
        style_data_row(ws, r, 2, last, k - 1)
        ws.cell(row=r, column=2).alignment = Alignment(horizontal="center", vertical="top")
        ws.cell(row=r, column=9).alignment = Alignment(horizontal="center", vertical="top")
        ws.cell(row=r, column=10).alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
        for i in (3, 4, 5, 6, 7, 11):
            ws.cell(row=r, column=i).alignment = Alignment(horizontal="left", vertical="top", wrap_text=True)
        ws.row_dimensions[r].height = 78
        r += 1
    # Notas al pie
    r += 1
    notas = [
        "Todas las rutas son relativas a AethonMod/Content/. «Primera vez que cambia» = primer nivel en el que la columna deja de valer lo que valía en el nivel 0.",
        "Los valores de cada nivel están en la hoja «Niveles 1–5000»; los redondeos son de presentación (el espejo trabaja en float32 como C#).",
        "Condiciones de la tabla: nivel normal puro, Despertar 0, sin festín, libro en la mano. El Despertar (0–120, se sube en el altar) es un multiplicador externo y no está incluido.",
        "Verificación del espejo: 12 niveles a mano OK y 12 niveles contra C# real compilado con dotnet (float32) OK — ver script tools/auditoria_estadisticas_v6189.py.",
    ]
    for t in notas:
        c = ws.cell(row=r, column=2, value=t)
        c.font = font_caption()
        ws.merge_cells(start_row=r, start_column=2, end_row=r, end_column=last)
        r += 1
    ws.freeze_panes = "D5"
    return ws


# ----------------------------------------------------------------------------
# HOJA 2 · NIVELES 1–5000
# ----------------------------------------------------------------------------
NUM_COLS = [c["clave"] for c in COLUMNAS if c["clave"] != "reforza_nombre"]


def escribir_hoja_niveles(wb):
    ws = wb.create_sheet("Niveles 1–5000")
    cab = ["Nivel"] + [f"{c['encabezado']}" + (f" [{c['unidad']}]" if c["unidad"] != "—" else "") for c in COLUMNAS]
    cab += [f"Δ {COL[c]['encabezado']}" + (f" [{COL[c]['unidad']}]" if COL[c]["unidad"] != "—" else "") for c in NUM_COLS]
    cab += ["Es hito (0/1)", "Qué cambia en este nivel"]
    last = len(cab) + 1
    setup_sheet(ws, title="Estadísticas del Grimorio Eterno por nivel, 1 a 5000 (Δ = diferencia respecto al nivel anterior)", last_col=last)
    for i, h in enumerate(cab, start=2):
        ws.cell(row=4, column=i, value=h)
    style_header_row(ws, 4, 2, last)
    ws.row_dimensions[4].height = 46
    fuente = font_body()
    cols_num = {i + 2: c for i, c in enumerate(COLUMNAS)}
    delta_num = {i + 2 + len(COLUMNAS): c for i, c in enumerate(NUM_COLS)}
    for n in range(1, NIVEL_MAX + 1):
        r = n + 4
        f, p = FILAS[n - 1], (FILAS[n - 2] if n > 1 else FILA0)
        ws.cell(row=r, column=2, value=n)
        for i, c in enumerate(COLUMNAS, start=2):
            v = f[c["clave"]]
            cell = ws.cell(row=r, column=i + 1, value=(v if c["texto"] else fx(v)))
            if not c["texto"]:
                cell.number_format = "#,##0" if c["entero"] else "#,##0.####"
        for i, clave in enumerate(NUM_COLS, start=2 + len(COLUMNAS)):
            if clave == "xp_siguiente" and n == 1:
                continue
            a, b = p[clave], f[clave]
            cell = ws.cell(row=r, column=i, value=fx(b - a))
            cell.number_format = "#,##0" if COL[clave]["entero"] else "#,##0.####;-#,##0.####;0"
        ws.cell(row=r, column=last - 1, value=f["es_hito"])
        ws.cell(row=r, column=last, value=" | ".join(f["cambios"]))
    # Formato: número alineado a la derecha, texto a la izquierda; cebra por formato condicional (barato en 5000 filas)
    ws.conditional_formatting.add(f"B5:{get_column_letter(last)}{NIVEL_MAX+4}",
                                  FormulaRule(formula=["MOD(ROW(),2)=0"], fill=PatternFill("solid", fgColor=base.NEUTRAL_100), font=Font(name=base.FONT_NAME, size=10, color=NEUTRAL_900)))
    ws.conditional_formatting.add(f"B5:{get_column_letter(last)}{NIVEL_MAX+4}",
                                  FormulaRule(formula=["MOD(ROW(),2)=1"], fill=PatternFill("solid", fgColor=base.NEUTRAL_0), font=Font(name=base.FONT_NAME, size=10, color=NEUTRAL_900)))
    ws.column_dimensions["B"].width = 8
    for i, c in enumerate(COLUMNAS, start=2):
        ws.column_dimensions[get_column_letter(i + 1)].width = 13 if c["clave"] != "reforza_nombre" else 18
    for i in range(len(NUM_COLS)):
        ws.column_dimensions[get_column_letter(2 + len(COLUMNAS) + i)].width = 11
    ws.column_dimensions[get_column_letter(last - 1)].width = 9
    ws.column_dimensions[get_column_letter(last)].width = 60
    ws.freeze_panes = "C5"
    ws.auto_filter.ref = f"B4:{get_column_letter(last-1)}{NIVEL_MAX+4}"
    return ws, cab


# ----------------------------------------------------------------------------
# HOJA 3 · HITOS
# ----------------------------------------------------------------------------
NOMBRES = dict(D["nombres_bonitos"])
NOMBRES.update({"reforza_dano": "Reforja: daño", "reforza_vel": "Reforja: velocidad", "reforza_crit": "Reforza: crítico",
                "reforza_mana": "Reforja: coste de maná", "reforza_retro": "Reforja: retroceso", "reforza_nombre": "Reforja (peldaño)"})


def escribir_hoja_hitos(wb):
    ws = wb.create_sheet("Hitos")
    cab = ["Nivel", "Estadística", "Antes", "Después", "Diferencia", "Unidad", "Detalle"]
    last = len(cab) + 1
    setup_sheet(ws, title="Hitos: solo los niveles en los que cambia alguna estadística discreta (reforza, ticks, contadores, topes)", last_col=last)
    for i, h in enumerate(cab, start=2):
        ws.cell(row=4, column=i, value=h)
    style_header_row(ws, 4, 2, last)
    r = 5
    k = 0
    niveles_hito = 0
    for n in range(1, NIVEL_MAX + 1):
        f, p = FILAS[n - 1], FILAS[n - 2] if n > 1 else FILA0
        if not f["es_hito"]:
            continue
        niveles_hito += 1
        filas_n = []
        if f["reforza_idx"] != p["reforza_idx"]:
            a, b = REF[p["reforza_idx"]], REF[f["reforza_idx"]]
            filas_n.append(("Reforja (peldaño)", a["nombre"], b["nombre"], "", "—", f"{b['linea']} · tier {b['tier']:+d}"))
            for clave, nombre in (("dano", "Reforja: daño"), ("velocidad", "Reforja: velocidad"), ("critico", "Reforja: crítico"),
                                  ("mana", "Reforja: coste de maná"), ("retroceso", "Reforza: retroceso")):
                filas_n.append((nombre, round(a[clave] * 100, 1), round(b[clave] * 100, 1), round((b[clave] - a[clave]) * 100, 1), "%", f"{b['linea']}"))
            for clave, col in (("velocidad", "ticks_total"),):
                filas_n.append(("useTime (nivel × reforja)", p[col], f[col], f[col] - p[col], "ticks", "GrimoireEternal.cs FactorVelocidadTotal"))
        for c in D["discretas"]:
            if c in ("reforza_idx",):
                continue
            if c == "ritmo_vel_pct" and n <= 100:
                continue
            if c == "homing_acel" and n > 100:
                continue
            a, b = p[c], f[c]
            if fx(a) != fx(b):
                filas_n.append((NOMBRES.get(c, c), fx(a), fx(b), fx(b - a), COL[c]["unidad"], COL[c]["encabezado"]))
        for (nombre, a, b, d, u, det) in filas_n:
            k += 1
            vals = [n, nombre, a, b, d, u, det]
            for i, v in enumerate(vals, start=2):
                cell = ws.cell(row=r, column=i, value=v)
                if isinstance(v, float):
                    cell.number_format = "#,##0.####"
                elif isinstance(v, int):
                    cell.number_format = "#,##0"
            style_data_row(ws, r, 2, last, k - 1)
            ws.row_dimensions[r].height = 18
            for i in (4, 5, 6):
                ws.cell(row=r, column=i).alignment = align_number()
            ws.cell(row=r, column=3).alignment = align_text()
            ws.cell(row=r, column=8).alignment = align_text()
            r += 1
    for i, w in enumerate([8, 30, 12, 12, 12, 10, 40], start=2):
        ws.column_dimensions[get_column_letter(i)].width = w
    ws.freeze_panes = "C5"
    ws.auto_filter.ref = f"B4:H{r-1}"
    return ws, niveles_hito, k


# ----------------------------------------------------------------------------
# HOJA 4 · RESUMEN + GRÁFICA
# ----------------------------------------------------------------------------
RESUMEN_FILAS = [
    ("Daño mágico +", "pct_magico", "%"), ("Daño de invocación +", "pct_invocacion", "%"),
    ("Multiplicador de daño total del nivel", "mult_dano_nivel", "×"), ("Daño del libro", "dano_libro", "daño"),
    ("Daño de nacimiento de un ojo", "dano_ojo", "daño"), ("Probabilidad de crítico mágico +", "crit_total", "%"),
    ("Penetración de armadura mágica +", "penetracion", "%"), ("useTime efectivo (nivel × reforja)", "ticks_total", "ticks"),
    ("Factor de velocidad total", "vel_factor", "×"), ("Multiplicador de retroceso total", "retro_mult_total", "×"),
    ("Maná máximo +", "mana_max", "maná"), ("Vida máxima +", "vida_max", "vida"), ("Regeneración de maná +", "regen_mana", "maná/s"),
    ("Regeneración de vida +", "regen_vida", "vida/s"), ("Daño recibido −", "reduccion", "%"), ("Robo de vida", "robo_vida", "%"),
    ("Ojos del escuadrón", "ojos", "ojos"), ("Coste de maná del ojo (con reforja)", "coste_mana_reforza", "maná"),
    ("Daño del rayo de los ojos +", "dano_rayo", "%"), ("Velocidad de los ojos +", "vel_ojo", "%"),
    ("Rango de detección de los ojos", "rango", "px"), ("Saltos del rayo en cadena", "cadena", "enemigos"),
    ("Cadencia de disparo del ojo", "cadencia", "ticks"), ("Seguimiento: aceleración", "homing_acel", "×"),
    ("Sombras de la página", "sombras_cap", "sombras"), ("FaucesGlobalNPC n", "fauces", "—"),
    ("Reforja (modificador)", "reforza_nombre", "—"), ("XP para el siguiente nivel", "xp_siguiente", "XP"),
]


def escribir_hoja_resumen(wb, ws_niv, cab_niv):
    ws = wb.create_sheet("Resumen")
    # Bloque A: muestras por nivel
    cols_a = ["Nivel"] + [str(n) for n in NIVELES_MUESTRA]
    setup_sheet(ws, title="Resumen: estadísticas en niveles clave, totales y saturaciones (nivel normal puro)", last_col=len(cols_a) + 1)
    for i, h in enumerate(cols_a, start=2):
        ws.cell(row=4, column=i, value=h)
    style_header_row(ws, 4, 2, len(cols_a) + 1)
    r = 5
    for k, (nombre, clave, unidad) in enumerate(RESUMEN_FILAS):
        ws.cell(row=r, column=2, value=f"{nombre} [{unidad}]")
        for j, n in enumerate(NIVELES_MUESTRA, start=3):
            v = FILAS[n - 1][clave]
            cell = ws.cell(row=r, column=j, value=(v if clave == "reforza_nombre" else fx(v, 2)))
            if clave != "reforza_nombre":
                cell.number_format = "#,##0.##"
        style_data_row(ws, r, 2, len(cols_a) + 1, k)
        for j in range(3, len(cols_a) + 2):
            ws.cell(row=r, column=j).alignment = align_number()
        r += 1
    # Bloque B: totales
    r += 1
    c = ws.cell(row=r, column=2, value="Totales del recorrido 1–5000")
    c.font = font_subheader()
    r += 1
    xp_total = sum(f["xp_siguiente"] for f in FILAS)
    xp_hasta = {n: sum(FILAS[i - 1]["xp_siguiente"] for i in range(1, n)) for n in NIVELES_MUESTRA if n > 1}
    saturadas = D["saturaciones"]
    totales = [
        ("Niveles auditados", NIVEL_MAX, "niveles"),
        ("XP acumulada para LLEGAR al nivel 5000 (suma de XP para el siguiente nivel, 1→4999)", xp_total - FILAS[-1]["xp_siguiente"], "XP"),
        ("XP acumulada para llegar al nivel 100", xp_hasta[100], "XP"),
        ("XP acumulada para llegar al nivel 500", xp_hasta[500], "XP"),
        ("XP acumulada para llegar al nivel 1000", xp_hasta[1000], "XP"),
        ("Niveles con escalón (hitos)", D["n_hitos"], "niveles"),
        ("Niveles sin escalón (solo crece el % continuo)", D["n_muertos"], "niveles"),
        ("Estadísticas con tope", len([s for s in saturadas if s["estadistica"] != "reforza_idx"]), "de 26"),
        ("Peldaños de la reforja", len(REF), "peldaños"),
        ("Niveles donde (int)(22×factor) de tML ≠ useTime interno", len(D["desajuste_ticks"]), "niveles"),
        ("Verificación a mano del espejo (12 niveles)", "OK" if D["verificado_mano"] else "FALLA", "—"),
        ("Verificación contra C# real, dotnet float32 (12 niveles)", "OK" if D["verificado_dotnet"] else "PENDIENTE", "—"),
    ]
    for k, (nombre, v, u) in enumerate(totales):
        ws.cell(row=r, column=2, value=nombre)
        cell = ws.cell(row=r, column=3, value=v)
        if isinstance(v, int):
            cell.number_format = "#,##0"
        ws.cell(row=r, column=4, value=u)
        style_data_row(ws, r, 2, 4, k)
        ws.cell(row=r, column=3).alignment = align_number()
        r += 1
    # Bloque C: saturaciones
    r += 1
    c = ws.cell(row=r, column=2, value="Estadísticas saturadas (llegan al tope y ya no se mueven)")
    c.font = font_subheader()
    r += 1
    for i, h in enumerate(["Estadística", "Tope", "Nivel en que se satura", "% del recorrido (nivel / 5000)", "Comentario"], start=2):
        ws.cell(row=r, column=i, value=h)
    style_header_row(ws, r, 2, 6)
    r += 1
    comentario = {
        "crit_total": "El crítico del nivel llega a 100 % al 500; con el peldaño Supremo (+15 %) la columna marca 115 % desde el 500",
        "penetracion": "Tope muy temprano: 2,5 % del recorrido", "ticks_nivel": "Desde el 137 el nivel ya no acelera más; la reforja baja hasta 9 ticks",
        "retro_mult_nivel": "Tope al 2 % del recorrido", "regen_mana": "Tope al 4 % del recorrido", "regen_vida": "Tope al 4 % del recorrido",
        "reduccion": "Único tope tardío, al 20 % del recorrido", "ojos": "Escuadrón completo al 2 % del recorrido",
        "coste_mana": "El coste deja de subir al 85; la reforja lo baja después", "area_px": "Tope al 2 % del recorrido",
        "dano_rayo": "Tope al 3 % del recorrido", "vel_ojo": "Tope al 2,4 % del recorrido", "rango": "Tope al 2 % del recorrido",
        "cadena": "Tope al 2 % del recorrido", "cadencia": "Ritmo máximo al 100; después solo cambia con el ritmo propio de cada ojo",
        "homing_acel": "Crece con raíz cuadrada hasta el 1000", "sombras_cap": "Sin tope: sigue sumando +1 cada 100 niveles",
        "fauces": "Tope al 4,2 % del recorrido", "ritmo_vel_pct": "Lineal hasta +50 % al 100", "reforza_idx": "Último peldaño (Supremo) al 500",
    }
    for k, s in enumerate(saturadas):
        vals = [NOMBRES.get(s["estadistica"], s["estadistica"]), fx(s["tope"], 2), s["nivel"], s["nivel"] / NIVEL_MAX, comentario.get(s["estadistica"], "")]
        for i, v in enumerate(vals, start=2):
            cell = ws.cell(row=r, column=i, value=v)
            if i == 5:
                cell.number_format = "0.0%"
            elif i == 4:
                cell.number_format = "#,##0"
        style_data_row(ws, r, 2, 6, k)
        for i in (3, 4, 5):
            ws.cell(row=r, column=i).alignment = align_number()
        ws.row_dimensions[r].height = 30
        ws.cell(row=r, column=6).alignment = Alignment(horizontal="left", vertical="center", wrap_text=True)
        r += 1
    for i, w in enumerate([3, 52, 14, 12, 12, 12, 12, 12, 12, 12, 12, 62], start=1):
        ws.column_dimensions[get_column_letter(i)].width = w
    # Bloque D: la escalera de la reforza
    r += 1
    c = ws.cell(row=r, column=2, value="La escalera de la reforja (14 peldaños)")
    c.font = font_subheader()
    r += 1
    for i, h in enumerate(["Peldaño", "Nombre", "Desde el nivel", "Daño", "Velocidad de uso", "Crítico", "Coste de maná", "Retroceso", "Tier", "Valor (precio)", "Dónde"], start=2):
        ws.cell(row=r, column=i, value=h)
    style_header_row(ws, r, 2, 12)
    r += 1
    for k, p in enumerate(REF):
        vals = [k + 1, p["nombre"], p["nivel"], p["dano"], p["velocidad"], p["critico"], p["mana"], p["retroceso"], p["tier"], p["valor"], p["linea"]]
        for i, v in enumerate(vals, start=2):
            cell = ws.cell(row=r, column=i, value=v)
            if i in (5, 6, 7, 8, 9):
                cell.number_format = "+0%;-0%;0%"
            elif i == 11:
                cell.number_format = "+0.00;-0.00;0.00"
            elif i == 10:
                cell.number_format = "+0;-0;0"
            else:
                cell.number_format = "#,##0"
        style_data_row(ws, r, 2, 12, k)
        for i in (3, 4, 5, 6, 7, 8, 9, 10, 11):
            ws.cell(row=r, column=i).alignment = align_number()
        r += 1
    # Bloque E: datos de la gráfica (muestreo logarítmico del nivel) + gráfica nativa de líneas
    r += 1
    c = ws.cell(row=r, column=2, value="Datos de la gráfica (muestreo logarítmico del nivel)")
    c.font = font_subheader()
    r += 1
    fila_datos_g = r
    CORTAS = {"pct_magico": "Daño mágico + %", "pct_invocacion": "Daño de invocación + %", "crit_total": "Crítico mágico + %"}
    for i, h in enumerate(["Nivel"] + list(CORTAS.values()), start=2):
        ws.cell(row=r, column=i, value=h)
    style_header_row(ws, r, 2, 5)
    r += 1
    niveles_g = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 15, 20, 25, 30, 40, 50, 60, 70, 80, 100, 120, 150, 200, 250, 300, 400, 500,
                 600, 700, 800, 1000, 1250, 1500, 2000, 2500, 3000, 4000, 5000]
    for k, n in enumerate(niveles_g):
        f = FILAS[n - 1]
        vals = [n, fx(f["pct_magico"], 2), fx(f["pct_invocacion"], 2), fx(f["crit_total"], 2)]
        for i, v in enumerate(vals, start=2):
            cell = ws.cell(row=r, column=i, value=v)
            cell.number_format = "#,##0.##"
        style_data_row(ws, r, 2, 5, k)
        for i in (3, 4, 5):
            ws.cell(row=r, column=i).alignment = align_number()
        r += 1
    # Gráfica nativa: daño % mágico e invocación + crítico % vs nivel (eje X a escala logarítmica por muestreo)
    from openpyxl.chart import LineChart
    from openpyxl.chart.data_source import NumData, NumVal, StrData, StrVal
    ch = LineChart()
    ch.title = make_chart_title("Daño mágico / invocación (+ %) y crítico (%) frente al nivel — eje X a escala logarítmica", 12)
    ch.style = 12
    ch.x_axis.title = make_chart_title("Nivel del grimorio (escala logarítmica)", 10, bold=False)
    ch.y_axis.title = make_chart_title("Porcentaje", 10, bold=False, axis=True)
    ch.x_axis.delete = False
    ch.y_axis.delete = False
    ch.legend.position = "b"
    ch.height = 12
    ch.width = 24
    datos = Reference(ws, min_col=3, max_col=5, min_row=fila_datos_g, max_row=fila_datos_g + len(niveles_g))
    cats = Reference(ws, min_col=2, min_row=fila_datos_g + 1, max_row=fila_datos_g + len(niveles_g))
    ch.add_data(datos, titles_from_data=True)
    ch.set_categories(cats)
    # Caché de valores: los visores que no leen la hoja (y el verificador chart-verify) necesitan los puntos guardados
    for s, clave in zip(ch.series, ("pct_magico", "pct_invocacion", "crit_total")):
        # set_categories() crea un numRef (los niveles son números); se rellena su caché
        if s.cat.numRef is not None:
            s.cat.numRef.numCache = NumData(ptCount=len(niveles_g), pt=[NumVal(idx=i, v=n) for i, n in enumerate(niveles_g)])
        else:
            s.cat.strRef.strCache = StrData(ptCount=len(niveles_g), pt=[StrVal(idx=i, v=str(n)) for i, n in enumerate(niveles_g)])
        s.tx.strRef.strCache = StrData(ptCount=1, pt=[StrVal(idx=0, v=CORTAS[clave])])
        s.val.numRef.numCache = NumData(ptCount=len(niveles_g), pt=[NumVal(idx=i, v=fx(FILAS[n - 1][clave], 2)) for i, n in enumerate(niveles_g)])
    apply_chart_colors(ch, [CHART_COLORS[0], CHART_COLORS[1], CHART_COLORS[2]])
    for s in ch.series:
        s.smooth = False
        s.marker = Marker(symbol="circle", size=4)
    ws.add_chart(ch, "N4")
    ws.freeze_panes = "C5"
    return ws


def main():
    wb = Workbook()
    wb.properties.creator = "Z.ai"
    wb.properties.title = "Auditoría de estadísticas del Grimorio Eterno (v6.189), niveles 1–5000"
    escribir_hoja_como(wb)
    ws_niv, cab_niv = escribir_hoja_niveles(wb)
    ws_hitos, n_hitos, n_cambios = escribir_hoja_hitos(wb)
    escribir_hoja_resumen(wb, ws_niv, cab_niv)
    assert n_hitos == D["n_hitos"], (n_hitos, D["n_hitos"])
    os.makedirs(os.path.dirname(SALIDA), exist_ok=True)
    wb.save(SALIDA)
    print(f"OK xlsx → {SALIDA}")
    print(f"hojas: {wb.sheetnames}")
    print(f"hitos: {n_hitos} niveles, {n_cambios} cambios · tamaño {os.path.getsize(SALIDA)/1e6:.1f} MB · {time.time()-t0:.0f} s")


if __name__ == "__main__":
    main()
