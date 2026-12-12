#!/usr/bin/env python3
# migra_haz_v6222.py — v6.222 — LA MUDANZA DEL HAZ.
#
# La letra: «a partir de ahora el ataque de haz del grimorio del eterno Ira de
# un ser exterior sera el ataque de haz del jefe aethon sellado, por lo tanto
# debes borrar las armas Rayo de prueba C el sueño y el arma rayo
# concentrado 2».
#
# Este instrumento hace la mudanza mecánica, de una sola vez y sin mano:
#   · los tres lanzamientos del jefe pasan a IraDelJefe.Disparar;
#   · la paleta del conjuro de los proyectiles del jefe pasa a PaletaDeLaIra;
#   · los dos sitios que miraban «¿vive el rayo viejo?» miran la librería;
#   · se borran el arma Rayo de Prueba (ProjBeam), Rayo de Prueba C — El Sueño
#     y Rayo Concentrado 2: clases, proyectiles, texturas, bolsa y claves;
#   · nacen las claves del haz de la librería (amistoso y hostil).
#
# Cada reemplazo exige el número exacto de apariciones: si el código ya no es
# el que este instrumento espera, se detiene sin escribir nada.
import os
import re
import sys

RAIZ = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "AethonMod")

BORRADOS = (
    "Content/Weapons/Definitivas/RayoConcentradoDos.cs",
    "Content/Weapons/Definitivas/RayoConcentradoDos.png",
    "Content/Weapons/Definitivas/RayoPruebaC.cs",
    "Content/Weapons/Definitivas/RayoPruebaC.png",
    "Content/Weapons/ProjBeam.png",
    "Content/Projectiles/Definitivas/RayoConcentradoDosProjectile.cs",
    "Content/Projectiles/Definitivas/RayosPruebaProjectile.cs",
    "Content/Projectiles/Jefes/RayoConcentradoDelDiosProjectile.cs",
)

# Lo que NO puede quedar vivo en el código del mod al terminar.
SOBRANTES = re.compile(
    r"RayosPruebaProjectile|RayoConcentradoDosProjectile|RayoConcentradoDelDiosProjectile"
    r"|RayoPruebaC|RayoConcentradoDos|ProjBeam")


def leer(ruta):
    with open(ruta, encoding="utf-8", newline="") as f:
        return f.read()


class Documento:
    """Un archivo de texto del mod: los cambios se acumulan en memoria y se
    escriben al final, solo si cambió algo."""

    def __init__(self, ruta):
        self.ruta = os.path.join(RAIZ, ruta)
        self.texto = leer(self.ruta).replace("\r\n", "\n")
        self.original = self.texto

    def cambiar(self, viejo, nuevo, veces=1):
        hay = self.texto.count(viejo)
        if hay == 0 and (not nuevo or self.texto.count(nuevo) >= veces):
            return   # ya estaba hecho (el instrumento se puede repetir)
        if hay != veces:
            sys.exit(f"[migra] {self.ruta}: esperaba {veces} vez/veces y hay {hay}: {viejo[:70]!r}")
        self.texto = self.texto.replace(viejo, nuevo)

    def cambiar_patron(self, patron, nuevo, veces):
        hay = len(re.findall(patron, self.texto, re.M))
        if hay == 0 and (not nuevo or self.texto.count(nuevo) >= veces):
            return   # ya estaba hecho
        if hay != veces:
            sys.exit(f"[migra] {self.ruta}: esperaba {veces} coincidencias y hay {hay}: {patron!r}")
        self.texto = re.sub(patron, lambda m: nuevo, self.texto, flags=re.M)

    def using(self, linea):
        if f"\n{linea}\n" in self.texto:
            return
        ultimas = [m.end() for m in re.finditer(r"^using [^\n]+;\n", self.texto, re.M)]
        if not ultimas:
            sys.exit(f"[migra] {self.ruta}: no sé dónde poner «{linea}»")
        self.texto = self.texto[:ultimas[-1]] + linea + "\n" + self.texto[ultimas[-1]:]

    def quitar_bloque_hjson(self, clave):
        """Quita el bloque «\tCLAVE: { … \t}» (con la línea en blanco que lo
        sigue, si la hay)."""
        lineas = self.texto.split("\n")
        apertura = f"\t{clave}: {{"
        if lineas.count(apertura) == 0:
            return   # ya estaba hecho
        if lineas.count(apertura) != 1:
            sys.exit(f"[migra] {self.ruta}: el bloque «{clave}» no aparece una sola vez")
        inicio = lineas.index(apertura)
        fin = inicio + 1
        while fin < len(lineas) and lineas[fin] != "\t}":
            fin += 1
        if fin >= len(lineas) or fin - inicio > 60:
            sys.exit(f"[migra] {self.ruta}: el bloque «{clave}» no cierra")
        fin += 1
        if fin < len(lineas) and lineas[fin] == "":
            fin += 1
        del lineas[inicio:fin]
        self.texto = "\n".join(lineas)

    def guardar(self):
        if self.texto == self.original:
            print(f"[migra] sin cambios: {os.path.relpath(self.ruta, RAIZ)}")
            return
        with open(self.ruta, "w", encoding="utf-8", newline="\n") as f:
            f.write(self.texto)
        print(f"[migra] reescrito: {os.path.relpath(self.ruta, RAIZ)}")


