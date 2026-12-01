#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
sombra_brazos_v6189.py — T6 · LA SOMBRA DE LA PÁGINA DEL DESPERTAR 119/120:
QUE VUELVA A SALIR + LOS BRAZOS DEL DOCTOR OCTOPUS (cirugía con asserts).

La letra del dueño (literal): «al parecer despues de activarla 1 vez la sombra
de la pagina del despertar 119 y 120 para el jugador no vuelve a salir, ademas
te dire algo mas, la sombra de la pagina al aparecer debe ser como los brazos
mecanicos del Doctor Octopus, El Doctor Octopus (Dr. Otto Octavius), de
spiderman (...) asi es como debe activarse la sombra de la pagina del despertar
119 y 120 para el jugador, se quedan al rededor del jugador, justo como los
brazos del doctor octupus».

CAUSA RAÍZ (parte A): la sombra del despertar nace SIN presa (ai[0] = 0 — su
daño es el pulso del 2 %) y el guardián de la caza de la v6.167 la mataba al
PRIMER tick de IA («presa no válida y no es de caza → DISIPAR»): jamás llegaba
a FASE_LATIGO. El disparo ya había armado la cuarentena de 10 min (un reloj
ABSOLUTO de GameUpdateCount en un static de proceso). Cada «aparición» era un
destello de 0,25 s y luego 10 minutos de nada — «no vuelve a salir».

