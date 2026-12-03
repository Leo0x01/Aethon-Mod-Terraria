#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
audit_lote_v6195.py — EL CONTRATO DE LOTE DE LOS MÉTODOS DE DIBUJO, EJECUTADO
SOBRE EL TEXTO C# REAL (no sobre una copia en Python de lo que el autor
CREYÓ escribir).

POR QUÉ EXISTE: en la v6.194 TRES dibujos nuevos lanzaban «Draw was called,
but Begin has not yet been called» — el Sol Coronado (el client.log del
dueño, 2/12/2026 20:20:22) y los dos telegrafos nuevos del Sellado. Ningún
gate de aquella versión podía verlo: eran simulaciones en Python que
repetían la intención del autor, y el servidor headless no dibuja.

QUÉ HACE:
  1. localiza la CLASE en su .cs y extrae el método pedido;
  2. lo parsea (if/else, try/catch, for/foreach/while, bloques, sentencias);
  3. lo INTERPRETA con el modelo de lote de la casa (REGISTRO de abajo);
  4. las llamadas a métodos PRIVADOS de la misma clase se EXPANDEN (se
     interpreta su cuerpo real — sin registro manual);
  5. una condición que no se sabe evaluar BIFURCA la ruta (se recorren las
     dos ramas): nada se asume en silencio; una llamada a una librería de
     dibujo que no esté en el registro HACE FALLAR el gate;
  6. en cada ruta exige: nunca Draw sin lote abierto, nunca End sin lote
     abierto, nunca Begin con el lote abierto, ningún EffectPass.Apply sin
     lote abierto, y cada salida en el estado que el contrato del método
     pide. (Un pase aplicado y NO dibujado antes de cerrar el lote NO es
     fallo: el SpriteBatch de FNA vuelve a aplicar su propio pase en cada
     volvado — SpriteBatch.PrepRenderState llama spriteEffectPass.Apply() —,
     así que el pase viejo nunca se filtra a los sprites siguientes.);
  7. cada sentencia dentro de un try (también en bloques anidados y en los
     ayudantes que llama) puede lanzar: se bifurca una ruta que sigue por el
     catch/finally con el estado que dejó esa sentencia.

Uso:
  python3 tools/audit_lote_v6195.py [--traza]
  python3 tools/audit_lote_v6195.py --cs /tmp/v.cs --clase C --metodo M \
      --entrada cerrado --salida cerrado      # control negativo suelto