def jefe():
    """Los tres lanzamientos y los comentarios del jefe."""
    motor = Documento("Content/NPCs/AethonSelladoMotorDivino.cs")
    motor.cambiar("Sello.RayoConcentradoDelDiosProjectile.Spawn(", "VFX.IraDelJefe.Disparar(", 2)
    motor.cambiar(
        "                // lance uno siempre al cambiar cada fase»): EL RAYO\n"
        "                // CONCENTRADO DEL DIOS — la MISMA animación del grimorio\n"
        "                // del eterno (RayoConcentradoDelDiosProjectile.Spawn: el\n"
        "                // mismo encuadre a la percusión de la partida) disparado\n",
        "                // lance uno siempre al cambiar cada fase»): LA IRA DE UN\n"
        "                // SER EXTERIOR — la MISMA animación del grimorio del\n"
        "                // eterno (IraDelJefe.Disparar: el mismo encuadre a la\n"
        "                // percusión de la partida) disparado\n")
    motor.cambiar(
        "        /// animación: el mismo proyectil y el mismo Spawn del grimorio\n"
        "        /// (RayoConcentradoDelDiosProjectile.Spawn — el RC2 de verdad con SU\n"
        "        /// shader, SU corona rúnica, SUS soles y SU encuadre a la percusión),\n",
        "        /// animación: el mismo haz y el mismo perfil del grimorio\n"
        "        /// (IraDelJefe.Disparar desde la v6.222 — la Ira de un Ser Exterior\n"
        "        /// con SU shader, SU corona rúnica, SUS soles y SU encuadre a la\n"
        "        /// percusión),\n")
    motor.cambiar(
        "        //    EL RAYO DE VERDAD: RayoConcentradoDelDiosProjectile — el RC2\n"
        "        //    del Grimorio del Eterno (mismo shader de plasma, misma corona\n",
        "        //    EL RAYO DE VERDAD: IraDelJefe.Disparar — la Ira de un Ser\n"
        "        //    Exterior del Grimorio del Eterno (mismo shader, misma corona\n")
    motor.guardar()

    ojo = Documento("Content/NPCs/OjoDelSelloMinion.cs")
    ojo.cambiar("Projectiles.Jefes.RayoConcentradoDelDiosProjectile.Spawn(",
                "VFX.IraDelJefe.Disparar(")
    ojo.guardar()

    hilos = Documento("Content/Projectiles/Jefes/JefeHacesProjectiles.cs")
    hilos.cambiar_patron(r"RayoConcentradoDosProjectile\s*\.ColorConjuro\(", "PaletaDeLaIra.En(", 11)
    hilos.guardar()

    arsenal = Documento("Content/Projectiles/Jefes/SelladoArsenalProjectiles.cs")
    arsenal.cambiar("//  verdad — RayoConcentradoDosProjectile): FASE CARGA 36 t (la",
                    "//  verdad — el PerfilDeHaz de la librería de haces): FASE CARGA 36 t (la")
    arsenal.guardar()