Uso:  python tools/sombra_brazos_v6189.py          (desde la raíz del repo)
Si un patrón no está, el script MUERE en vez de corromper (protocolo de la casa).
"""
import os
import sys

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def leer(rel):
    with open(os.path.join(RAIZ, rel), "r", encoding="utf-8") as f:
        return f.read()


def escribir(rel, s):
    with open(os.path.join(RAIZ, rel), "w", encoding="utf-8", newline="") as f:
        f.write(s)


def unico(s, viejo, rel):
    n = s.count(viejo)
    assert n == 1, f"[{rel}] el patrón aparece {n} veces (se esperaba 1):\n{viejo[:160]}"
    return s.index(viejo)


def reemplazar_unico(s, viejo, nuevo, rel):
    unico(s, viejo, rel)
    return s.replace(viejo, nuevo, 1)


def entre(s, inicio, fin, nuevo, rel):
    i0 = unico(s, inicio, rel)
    i1 = s.index(fin, i0)
    assert i1 > i0, f"[{rel}] el fin ({fin[:40]!r}) no sigue al inicio"
    return s[:i0] + nuevo + s[i1:]


# =====================================================================
#  1 · DespertarGrimorio.cs — 119 → 4 brazos · 120 → 6 brazos
# =====================================================================
P_DES = "AethonMod/Content/Systems/DespertarGrimorio.cs"
s = leer(P_DES)
s = reemplazar_unico(
    s,
    "        /// <summary>El porcentaje de SOMBRA DE LA PÁGINA: 119 → 3 % (una, 2 s) ·\n"
    "        /// 120 → 5 % (cinco, 5 s, quemadura 10 s).</summary>\n",
    "        /// <summary>El porcentaje de SOMBRA DE LA PÁGINA: 119 → 3 % (4 brazos, 5 s) ·\n"
    "        /// 120 → 5 % (6 brazos, 5 s, quemadura 10 s).</summary>\n",
    P_DES)
s = reemplazar_unico(
    s,
    "        public static int SombrasDelDisparo(int despertar) => despertar >= 120 ? 5 : 1;\n",
    "        /// <summary>v6.189 — LOS BRAZOS DEL DESPERTAR (la letra: «debe ser como los\n"
    "        /// brazos mecánicos del Doctor Octopus […] se quedan al rededor del jugador»):\n"
    "        /// 119 → 4 brazos (los cuatro del Doctor) · 120 → 6 brazos. La v6.188 daba\n"
    "        /// 1 y 5: látigos sueltos, sin manada.</summary>\n"
    "        public static int SombrasDelDisparo(int despertar) => despertar >= 120 ? 6 : 4;\n",
    P_DES)
escribir(P_DES, s)
print("✔ DespertarGrimorio.cs — 4 / 6 brazos")

# =====================================================================
#  2 · AlmaEternoGlobalItem.cs — el REMANENTE de la cuarentena en el alma
# =====================================================================
P_ALMA = "AethonMod/Content/Globals/AlmaEternoGlobalItem.cs"
s = leer(P_ALMA)
s = reemplazar_unico(
    s,
    "        public int NivelDespertar = 0;\n",
    "        public int NivelDespertar = 0;\n"
    "\n"
    "        /// <summary>v6.189 — LA CUARENTENA DE LAS SOMBRAS DEL DESPERTAR que le\n"
    "        /// queda a ESTE libro, en TICKS (0 = el disparador armado). La letra:\n"
    "        /// «una vez que aparece la sombra de la página del despertar 119 y 120,\n"
    "        /// no volverá a aparecer hasta dentro de 10 minutos» · «despues de\n"
    "        /// activarla 1 vez […] no vuelve a salir». La v6.188 guardaba un\n"
    "        /// GameUpdateCount ABSOLUTO en un static de proceso: no viajaba en el\n"
    "        /// .plr. AHORA es un REMANENTE que GrimoireEternal.UpdateInventory\n"
    "        /// descuenta tick a tick (clave «almaSombraCuarentena»: los saves\n"
    "        /// viejos no la traen → 0, nada se rompe).</summary>\n"
    "        public int SombraCuarentenaRestante = 0;\n",
    P_ALMA)
s = reemplazar_unico(
    s,
    "                tag[\"almaManifestacion\"] = ManifestacionVivida;\n",
    "                tag[\"almaManifestacion\"] = ManifestacionVivida;\n"
    "                // v6.189 — la cuarentena de las sombras del despertar (remanente en ticks)\n"
    "                if (SombraCuarentenaRestante > 0) tag[\"almaSombraCuarentena\"] = SombraCuarentenaRestante;\n",
    P_ALMA)
s = reemplazar_unico(
    s,
    "                ManifestacionVivida = tag.GetBool(\"almaManifestacion\");\n",
    "                ManifestacionVivida = tag.GetBool(\"almaManifestacion\");\n"
    "                // v6.189 — el remanente de la cuarentena de las sombras (saves viejos: 0)\n"
    "                SombraCuarentenaRestante = System.Math.Max(0, tag.GetInt(\"almaSombraCuarentena\"));\n",
    P_ALMA)
escribir(P_ALMA, s)
print("✔ AlmaEternoGlobalItem.cs — SombraCuarentenaRestante (save/load)")

# =====================================================================
#  3 · GrimoireEternal.cs — el reloj que sí termina + la manada de brazos
# =====================================================================
P_GRIM = "AethonMod/Content/Weapons/GrimoireEternal.cs"
s = leer(P_GRIM)
s = reemplazar_unico(
    s,
    "        /// <summary>v6.188 — la cuarentena de las sombras del despertar (10 min\n"
    "        /// tras una aparición — GameUpdateCount hasta la que no vuelven).</summary>\n"
    "        private static ulong _sombraCuarentenaHasta;\n",
    "        // v6.188 — LA CUARENTENA DE LAS SOMBRAS DEL DESPERTAR (la letra:\n"
    "        //     «una vez que aparece la sombra de la página del despertar 119\n"
    "        //     y 120, no volverá a aparecer hasta dentro de 10 minutos»).\n"
    "        // v6.189 — EL RELOJ QUE SÍ TERMINA (la letra: «despues de activarla\n"
    "        //     1 vez […] no vuelve a salir»): la v6.188 comparaba\n"
    "        //     Main.GameUpdateCount con un static de proceso — un reloj\n"
    "        //     ABSOLUTO que no viaja en el .plr y no era de ningún libro.\n"
    "        //     AHORA el REMANENTE en ticks vive en el ALMA de ESTE libro\n"
    "        //     (AlmaEternoGlobalItem.SombraCuarentenaRestante) y\n"
    "        //     UpdateInventory lo descuenta tick a tick: a 0 el disparador\n"
    "        //     vuelve a estar armado — en la misma sesión y tras guardar/cargar.\n"
    "        /// <summary>Lo que arranca el remanente al nacer una aparición: los\n"
    "        /// 300 ticks de vida de los brazos + 36.000 (10 min DESDE QUE TERMINAN).</summary>\n"
    "        internal const int CuarentenaSombraTicks = 300 + 36000;\n",
    P_GRIM)
s = reemplazar_unico(
    s,
    "            base.UpdateInventory(player);   // EL RELOJ DEL HAMBRE de la familia — INTACTO\n"
    "            try\n"
    "            {\n"
    "                if (Item == null || Item.IsAir) return;\n",
    "            base.UpdateInventory(player);   // EL RELOJ DEL HAMBRE de la familia — INTACTO\n"
    "            try\n"
    "            {\n"
    "                if (Item == null || Item.IsAir) return;\n"
    "                // v6.189 — EL RELOJ DE LA CUARENTENA DE LAS SOMBRAS (10 min): el\n"
    "                //     remanente baja UNO por tick; a 0 el disparador del 119/120\n"
    "                //     vuelve a estar armado. Un remanente, no un reloj absoluto:\n"
    "                //     sobrevive al guardar/cargar y a cualquier GameUpdateCount.\n"
    "                var almaCuarentena = global::AethonMod.Content.Globals.AlmaEternoGlobalItem.De(Item);\n"
    "                if (almaCuarentena != null && almaCuarentena.SombraCuarentenaRestante > 0)\n"
    "                    almaCuarentena.SombraCuarentenaRestante--;\n",
    P_GRIM)

BLOQUE_SOMBRA = '''            // === LA SOMBRA DE LA PÁGINA (119/120 — la letra: «una posibilidad
            //     del 3 % de que en vez del salir el proyectil […] lo que
            //     salga sea un Sombra de la pagina con todo el daño acumulado
            //     base del proyectil y su respectivo calculo con el daño del
            //     grimorio» · 120: «5 % de que salgan 5 sombras […] con el
            //     mismo calculo de daño anterior produciendo quemadura del
            //     vacio que durara 10 segundos mientras que estas sombras
            //     duran 5 segundos de vida») ===
            // v6.188 — LA CUARENTENA DE LAS SOMBRAS DEL DESPERTAR (la letra:
            //     «una vez que aparece la sombra de la página del despertar
            //     119 y 120, no volverá a aparecer hasta dentro de 10 minutos»).
            // v6.189 — LA CUARENTENA QUE SÍ TERMINA (la letra: «al parecer
            //     despues de activarla 1 vez la sombra de la pagina del
            //     despertar 119 y 120 para el jugador no vuelve a salir»): el
            //     remanente en ticks vive en el ALMA de ESTE libro y baja en
            //     UpdateInventory; aquí SOLO se arma (300 de vida + 36.000
            //     desde que terminan). Cumplido el plazo y la condición, la
            //     sombra VUELVE A SALIR — misma sesión y tras guardar/cargar.
            var almaSombra = global::AethonMod.Content.Globals.AlmaEternoGlobalItem.De(Item);
            int cuarentenaRestante = almaSombra != null ? almaSombra.SombraCuarentenaRestante : 0;
            float probSombra = cuarentenaRestante > 0 ? 0f
                : Systems.DespertarGrimorio.ProbabilidadSombra(despertarBasico);
            if (probSombra > 0f && Main.rand.NextFloat() < probSombra)
            {
                if (almaSombra != null)
                    almaSombra.SombraCuarentenaRestante = CuarentenaSombraTicks;   // 5 s de vida + 10 minutos
                // v6.189 — LOS BRAZOS DEL DOCTOR OCTOPUS (la letra: «la sombra
                //     de la página al aparecer debe ser como los brazos mecánicos
                //     del Doctor Octopus, El Doctor Octopus (Dr. Otto Octavius),
                //     de spiderman […] se quedan al rededor del jugador, justo
                //     como los brazos del doctor octupus»): 119 → 4 brazos ·
                //     120 → 6, colgados del HOMBRO del portador — la cadena
                //     procedural vive en SombraPaginaProjectile (FASE_LATIGO)
                int nSombras = Systems.DespertarGrimorio.SombrasDelDisparo(despertarBasico);
                int vidaSombras = 300;   // v6.188: 5 s ancladas latigando (la letra)
                int tipoSombra = ModContent.ProjectileType
                    <global::AethonMod.Content.Projectiles.Sombras.SombraPaginaProjectile>();
                bool conQuemadura = Systems.DespertarGrimorio.QuemaduraDelVacio(despertarBasico);
                int semillaBrazos = Main.rand.Next(1, 999999);   // UN dado de la manada (viaja por SendExtraAI)
                Vector2 hombro = player.Center + new Vector2(-player.direction * 14f, -10f);
                for (int i = 0; i < nSombras; i++)
                {
                    // v6.189: el brazo nace QUIETO en el hombro y la cadena lo
                    //     despliega hacia su órbita (el rumbo en abanico de la
                    //     v6.188 era del látigo suelto)
                    int idxS = Projectile.NewProjectile(source, hombro, Vector2.Zero, tipoSombra, damage, knockback,
                        player.whoAmI, 0, 0, 0);
                    if (idxS >= 0 && idxS < Main.maxProjectiles &&
                        Main.projectile[idxS].ModProjectile is
                            global::AethonMod.Content.Projectiles.Sombras.SombraPaginaProjectile sombra)
                    {
                        Main.projectile[idxS].timeLeft = vidaSombras;
                        sombra.DanoHeredado = damage;             // todo el daño acumulado del disparo
                        sombra.QuemaduraHeredada = conQuemadura;
                        // v6.188: la del despertar nace del ANCLA del disparo y se queda
                        sombra.DeDespertar = true;
                        sombra.AnclaSombra = pos;
                        // v6.189: SU sitio en la manada (ángulo de guardia + turno de latigazo)
                        sombra.IndiceBrazo = i;
                        sombra.TotalBrazos = nSombras;
                        sombra.SemillaBrazos = semillaBrazos;
                        Main.projectile[idxS].netUpdate = true;
                    }
                }
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(-0.2f), pos);
                return false;
            }

'''
s = entre(s,
          "            // v6.188 — LA CUARENTENA DE LAS SOMBRAS DEL DESPERTAR (la letra:\n",
          "            // === LA ESTRELLA (una por disparo",
          BLOQUE_SOMBRA, P_GRIM)
assert "_sombraCuarentenaHasta" not in s, "quedó un resto del reloj absoluto"
escribir(P_GRIM, s)
print("✔ GrimoireEternal.cs — reloj por remanente + manada 4/6")

# =====================================================================
#  4 · SombraPaginaProjectile.cs — el guardián de la caza + LOS BRAZOS
# =====================================================================
P_PRO = "AethonMod/Content/Projectiles/Sombras/SombraPaginaProjectile.cs"
s = leer(P_PRO)

# 4a · campos públicos de la manada + el estado de la cadena
s = reemplazar_unico(
    s,
    "        public bool DeDespertar;\n"
    "        public Vector2 AnclaSombra = Vector2.Zero;\n"
    "        public int TickAnio;\n",
    '''        public bool DeDespertar;
        public Vector2 AnclaSombra = Vector2.Zero;
        public int TickAnio;

        // ================================================================
        //  v6.189 — LOS BRAZOS DEL DOCTOR OCTOPUS (la letra: «la sombra de la
        //  página al aparecer debe ser como los brazos mecánicos del Doctor
        //  Octopus, El Doctor Octopus (Dr. Otto Octavius), de spiderman (...)
        //  asi es como debe activarse la sombra de la pagina del despertar
        //  119 y 120 para el jugador, se quedan al rededor del jugador, justo
        //  como los brazos del doctor octupus»). Cada sombra del disparo es
        //  UN BRAZO: una cadena de 5 nodos (4 segmentos de 22 px) colgada del
        //  HOMBRO del portador. La cabeza persigue un objetivo que ORBITA al
        //  jugador (70–110 px, «respirando» ±0,9 rad) y cada 1,4–2 s —
        //  escalonado por Hash01 — LATIGA hacia el enemigo más cercano en
        //  600 px (o hacia delante) a 320–420 px y vuelve en 10–16 ticks. La
        //  cadena se resuelve por sigue-al-líder + restricción de distancia
        //  desde el hombro. EL ESPEJO 1:1 en Python (misma aritmética):
        //  tools/sim_sombra_brazos_v6189.py.
        // ================================================================
        /// <summary>El índice de ESTE brazo en la manada (0..TotalBrazos−1) y
        /// cuántos son: de aquí salen su ángulo de guardia y su turno de
        /// latigazo. Viajan por SendExtraAI (cada pantalla ve los mismos brazos).</summary>
        public int IndiceBrazo;
        public int TotalBrazos = 1;

        /// <summary>La semilla de la manada (UN dado del disparo): respiración
        /// y latigazos deterministas en toda la red — cero Main.rand en la cadena.</summary>
        public int SemillaBrazos;

        /// <summary>¿Está latigando ahora ESTE brazo? (solo lectura: el sim y el dibujo).</summary>
        public bool Latigando => _latigazoActivo;

        // === LOS NÚMEROS DE LA CASA (el sim los lee de aquí — no los copies a mano) ===
        internal const int NodosBrazo = 5;             // hombro + 4 articulaciones
        internal const float SegmentoBrazo = 22f;      // px entre nodos en guardia
        internal const float RadioMinBrazo = 70f;      // la órbita: 70–110 px del jugador
        internal const float RadioMaxBrazo = 110f;
        internal const float RespiracionBrazo = 0.9f;  // ±0,9 rad («respiran» en guardia)
        internal const int NaceBrazoEn = 20;           // el brazo se despliega del hombro en 20 ticks
        internal const float SuavizaGuardia = 0.15f;   // la cabeza sigue su órbita, suave
        internal const float SuavizaLatigo = 0.35f;    // el suavizado 0,35 del látigo
        internal const int LatigoMinTicks = 84;        // 1,4 s …
        internal const int LatigoRangoTicks = 36;      // … hasta 2,0 s
        internal const int LatigoVueltaMin = 10;       // vuelve en 10 …
        internal const int LatigoVueltaRango = 6;      // … a 16 ticks
        internal const int LatigoNaceEn = 20;          // el primer latigazo, no antes de 0,33 s
        internal const float AlcancePresaBrazo = 600f; // el enemigo más cercano en 600 px
        internal const float LatigoDistMin = 320f;     // el objetivo salta a 320 …
        internal const float LatigoDistRango = 100f;   // … 420 px del jugador
        /// <summary>¿El brazo SE ESTIRA en el latigazo? 4 segmentos de 22 px
        /// alcanzan 88 px del hombro: el latigazo de 320–420 px exige que el
        /// segmento crezca hasta (objetivo + 48)/4 y vuelva a 22 en una campana
        /// (R53, la letra de la casa: «nacen estirados y luego se contraen
        /// como un látigo»). En false: brazo RÍGIDO a lo Doc Ock (chasquido de 88 px).</summary>
        internal const bool BrazoSeExtiendeEnElLatigazo = true;

        private readonly Vector2[] _nodo = new Vector2[NodosBrazo];
        private Vector2 _cabezaLibre;
        private bool _latigazoActivo;
        private bool _cadenaNacio;
''',
    P_PRO)

# 4b · la red: la manada viaja
s = reemplazar_unico(
    s,
    "            writer.Write(AnclaSombra.X);\n"
    "            writer.Write(AnclaSombra.Y);\n"
    "        }\n",
    "            writer.Write(AnclaSombra.X);\n"
    "            writer.Write(AnclaSombra.Y);\n"
    "            writer.Write(IndiceBrazo);      // v6.189: la manada (índice · tamaño · semilla)\n"
    "            writer.Write(TotalBrazos);\n"
    "            writer.Write(SemillaBrazos);\n"
    "        }\n",
    P_PRO)
s = reemplazar_unico(
    s,
    "            AnclaSombra = new Vector2(reader.ReadSingle(), reader.ReadSingle());\n"
    "        }\n",
    "            AnclaSombra = new Vector2(reader.ReadSingle(), reader.ReadSingle());\n"
    "            IndiceBrazo = reader.ReadInt32();      // v6.189: la manada\n"
    "            TotalBrazos = reader.ReadInt32();\n"
    "            SemillaBrazos = reader.ReadInt32();\n"
    "        }\n",
    P_PRO)

# 4c · LA CAUSA RAÍZ: el guardián de la caza mataba al brazo al primer tick
s = reemplazar_unico(
    s,
    "            bool presaValida = presa != null && presa.active && presa.life > 0;\n"
    "            if (fase != FASE_DISIPAR && !presaValida)\n"
    "            {\n",
    "            bool presaValida = presa != null && presa.active && presa.life > 0;\n"
    "            // v6.189 — LA CAUSA RAÍZ DEL «NO VUELVE A SALIR» (la letra:\n"
    "            //     «despues de activarla 1 vez la sombra de la pagina del\n"
    "            //     despertar 119 y 120 para el jugador no vuelve a salir»):\n"
    "            //     la sombra del despertar nace SIN presa (ai[0] = 0 — su daño\n"
    "            //     es el pulso del 2 %) y este guardián de la caza la mandaba\n"
    "            //     a DISIPAR en su PRIMER tick de IA: jamás llegaba al látigo.\n"
    "            //     El brazo no caza: vive de su hombro y no pasa por aquí.\n"
    "            if (!DeDespertar && fase != FASE_DISIPAR && !presaValida)\n"
    "            {\n",
    P_PRO)

# 4d · el brazo nace plegado en el hombro, no emerge como el látigo viejo
s = reemplazar_unico(
    s,
    "                case FASE_EMERGER:\n"
    "                {\n"
    "                    Vector2 raiz = RaizDeSombra(dueño);\n",
    "                case FASE_EMERGER:\n"
    "                {\n"
    "                    // v6.189 — el brazo del despertar NO emerge como el látigo\n"
    "                    //     viejo: nace plegado en el HOMBRO y pasa a GUARDIA\n"
    "                    //     (FASE_LATIGO despliega la cadena; ai[2] sigue\n"
    "                    //     contando: es el reloj de la manada, sin reseteo)\n"
    "                    if (DeDespertar) { Projectile.ai[1] = FASE_LATIGO; break; }\n"
    "                    Vector2 raiz = RaizDeSombra(dueño);\n",
    P_PRO)

# 4e · FASE_LATIGO entera → LOS BRAZOS (un paso por TICK de juego)
FASE_LATIGO_NUEVA = '''                case FASE_LATIGO:
                {
                    // v6.189 — LOS BRAZOS EN GUARDIA: UN paso por TICK de juego.
                    //     El proyectil lleva extraUpdates = 2: su IA corre 3 veces
                    //     por tick. La v6.188 contaba 300 y 60 en pasos de IA
                    //     (= 1,7 s y 0,33 s): los 5 s y el 2 % por segundo de la
                    //     letra son TICKS — ai[2] % 3 == 0 cae UNA vez por tick.
                    if (Projectile.ai[2] % 3f != 0f) break;
                    PasoDelBrazo(dueño, (int)(Projectile.ai[2] / 3f));
                    break;
                }
'''
s = entre(s, "                case FASE_LATIGO:\n", "                case FASE_CAZA:\n", FASE_LATIGO_NUEVA, P_PRO)

# 4f · el paso del brazo + la presa del latigazo, antes de Colliding
PASO = '''        // ------------------------------------------------------------------
        //  v6.189 — EL PASO DEL BRAZO (un TICK de juego). El espejo exacto en
        //  Python: tools/sim_sombra_brazos_v6189.py — misma aritmética, mismo
        //  orden: turno → objetivo → cabeza (suavizado) → el cuerpo sigue a la
        //  cabeza → restricción de distancia DESDE EL HOMBRO.
        // ------------------------------------------------------------------
        private void PasoDelBrazo(Player dueño, int t)
        {
            if (dueño == null || !dueño.active) { Projectile.Kill(); return; }

            // EL HOMBRO: detrás del portador — el brazo SALE de él (la letra:
            //     «se quedan al rededor del jugador»), esté donde esté
            Vector2 hombro = dueño.Center + new Vector2(-dueño.direction * 14f, -10f);
            int N = System.Math.Max(1, TotalBrazos);
            int i = System.Math.Clamp(IndiceBrazo, 0, N - 1);
            int semilla = SemillaBrazos;

            // === EL TURNO DEL LATIGAZO (determinista en toda la red) ===
            //     periodo propio 1,4–2 s · vuelta 10–16 ticks · el primero a
            //     0,33 s + desfase. EL ESCALONADO POR CONSTRUCCIÓN: el brazo i
            //     solo ARRANCA en ticks con t % N == i → dos brazos jamás
            //     empiezan a latigar en el mismo tick.
            int periodo = LatigoMinTicks + (int)(VFXCore.Hash01(semilla, i, 3) * (LatigoRangoTicks + 1));
            int vuelta = LatigoVueltaMin + (int)(VFXCore.Hash01(semilla, i, 5) * (LatigoVueltaRango + 1));
            int t0 = LatigoNaceEn + (int)(VFXCore.Hash01(semilla, i, 4) * periodo);
            _latigazoActivo = false;
            int latigazoInicio = 0;
            if (t >= t0)
            {
                int k = (t - t0) / periodo;
                int inicio = t0 + k * periodo;
                int turno = inicio + ((i - (inicio % N)) + N) % N;   // el primer tick ≥ inicio con t % N == i
                if (t >= turno && t < turno + vuelta)
                {
                    _latigazoActivo = true;
                    latigazoInicio = turno;
                }
            }

            // === EL OBJETIVO DE LA CABEZA: la órbita que «respira» ===
            //     ángulo_i = i·2π/N + 0,9·sin(t·0,11 + Hash01(semilla,i,1)·6,28)
            float angulo = i * 6.2831853f / N
                + RespiracionBrazo * MathF.Sin(t * 0.11f + VFXCore.Hash01(semilla, i, 1) * 6.28f);
            float radio = RadioMinBrazo + (RadioMaxBrazo - RadioMinBrazo) * VFXCore.Hash01(semilla, i, 2);
            radio *= MathHelper.Clamp(t / (float)NaceBrazoEn, 0f, 1f);   // se despliega del hombro
            Vector2 objetivo = dueño.Center + new Vector2(MathF.Cos(angulo), MathF.Sin(angulo)) * radio;
            float suaviza = SuavizaGuardia;
            float segmento = SegmentoBrazo;
            float rigidez = 0f;                        // la campana del latigazo: 0 = sigue-al-líder libre
            Vector2 rumboLatigo = Vector2.UnitX;
            if (_latigazoActivo)
            {
                // EL LATIGAZO: el objetivo SALTA hacia el enemigo más cercano en
                //     600 px (o hacia delante del portador si no hay) a 320–420 px
                NPC presa = PresaMasCercana(dueño.Center, AlcancePresaBrazo);
                float dist = LatigoDistMin + LatigoDistRango * VFXCore.Hash01(semilla, i, 6);
                Vector2 dir = presa != null
                    ? (presa.Center - dueño.Center).SafeNormalize(Vector2.UnitX)
                    : new Vector2(dueño.direction, 0f).RotatedBy((VFXCore.Hash01(semilla, i, 7) - 0.5f) * 0.6f);
                objetivo = dueño.Center + dir * dist;
                suaviza = SuavizaLatigo;
                rumboLatigo = dir;
                if (BrazoSeExtiendeEnElLatigazo)
                {
                    // una CAMPANA: el segmento crece hasta (objetivo + 48)/4 y al
                    // terminar el latigazo ya volvió a 22 — la cadena nunca queda estirada
                    float p = (t - latigazoInicio) / (float)vuelta;
                    float ext = MathF.Sqrt(MathF.Sin(MathF.PI * p));   // campana plana: más ticks a tope
                    rigidez = ext;
                    float maximo = (dist + 48f) / (NodosBrazo - 1);    // +48: el jugador en marcha ADELANTA a la cadena
                    segmento = SegmentoBrazo + (maximo - SegmentoBrazo) * ext;
                }
            }

            // === EL NACIMIENTO: plegado en el hombro, mirando a su órbita ===
            if (!_cadenaNacio)
            {
                _cadenaNacio = true;
                Vector2 d0 = (objetivo - hombro).SafeNormalize(-Vector2.UnitY);
                for (int k = 0; k < NodosBrazo; k++) _nodo[k] = hombro + d0 * (SegmentoBrazo * k);
                _cabezaLibre = _nodo[NodosBrazo - 1];
            }

            // === LA CABEZA PERSIGUE (el suavizado ES la inercia del sigue-al-líder) ===
            _cabezaLibre = Vector2.Lerp(_cabezaLibre, objetivo, suaviza);
            _nodo[NodosBrazo - 1] = _cabezaLibre;

            // === EL CUERPO SIGUE A LA CABEZA (de la muñeca hacia el hombro) ===
            for (int k = NodosBrazo - 2; k >= 1; k--)
            {
                Vector2 d = (_nodo[k] - _nodo[k + 1]).SafeNormalize(Vector2.UnitY);
                // EL LATIGAZO ES RÍGIDO: al estirarse la cadena se ALINEA con el tajo
                //     (acero, no látigo: el brazo del Doctor NO curva al golpear)
                if (rigidez > 0f) d = Vector2.Lerp(d, -rumboLatigo, rigidez).SafeNormalize(Vector2.UnitY);
                _nodo[k] = _nodo[k + 1] + d * segmento;
            }

            // === LA RESTRICCIÓN DE DISTANCIA DESDE EL HOMBRO ===
            //     nodo[k] = nodo[k−1] + normalize(nodo[k] − nodo[k−1])·segmento
            //     (k = 1..4): cada segmento mide EXACTAMENTE `segmento` y el
            //     primero sale del hombro — jamás un nodo se estira.
            _nodo[0] = hombro;
            for (int k = 1; k < NodosBrazo; k++)
                _nodo[k] = _nodo[k - 1] + (_nodo[k] - _nodo[k - 1]).SafeNormalize(Vector2.UnitY) * segmento;

            Projectile.Center = _nodo[NodosBrazo - 1];
            Projectile.rotation = (_nodo[NodosBrazo - 1] - _nodo[NodosBrazo - 3]).ToRotation();

            // === EL DAÑO FIJO DE LA CASA (v6.188, INTACTO): cada 60 ticks (1 s
            //     de verdad) el 2 % de la vida MÁXIMA a todo enemigo a ≤260 px
            //     del ancla; a los 120, la QUEMADURA DEL VACÍO de 10 s (la
            //     letra del 120: «quemadura del vacio que durara 10 segundos») ===
            TickAnio++;
            if (TickAnio >= 60)
            {
                TickAnio = 0;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int quemadura = QuemaduraHeredada
                        ? ModContent.BuffType<global::AethonMod.Content.Buffs.QuemaduraVacioExterior>() : 0;
                    foreach (NPC n in Main.ActiveNPCs)
                    {
                        if (n.lifeMax <= 0 || n.friendly || n.dontTakeDamage) continue;
                        if (Vector2.DistanceSquared(n.Center, hombro) > 260f * 260f) continue;
                        int dmg = System.Math.Max(1, (int)(n.lifeMax * 0.02f));
                        n.life -= dmg;
                        n.netUpdate = true;
                        n.life = System.Math.Max(0, n.life);
                        if (quemadura != 0) n.AddBuff(quemadura, 600);
                        if (n.life <= 0) n.checkDead();
                    }
                }
                if (!Main.dedServ)
                    Sonar(SoundID.NPCHit9.WithPitchOffset(-0.25f).WithVolumeScale(0.6f), Projectile.Center);
            }

            // LOS 5 SEGUNDOS DE LA CASA: el pulso de los 300 corre primero
            //     (cinco pulsos = 10 %) y el brazo se apaga (timeLeft = 300
            //     también lo corta — R23: nada vive más de lo que debe)
            if (t >= 300) Projectile.Kill();
        }

        /// <summary>v6.189 — el enemigo más cercano a <c>desde</c> dentro de
        /// <c>alcance</c>: la puerta de la casa del v6.188 (EsObjetivo O la de
        /// vanilla !friendly &amp;&amp; !dontTakeDamage — el muñeco negro entra).</summary>
        private static NPC PresaMasCercana(Vector2 desde, float alcance)
        {
            NPC mejor = null;
            float mejorD = alcance * alcance;
            foreach (NPC n in Main.ActiveNPCs)
            {
                if (!VFXCore.EsObjetivo(n) && !(n.lifeMax > 0 && !n.friendly && !n.dontTakeDamage)) continue;
                float d = Vector2.DistanceSquared(n.Center, desde);
                if (d < mejorD) { mejorD = d; mejor = n; }
            }
            return mejor;
        }

'''
s = reemplazar_unico(
    s,
    "        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)\n",
    PASO + "        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)\n",
    P_PRO)

# 4g · el dibujo: el brazo es una CADENA (el charco del portador se queda)
s = reemplazar_unico(
    s,
    "            SombrasLib.Charco(SombraProyectada(dueño), 44f, 0.55f, tiempo, semilla);\n"
    "\n"
    "            // === LA COLUMNA y LA MASA ===\n",
    "            SombrasLib.Charco(SombraProyectada(dueño), 44f, 0.55f, tiempo, semilla);\n"
    "\n"
    "            // v6.189 — EL BRAZO DEL DESPERTAR SE DIBUJA COMO CADENA (cápsulas de\n"
    "            //     tinta + filo morado + garra de 3 púas — R29: cero sprites)\n"
    "            if (DeDespertar)\n"
    "            {\n"
    "                if (_cadenaNacio) DibujarBrazo(tiempo, semilla);\n"
    "                return;\n"
    "            }\n"
    "\n"
    "            // === LA COLUMNA y LA MASA ===\n",
    P_PRO)

DIBUJO = '''        /// <summary>v6.189 — EL BRAZO DIBUJADO COMO CADENA (la letra: los brazos
        /// mecánicos de sombra del Doctor Octopus). Tres tramos y cada uno abre
        /// y cierra SU lote (R21/R49): (1) la TINTA — lote alfa, porque lo
        /// oscuro NO existe en aditivo (negro + negro = invisible): una cápsula
        /// por segmento, de 8 px en el hombro a 2 px en la muñeca; (2) el FILO
        /// MORADO — lote aditivo (R4: el color va premultiplicado por
        /// SombrasLib.Alfa): el halo violeta profundo y la viva; (3) la GARRA
        /// de 3 púas — Capsule directo tras AbrirAdditive. Se sale con
        /// RestaurarLoteVanilla: jamás un End a mano. Cero sprites nuevos
        /// (R29) y cero Main.rand (R5/R22): la única variación es Hash01.</summary>
        private void DibujarBrazo(float tiempo, int semilla)
        {
            // los últimos 15 ticks el brazo se apaga (timeLeft baja 1 por tick)
            float alfa = MathHelper.Clamp(Projectile.timeLeft / 15f, 0f, 1f);
            if (alfa <= 0.02f) return;
            Vector2 punta = _nodo[NodosBrazo - 1];
            Vector2 rumbo = (punta - _nodo[NodosBrazo - 3]).SafeNormalize(Vector2.UnitX);

            // LA GARRA: 3 púas que se abren y cierran — respiración DETERMINISTA
            float abre = 0.5f + 0.12f * MathF.Sin(tiempo * 3.1f + VFXCore.Hash01(semilla, 1, 9) * 6.28f);
            float[] largoPua = { 15f, 23f, 15f };
            Vector2[] pua = new Vector2[3];
            for (int p = 0; p < 3; p++)
                pua[p] = punta + rumbo.RotatedBy((p - 1) * abre) * largoPua[p];

            // === (1) LA TINTA — lote ALFA: cápsulas blandas (SoftGlow) ===
            Color tinta = SombrasLib.Alfa(SombrasLib.HumoNegro, 0.95f * alfa);
            VFXCore.Begin();
            for (int k = 1; k < NodosBrazo; k++)
            {
                float f = k / (float)(NodosBrazo - 1);
                float grosor = MathHelper.Lerp(8f, 2.5f, f) + 4f;
                VFXCore.Line(_nodo[k - 1], _nodo[k], tinta, grosor);
                VFXCore.Quad(_nodo[k], tinta, grosor);   // la articulación: el tope redondo
            }
            for (int p = 0; p < 3; p++)
                VFXCore.Line(punta, pua[p], tinta, 4.5f);
            VFXCore.FlushAlpha();   // vuelca y CIERRA su lote

            // === (2) EL FILO MORADO — lote ADITIVO: halo violeta + viva ===
            Color halo = SombrasLib.Alfa(SombrasLib.Violeta, 0.20f * alfa);
            Color viva = SombrasLib.Alfa(SombrasLib.Violeta, 0.55f * alfa);
            VFXCore.Begin();
            for (int k = 1; k < NodosBrazo; k++)
            {
                float f = k / (float)(NodosBrazo - 1);
                VFXCore.Line(_nodo[k - 1], _nodo[k], halo, MathHelper.Lerp(14f, 6f, f));
                VFXCore.Line(_nodo[k - 1], _nodo[k], viva, MathHelper.Lerp(2.4f, 1.2f, f));
            }
            for (int p = 0; p < 3; p++)
                VFXCore.Line(punta, pua[p], viva, 2f);
            VFXCore.FlushAdditive();   // vuelca y CIERRA su lote

            // === (3) LAS GARRAS — dibujo DIRECTO: abre SU lote aditivo ===
            VFXCore.AbrirAdditive();
            for (int p = 0; p < 3; p++)
            {
                Vector2 mid = (punta + pua[p]) * 0.5f;
                float len = (pua[p] - punta).Length();
                VFXCore.Capsule(mid, len * 0.6f, 5f, rumbo.RotatedBy((p - 1) * abre).ToRotation(), viva);
                VFXCore.Capsule(pua[p], 6f, 7f, 0f, halo);
            }
            VFXCore.RestaurarLoteVanilla();   // R49: Cerrar + Reabrir — jamás un End a mano
        }

'''
s = reemplazar_unico(
    s,
    "        private static void Sonar(Terraria.Audio.SoundStyle estilo, Vector2 pos)\n",
    DIBUJO + "        private static void Sonar(Terraria.Audio.SoundStyle estilo, Vector2 pos)\n",
    P_PRO)

# 4h · la cabecera de la clase cuenta la versión
s = reemplazar_unico(
    s,
    "    /// Mismo comportamiento que el ARMA 1 (emerge del jugador → caza al\n"
    "    /// jefe a cualquier distancia → muerde y drena 2.5%/6t → a 1 HP el\n"
    "    /// motor del festín, estilo 3).\n"
    "    /// </summary>\n",
    "    /// Mismo comportamiento que el ARMA 1 (emerge del jugador → caza al\n"
    "    /// jefe a cualquier distancia → muerde y drena 2.5%/6t → a 1 HP el\n"
    "    /// motor del festín, estilo 3).\n"
    "    ///\n"
    "    /// v6.189 — LOS BRAZOS DEL DOCTOR OCTOPUS: la sombra del DESPERTAR\n"
    "    /// (DeDespertar, 119/120) ya no es un látigo anclado: es UN brazo de\n"
    "    /// la manada (4 en el 119 · 6 en el 120) colgado del hombro del\n"
    "    /// portador — cadena de 5 nodos, órbita que respira, latigazos\n"
    "    /// escalonados. La sombra de caza del arma sigue EXACTA (la letra de\n"
    "    /// la v6.188 tocaba solo a la del despertar). La causa raíz del «no\n"
    "    /// vuelve a salir» estaba en el guardián de la caza (ver AI).\n"
    "    /// </summary>\n",
    P_PRO)

escribir(P_PRO, s)
print("✔ SombraPaginaProjectile.cs — guardián de la caza + brazos (cadena, latigazo, dibujo)")
print("CIRUGÍA T6 TERMINADA ✔")
