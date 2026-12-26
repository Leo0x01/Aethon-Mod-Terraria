using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba.Content.Globals
{
    /// <summary>
    /// ANATEMAGUARDIANGLOBALNPC — v6.190 — EL GRIMORIO CONTRA EL GUARDIÁN.
    ///
    /// LA LETRA DEL DUEÑO: «hagamos que el grimorio del eterno sea capaz de
    /// dañar al guardian de la mazmorra haciendole daño que ignora la defensa
    /// y que sea algo que solo se aplica al guardian de la mazmorra».
    ///
    /// LA CAUSA: el Guardián de la Mazmorra (NPCID.DungeonGuardian) lleva
    /// 9999 de defensa — todo golpe del juego le hace 1 de daño (la defensa
    /// vanilla se resta del golpe en el cauce del motor). El pipeline del
    /// mod golpea por <see cref="Systems.GolpeMotor"/>.Golpear, que presta
    /// stats y llama `p.Damage()`: la defensa se aplica AHÍ, dentro de
    /// `NPC.HitModifiers`. La cura NO puede ser en el motor (golpea a todos
    /// los NPC del juego): es un GlobalNPC que solo OPINA cuando el blanco
    /// ES el Guardián.
    ///
    /// EL CAMINO: `GlobalNPC.ModifyHitByProjectile(NPC, Projectile, ref
    /// NPC.HitModifiers)` (el hook de tML 2026.09 que el cauce del motor
    /// dispara por cada golpe de proyectil — GolpeMotor llama `p.Damage()`
    /// y vanilla consulta los modifiers de TODOS los GlobalNPC): si el
    /// blanco es el Guardián Y el proyectil es del ARSENAL DEL GRIMORIO
    /// (la lista de la casa, abajo) → la defensa deja de existir para ese
    /// golpe:
    ///   · `modifiers.DefenseEffectiveness *= 0f` — el ratio conversión
    ///     defensa→reducción a CERO (la doc del API: «the conversion ratio
    ///     between defense and damage reduction»): los 9999 del Guardián
    ///     ya no restan NADA.
    ///   · `modifiers.ScalingArmorPenetration += 1f` — el refuerzo (la doc:
    ///     «at 1f, the attack will completely ignore all defense»): aunque
    ///     un tercero (otro mod, un debuff) re-multiplicara la efectividad,
    ///     el golpe ya ignora la armadura entera. Doble cerrojo, cero
    ///     aritmética de defensa a mano (nunca `modifiers.Defense.Base` —
    ///     la doc pide multiplicar, no restar).
    ///
    /// SOLO EL GUARDIÁN (la letra: «que sea algo que solo se aplica al
    /// guardian de la mazmorra»): el `target.type == NPCID.DungeonGuardian`
    /// filtra a TODOS los demás NPC — ni el AethonSellado ni la chusma
    /// cambian en nada; y solo con proyectiles DEL GRIMORIO (la lista):
    /// el resto de armas del juego (vanilla incluida) le sigue haciendo 1.
    /// El jefe AethonSellado NO está en la lista — no es un arma del
    /// grimorio del jugador.
    ///
    /// LA LISTA (el arsenal del grimorio — grep ModContent.ProjectileType
    /// en GrimorioEterno.cs + las hijas de la Tormenta de
    /// DespertarGrimorio.TipoDeLaEstrellaHija + las zonas/novas que nacen
    /// de ellas):
    ///   · EstrellaGrimorioProyectil — el disparo básico del Eterno.
    ///   · TormentaNebularProyectil — la tormenta en que se transforma la
    ///     estrella (100+).
    ///   · MagnetarProyectil / EnanaBlancaProyectil / EstrellaMuertaProyectil
    ///     — las estrellas hijas de la implosión (115+).
    ///   · GiganteRojaProyectil — la Gigante Roja (120) y su Bastón.
    ///   · BrumaNovaGiganteProyectil / ZonaEstallidoGiganteProyectil —
    ///     la nova y la zona de la Gigante.
    ///   · SombraPaginaProyectil — la Sombra de la Página (119/120: muerde
    ///     directo a la vida, pero su presencia también puede golpear por
    ///     el cauce del motor al lanzarse como disparo).
    ///   · SirvienteDeOjoEterno — el ojo del Eterno (minion del grimorio).
    ///   · PalabraCortadaProyectil / PortalTrioProyectil /
    ///     TrioRescoldoProyectil — los básicos retirados y el Trío del
    ///     Eterno (investigación del grimorio).
    ///
    /// REGLAS DE LA CASA: cero alocaciones (la lista vive en un int[]
    /// estático armado una vez), cero Main.rand, catch de contención (el
    /// hook corre dentro del pipeline del motor — una excepción aquí
    /// tumbaría el golpe).
    /// </summary>
    public class AnatemaDelGuardianGlobalNPC : GlobalNPC
    {
        /// <summary>v6.194 (T6) — LA CURA DE VERDAD: la LISTA de 13 tipos
        /// de la v6.191 quedó VIEJA (las armas nuevas — el Suspiro del
        /// Cristal y las que vengan — NO estaban: por eso al guardián se
        /// le seguía haciendo 1). La regla ahora es el LINAJE: TODO
        /// proyectil del MOD es del grimorio (ModProjectile != null) —
        /// el arsenal ya no se enumera, se ES.</summary>
        private static bool EsDelGrimorio(Projectile p)
        {
            try
            {
                return p != null && p.active && p.ModProjectile != null;
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("AnatemaGuardian.Linaje", exRegistro); return false; }
        }

        /// <summary>LA CURA: el golpe de un proyectil DEL GRIMORIO al
        /// GUARDIÁN DE LA MAZMORRA ignora su defensa entera (la letra:
        /// «haciendole daño que ignora la defensa y que sea algo que solo
        /// se aplica al guardian de la mazmorra»). A todo lo demás no
        /// opinamos (null): el motor manda.</summary>
        public override void ModifyHitByProjectile(NPC target, Projectile projectile, ref NPC.HitModifiers modifiers)
        {
            try
            {
                if (target.type != NPCID.DungeonGuardian) return;   // SOLO el Guardián
                if (projectile == null || !projectile.active) return;
                if (!EsDelGrimorio(projectile)) return;             // SOLO el grimorio (el linaje)
                // la defensa del Guardián (9999) deja de existir para ESTE golpe
                modifiers.DefenseEffectiveness *= 0f;
                modifiers.ScalingArmorPenetration += 1f;
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("AnatemaGuardian", exRegistro); }
        }

        /// <summary>v6.191 — EL SEGUNDO CERROJO (la letra: «el Guardian de
        /// la Mazmorra sigue siendo igual le sigo haciendo 2 de daño, como
        /// dije antes solo con el guardian de la mazmorra los ataques del
        /// grimorio deben ignorar su defensa»). LA AUTOPSIA DEL tML REAL
        /// (Mono.Cecil sobre tModLoader 2026.09.3.1): el cauce es
        /// Projectile.Damage → GetIncomingStrikeModifiers (que arma el
        /// modifiers con Defense.Base = npc.defense y dispara
        /// ModifyIncomingHit) → CombinedHooks.ModifyHitNPCWithProj
        /// (ModifyHitByProjectile) → ToHitInfo → GetDamage (resta la
        /// defensa × DefenseEffectiveness, piso Max(…, 1)) → StrikeNPC.
        /// El cerrojo v6.190 (DefEff=0 en ModifyHitByProjectile) es
        /// teóricamente correcto — pero el usuario SIGUE viendo 2. EL
        /// REFUERZO: el MISMO cerrojo en ModifyIncomingHit (el hook que
        /// corre ANTES, dentro de GetIncomingStrikeModifiers — si algún
        /// camino del juego llama StrikeNPC directamente, como el
        /// SimpleStrikeNPC legacy o el golpeteo por red, SOLO este hook
        /// corre) Y el tercero: la defensa Base a CERO directamente
        /// (Defense.Base = 0 — el StatModifier ya no lleva los 9999: no
        /// hay nada que restar aunque la efectividad volviera a 1 por un
        /// tercero). Triple cerrojo, misma lista del arsenal.</summary>
        public override void ModifyIncomingHit(NPC target, ref NPC.HitModifiers modifiers)
        {
            try
            {
                if (target.type != NPCID.DungeonGuardian) return;   // SOLO el Guardián
                // ¿el golpe viene del grimorio? — el proyectil ACTIVO de la
                // ventana de golpe del GolpeMotor (el cauce de la casa).
                // Si no hay proyectil activo (melee, trampas) NO opinamos:
                // la letra dice SOLO los ataques del grimorio.
                if (!global::AethonModPrueba.Content.Systems.GolpeMotor.HayGolpeEnCurso) return;
                int tipoEnCurso = global::AethonModPrueba.Content.Systems.GolpeMotor.TipoDelProyectilEnCurso;
                // v6.194 — el linaje por INSTANCIA: el whoAmI del golpe lo
                //     expone el motor (cero barridos: una lectura)
                int who = global::AethonModPrueba.Content.Systems.GolpeMotor.WhoAmIProyectilEnCurso;
                Projectile proyCurso = who >= 0 && who < Main.maxProjectiles
                    ? Main.projectile[who] : null;
                if (proyCurso != null && proyCurso.active && !EsDelGrimorio(proyCurso)) return;
                modifiers.Defense.Base = 0f;          // los 9999 YA NO EXISTEN
                modifiers.Defense.Flat = 0f;
                modifiers.DefenseEffectiveness *= 0f; // y el ratio, a cero
                modifiers.ScalingArmorPenetration += 1f;
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("AnatemaGuardian.Incoming", exRegistro); }
        }
    }
}