def espectadores():
    """Los dos sitios que preguntaban por el tipo del rayo viejo."""
    bruma = Documento("Content/Projectiles/Definitivas/BrumaNacimientoIraProjectile.cs")
    bruma.using("using AethonMod.Content.Projectiles.Libreria;")
    bruma.cambiar(
        "            bool vivo = haz != null && haz.active\n"
        "                        && haz.type == ModContent.ProjectileType<RayosPruebaProjectile>();\n",
        "            bool vivo = haz != null && haz.active && haz.ModProjectile is HazDeLaLibreria;\n")
    bruma.guardar()

    combinados = Documento("Content/Systems/AtaquesCombinadosSistema.cs")
    combinados.using("using AethonMod.Content.Projectiles.Libreria;")
    combinados.cambiar(
        "                        int tipoHaz = ModContent.ProjectileType<RayosPruebaProjectile>();\n",
        "")
    combinados.cambiar(
        "                                if (ph != null && ph.active && ph.type == tipoHaz &&\n"
        "                                    ph.owner == p.whoAmI)\n",
        "                                if (ph != null && ph.active && ph.owner == p.whoAmI\n"
        "                                    && ph.ModProjectile is HazDeLaLibreria)\n")
    combinados.guardar()


def comentarios():
    """Los tres comentarios de historia que aún nombran clases retiradas."""
    prueba = Documento("Content/Globals/TestAdvancedFX.cs")
    prueba.cambiar("    /// 4001 = ProjBeam\n", "")
    prueba.guardar()

    conducto = Documento("Content/VFX/Libreria/Efectos.Conducto.cs")
    conducto.cambiar(
        "        /// de un arma de prueba (RayosPruebaProjectile), el haz del jefe era\n"
        "        /// otro proyectil distinto (RayoConcentradoDelDios) y cada uno traía\n",
        "        /// de un arma de prueba que ya se retiró, el haz del jefe era otro\n"
        "        /// proyectil distinto y cada uno traía\n")
    conducto.guardar()

    ceremonia = Documento("Content/Projectiles/Definitivas/IraSerExteriorCeremonia.cs")
    ceremonia.cambiar(
        "        //  durante la ceremonia — ambas en RayosPruebaProjectile.)\n",
        "        //  durante la ceremonia — ambas en el proyectil del arma, retirado.)\n")
    ceremonia.guardar()

    arsenal = Documento("Content/Projectiles/Jefes/SelladoArsenalProjectiles.cs")
    arsenal.cambiar("/// casa copiada del RayoConcentradoDos): núcleo blanco + halo",
                    "/// casa, nacida del antiguo Rayo Concentrado 2): núcleo blanco + halo")
    arsenal.cambiar("//     firma del RayoConcentradoDos) ===",
                    "//     firma del antiguo Rayo Concentrado 2) ===")
    arsenal.guardar()


def clase_del_rayo_de_prueba():
    """El arma Rayo de Prueba vivía dentro del archivo de las armas de prueba:
    se quita SU bloque y se deja el resto intacto."""
    pruebas = Documento("Content/Weapons/TestAdvanced.cs")
    lineas = pruebas.texto.split("\n")
    apertura = "    // === PROJ BEAM (funciona) ==="
    cierre = "    // === TEST MAGIC RING V2 (funciona) ==="
    if lineas.count(apertura) == 0 and lineas.count(cierre) == 1:
        return   # ya estaba hecho
    if lineas.count(apertura) != 1 or lineas.count(cierre) != 1:
        sys.exit("[migra] TestAdvanced.cs: no encuentro los marcadores del Rayo de Prueba")
    del lineas[lineas.index(apertura):lineas.index(cierre)]
    pruebas.texto = "\n".join(lineas)
    pruebas.guardar()


