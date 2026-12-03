#!/usr/bin/env python3
"""amplia_registro_lote_v6196.py — T5b: amplía el REGISTRO del gate de lotes
con los patrones de la casa que el barrido completo (los 56 PreDraw
pendientes) descubrió:

  · HazLib.IntensidadGlobal = HacesVida.Rampa(...)  → SIN_LOTE (un float)
  · RayoStrip.VolcarTriangulos()                    → volcar (gestiona su lote)
  · RayoStrip.FajaTexturadaEnLote(...)              → encolar (al búfer propio)
  · RiftLib.Star/Tear/HeridaElectrica/OjoEspacial/  → abrir+dibujar+restaurar
    PortalAnillos/GargantaVacio/LeviatanEspectral/UmbralRoto (patrón cerrar→
    volcar por GraphicsDevice→reabrir del finally: SIN TOCAR el lote del
    llamador al salir)
  · AuraLib.DibujarJugador(...)                     → abre y RESTAURA al salir

Con esto el barrido deja a los PreDraw auditables en OK y los «demasiadas
rutas» quedan como PENDIENTE por presupuesto (se listan, no fallan)."""

import re

RUTA = "tools/audit_lote_v6195.py"
texto = open(RUTA, encoding="utf-8").read()

# ── 1. SIN_LOTE: las asignaciones de intensidad y las rampas ──
viejo_sin = """SIN_LOTE = [
    r"^VFXCore\\.(Hash01|TintAlfa|Tint|Breathe|Sway|RingQuadSize)\\(",
    r"^SelladoArsenalComun\\.(Semilla|Suavizado)\\(",
]"""
nuevo_sin = """SIN_LOTE = [
    r"^VFXCore\\.(Hash01|TintAlfa|Tint|Breathe|Sway|RingQuadSize)\\(",
    r"^SelladoArsenalComun\\.(Semilla|Suavizado)\\(",
    # v6.196 (T5b) — los patrones que el barrido completo destapó:
    # una ASIGNACIÓN de intensidad (HazLib.IntensidadGlobal = Rampa(...)) es
    # un float en una variable estática: no toca NINGÚN lote.
    r"^HazLib\\.IntensidadGlobal\\s*=",
    r"^HacesVida\\.Rampa\\(",
    r"^DefinitivasLib\\.Alfa\\(",
    r"^ColorPrisma\\(",
]"""
assert viejo_sin in texto, "[falta] SIN_LOTE"
texto = texto.replace(viejo_sin, nuevo_sin)
print("[ok] SIN_LOTE ampliado")

# ── 2. REGISTRO: las librerías que gestionan SU PROPIO lote ──
viejo_reg = """    (r"^SigiloLib\\.AnilloRunico\\(", "encolar"),
]"""
nuevo_reg = """    (r"^SigiloLib\\.AnilloRunico\\(", "encolar"),
    # v6.196 (T5b) — EL PATRÓN DE VOLCADO POR GraphicsDevice: las librerías
    # de la casa cierran el lote que haya (CerrarLoteSiAbierto), vuelcan sus
    # triángulos con su BasicEffect (pass.Apply con lote CERRADO es LEGAL —
    # no es SpriteBatch) y su finally REABRE el lote de vanilla: al volver,
    # el lote del llamador está como estaba. Se modela como «volcar» (cierra
    # lo que haya, dibuja en su propio estado y devuelve el lote ABIERTO).
    (r"^RayoStrip\\.VolcarTriangulos\\(\\)", "volcar"),
    (r"^RayoStrip\\.FajaTexturadaEnLote\\(", "encolar"),
    (r"^AuraLib\\.DibujarJugador\\(", "volcar"),
    (r"^RiftLib\\.(Star|Tear|HeridaElectrica|OjoEspacial|PortalAnillos|GargantaVacio|LeviatanEspectral|UmbralRoto)\\(", "volcar"),
    (r"^AlasAuroraLib\\.(Dibujar|DibujarRunas)\\(", "volcar"),
]"""
assert viejo_reg in texto, "[falta] REGISTRO"
texto = texto.replace(viejo_reg, nuevo_reg)
print("[ok] REGISTRO ampliado (volcados por GraphicsDevice)")

open(RUTA, "w", encoding="utf-8").write(texto)
print("[listo] registro del gate ampliado para el barrido completo")
