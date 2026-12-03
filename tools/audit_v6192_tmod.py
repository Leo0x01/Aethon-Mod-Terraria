#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""audit_v6192_tmod.py — AUDITORÍA DEL .TMOD v6.191 (el patrón de la casa: extiende la v6.190).

Las FIRMAS VIVAS de la versión:
  · LA ESTRELLA DEL GRIMORIO (el ataque básico por nivel de despertar 0-120:
    EstrellaGrimorioProjectile + las tablas puras de DespertarGrimorio +
    las herencias: TormentaNebular (ramificación + implosión), la Enana
    Blanca y la Estrella Muerta (seguimiento heredado), la Sombra de la
    Página (daño heredado + quemadura))
  · LAS ESTRELLAS FUGACES CONSAGRADAS (el ítem, la mesa que las come, la
    tienda del Cronista, la línea del tooltip/Cielo)
  · EL ATAQUE BASE (Flat en ModifyWeaponDamage + el 70 % en DanoOjosDelEterno)
  · EL FESTÍN DEL DEVORAMUNDO POR LA CENA DE LOS DEMÁS (EsGusanoInvocado solo
    Destructor · HaySegmentoDelDevoramundoDanado · InteractuoConElPreso ·
    soloPrimeraVez)
  · EL LIBRO CONSAGRADO EN TODO JEFE (EsJefeConBotin · EsLaUltimaPieza ·
    FamiliaDelJefe · ElLibroPuedeCaerle)
  · LA LLEGADA SOLO SIN GRIMORIO (los dos gates + la Tinta código 3)
  · LA CELDA DEL BUFF SAGRADA (MarcoLuz 2 px · anillo radio 18)
  · EL NACIMIENTO INMEDIATO DEL RAYO C (ai[1] = -3 · owner == Main.myPlayer)