"""
import re
import sys

RAIZ = "AethonMod/"
MAX_RUTAS = 300000
PRESUPUESTO_BARRIDO = 40000   # pasos por método en el barrido (más = más lento)

# ── los métodos auditados: (archivo, clase.método, entrada, salida) ──────────
# entrada/salida: "cerrado" o "abierto". Un PreDraw de la casa ENTRA con el
# lote de vanilla abierto (Main.DrawProj lo deja abierto) y DEBE salir con el
# lote de vanilla restaurado (abierto): la lección v6.50.11 de VFXCore.
AUDITADOS = [
    ("Content/VFX/RuneSunRenderer.cs", "RuneSunRenderer.DrawSunBody", "cerrado", "cerrado"),
    ("Content/Projectiles/Jefes/SelladoArsenalProjectiles.cs", "TelegrafoSelladoProjectile.Dibujar", "cerrado", "cerrado"),
    ("Content/Projectiles/Jefes/SelladoProjectiles.cs", "ParejaSelladoProjectile.PreDraw", "abierto", "abierto"),
    ("Content/Projectiles/Cosmic/SolCoronadoProjectile.cs", "SolCoronadoProjectile.PreDraw", "abierto", "abierto"),
]

# ── el modelo del lote: llamada (texto normalizado) → efecto ─────────────────
# begin   abre un lote (lanza si ya hay uno abierto)
# abrir   cierra el que haya y abre            (VFXCore.AbrirAdditive/Alpha)
# reabrir abre solo si no hay uno abierto      (VFXCore.ReabrirLoteVanilla)
# restaurar cierra el que haya y reabre vanilla (VFXCore.RestaurarLoteVanilla)
# draw    dibuja en el lote ABIERTO            (exige abierto)
# end     cierra el lote                       (exige abierto)
# cerrar  cierra solo si hay uno abierto       (VFXCore.CerrarLoteSiAbierto)
# limpiar vacía el búfer de cuadros — ¡NO abre ningún lote! (VFXCore.Begin)
# encolar mete un cuadro en el búfer           (VFXCore.Quad/Line/Ribbon…)
# volcar  dibuja el búfer en su PROPIO lote (si hay cuadros: cierra cualquier
#         lote vivo — también el del llamador —, abre, dibuja y cierra)
# apply   EffectPass.Apply: exige lote abierto
REGISTRO = [
    (r"^Main\.spriteBatch\.Begin\(", "begin"),
    # alias del lote del juego: el parámetro `sb`/`batch` de los PreDraw y de
    # las librerías de la casa ES Main.spriteBatch
    (r"^(?:sb|batch|spriteBatch)\.Begin\(", "begin"),
    (r"^(?:sb|batch|spriteBatch)\.Draw\(", "draw"),
    (r"^(?:sb|batch|spriteBatch)\.End\(", "end"),
    (r"^Main\.spriteBatch\.Draw\(", "draw"),
    (r"^Main\.spriteBatch\.End\(", "end"),
    (r"^VFXCore\.Begin\(\)", "limpiar"),
    (r"^VFXCore\.(Quad|QuadSrc|Line|Ribbon|RibbonTinted)\(", "encolar"),
    (r"^VFXCore\.Flush(Additive|Alpha)\(", "volcar"),
    (r"^VFXCore\.CerrarLoteSiAbierto\(\)", "cerrar"),
    (r"^VFXCore\.RestaurarLoteVanilla\(\)", "restaurar"),
    (r"^VFXCore\.ReabrirLoteVanilla\(\)", "reabrir"),
    # v6.198 — EL ALIAS DEL AURA: mismo contrato (reabre solo si no hay
    # lote abierto) — otra pendiente de registro de la carta.
    (r"^AuraLib\.ReabrirLoteVanilla\(\)", "reabrir"),
    (r"^VFXCore\.Abrir(Additive|Alpha)\(\)", "abrir"),
    (r"^VFXCore\.(Capsule|RingQuad)\(", "draw"),
    (r"^BrumaFX\.Begin(Mass|Glow)\(\)", "begin"),
    (r"^BrumaFX\.Cloud\(", "draw"),
    # v6.198 — LAS PENDIENTES DE REGISTRO (la carta): SombrasLib.Bruma/
    # BrumaColumna/BrumaGigante corren TODO dentro de LoteDeBruma — cierra
    # el lote vivo, abre SU BeginMass, dibuja, cierra y REABRE el lote de
    # vanilla (su finally, v6.196 T5b): al volver, el lote está COMO
    # ESTABA. Semántica «volcar_y_abrir»: dibuja en SU lote y devuelve el
    # lote de vanilla ABIERTO.
    (r"^SombrasLib\.(Bruma|BrumaColumna|BrumaGigante|BrumaLento)\(", "volcar_y_abrir"),
    (r"^SombrasLib\.(AlientoVioleta|Aliento)\(", "encolar"),
    (r"^OndaLib\.Shock\(Main\.spriteBatch,", "draw"),
    (r"^SigiloLib\.AnilloRunico\(", "encolar"),
    # v6.196 (T5b) — EL PATRÓN DE VOLCADO POR GraphicsDevice: las librerías
    # de la casa cierran el lote que haya (CerrarLoteSiAbierto), vuelcan sus
    # triángulos con su BasicEffect (pass.Apply con lote CERRADO es LEGAL —
    # no es SpriteBatch) y su finally REABRE el lote de vanilla: al volver,
    # el lote del llamador está como estaba. Se modela como «volcar» (cierra
    # lo que haya, dibuja en su propio estado y devuelve el lote ABIERTO).
    (r"^RayoStrip\.VolcarTriangulos\(\)", "volcar"),
    (r"^RayoStrip\.FajaTexturadaEnLote\(", "encolar"),
    # v6.196 (T5b) — EL PAR DE GUARDIA DE RayoStrip (HazLib lo envuelve):
    # Abrir() cierra el lote vivo (el del switch que lo llama) y sube la
    # profundidad; los Dibujar van al POZO de RayoStrip (no tocan
    # SpriteBatch); Cerrar() vuelca el pozo por GraphicsDevice y, a
    # profundidad 0, ABRE el lote Additive si no hay ninguno. El modelo:
    # Abrir = cierra (el pozo no es SpriteBatch), Cerrar = abre.
    (r"^(?:HazLib|RayoStrip)\.(?:Abrir|AbrirLote)\(\)", "cerrar"),
    (r"^(?:HazLib|RayoStrip)\.(?:Cerrar|CerrarLote)\(\)", "abrir"),
    # v6.196 (T5b) — los DIBUJOS del haz van al POZO de RayoStrip
    # (DrawUserPrimitives por GraphicsDevice), NO al SpriteBatch:
    # nunca abren ni cierran lote — se encolan y vuelcan con el par.
    (r"^HazLib\.(?:PrepararPar|Preparar|PrepararCono|Dibujar|DibujarFaja)\(", "encolar"),
    (r"^AuraLib\.DibujarJugador\(", "volcar"),
    (r"^RiftLib\.(Star|Tear|HeridaElectrica|OjoEspacial|PortalAnillos|GargantaVacio|LeviatanEspectral|UmbralRoto)\(", "volcar"),
    (r"^AlasAuroraLib\.(Dibujar|DibujarRunas)\(", "volcar"),
]
# llamadas de la casa que NO tocan el lote (consultas, azar, matemáticas)
SIN_LOTE = [
    r"^VFXCore\.(Hash01|TintAlfa|Tint|Breathe|Sway|RingQuadSize)\(",
    r"^SelladoArsenalComun\.(Semilla|Suavizado)\(",
    # v6.196 (T5b) — los patrones que el barrido completo destapó:
    # una ASIGNACIÓN de intensidad (HazLib.IntensidadGlobal = Rampa(...)) es
    # un float en una variable estática: no toca NINGÚN lote.
    r"^HazLib\.IntensidadGlobal\s*=",
    r"^HacesVida\.Rampa\(",
    r"^DefinitivasLib\.Alfa\(",
    r"^ColorPrisma\(",
]
LIBRERIAS = re.compile(r"^(?:global::)?(?:[\w.]+\.)?(VFXCore|BrumaFX|\w+Lib|RayoStrip|ParticleManager|"
                       r"VFXCoreSystem|OndaSystem|PulsoSistema)\b\.")


# ── 1. extracción ───────────────────────────────────────────────────────────
def limpiar(cs: str) -> str:
    """Quita comentarios y vacía las cadenas (conservando los saltos de línea)."""
    out = []
    i, n = 0, len(cs)
    while i < n:
        dos = cs[i:i + 2]
        if dos == "//":
            j = cs.find("\n", i)
            i = n if j < 0 else j
        elif dos == "/*":
            j = cs.find("*/", i + 2)
            j = n if j < 0 else j + 2
            out.append("\n" * cs.count("\n", i, j))
            i = j
        elif cs[i] == '"':
            j = i + 1
            while j < n and cs[j] != '"':
                j += 2 if cs[j] == "\\" else 1
            out.append('""')
            i = j + 1
        else:
            out.append(cs[i])
            i += 1
    return "".join(out)


def entre_llaves(cs: str, inicio: int) -> str:
    """El texto ENTRE las llaves que empiezan en `inicio`."""
    prof, j = 0, inicio
    while j < len(cs):
        prof += cs[j] == "{"
        prof -= cs[j] == "}"
        j += 1
        if prof == 0:
            return cs[inicio + 1:j - 1]
    raise SystemExit("[FALLO] llaves desbalanceadas")


def cuerpo_clase(cs: str, clase: str):
    simple = clase.split(".")[-1]
    m = re.search(r"\bclass\s+" + re.escape(simple) + r"\b[^{;]*\{", cs)
    if not m:
        raise SystemExit(f"[FALLO] no está la clase {simple}")
    return entre_llaves(cs, m.end() - 1)


def cuerpo_metodo(cs: str, nombre: str):
    """El cuerpo del método `nombre` (estático o de instancia) dentro de un texto de clase."""
    m = re.search(r"(?:private|internal|public|protected)(?:\s+static)?\s+(?:override\s+)?[^\n(=;{}]+?\s"
                  + re.escape(nombre) + r"\s*\(", cs)
    if not m:
        return None
    # un método EXPRESIÓN (`bool PreDraw(...) => false;`) no tiene cuerpo que
    # auditar: devuelve None en vez de reventar buscando una llave
    cola = cs[m.end():m.end() + 400]
    fin_firma = cola.find("{")
    fin_expr = min(x for x in (cola.find("=>"), cola.find(";")) if x >= 0) if (
        "=>" in cola or ";" in cola) else -1
    if fin_firma < 0 or (fin_expr >= 0 and fin_expr < fin_firma):
        return None
    return entre_llaves(cs, cs.index("{", m.end()))


# ── 2. tokens y parser ──────────────────────────────────────────────────────
TOK = re.compile(r"[A-Za-z_][A-Za-z0-9_]*|\d+(?:\.\d+)?f?|&&|\|\||!=|==|<=|>=|"
                 r"\?\?=|->|\+\+|--|[{}();=<>!+\-*/,.:]|\"\"|\S")


def tokenizar(txt: str):
    return TOK.findall(txt)


def norm(txt: str) -> str:
    """Sin espacios alrededor de . ( ) , — `Main.spriteBatch.Draw(a,b)`."""
    return re.sub(r"\s*([.(),])\s*", r"\1", txt)


class P:
    def __init__(self, toks):
        self.t, self.i = toks, 0

    def ver(self):
        return self.t[self.i] if self.i < len(self.t) else None

    def sig(self):
        tok = self.ver()
        self.i += 1
        return tok

    def hasta(self, cierre):
        """Texto (normalizado) hasta `cierre` a profundidad 0, sin incluirlo."""
        prof, out = 0, []
        while True:
            tok = self.ver()
            if tok is None:
                raise SystemExit(f"[FALLO] fin de texto buscando `{cierre}` — últimos tokens: "
                                 f"{' '.join(self.t[-40:])}")
            if prof == 0 and tok == cierre:
                self.i += 1
                return norm(" ".join(out))
            if tok == "(":
                prof += 1
            elif tok == ")":
                prof -= 1
            out.append(tok)
            self.i += 1

    def bloque(self):
        if self.ver() == "{":
            self.i += 1
            sts = []
            while self.ver() != "}":
                if self.ver() is None:
                    raise SystemExit("[FALLO] bloque sin cerrar")
                sts.append(self.sentencia())
            self.i += 1
            return sts
        return [self.sentencia()]

    def sentencia(self):
        tok = self.ver()
        if tok == "if":
            self.i += 1
            assert self.sig() == "("
            cond = self.hasta(")")
            entonces = self.bloque()
            sino = None
            if self.ver() == "else":
                self.i += 1
                sino = self.bloque()
            return ("if", cond, entonces, sino)
        if tok == "try":
            self.i += 1
            cuerpo = self.bloque()
            catch, final = None, None
            if self.ver() == "catch":
                self.i += 1
                if self.ver() == "(":
                    self.i += 1          # el paréntesis de apertura se consume ANTES de buscar el cierre
                    self.hasta(")")
                catch = self.bloque()
            if self.ver() == "finally":
                self.i += 1
                final = self.bloque()
            if catch is None and final is None:
                raise SystemExit("[FALLO] try sin catch ni finally")
            return ("try", cuerpo, catch, final)
        if tok in ("for", "foreach"):
            self.i += 1
            assert self.sig() == "("
            self.hasta(")")
            return ("bucle", 1, self.bloque())
        if tok == "while":
            self.i += 1
            assert self.sig() == "("
            self.hasta(")")
            return ("bucle", 0, self.bloque())
        if tok in ("using", "lock"):
            self.i += 1
            if self.ver() == "(":
                self.i += 1
                self.hasta(")")
            return ("bloque", self.bloque())
        if tok == "switch":
            # cada `case`/`default` es una rama INDEPENDIENTE (sin caída entre
            # cases: un case sin break que sigue en el siguiente no está modelado)
            self.i += 1
            assert self.sig() == "("
            self.hasta(")")
            assert self.sig() == "{"
            ramas, actual = [], None
            while self.ver() != "}":
                if self.ver() in ("case", "default"):
                    if self.sig() == "case":
                        self.hasta(":")
                    else:
                        assert self.sig() == ":"
                    if actual:
                        ramas.append(actual)
                    actual = []
                else:
                    if actual is None:
                        raise SystemExit("[FALLO] sentencia antes del primer case de un switch")
                    actual.append(self.sentencia())
            self.i += 1
            if actual:
                ramas.append(actual)
            ramas = [r for r in ramas if r]
            return ("switch", ramas) if ramas else ("bloque", [])
        if tok == "return":
            self.hasta(";")
            return ("return",)
        if tok in ("throw",):
            self.hasta(";")
            return ("lanza",)
        if tok in ("continue", "break"):
            self.hasta(";")
            return ("corte", tok)
        if tok == "{":
            return ("bloque", self.bloque())
        return ("simple", self.hasta(";"))


# ── 3. el intérprete ────────────────────────────────────────────────────────
_INDICE_CLASES = None


def indice_clases():
    """clase → ruta del .cs donde está declarada (todo el mod)."""
    global _INDICE_CLASES
    if _INDICE_CLASES is None:
        import glob
        _INDICE_CLASES = {}
        for ruta in sorted(glob.glob(RAIZ + "**/*.cs", recursive=True)):
            with open(ruta, encoding="utf-8-sig") as f:
                cs = f.read()
            for nombre in re.findall(r"^\s*(?:\w+\s+)*class\s+(\w+)", cs, flags=re.M):
                _INDICE_CLASES.setdefault(nombre, ruta)
    return _INDICE_CLASES


class NoModelada(Exception):
    """Una llamada de dibujo que el registro del gate todavía no modela."""


class Estado:
    __slots__ = ("abierto", "apply", "cuadros", "traza", "draws")

    def __init__(self, abierto):
        self.abierto = abierto   # ¿hay un Begin vivo?
        self.apply = False       # ¿un Apply espera su Draw?
        self.cuadros = 0         # cuadros en el búfer de VFXCore
        self.traza = ()
        self.draws = 0

    def copia(self):
        e = Estado(self.abierto)
        e.apply, e.cuadros, e.traza, e.draws = self.apply, self.cuadros, self.traza, self.draws
        return e


class Gate:
    def __init__(self, cs: str, clase: str, metodo: str, entrada: str, salida: str, verbose: bool):
        self.nombre = f"{clase}.{metodo}"
        self.clase_txt = limpiar(cuerpo_clase(cs, clase))
        cuerpo = cuerpo_metodo(self.clase_txt, metodo)
        if cuerpo is None:
            raise SystemExit(f"[FALLO] no está el método {metodo} en {clase}")
        self.arbol = P(tokenizar("{" + cuerpo + "}")).bloque()
        self.entrada = entrada == "abierto"
        self.salida = salida == "abierto"
        self.verbose = verbose
        self.fallos = {}        # mensaje → traza (deduplicado)
        self.rutas = 0
        self.salidas = 0
        self.cache = {}
        self.donde_de = {}       # id(stmts) → nombre del método dueño
        self.clase_de = {}       # id(stmts) → clase dueña (para resolver sus llamadas)
        self.donde_actual = "cuerpo"
        self.clase_actual = clase
        self.textos = {clase: self.clase_txt}   # clase → texto limpio (lazy)
        self.pendiente = None    # mensaje de la llamada no modelada (modo barrido)
        self.presupuesto = MAX_RUTAS   # pasos por método antes de declararlo demasiado ramificado

    # — métodos privados de la clase, para expandir sus llamadas —
    # Si en la llamada un parámetro `bool` llega con un LITERAL (`true`/`false`),
    # el árbol se ESPECIALIZA: los `if (param)` / `if (!param)` se resuelven con
    # ese valor (si no, `DrawStarVisuals(p, true)` exploraría también la rama en
    # la que `endActiveBatch` es false y el llamador ya cerró el lote).
    def texto_de(self, clase: str):
        """El texto limpio de una clase DEL MOD (la propia o una librería)."""
        if clase not in self.textos:
            ruta = indice_clases().get(clase)
            if ruta is None:
                return None
            with open(ruta, encoding="utf-8-sig") as f:
                self.textos[clase] = limpiar(cuerpo_clase(f.read(), clase))
        return self.textos[clase]

    def arbol_de(self, nombre: str, ligas: dict | None = None, clase: str | None = None):
        clase = clase or self.clase_actual
        llave = (clase, nombre, tuple(sorted((ligas or {}).items())))
        if llave not in self.cache:
            texto = self.texto_de(clase)
            cuerpo = None if texto is None else cuerpo_metodo(texto, nombre)
            arbol = None if cuerpo is None else P(tokenizar("{" + cuerpo + "}")).bloque()
            self.cache[llave] = arbol if arbol is None else self.especializar(arbol, ligas or {})
        return self.cache[llave]

    def especializar(self, stmts, ligas):
        out = []
        for st in stmts:
            if st[0] == "if":
                cond, resuelto = st[1], None
                if cond in ligas:
                    resuelto = ligas[cond]
                elif cond.startswith("!") and cond[1:] in ligas:
                    resuelto = not ligas[cond[1:]]
                if resuelto is None:
                    out.append(("if", cond, self.especializar(st[2], ligas),
                                self.especializar(st[3], ligas) if st[3] is not None else None))
                else:
                    rama = st[2] if resuelto else st[3]
                    if rama:
                        out.append(("bloque", self.especializar(rama, ligas)))
            elif st[0] == "bloque":
                out.append(("bloque", self.especializar(st[1], ligas)))
            elif st[0] == "try":
                out.append(("try", self.especializar(st[1], ligas),
                            self.especializar(st[2], ligas) if st[2] is not None else None,
                            self.especializar(st[3], ligas) if st[3] is not None else None))
            elif st[0] == "bucle":
                out.append(("bucle", st[1], self.especializar(st[2], ligas)))
            elif st[0] == "switch":
                out.append(("switch", [self.especializar(r, ligas) for r in st[1]]))
            else:
                out.append(st)
        return out

    def parametros_de(self, nombre: str, clase: str | None = None):
        """Los nombres de los parámetros del método `nombre` (en orden)."""
        texto = self.texto_de(clase or self.clase_actual) or ""
        m = re.search(r"(?:private|internal|public|protected)(?:\s+static)?\s+(?:override\s+)?[^\n(=;{}]+?\s"
                      + re.escape(nombre) + r"\s*\(", texto)
        if not m:
            return []
        prof, actuales, actual = 0, [], []
        k = m.end()
        while k < len(texto) and texto[k] != ")" or prof > 0:
            ch = texto[k]
            if ch in "(<[":
                prof += 1
            elif ch in ")>]":
                prof -= 1
            if ch == "," and prof == 0:
                actuales.append("".join(actual))
                actual = []
            else:
                actual.append(ch)
            k += 1
        actuales.append("".join(actual))
        nombres = []
        for par in actuales:
            par = re.sub(r"\[[^\]]*\]", "", par)          # atributos [In, ...]
            par = par.split("=")[0]                           # sin valor por defecto
            toks = re.findall(r"[A-Za-z_]\w*", par)
            if toks:
                nombres.append(toks[-1])
        return nombres

    def ligas_de(self, nombre: str, txt: str, clase: str | None = None):
        """Los parámetros que en la llamada `txt` llegan con un bool LITERAL."""
        try:
            ini = txt.index("(")
            args, prof, actual = [], 0, []
            for ch in txt[ini + 1:]:
                if ch in "(<[":
                    prof += 1
                elif ch in ")>]":
                    if prof == 0:
                        break
                    prof -= 1
                if ch == "," and prof == 0:
                    args.append("".join(actual))
                    actual = []
                else:
                    actual.append(ch)
            args.append("".join(actual))
        except ValueError:
            return {}
        nombres = self.parametros_de(nombre, clase)
        ligas = {}
        for k, arg in enumerate(args):
            if k < len(nombres) and arg.strip() in ("true", "false"):
                ligas[nombres[k]] = arg.strip() == "true"
        return ligas

    def falla(self, donde, msg, traza):
        self.fallos.setdefault(f"{self.nombre} · {donde}: {msg}", traza)

    # — el efecto de una sentencia simple —
    def efecto(self, txt: str):
        for rx, ev in REGISTRO:
            if re.match(rx, txt):
                return ev
        for rx in SIN_LOTE:
            if re.match(rx, txt):
                return None
        if ".Apply()" in txt:
            return "apply"
        # una llamada CUALIFICADA a una clase DEL MOD (HazLib.Abrir(), …) se
        # interpreta igual: el cuerpo real de esa función está en el repo
        mc = re.match(r"^(?:global::)?(?:[\w.]+\.)?(\w+)\.(\w+)\(", txt)
        if mc and mc.group(1) in indice_clases():
            ligas = self.ligas_de(mc.group(2), txt, mc.group(1))
            arbol = self.arbol_de(mc.group(2), ligas, mc.group(1))
            if arbol is not None:
                return ("llamar", f"{mc.group(1)}.{mc.group(2)}", arbol, mc.group(1))
        m = re.match(r"^(?:global::)?(?:[\w.]+\.)?(\w+)\(", txt)
        if m and not LIBRERIAS.match(txt):
            ligas = self.ligas_de(m.group(1), txt)
            arbol = self.arbol_de(m.group(1), ligas)
            if arbol is not None:
                return ("llamar", m.group(1), arbol, self.clase_actual)
        # una DECLARACIÓN (`MoldeLib.Molde m = MoldeLib.Molde.OjoAlado;`) no dibuja
        if (LIBRERIAS.match(txt) or "spriteBatch." in txt) and re.search(r"\w\s*\(", txt):
            raise NoModelada(f"llamada de dibujo NO MODELADA: `{txt[:90]}` (en {self.nombre}) — "
                             "ampliar el registro del gate")
        return None

    def aplicar(self, ev, txt, st: Estado, donde: str):
        st.traza += (ev,)
        if ev == "begin":
            if st.abierto:
                self.falla(donde, f"Begin con el lote YA abierto (lanza) — `{txt[:70]}`", st.traza)
            st.abierto, st.apply = True, False
        elif ev == "abrir":
            st.abierto, st.apply = True, False
        elif ev == "reabrir":
            st.abierto = True
        elif ev == "restaurar":
            st.abierto, st.apply = True, False
        elif ev == "end":
            if not st.abierto:
                self.falla(donde, f"End SIN lote abierto — `{txt[:60]}`", st.traza)
            st.abierto, st.apply = False, False
        elif ev == "cerrar":
            st.abierto, st.apply = False, False
        elif ev == "draw":
            st.draws += 1
            if not st.abierto:
                self.falla(donde, "Draw SIN lote abierto — el «Draw was called, but Begin has not yet been "
                                  f"called» del client.log — `{txt[:60]}`", st.traza)
            st.apply = False
        elif ev == "limpiar":
            st.cuadros = 0
        elif ev == "encolar":
            st.cuadros += 1
        elif ev == "volcar":
            if st.cuadros > 0:
                st.abierto, st.apply, st.cuadros = False, False, 0
        elif ev == "volcar_y_abrir":
            # v6.198 — las librerías que DEVUELVEN el lote de vanilla
            # ABIERTO (SombrasLib.Bruma y su LoteDeBruma): cierra lo que
            # haya, dibuja en SU lote, cierra y REABRE vanilla (v6.196
            # T5b): el llamador nunca pierde su lote.
            st.abierto, st.apply, st.cuadros = True, False, 0
        elif ev == "apply":
            # v6.198 — EL APPLY DE GRAPHICSDEVICE: tras un cierre VOLUNTARIO
            # (CerrarLoteSiAbierto explícito) o tras OTRO Apply (el
            # pixelShader de vanilla que restaura el pase), el Apply dibuja
            # por GraphicsDevice (DrawUserPrimitives — el patrón de
            # RayoStrip y del RayoConcentrado: «pass.Apply con lote
            # CERRADO es LEGAL — no es SpriteBatch»). Solo es MAL un Apply
            # con el lote cerrado SIN ese cierre voluntario previo.
            # OJO: la traza ya lleva ESTE apply encima → se mira traza[-2].
            if not st.abierto and (len(st.traza) < 2 or st.traza[-2] not in ("cerrar", "apply")):
                self.falla(donde, "EffectPass.Apply SIN lote abierto", st.traza)
            st.apply = True

    def salir(self, st: Estado, donde: str):
        self.salidas += 1
        if st.abierto != self.salida:
            self.falla(donde, f"sale con el lote {'ABIERTO' if st.abierto else 'CERRADO'} y su contrato pide "
                              f"salir {'ABIERTO' if self.salida else 'CERRADO'}", st.traza)

    # — el recorrido —
    # Lista de trabajo + memoria de visitados: dos rutas que llegan a la misma
    # sentencia con el MISMO estado de lote son la misma ruta (si no, los `if`
    # de datos de un dibujo grande — `if (glow != null)`… — explotan en 2^n).
    #
    # Un MARCO es (stmts, i, nivel, tag, iteración, extra):
    #   tag "bloque" — un bloque, una rama de if o el cuerpo de un ayudante
    #        (nivel + 1: su `return` vuelve al llamador)
    #   tag "bucle"  — el cuerpo de un bucle (corre DOS veces: si cambia el
    #        estado del lote por iteración, la segunda Begin-sobre-Begin salta)
    #   tag "try"    — el cuerpo de un try; extra = (catch, finally)
    #   tag "catch"  — el bloque catch; extra = finally (corre al terminar)
    #   tag "final"  — un bloque finally; extra = True si después la
    #        excepción SIGUE subiendo (try/finally sin catch)
    # Invariante: al empujar un marco, el índice del padre ya quedó EN la
    # sentencia siguiente (el `return` de un ayudante sólo hace pop).
    def marco(self, stmts, i, nivel, tag="bloque", it=0, extra=None, clase=None):
        self.donde_de[id(stmts)] = self.donde_actual
        self.clase_de[id(stmts)] = clase or self.clase_actual
        return (stmts, i, nivel, tag, it, extra)

    def clave_de(self, marcos, st: Estado):
        return (tuple((id(m[0]), m[1], m[3], m[4]) for m in marcos),
                st.abierto, st.apply, st.cuadros > 0)

    def propagar(self, marcos, st: Estado):
        """Una excepción sube al try más cercano: devuelve los marcos de la
        ruta de excepción (None si nadie la atrapa: la ruta muere)."""
        for k in range(len(marcos) - 1, -1, -1):
            if marcos[k][3] == "try":
                catch, final = marcos[k][5]
                base = list(marcos[:k])
                # el catch/finally es de la clase dueña del try (la excepción
                # puede venir de una librería de OTRA clase)
                clase_try = self.clase_de.get(id(marcos[k][0]), self.clase_actual)
                if catch is not None:
                    base.append(self.marco(catch, 0, marcos[k][2], "catch", 0, final, clase_try))
                else:
                    base.append(self.marco(final, 0, marcos[k][2], "final", 0, True, clase_try))
                return base
        return None

    def paso(self, marcos, st: Estado, pendientes):
        """Un paso de una ruta. Devuelve True si la ruta sigue viva."""
        if not marcos:
            return False
        stmts, i, nivel, tag, it, extra = marcos[-1]
        self.donde_actual = self.donde_de[id(stmts)]
        self.clase_actual = self.clase_de[id(stmts)]
        if i >= len(stmts):
            # el marco terminó
            if tag == "bucle" and it == 1:
                marcos[-1] = (stmts, 0, nivel, "bucle", 2, extra)
                return True
            marcos.pop()
            if tag == "try" and extra[1] is not None:
                # el cuerpo del try terminó BIEN: el finally corre igual
                marcos.append(self.marco(extra[1], 0, nivel, "final", 0, False))
                return True
            if tag == "catch" and extra is not None:
                marcos.append(self.marco(extra, 0, nivel, "final", 0, False))
                return True
            if tag == "final" and extra:
                m2 = self.propagar(marcos, st)
                if m2 is None:
                    return False
                marcos[:] = m2
                return True
            if not marcos:
                self.salir(st, "fin")   # el método auditado terminó
                return False
            return True
        stc = stmts[i]
        tipo = stc[0]

        def avanzar():
            marcos[-1] = (stmts, i + 1, nivel, tag, it, extra)

        if tipo == "bloque":
            avanzar()
            marcos.append(self.marco(stc[1], 0, nivel))
            return True
        if tipo == "if":
            avanzar()
            # la condición NO se evalúa: la rama del then…
            marcos.append(self.marco(stc[2], 0, nivel))
            # …y la otra rama (el else, o seguir de largo si no lo hay)
            if stc[3] is not None:
                pendientes.append(([m if j < len(marcos) - 1 else self.marco(stc[3], 0, nivel)
                                    for j, m in enumerate(marcos)], st.copia()))
            else:
                pendientes.append((list(marcos[:-1]), st.copia()))
            return True
        if tipo == "try":
            avanzar()
            marcos.append(self.marco(stc[1], 0, nivel, "try", 0, (stc[2], stc[3])))
            return True
        if tipo == "bucle":
            avanzar()
            if stc[1] == 0:   # while: puede no entrar nunca
                pendientes.append((list(marcos), st.copia()))
            marcos.append(self.marco(stc[2], 0, nivel, "bucle", 1))
            return True
        if tipo == "return":
            # v6.198 — LA SEMÁNTICA DEL finally AL VOLVER (la cura del falso
            # MAL): en C# un `return` dentro de un try/catch con finally
            # EJECUTA el finally antes de salir — el simulador saltaba los
            # finally al hacer pop y marcaba contratos rotos que el juego
            # real NO rompe. Los finally de los marcos try/catch que el
            # return CRUZA se ejecutan EN LÍNEA (sus efectos de lote se
            # aplican al estado AHORA, en orden del más interno al más
            # externo — los finally de la casa son lineales: reabrir,
            # cerrar, volcar).
            pend = []
            k = len(marcos) - 1
            while k >= 0 and marcos[k][2] >= nivel:
                mk = marcos[k]
                if mk[3] == "try" and mk[5] is not None and mk[5][1] is not None:
                    pend.append(mk)
                # el return escrito DENTRO de un catch con finally también
                # suelta SU finally al volver (en C# corre siempre)
                elif mk[3] == "catch" and mk[5] is not None:
                    pend.append((mk[0], 0, mk[2], "final-catch", 0, mk[5]))
                k -= 1
            marcos[:] = marcos[:k + 1]
            if not pend:
                if nivel == 0:
                    self.salir(st, "return")
                    return False
                return bool(marcos)
            for m in reversed(pend):
                bloque = m[5] if m[3] == "final-catch" else m[5][1]
                if bloque is None:
                    continue
                clase_final = self.clase_de.get(id(m[0]), self.clase_actual)
                vieja = self.clase_actual
                self.clase_actual = clase_final
                try:
                    self.recorre_en_linea(bloque, st)
                finally:
                    self.clase_actual = vieja
            if nivel == 0:
                self.salir(st, "return")
                return False
            return bool(marcos)
        if tipo == "lanza":
            m2 = self.propagar(marcos, st)
            if m2 is None:
                return False
            marcos[:] = m2
            return True
        if tipo == "switch":
            avanzar()
            for rama in reversed(stc[1][1:]):
                pendientes.append((list(marcos) + [self.marco(rama, 0, nivel, "caso")], st.copia()))
            marcos.append(self.marco(stc[1][0], 0, nivel, "caso"))
            return True
        if tipo == "corte":
            corte_en = ("bucle", "caso") if stc[1] == "break" else ("bucle",)
            while marcos and marcos[-1][3] not in corte_en:
                marcos.pop()
            if not marcos:
                raise SystemExit(f"[FALLO] `{stc[1]}` fuera de bucle/case (no modelado) en {self.nombre}")
            marcos.pop()   # break/continue: sigue lo de después del bucle o del switch
            return bool(marcos)
        ev = self.efecto(stc[1])
        if ev is None:
            avanzar()
        elif isinstance(ev, tuple):
            avanzar()
            self.donde_actual = ev[1]
            marcos.append(self.marco(ev[2], 0, nivel + 1, clase=ev[3]))
        else:
            self.aplicar(ev, stc[1], st, self.donde_actual)
            avanzar()
        # dentro de un try, CUALQUIER sentencia puede lanzar DESPUÉS de hacer
        # su efecto (también dentro de un bloque anidado o de un ayudante): se
        # siembra la ruta de excepción con el estado que dejó esa sentencia
        if tipo == "simple" and any(m[3] == "try" for m in marcos):
            m2 = self.propagar(marcos, st)
            if m2 is not None:
                pendientes.append((m2, st.copia()))
        return True

    def recorre_en_linea(self, stmts, st: Estado):
        """v6.198 — ejecuta un bloque finally EN LÍNEA (sin marcos): sus
        llamadas de lote aplican sus efectos al estado AHORA. Los finally
        de la casa son lineales (reabrir/cerrar/volcar) — si apareciera un
        return o un lanza dentro, se ignora (el finally ya no devuelve
        nada que importe al contrato de salida)."""
        pila = [stmts]
        while pila:
            s = pila.pop()
            for stc in s:
                tipo = stc[0]
                if tipo == "simple":
                    ev = self.efecto(stc[1])
                    if isinstance(ev, str):
                        self.aplicar(ev, stc[1], st, self.donde_actual)
                elif tipo == "bloque":
                    pila.append(stc[1])
                elif tipo == "try":
                    pila.append(stc[3] if stc[3] is not None else stc[2])
                elif tipo == "if":
                    pila.append(stc[2])
                    if stc[3] is not None:
                        pila.append(stc[3])
                elif tipo == "bucle":
                    pila.append(stc[2])
                    pila.append(stc[3] if len(stc) > 3 else stc[2])

    def auditar(self):
        raiz = self.marco(self.arbol, 0, 0)
        self.donde_de[id(self.arbol)] = "cuerpo"
        pendientes = [([raiz], Estado(self.entrada))]
        visitados = set()
        while pendientes:
            marcos, st = pendientes.pop()
            clave = self.clave_de(marcos, st)
            if clave in visitados:
                continue
            visitados.add(clave)
            while self.paso(marcos, st, pendientes):
                self.rutas += 1
                if self.rutas > self.presupuesto:
                    raise SystemExit("demasiadas rutas: el método (con sus librerías) es demasiado ramificado "
                                     "para el gate — resumir sus ayudantes o ampliar el presupuesto")
        self.rutas = len(visitados)
        return len(self.fallos)

    def auditar_o_pendiente(self):
        """Como auditar(), pero una llamada no modelada deja el método como
        PENDIENTE (devuelve None) en vez de tumbar el barrido completo."""
        try:
            return self.auditar()
        except NoModelada as e:
            self.pendiente = str(e)
            return None


def barrido():
    """Recorre TODOS los PreDraw del mod (abierto → abierto). Los contratos
    rotos hacen FALLAR; una llamada de librería que el registro todavía no
    modela deja el método como PENDIENTE (se lista, no falla)."""
    import glob
    ok, malos, pendientes = [], {}, {}
    for ruta in sorted(glob.glob(RAIZ + "**/*.cs", recursive=True)):
        with open(ruta, encoding="utf-8-sig") as f:
            cs = f.read()
        if "PreDraw" not in cs:
            continue
        for clase in dict.fromkeys(re.findall(r"\bclass\s+(\w+)", cs)):
            try:
                txt = limpiar(cuerpo_clase(cs, clase))
            except SystemExit:
                continue
            if cuerpo_metodo(txt, "PreDraw") is None:
                continue
            g = Gate(cs, clase, "PreDraw", "abierto", "abierto", False)
            g.presupuesto = PRESUPUESTO_BARRIDO
            try:
                n = g.auditar_o_pendiente()
            except SystemExit as e:
                pendientes[f"{clase}.PreDraw"] = str(e)
                continue
            if n is None:
                pendientes[f"{clase}.PreDraw"] = g.pendiente
            elif n:
                malos[f"{clase}.PreDraw"] = (ruta, sorted(g.fallos))
            else:
                ok.append(f"{clase}.PreDraw")
    print(f"[barrido lotes] {len(ok)} PreDraw OK · {len(malos)} con contratos rotos · "
          f"{len(pendientes)} pendientes de registro")
    for nombre, (ruta, fallos) in sorted(malos.items()):
        print(f"    [MAL] {nombre} ({ruta})")
        for msg in fallos[:4]:
            print(f"          {msg[:230]}")
    for nombre, msg in sorted(pendientes.items()):
        print(f"    [PENDIENTE] {nombre}: {msg[:150]}")
    if malos:
        print(f"[barrido lotes] FALLO: {len(malos)} PreDraw rompen el contrato de lote")
        sys.exit(1)
    print("[barrido lotes] OK: ningún PreDraw auditable rompe el contrato de lote")


def main():
    argv = sys.argv[1:]
    verbose = "--traza" in argv
    if "--barrido" in argv:
        barrido()
        return
    if "--cs" in argv:
        i = argv.index("--cs")
        with open(argv[i + 1], encoding="utf-8-sig") as f:
            cs = f.read()
        clase = argv[argv.index("--clase") + 1]
        metodo = argv[argv.index("--metodo") + 1]
        entrada = argv[argv.index("--entrada") + 1] if "--entrada" in argv else "cerrado"
        salida = argv[argv.index("--salida") + 1] if "--salida" in argv else "cerrado"
        metodos = [(None, f"{clase}.{metodo}", entrada, salida, cs)]
    else:
        metodos = []
        for ruta, nombre, entrada, salida in AUDITADOS:
            with open(RAIZ + ruta, encoding="utf-8-sig") as f:
                metodos.append((ruta, nombre, entrada, salida, f.read()))
    total_malos = 0
    for ruta, nombre, entrada, salida, cs in metodos:
        clase, metodo = nombre.rsplit(".", 1)
        g = Gate(cs, clase, metodo, entrada, salida, verbose)
        malos = g.auditar()
        estado = "FALLO" if malos else "OK"
        print(f"[audit lote] {nombre} ({entrada} → {salida}): {estado} · {g.rutas} estados · "
              f"{g.salidas} salidas · {len(g.fallos)} contratos rotos")
        if verbose and not malos:
            print(f"    salidas revisadas: {g.salidas}")
        for msg in sorted(g.fallos)[:12]:
            print(f"    [MAL] {msg}")
            if verbose:
                print(f"          traza: {' → '.join(g.fallos[msg])}")
        if len(g.fallos) > 12:
            print(f"    … y {len(g.fallos) - 12} más")
        total_malos += malos
    if total_malos:
        print(f"[audit lote] FALLO: {total_malos} contratos de lote rotos")
        sys.exit(1)
    print("[audit lote] OK: ningún método dibuja sin lote abierto y todos salen como su contrato pide")


if __name__ == "__main__":
    main()