def bolsa():
    bolsas = Documento("Content/Items/Bolsas/BolsasCategorias.cs")
    bolsas.cambiar("            l.Add((ModContent.ItemType<Weapons.ProjBeam>(), 1));\n", "")
    bolsas.cambiar(
        "                (ModContent.ItemType<RayoConcentradoDos>(), 1),\n"
        "                // v6.59 — LA COPIA GANADORA: los rayos de prueba A y B\n"
        "                // murieron con la elección («me quedare con rayo de prueba\n"
        "                // C el sueño, el resto los puedes borrar»); C — EL SUEÑO —\n"
        "                // es LA definitiva (y el haz de la Ira de un Ser Exterior).\n"
        "                (ModContent.ItemType<RayoPruebaC>(), 1),\n",
        "                // v6.222 — El Rayo Concentrado 2 y Rayo de Prueba C — El Sueño\n"
        "                // se retiraron: el haz de la casa es LA IRA DE UN SER\n"
        "                // EXTERIOR, que vive en la Bolsa de las Armas de Efectos.\n")
    bolsas.cambiar('"Los ataques definitivos: el RC2, El Sueño y El Renglón Final"',
                   '"Los ataques definitivos: El Renglón Final y la Ira de un Ser Exterior (en la Bolsa de las Armas de Efectos)"')
    bolsas.guardar()


def claves():
    """Los bloques y las claves de las clases retiradas salen; entran las del
    haz de la librería."""
    nuevas = ("\tHazDeEfectosProjectile.DisplayName: Ira de un Ser Exterior\n"
              "\tHazHostilDeEfectosProjectile.DisplayName: Ira de un Ser Exterior\n")
    for ruta, vieja in (
        ("Localization/en-US_Mods.AethonMod.hjson",
         "\tRayosPruebaProjectile.DisplayName: Rayos Prueba Projectile\n"),
        ("Localization/es-ES_Mods.AethonMod.hjson",
         "\t// RayosPruebaProjectile.DisplayName: Rayos Prueba Projectile\n"),
    ):
        textos = Documento(ruta)
        for clave in ("ProjBeam", "RayoConcentradoDos", "RayoPruebaC"):
            textos.quitar_bloque_hjson(clave)
        for clase in ("RayoConcentradoDosProjectile", "RayoConcentradoDelDiosProjectile"):
            textos.cambiar_patron(r"^\t(?:// )?" + clase + r"\.DisplayName:[^\n]*\n", "", 1)
        textos.cambiar(vieja, nuevas)
        textos.guardar()


def borrar_archivos():
    # Repetir el instrumento está permitido; un borrado a medias, no.
    vivos = [relativo for relativo in BORRADOS if os.path.isfile(os.path.join(RAIZ, relativo))]
    if vivos and len(vivos) != len(BORRADOS):
        sys.exit(f"[migra] borrado a medias: quedan {vivos}")
    for relativo in vivos:
        os.remove(os.path.join(RAIZ, relativo))
        print(f"[migra] borrado: {relativo}")


def comprobar():
    """Nada retirado puede seguir vivo en el código ni en los textos del mod."""
    vivos = 0
    for carpeta, _, archivos in os.walk(RAIZ):
        for nombre in archivos:
            if not nombre.endswith((".cs", ".hjson")):
                continue
            # La traducción es-MX entera se retira en su propio paso.
            if nombre == "es-MX_Mods.AethonMod.hjson":
                continue
            ruta = os.path.join(carpeta, nombre)
            for numero, linea in enumerate(leer(ruta).split("\n"), 1):
                if SOBRANTES.search(linea):
                    print(f"[migra] SOBRA {os.path.relpath(ruta, RAIZ)}:{numero}: {linea.strip()[:110]}")
                    vivos += 1
    if vivos:
        sys.exit(f"[migra] quedan {vivos} referencias a lo retirado")
    print("[migra] cero referencias a lo retirado en .cs y .hjson")


def main():
    jefe()
    espectadores()
    comentarios()
    clase_del_rayo_de_prueba()
    bolsa()
    claves()
    borrar_archivos()
    comprobar()


if __name__ == "__main__":
    main()