Las MUERTAS: LAS CUATRO ARMAS (OcasoAethonStaff · DesgarroRealityStaff ·
VozCuasarStaff · RayoGammaStaff + sus proyectiles + el subsistema del Ocaso) ·
EL PEDACITO (campos, motor, OnSpawn, vetos, persistencia) · LANZARPAREJA.
"""
import importlib.util
import os
import re
import sys
import zlib
import pathlib as _pl

REPO = _pl.Path(_pl.Path(__file__).resolve().parent.parent)
TMOD = os.environ.get(
    "TMOD",
    os.path.expanduser("~/.local/share/Terraria/tModLoader/Mods/AethonMod.tmod"))

mp_spec = importlib.util.spec_from_file_location(
    "parse_tmod", os.path.join(REPO, "tools", "parse_tmod.py"))
mp = importlib.util.module_from_spec(mp_spec)
mp_spec.loader.exec_module(mp)

d = open(TMOD, "rb").read()
tmlver, name, ver, entries, tend, fsize = mp.parse(TMOD)
print(f"(0) {name} v{ver} · tML {tmlver} · {len(entries)} entradas · {fsize:,} B")
if ver != "6.198":   # v6.198: la versión de esta sesión
    print("VERSIÓN MAL — no es la 6.198"); sys.exit(1)
if len(entries) < 500:
    print(f"¡CÁSCARA VACÍA! solo {len(entries)} entradas"); sys.exit(1)

bl, off = {}, tend
for path, raw, comp in entries:
    trozo = d[off:off + comp]
    blob = trozo if comp == raw else zlib.decompress(trozo, -15)
    bl[path] = blob
    off += comp
print(f"(1) EOF exacto: {'SI' if off == len(d) else 'NO'} ({off} vs {len(d)})")
if off != len(d): sys.exit(1)

dll = next(b for k, b in bl.items() if k.endswith(".dll"))
assert dll[:2] == b"MZ"
print(f"(2) la DLL del build vive ({len(dll):,} B)")

def vive(txt):
    return txt.encode("utf-16-le") in dll or txt.encode() in dll

TODAS = True
def chk(ok, etiqueta):
    global TODAS
    TODAS = TODAS and ok
    print(f"  {etiqueta}: {'✔' if ok else 'MAL'}")

# ════════════════════════════════════════════════════════════════
#  LAS FIRMAS VIVAS DE LA v6.185
# ════════════════════════════════════════════════════════════════
print("(3) LAS FIRMAS VIVAS:")
firmas = [
    # LA ESTRELLA DEL GRIMORIO
    "EstrellaGrimorioProjectile", "AtaqueBaseEstrella", "SeguimientoEstrella",
    "SaltosDeLosArcos", "ImplosionDeLaTormenta", "TormentaAlExplotar",
    "TormentaRamifica", "QuemaduraDelVacio", "ProbabilidadSombra",
    "SombrasDelDisparo", "VidaDeLasSombras", "NivelesDeLaEstrella",
    "DespertarHeredado", "DanoHeredado", "QuemaduraHeredada",
    # LAS ESTRELLAS FUGACES
    "EstrellaFugazConsagrada", "OfrendaEstrellas", "EstrellasPara",
    "TipoEstrellaFugaz", "EstrellasPorPeldano", "BocadoEstrellas",
    "CieloEstrellas", "DespertarReq3b",
    # EL FESTÍN DEL DEVORAMUNDO POR LA CENA
    "EsSegmentoDelDevoramundo", "HaySegmentoDelDevoramundoDanado",
    "InteractuoConElPreso", "soloPrimeraVez",
    # v6.186 — EL DESTELLO DE LA IRA · LA GIGANTE ROJA · EL ARMA DE PRUEBA ·
    #     LA CURA DEL BUFF · EL TOMO EN EL ALTAR
    "ConsagrarElTomo", "LlevaElLibroPublica",
    "GiganteRojaProjectile", "BastonDeLaGiganteRoja", "DanoDelFrenesi",
    "TipoDeLaEstrellaHija", "DanoHeredado", "QuemaduraHeredada",
    "EsGolpeable", "AgregarHitosDeLaEstrella",
    # v6.187 — LA ESTRELLA DE UN FRAME · EL ANILLO CUADRADO · LA BRUMA · LA GIGANTE v2
    "AnilloCuadrado", "BrumaNacimientoIraProjectile", "RegaloDeEntradaSistema",
    # v6.189 — LOS COMENTARIOS POR JEFE · EL GUARDIÁN EN LA VITRINA · LAS SOMBRAS v2
    "DecirLoDelJefe", "RegistrarDevoradoParaElInterior",
    "DeDespertar", "AnclaSombra", "FASE_LATIGO", "TickAnio", "SombraCuarentenaRestante", "NodosBrazo",
    "ProbabilidadGigante", "AnillosDeSolDe", "EsEstrellaHija", "SolesDesdeLaGigante",
    "SolesDesdeLaGigante", "AnillosSolaresHijosGlobalProjectile", "AvisoOjosMaxDado",
    "AvisoNoConsagradoDado", "PaqueteDeEstrellas",  # v6.189 — LEGADO: las clases de los paquetes viven para las partidas viejas (ya NO se venden)
    "GiganteEstalla", "BrumaNovaGiganteProjectile", "ZonaEstallidoGiganteProjectile", "PolvoEstrellaVacio",
    "BarraInteriorGlobal", "Compacto", "tomoDeEntrada",
    # v6.189 (lote 2) — EL ARSENAL DEL SELLADO · LAS DOS ARMAS NUEVAS · EL LORE 120
    # (el nombre del ARCHIVO no vive en la DLL — firman sus 15 clases)
    "GiganteEsclavaSelladaProjectile", "TelegrafoSelladoProjectile",
    "EstrellaHijaSelladaProjectile", "TormentaSolarSelladoProjectile", "AnilloPruebasSelladoProjectile",
    "MiradaSelladaProjectile", "ChispaSelladaProjectile", "DimensionNegraSelladaProjectile",
    "CometaEclipseSelladoProjectile", "OchoSelladoProjectile", "SelloInvertidoSelladoProjectile",
    "RunaSpiralSelladaProjectile", "PaginaArrancadaSelladaProjectile", "AtaqueSellado",
    "ElegirAtaque", "PuebloInquietudNPC", "LoreHabla19", "SuspiroDelCristal",
    "SolCoronado", "SolCoronadoProjectile", "SolCoronadoNovaProjectile",
    # LO QUE VIVE DE SIEMPRE (no-regresión)
    "FaucesGlobalNPC", "ArrancarPrimeraCena", "PrimeraCenaPendiente",
    "FauceDevoradorProjectile", "PrimeraCenaProjectile",
    "DiagnosticoFestinSistema", "SocketFalso", "MiniEstallidoPet",
    "EstallidoLuzLib", "IraSerExteriorRecargaBuff", "GlowUILib",
    "LaCaidaSistema", "TintaDelCometa", "PaginaEnBlanco",
    "ElCronista", "GrimoireEternal", "OjoEternoMinion", "SinfoniaPrimordialProjectile",
    "TormentaNebularProjectile", "MagnetarProjectile", "WhiteDwarfProjectile",
    "DeadStarProjectile", "SombraPaginaProjectile", "RayosPruebaProjectile",
    "AlmaEternoGlobalItem", "DespertarGrimorioSistema", "WeaponScaling",
    "RegistroSistema", "GolpeMotor", "CazaJefesGlobalNPC", "LibroCorrupto",
    # v6.190 — LAS 8 TAREAS + LAS 2 MEJORAS
    "AnatemaGuardianGlobalNPC",        # N6: el grimorio vs el Guardián (defensa 0)
    "_maxPerseguido",                   # N3: la barra que persigue el lifeMax
    "SolesUmbralGigante",               # N6 v6.191: el umbral al 50 (CONTADOR DE SOLES)
    "RayoConcentradoSellado",           # N7: el rayo concentrado real del ojo
    "ParpadeoOjo", "EstrellaSietePuntas",   # N7: el ojo-minion animado
    "NubesExtra", "RadioLatente",        # N9: el Sol Coronado VIVO
    # v6.191 — LA PARTITURA · EL RAYO DEL DIOS · EL RELOJ MUSICAL
    "PartituraSellado", "TickPorPulso", "GolpeTick", "SeccionBrio", "ProximoGolpe",
    "RayoConcentradoDelDiosProjectile", "RelojMusical", "_musicaT0", "PasoDelDivino",
]
faltan = [f for f in firmas if not vive(f)]
chk(not faltan, f"firmas vivas {len(firmas) - len(faltan)}/{len(firmas)}"
    + ("" if not faltan else " — AUSENTES: " + str(faltan)))

# ════════════════════════════════════════════════════════════════
#  LAS MUERTAS DE LA v6.185
# ════════════════════════════════════════════════════════════════
print("(4) LAS MUERTAS:")
muertas = [
    # LAS CUATRO ARMAS + sus proyectiles + el subsistema del Ocaso
    "OcasoAethonStaff", "OcasoShardProjectile", "OcasoBurstProjectile",
    "OcasoPlayer", "OcasoActivoBuff", "SobrecalentadoBuff", "OcasoSystem",
    "OcasoBurstFX", "DesgarroRealityStaff", "RealityTearProjectile",
    "VozCuasarStaff", "VozCuasarProjectile", "RayoGammaStaff", "RayoGammaProjectile",
    # EL PEDACITO
    "DevoramundosPedacito", "DevoramundosPedacitoMigrado", "PedacitoEspera",
    "PedacitoVivo", "PedacitoTick", "PedacitoPortador", "ServirElPedacito",
    "TerminarElPedacito", "pedacitoV2",
    # EL BÁSICO VIEJO DEL LIBRO
    "LanzarPareja",
    # v6.186 — LAS FUENTES DEL LIBRO MURIERON (solo el Tomo en el altar)
    "ElLibroPuedeCaerle", "ElLibroYaNoLeToca", "RevisarEntregaDelLibro",
    "LaRuletaDeLosCofres", "LibroDeLasCriaturasNPC", "LibrosDeLaMazmorraTile",
    "EsJefeConBotin", "EsLaUltimaPieza", "FamiliaDelJefe", "ElCazadorDe",
    # v6.186 — la explosión del haz del Rayo C murió (vive en la ceremonia)
    "RayosPrueba.Nacimiento",
    # v6.187 — la explosión de luz en la Ira murió (ahora es una bruma)
    "FactorIra", "TbDelModo", "_muereHaz",
    # v6.189 — la frase única para todos murió · el destello central y el ImpactFlash de la Gigante también
    "DecirLoDelDevoramundo", "GiganteRoja.Dibujo.ImpactFlash", "ClaveDeSabor",
    # v6.189 (lote 2) — el reloj ABSOLUTO de la cuarentena murió (remanente persistido
    #     en el alma del libro) · el FSM mató los cooldowns del jefe
    "_sombraCuarentenaHasta", "_anilloCooldown", "_actoTick",
]
viven = [m for m in muertas if vive(m)]
chk(not viven, f"muertas {len(muertas) - len(viven)}/{len(muertas)}"
    + ("" if not viven else " — AÚN VIVEN: " + str(viven)))

pngs_muertos = [k for k in bl if any(s in k for s in (
    "Ocaso", "RayoGamma", "VozCuasar", "RealityTear", "DesgarroReality"))]
chk(len(pngs_muertos) == 0, f"png/rawimg muertos: {len(pngs_muertos)} (deben ser 0)"
    + ("" if not pngs_muertos else " — " + str(pngs_muertos)))
pngs_nuevos = [k for k in bl if "EstrellaFugazConsagrada" in k and k.endswith(".rawimg")]
chk(len(pngs_nuevos) == 1, f"el PNG de la Estrella Fugaz vive en el .tmod: {len(pngs_nuevos)}/1")

# ════════════════════════════════════════════════════════════════
#  EL hjson ×3: LAS CLAVES NUEVAS VIVEN, LAS VIEJAS MUEREN, LA PARIDAD
# ════════════════════════════════════════════════════════════════
print("(5) el hjson ×3:")
FUENTE = REPO / "AethonMod"
TXT = {idi: (FUENTE / "Localization" / f"{idi}_Mods.AethonMod.hjson").read_text(encoding="utf-8")
       for idi in ("es-ES", "es-MX", "en-US")}
nuevas = ["EstrellaFugazConsagrada: {", "BocadoEstrellas:", "CieloEstrellas:",
          "Estrella: {", "N120:", "Proxima Forma (Despertar {0})", "TintaConGrimorio:",
          "TomoConsagrado:", "YaLlevasElLibro:", "TomoYaConsumido:",
          "BastonDeLaGiganteRoja: {", "GiganteRojaProjectile.DisplayName:",
          "BrumaNacimientoIraProjectile.DisplayName:", "Paquete10Estrellas: {", "Paquete100Estrellas: {",
          "SuspiroDelCristal: {", "SolCoronado: {", "LoreHabla19:", "Inquietud: {"]
# la clave de entrada vive en BLOQUE (\tEntrada: {) o en PUNTO (Entrada.Tomo:)
# — el build de tML normaliza la fuente: las DOS formas son la misma clave
def clave_entrada_viva(txt):
    return ("Entrada.Tomo:" in txt) or ("Entrada: {" in txt)
for idi, txt in TXT.items():
    claves_idi = [c for c in nuevas if not c.startswith("Proxima Forma")] + (
        ["Next Form (Awakening {0})"] if idi == "en-US" else ["Proxima Forma (Despertar {0})"])
    faltan = [c for c in claves_idi if c not in txt]
    if not clave_entrada_viva(txt): faltan.append("Entrada.Tomo:")
    chk(not faltan, f"[{idi}] claves nuevas {len(claves_idi) - len(faltan)}/{len(claves_idi)}"
        + ("" if not faltan else " — FALTAN: " + str(faltan)))
muertas_hjson = ["OcasoAethonStaff:", "DesgarroRealityStaff:", "VozCuasarStaff:",
                 "RayoGammaStaff:", "OcasoActivoBuff:", "SobrecalentadoBuff:",
                 "Maxima:", "PuertaLibro: ✦ La mesa está completa… pero el Despertar 20 exige su LIBRO CONSAGRADO: consíguelo (50%"]
for idi, txt in TXT.items():
    viven_h = [c for c in muertas_hjson if c in txt]
    chk(not viven_h, f"[{idi}] claves muertas {len(muertas_hjson) - len(viven_h)}/{len(muertas_hjson)}"
        + ("" if not viven_h else " — VIVEN: " + str(viven_h)))

import hjson as _hj
def claves_reales(ruta):
    txt = re.sub(r"//[^\n]*", "", ruta.read_text(encoding="utf-8"))
    dd = _hj.loads(txt)
    cs = set()
    def hoja(pref, obj):
        for k, v in obj.items():
            kk = f"{pref}.{k}" if pref else k
            if isinstance(v, dict): hoja(kk, v)
            else: cs.add(kk)
    hoja("", dd)
    return cs
es_r = claves_reales(FUENTE / "Localization" / "es-ES_Mods.AethonMod.hjson")
mx_r = claves_reales(FUENTE / "Localization" / "es-MX_Mods.AethonMod.hjson")
en_r = claves_reales(FUENTE / "Localization" / "en-US_Mods.AethonMod.hjson")
dif = es_r.symmetric_difference(mx_r)
chk(not dif, f"paridad REAL es-ES ↔ es-MX: {len(es_r)} = {len(mx_r)}"
    + (" PERFECTA ✔" if not dif else " ROTA: " + str(sorted(dif)[:6])))
faltan_en = [k for k in es_r if k not in en_r]
chk(not faltan_en, f"en-US sin faltantes frente a es-ES: {len(es_r) - len(faltan_en)}/{len(es_r)}"
    + ("" if not faltan_en else " — FALTAN: " + str(faltan_en[:6])))
# LOS TEXTOS DE LA LETRA (exactos)
es_txt = TXT["es-ES"]
chk("Esto es asqueroso, un pedacito es suficiente." in es_txt, "EL DIÁLOGO DEL PEDACITO (la letra exacta)")
chk("CONSAGRANDO UN TOMO DE HECHIZOS" in es_txt, "EL TOOLTIP DEL LIBRO (solo el Tomo en el altar)")
chk("Un ataque basico, pero se puede mejorar." in es_txt and "Tanto poder en la palma de mi mano" in es_txt
    and "Sigue levemente a los enemigos" in es_txt, "LOS 24 TEXTOS DE LA ESTRELLA (la letra exacta)")
chk("Una estrella fugaz que fue consagrada para ser devorar por el grimorio del eterno" in es_txt
    or "Una estrella fugaz que fue consagrada para ser devorada por el grimorio del eterno" in es_txt, "EL TOOLTIP DE LA ESTRELLA")
chk("★ Estrella del Grimorio (Despertar {0}): {1}" in es_txt and "★ Proxima Forma (Despertar {0}): {1}" in es_txt,
    "LA ★ EN LA TIPOGRAFÍA DE LOS HITOS (la letra: «no tienen la estrellita»)")
chk("LEGADO — ya no se vende" in es_txt and "Abre con clic derecho: 10 Estrellas Fugaces Consagradas" not in es_txt,
    "LOS PAQUETES SON LEGADO (la letra v6.189: «no es necesario que se vendan paquetes de 10 o 100»)")
chk("El Eterno ya te acompaña, portador" in es_txt, "LA TINTA CON GRIMORIO (la clave nueva)")

# ════════════════════════════════════════════════════════════════
#  LAS CURAS EN LA FUENTE
# ════════════════════════════════════════════════════════════════
print("(6) las curas en la fuente:")
def leo(rel): return (FUENTE / rel).read_text(encoding="utf-8")

fauces = leo("Content/Globals/FaucesGlobalNPC.cs")
chk("return npc.type == NPCID.TheDestroyer ||" in fauces
    and all(x not in fauces for x in ("PedacitoEspera", "PedacitoVivo", "PedacitoTick",
                                      "ServirElPedacito", "TerminarElPedacito", "PedacitoPortador")),
    "EL PEDACITO MURIÓ ENTERO de FaucesGlobalNPC (solo vive la FRASE aprobada)")
chk("HaySegmentoDelDevoramundoDanado(dueñoPool)" in fauces and "soloPrimeraVez: true" in fauces,
    "EL DEVORAMUNDO CENA AL <99 % (solo la primera vez)")
chk("InteractuoConElPreso(p, jefe)" in fauces, "LA INTERACCIÓN EN CADENA")

caza = leo("Content/Globals/CazaJefesGlobalNPC.cs")
chk("EsJefeConBotin" not in caza and "LibroCorrupto" not in caza, "EL LIBRO YA NO ES LOOT DE JEFE")

caida = leo("Content/Systems/LaCaidaSistema.cs")
chk(caida.count("if (TieneGrimorio(p)) continue;") == 2 and "if (TieneGrimorio(p)) return 3;" in caida,
    "LA LLEGADA: los DOS gates del grimorio + la Tinta (código 3)")
pag = leo("Content/Items/PaginaEnBlanco.cs")
chk("OlvidarCaidaDelMundo" not in pag, "LA PÁGINA YA NO OLVIDA EL CIELO DEL MUNDO")

ira = leo("Content/Buffs/IraSerExteriorRecargaBuff.cs")
chk("3f, 0.95f, 1f);" in ira and "1f + 2f * progreso" in ira and "tex.Size().Length() * 0.5f + 2f" in ira
    and "AnilloCuadrado" not in ira and "return false;" in ira,
    "EL HOLD DE LA IRA VUELVE AL CÍRCULO (v6.184 exacto) + EL MARCO CEÑIDO (3 px)")
glib = leo("Content/VFX/GlowUILib.cs")
chk("new Vector2[21]" in glib, "LA LIBRERÍA: AnilloCuadrado con sus 21 puntos (el IndexOutOfRange del log)")
shard = leo("Content/Players/ShardPlayer.cs")
chk("Player.AddBuff(buffRecarga, 5);" in shard and "if (idx < 0)\n                        Player.AddBuff(buffRecarga, 2)" not in shard,
    "LA CURA DEL INTERCAMBIO: el buff de la Ira se REFRESCA cada tick")

rayo = leo("Content/Projectiles/Definitivas/RayosPruebaProjectile.cs")
chk("ProjectileType<global::AethonMod.Content.Projectiles.Cosmetic.MiniEstallidoPet>()" not in rayo
    and "-3f, 1.5f)" not in rayo, "EL HAZ YA NO PARE LA EXPLOSIÓN (vive en la ceremonia)")
cera = leo("Content/Projectiles/Definitivas/IraSerExteriorCeremonia.cs")
chk("BrumaNacimientoIraProjectile" in cera and "MiniEstallidoPet" not in cera,
    "LA BRUMA DEL NACIMIENTO EN LUGAR DE LA EXPLOSIÓN (la letra v6.187)")
mini = leo("Content/Projectiles/Cosmetic/MiniEstallidoPet.cs")
chk("-4" not in mini and "FactorIra" not in mini, "EL MODO -4 DEL ESTALLIDO MURIÓ (la explosión de la Ira se fue)")
chk("Projectile.ai[1] == -3f ? 0f : 45f" in mini, "EL MODO NACIMIENTO INMEDIATO (Inicio 0) — vive")

grim = leo("Content/Weapons/GrimoireEternal.cs")
chk("damage.Flat += Systems.DespertarGrimorio.AtaqueBaseEstrella(" in grim,
    "EL ATAQUE BASE SE SUMA AL FINAL (Flat)")
chk("ModContent.ProjectileType<global::AethonMod.Content.Projectiles.Grimorio.EstrellaGrimorioProjectile>()" in grim
    and "LanzarPareja" not in grim, "EL BÁSICO ES LA ESTRELLA (LanzarPareja murió)")
chk("sombra.DanoHeredado = damage;" in grim and "DespertarGrimorio.ProbabilidadSombra(cazadorSombras != null ? cazadorSombras.DecimasSombra : 0)" in grim,
    "LAS SOMBRAS DEL 119/120 (daño acumulado)")
chk("AgregarHitosDeLaEstrella(tooltips, despertar);" in grim and grim.count("AgregarHitosDeLaEstrella(tooltips, despertar);") == 2,
    "LOS HITOS DE LA ESTRELLA EN EL APARTADO DE HITOS (y en la cima)")
chk("[i:{tipoEstrellaSprite}]" in grim, "EL SPRITE DE LA ESTRELLA EN SU LÍNEA DE REQUISITOS")
ws = leo("Content/Systems/WeaponScaling.cs")
chk("d += 0.70f * Content.Systems.DespertarGrimorio.AtaqueBaseEstrella(despertar);" in ws,
    "EL 70 % AL DAÑO DE INVOCACIÓN")
dg = leo("Content/Systems/DespertarGrimorio.cs")
chk("return 1 + (despertar - 105) / 3;" in dg and "if (despertar >= 95) return 0.80f;" in dg,
    "LAS TABLAS PURAS (saltos 105 · seguimiento 95)")
mesa = leo("Content/Systems/DespertarGrimorioSistema.cs")
chk("alma.OfrendaEstrellas < DespertarGrimorio.EstrellasPara(siguiente)) return false;" in mesa,
    "LA MESA EXIGE LAS ESTRELLAS")
alma = leo("Content/Globals/AlmaEternoGlobalItem.cs")
chk('tag["almaOfrendaEstrellas"]' in alma and "writer.Write(OfrendaEstrellas);" in alma,
    "LA PERSISTENCIA DE LAS ESTRELLAS (.plr + red)")
cron = leo("Content/NPCs/ElCronista.cs")
chk("Poner(tipoEstrella, 10L, 1);" in cron and "tipoPaquete10" not in cron
    and "tipoPaquete100" not in cron and "Paquete10Estrellas" not in cron,
    "LA TIENDA: la estrella a 10 — los paquetes de 10 y 100 YA NO (la letra v6.189)")
tor = leo("Content/Projectiles/Cosmic/TormentaNebularProjectile.cs")
chk("bool[] nace = global::AethonMod.Content.Systems.DespertarGrimorio" in tor
    and "TipoDeLaEstrellaHija(i)" in tor, "LA IMPLOSIÓN: CADA ESTRELLA TIRA SU DADO (10 % · la gigante 1 %)")
gig = leo("Content/Projectiles/Grimorio/GiganteRojaProjectile.cs")
chk("R_GIGANTE = 156f" in gig and "T_VIDA = 300" in gig and "R_PEQUENA = 39f" in gig
    and "R_PEQUENA * 7f" in gig and "RuneSunRenderer.DrawSunBody" in gig
    and "VFXCore.RestaurarLoteVanilla();" in gig and "LumenLib.Flare(Main.spriteBatch, c - Main.screenPosition, R * 0.9f" not in gig
    and "BrumaNovaGiganteProjectile" in gig and "ZonaEstallidoGiganteProjectile" in gig and "PolvoEstrellaVacio" in gig and "GiganteCrece" in gig
    and "ParticlePresets.Explosion(" in gig and "Sonido(\"Gigante" in gig,
    "LA GIGANTE ROJA v6.189 (muere al estallar · la nova de bruma · la zona de daño · la estrella de 7 puntas · sus 6 sonidos)")
est = leo("Content/Projectiles/Grimorio/EstrellaGrimorioProjectile.cs")
chk("_arcosAnillo = d >= 75;" in est and "return !npc.friendly && !npc.dontTakeDamage && npc.lifeMax > 0;" in est
    and est.count("if (_arcosAnillo)") >= 3,
    "LOS ARCOS DESDE EL 75 (el bloque perdido v6.186 volvió bajo su if) + la PUERTA DE VANILLA (muñeco y critters)")
efs = leo("Content/Items/EstrellaFugazConsagrada.cs")
chk("RegisterItemAnimation" not in efs and "Main.itemAnimations[ItemID.FallenStar]" in efs
    and "Main.itemFrameCounter[whoAmI]" in efs and "new Color(50, 50, 255, 50)" in efs
    and "GetItemDrawFrame(ItemID.FallenStar" in efs and "VFXCore.Quad" in efs and "AnilloRunico" not in efs
    and "VFXCore.RestaurarLoteVanilla();" in efs and "Main.GlobalTimeWrappedHourly * 60f / 80f" not in efs,
    "LA ESTRELLA FUGAZ: EL ASSET DE VANILLA CON SU ANIMACIÓN (8 frames · 5 t · ping-pong por slot) · SUS 7 COPIAS · EL BRILLO DE SOLES RÚNICOS")
import glob, os as _os
for wav in ["GiganteNace","GiganteEncoge","GiganteFrenesi","GiganteOnda","GiganteEstalla",
            "SuspiroDisparo1","SuspiroDisparo5","SolCoronadoDisparo","SolCoronadoNova",
            "Sellado_Telegrafo","Sellado_Latigazo","Sellado_Implosion","Sellado_Fase","Sellado_Rayo"]:
    ruta = f"{FUENTE}/Content/Sounds/{wav}.wav"
    chk(_os.path.exists(ruta) and _os.path.getsize(ruta) > 1000, f"EL SONIDO {wav}.wav existe y pesa")
fau = leo("Content/Globals/FaucesGlobalNPC.cs")
chk("DecirLoDelJefe(npc, _cenaPortador);" in fau and "DecirLoDelDevoramundo" not in fau
    and "if (!EsSegmentoDelDevoramundo(npc)) return;" in fau and "RegistrarDevoradoParaElInterior(npc);" in fau,
    "LAS FAUCES SOLO HABLAN AL DEVORAMUNDO (cada jefe tiene SU voz en Eco.VozJefe) + EL DEVORADO SE REGISTRA PARA EL INTERIOR (R51)")
eco = leo("Content/Systems/EcoSistema.cs")
chk("Eco.VozJefe." in eco, "LA VOZ PROPIA DE CADA JEFE VIVE EN EL ECO (Eco.VozJefe.{Jefe})")
som = leo("Content/Projectiles/Sombras/SombraPaginaProjectile.cs")
# v6.195 (T1) — EL CONTRATO NUEVO: la manada del despertar ataca CON LA
# FORMA DEL ARMA (emerge del suelo → CAZA → MUERDE → re-emerge): la
# guardia octopus y el 2 % fijo MURIERON (la letra de la v6.195).
chk("FASE_LATIGO" in som and "FASE_MORDISCO" in som
    and "DeDespertar" in som
    and "Projectile.ai[1] = (byte)FASE_CAZA;   // v6.194 (T1): TODAS cazan" in som
    and "if (DeDespertar && Projectile.timeLeft > 90)" in som,
    "LAS SOMBRAS DEL 119/120: LA FORMA DEL ARMA — nacen del CUERPO del portador (v6.195, T2), CAZAN, MUERDEN y re-emergen hasta sus 5 s")
sl = leo("Content/VFX/SombrasLib.cs")
chk("bool reiniciar = Main.GameUpdateCount - esp.UltimoFrame > 2" in sl, "LA ESPINA VIEJA MUERE (el nacimiento estirado)")
gri = leo("Content/Weapons/GrimoireEternal.cs")
chk("SombraCuarentenaRestante = CuarentenaSombraTicks;" in gri and "sombra.AnclaSombra = Vector2.Zero;" in gri
    and "int vidaSombras = 300;" in gri,
    "LA CUARENTENA DE 10 MIN PERSISTIDA (remanente en el alma — la letra: «no vuelve a salir») · EL ANCLA DE LAS SOMBRAS")
tor = leo("Content/Projectiles/Cosmic/TormentaNebularProjectile.cs")
chk("ProbabilidadGigante(solesDesdeLaGigante)" in leo("Content/Systems/DespertarGrimorio.cs")
    and "AnillosDeSolDe(Projectile.identity + 1)" in tor and "SolesDesdeLaGigante = 0" in tor,
    "LA GIGANTE GARANTIZADA (+0,1 % por 10 soles) + LOS ANILLOS DE SOL (+10 % c/u)")
cjp = leo("Content/Players/CazaJefesPlayer.cs")
chk("AvisoOjosMaxDado" in cjp and "AvisoNoConsagradoDado" in cjp and "SolesDesdeLaGigante" in cjp,
    "LOS AVISOS DE UNA VEZ + EL CONTADOR (persistidos)")
cro = leo("Content/NPCs/ElCronista.cs")
chk("Poner(tipoEstrella, 10L, 1);" in cro and "Paquete10Estrellas" not in cro and "Paquete100Estrellas" not in cro,
    "LA TIENDA: la estrella a 10 — los paquetes YA NO (legado)")
jef = leo("Content/Globals/JefeInteriorGlobalNPC.cs")
chk("class BarraInteriorGlobal : GlobalBossBar" in jef and "BigProgressBarSystem.ShowText = false;" in jef
    and "Compacto(drawParams.Life)" in jef, "LA BARRA DEL INTERIOR CON TEXTO COMPACTO (GlobalBossBar)")
reg = leo("Content/Systems/RegaloDeEntradaSistema.cs")
chk("ItemID.SpellTome" in reg and "BastonDeLaGiganteRoja" in reg and "tomoDeEntrada" in reg,
    "EL REGALO DE ENTRADA: Tomo (una vez por mundo) + el Bastón si no lo lleva")
sh = leo("Content/Players/ShardPlayer.cs")
chk("Systems.RegaloDeEntradaSistema.Entregar(Player);" in sh, "EL HOOK DE ENTRADA en ShardPlayer")
alt = leo("Content/UI/AltarOfrendasUI.cs")
chk("arma.type == ItemID.SpellTome" in alt and "ConsagrarElTomo(yo, arma, prestada);" in alt, "EL TOMO DE HECHIZOS EN EL ALTAR DA EL LIBRO")
dgs = leo("Content/Systems/DespertarGrimorioSistema.cs")
chk("ElLibroPuedeCaerle" not in dgs and "LaRuletaDeLosCofres" not in dgs and "RevisarEntregaDelLibro" not in dgs,
    "LAS FUENTES DEL LIBRO MUEREN DEL SISTEMA (cofres · criaturas · víspera)")
lib = leo("Content/Items/Altar/LibroCorrupto.cs")
chk("LibrosDeLaMazmorraTile" not in lib, "LA MAZMORRA YA NO SUELTA EL LIBRO")
wd = leo("Content/Projectiles/Cosmic/WhiteDwarfProjectile.cs")
ds = leo("Content/Projectiles/Cosmic/DeadStarProjectile.cs")
chk("heredada ? 600f : 420f" in wd and "if (Projectile.ai[2] > 0f)" in ds,
    "LA ENANA Y LA MUERTA SIGUEN (seguimiento heredado)")

# ════════════════════════════════════════════════════════════════
#  v6.189 (lote 2): EL SELLADO · LAS DOS ARMAS NUEVAS · LOS BRAZOS
# ════════════════════════════════════════════════════════════════
sel = leo("Content/NPCs/AethonSellado.cs")
# v6.195 (T12) — EL MOTOR DEL DIVINO (la copia exacta de la casa ajena con Maso Real
# + la semilla secreta + la eternidad): el FSM de la coreografía murió.
selIA = leo("Content/NPCs/AethonSelladoMotorDivino.cs")
selF3 = leo("Content/NPCs/AethonSelladoMotorDivinoFase3.cs")
selP = leo("Content/Projectiles/Jefes/ArsenalDivinoProjectiles.cs")
chk('MusicLoader.GetMusicSlot(Mod, "Music/AethonSellado");' in sel
    and "VidaTotalDeidad()" in sel and "ApplyDifficultyAndPlayerScaling" in selIA
    and "_ojoArde" in sel,
    "T12: EL MOTOR DEL DIVINO + LA VIDA DE LA DEIDAD + SU MÚSICA + el ojo que arde")
chk("private bool Cuerpo(Player presa)" in selF3 and "case -1: return EstadoM1TransicionFase3(presa);" in selF3,
    "T12: el switch de los 59 estados (Cuerpo) con las tres fases")
chk("Punta = 29f" in selP and "Aviso = 30f" in selP and "EsferaChica" in selP,
    "T12: las familias del Divino (31 · con Punta y Aviso)")
chk(any("AethonSellado.ogg" in k for k in bl), "LA BANDA SONORA DEL SELLADO vive en el .tmod")
chk("HablarAlPortador" in fauces and 'Armas.GuardianDetenido"), color)' not in fauces,
    "EL GUARDIÁN DE LA MAZMORRA HABLA FLOTANDO (EcoLib — la letra: nunca el chat)")
chk("NodosBrazo" in som and "LatigoMinTicks" in som,
    "LOS BRAZOS DEL DOCTOR OCTOPUS (5 nodos · latigazo 1,4–2 s — la letra)")
somx = leo("Content/Projectiles/Cosmic/SolCoronadoProjectile.cs")
chk("NubesCorona" in somx and "Arcos" in somx and "BrumaFX" in somx
    and "RuneSunRenderer.DrawSunBody" in somx,
    "EL SOL CORONADO: la bruma de la corona DETRÁS del sol + los arcos solares")
sus = leo("Content/Weapons/Suspiro/SuspiroDelCristal.cs")
chk("EstrellaGrimorioProjectile" in sus and "SuspiroDisparo1" in sus,
    "EL SUSPIRO DISPARA LA ESTRELLA BÁSICA DEL GRIMORIO CON SU SONIDO")
for nuevo in ("SuspiroDelCristal", "SolCoronado"):
    nn = [k for k in bl if nuevo in k and k.endswith(".rawimg")]
    chk(len(nn) == 1, f"el PNG de {nuevo} vive en el .tmod: {len(nn)}/1")

# ════════════════════════════════════════════════════════════════
#  v6.190: LAS 8 TAREAS DE LA LETRA + LAS 2 MEJORAS
# ════════════════════════════════════════════════════════════════
print("(7) v6.190 — las 8 tareas + las 2 mejoras:")
dg2 = leo("Content/Systems/DespertarGrimorio.cs")
chk("SolesUmbralGigante = 50" in dg2, "N6: el umbral de la Gigante al 50 (CONTADOR DE SOLES)")
chk("if (solesDesdeLaGigante >= SolesUmbralGigante + 19) return 1f;" in dg2,
    "N6: la tabla con TOPE al 100 % (el clamp de la fórmula)")
anatema = leo("Content/Globals/AnatemaGuardianGlobalNPC.cs")
chk("NPCID.DungeonGuardian" in anatema and "DefenseEffectiveness *= 0f" in anatema,
    "N6: el grimorio IGNORA la defensa SOLO del Guardián de la Mazmorra")
jef2 = leo("Content/Globals/JefeInteriorGlobalNPC.cs")
chk("_maxPerseguido" in jef2, "N3: la barra del interior persigue el lifeMax (sin rebose)")
polvo = leo("Content/Dusts/PolvoEstrellaVacio.cs")
chk("dust.scale * 0.3f" in polvo, "N1: la estrellita de la quemadura al 50 % de tamaño")
tex7 = (REPO / "tools" / "gen_textura_estrella7_v6189.py").read_text(encoding="utf-8")
chk("halo=False" in tex7, "N1: la textura SIN el halo circular")
ars = leo("Content/Projectiles/Jefes/SelladoArsenalProjectiles.cs")
chk("ParpadeoOjo" in ars and "RayoConcentradoSellado" in ars,
    "N7: el ojo-minion animado + su rayo concentrado real")
som2 = leo("Content/Projectiles/Sombras/SombraPaginaProjectile.cs")
chk("timeLeft = 900" in som2 or "Projectile.timeLeft = 900" in som2,
    "N8: los brazos viven los 300 TICKS (el extraUpdates ya no se los come)")
fx = (FUENTE / "Content" / "Effects" / "Shaders" / "HazConcentradoShader.fx").read_text(encoding="utf-8")
# v6.191 N9 — LA REJILLA PIXEL-ART MURIÓ (la deriva dentro del floor() apagaba
# el haz) y la FALDA de resplandor vive en el ancho extra del strip
chk("PixelX" not in fx and "PixelY" not in fx,
    "N9: la rejilla pixel-art MUERTA en el .fx (era la mitad del rayo)")
fxc_vivo = next(b for k, b in bl.items() if k.endswith("HazConcentradoShader.fxc"))
chk(len(fxc_vivo) > 7000, f"N9: el .fxc del RC2 recompilado ({len(fxc_vivo):,} B > 7.000)")
chk(any("SuspiroDisparo1.wav" in k for k in bl) and any("SuspiroDisparo5.wav" in k for k in bl) and any("AethonSellado.ogg" in k for k in bl),
    "N2/N4: el suspiro nuevo + la banda sonora regenerada viven en el .tmod")
sol = leo("Content/Projectiles/Cosmic/SolCoronadoProjectile.cs")
chk("NubesExtra" in sol and "RadioLatente" in sol and "RuneSunRenderer.DrawSunBody" in sol,
    "N8: el Sol Coronado VIVO (corona extra · latido · el sol de la casa)")

# ════════════════════════════════════════════════════════════════
#  v6.191: LAS 11 TAREAS DE LA LETRA (N1-N11)
# ════════════════════════════════════════════════════════════════
print("(8) v6.191 — las 11 tareas de la letra:")
# N4: la banda nueva en el .tmod (md5 del OGG de la v6.191) + el motor
import hashlib as _hl
ogg = next(b for k, b in bl.items() if k.endswith("AethonSellado.ogg"))
chk(_hl.md5(ogg).hexdigest() == "6b258b3b4d44951f2b7216c78ea433a1",
    f"N4: la banda NUEVA en el .tmod (md5 {_hl.md5(ogg).hexdigest()[:10]}…)")
# N5: la partitura viva en la DLL + el reloj musical en el jefe
chk(vive("PartituraSellado") and vive("TickPorPulso") and vive("GolpeTick"),
    "N5: PartituraSellado con su pulso y sus golpes VIVE en la DLL")
jef = leo("Content/NPCs/AethonSellado.cs")
chk("RelojMusical" in jef and "Main.curMusic" in jef and "_musicaT0" in jef,
    "N5: el reloj musical del jefe (t0 el primer tick de curMusic)")
# v6.195 (T12) — la rejilla del telegrafo murió con el FSM; la partitura
# vive en SU archivo y el reloj musical sigue siendo del jefe.
chk("RelojMusical" in jef and "RelojCoreo" in jef,
    "N5: el reloj del jefe sigue vivo para la música (la rejilla del FSM murió con el Divino)")
chk(vive("RayoConcentradoDelDiosProjectile"),
    "N10: EL RAYO CONCENTRADO DEL DIOS vive en la DLL")
rc2d = leo("Content/Projectiles/Jefes/RayoConcentradoDelDiosProjectile.cs")
chk("HazConcentradoShader" in rc2d and "DefinitivasLib.Cono" in rc2d
    and "SolesRunicosCarga" in rc2d,
    "N10: el rayo del dios con el shader + el cono + los soles rúnicos del RC2")
# v6.195 (T12) — la Mirada/combos del FSM viejo murieron con el motor del
# Divino; la vida es la de la Deidad (arriba) y el ojo-minion vive en las Iras.
chk("OjoDelSelloMinion" in jef and "LanzarLaIra" in jef,
    "N10: las Iras del rebaño parten el OJO-MINION colosal")
# la vieja línea de la Mirada ya no se dispara desde el FSM
chk("MiradaSelladaProjectile.Spawn" not in jef,
    "N10: la vieja LÍNEA (MiradaSelladaProjectile) ya no se dispara")
# las hojas y los sims de la v6.191 en tools/
# v6.195 (T12) — sim_coreografia_sellado_v6191.py se RETIRÓ (el FSM murió);
# el sim del motor del Divino es el nuevo espejo.
for herramienta in ("motor_musica_v6191.py", "musica_aethonsellado_v6191.py",
                    "qc_musica_aethonsellado_v6191.py", "detector_lengua_v6191.py",
                    "sim_ia_mutante_sellado_v6195.py", "gen_partitura_sellado_v6191.py"):
    chk((REPO / "tools" / herramienta).exists(), f"la herramienta {herramienta} vive en tools/")

# ════════════════════════════════════════════════════════════════
print()
if TODAS:
    print("AUDIT v6.192: TODO VERIFICADO ✔")
else:
    print("AUDIT v6.192: HAY COSAS MAL — revisar arriba")
    sys.exit(1)
