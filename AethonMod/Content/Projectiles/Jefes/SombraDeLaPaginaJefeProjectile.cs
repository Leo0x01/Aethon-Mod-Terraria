// ============================================================================
//  SombraDeLaPaginaJefeProjectile — v6.202 — LA SOMBRA DE LA PÁGINA DEL JEFE.
//
//  LA CARTA (textual): «los tentaculos del jefe Aethon sellado deben ser los
//  proyectiles del arma sombra de la pagina, pero para que no hayan
//  interferencias, debes crear un nuevo proyectil de jefe que se llamara
//  sombra de la pagina jefe, para crear este nuevo proyectil, solo debes
//  tomar y copiar el codigo de sombra de la pagina copiando el proyectil
//  sombra de la pagina, luego en sombra de la pagina jefe debes adaptarlo
//  para que el jefe lo pueda usar sin interferir con el arma del jugador».
//
//  LA COPIA FIEL: este proyectil es el dibujo del arma
//  (SombraPaginaEterno, la página del Grimorio del Eterno) COPIADO — la
//  MISMA PIEL de la casa: ColumnaViva (la física verlet del látigo) + la
//  MASA LISA Y NEGRA (sin ojos, sin colmillos — la página original) + la
//  BRUMA que exhala + la CabezaDeBruma de la punta. Lo que cambió para el
//  JEFE (y solo eso):
//    · LA RAÍZ: nace del CENTRO DEL DIOS y lo sigue (el arma la ancla al
//      libro flotante del jugador; aquí jamás se toca Main.player[owner]
//      como raíz — CERO interferencias con el arma).
//    · LA PRESA: el JUGADOR que mira el jefe (jefe.target — jamás un NPC:
//      jamás puede morder al propio dios).
//    · EL DAÑO: hostil del jefe (DañoDivino), no la fórmula del grimorio
//      (GolpeDeLaSombra sigue siendo del arma, intacta).
//    · EL PAGO: sin grimorio, sin SombrasGastadas, sin absorción — el
//      dios no devuelve sombras: su corona vive con la pelea.
//    · LA CORONA: hereda la IA del tentáculo del jefe (orbitar en hélice
//      alrededor del dios + el LATIGAZO que se cierra sobre la presa) —
//      la letra v6.200 de «formando espirales para atacarlo».
// ============================================================================

using Microsoft.Xna.Framework;
using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Jefes
{
    public class SombraDeLaPaginaJefeProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";

        // ── EL ESTADO (todo viaja por la red — el patrón del tentáculo del jefe) ──
        /// <summary>El índice de ESTA sombra en la corona (para el ángulo).</summary>
        public int Indice;
        /// <summary>¿Cuántas sombras tiene la corona?</summary>
        public int Total;
        /// <summary>El whoAmI del jefe dueño (la raíz lo sigue).</summary>
        public int DueñoJefe;
        /// <summary>La semilla de la corona (determinista en la red).</summary>
        public int Semilla;
        /// <summary>El modo: 0 ORBITAR (la corona) · 1 LATIGAZO (se cierra en hélice).</summary>
        public byte ModoSombra;
        /// <summary>El reloj del latigazo (crece en modo 1).</summary>
        public int RelojLatigo;

        private const byte MODO_ORBITAR = 0;
        private const byte MODO_LATIGAZO = 1;

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.hostile = true;       // EL JEFE MANDA: daña al jugador
            Projectile.friendly = false;     // JAMÁS daña a un NPC (jamás al dios)
            Projectile.tileCollide = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 60 * 60 * 30;   // vive con la pelea (el jefe la retira)
            Projectile.netImportant = true;
        }

        // ════════════════════════════════════════════════════════════
        //  LA IA — la corona orbital + el latigazo en hélice (el patrón
        //  del tentáculo del jefe, SIN tocar al arma del jugador)
        // ════════════════════════════════════════════════════════════
        public override void AI()
        {
            NPC jefe = Main.npc[DueñoJefe];
            // EL JEFE MURIÓ: la sombra se disuelve
            if (jefe == null || !jefe.active || jefe.life <= 0)
            {
                Projectile.Kill();
                return;
            }

            // sin presa válida no hay a quién morder (guarda de jefe.target)
            if (jefe.target < 0 || jefe.target >= Main.maxPlayers) { Projectile.Kill(); return; }
            Player presa = Main.player[jefe.target];
            if (presa == null || !presa.active || presa.dead) return;

            float tiempo = Main.GlobalTimeWrappedHourly;
            int N = Math.Max(1, Total);
            int i = Math.Clamp(Indice, 0, N - 1);
            float agresivo = jefe.life * 3 < jefe.lifeMax ? 1.35f : 1f;   // fase 3: errática

            RelojLatigo++;

            if (ModoSombra == MODO_ORBITAR)
            {
                // LA CORONA: cada sombra en SU ángulo alrededor del dios,
                // la punta orbita en hélice y RESPIRA hacia la presa
                float ang = i * 6.2831853f / N + tiempo * 0.9f * agresivo;
                float radio = (150f + 55f * MathF.Sin(tiempo * 0.7f + i * 1.3f)) * agresivo;
                Vector2 punta = jefe.Center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radio;
                punta += (presa.Center - punta) * 0.18f;   // la presa ATRAE la punta
                Projectile.Center = Vector2.Lerp(Projectile.Center, punta, 0.14f);
            }
            else
            {
                // EL LATIGAZO: se LANZA sobre la presa en HÉLICE (la carta:
                // «formando espirales para atacarlo, lanzando sus sombras»)
                float duracion = 70;
                float avance = Math.Clamp(RelojLatigo / duracion, 0f, 1f);
                float ang = i * 6.2831853f / N + tiempo * 2.2f;
                // la hélice SE CIERRA conforme avanza: arranca ancha y cae sobre la presa
                float radio = (220f + 60f * agresivo) * (1f - avance * 0.92f);
                Vector2 nucleo = Vector2.Lerp(jefe.Center, presa.Center, avance);
                Vector2 punta = nucleo + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radio;
                Projectile.Center = Vector2.Lerp(Projectile.Center, punta, 0.30f);
                // al terminar el latigazo: vuelve a la corona
                if (RelojLatigo >= duracion)
                {
                    ModoSombra = MODO_ORBITAR;
                    RelojLatigo = 0;
                    Projectile.netUpdate = true;
                }
            }

            // LA ROTACIÓN de la cabeza (hacia la presa siempre)
            Projectile.rotation = (presa.Center - Projectile.Center).ToRotation();
        }

        /// <summary>EL LATIGAZO DE LA CORONA: el dios ordena y TODAS las sombras
        /// se lanzan a la vez (lo llama el motor del jefe).</summary>
        public void LanzarLatigazo()
        {
            if (ModoSombra == MODO_ORBITAR)
            {
                ModoSombra = MODO_LATIGAZO;
                RelojLatigo = 0;
                Projectile.netUpdate = true;
            }
        }

        // ════════════════════════════════════════════════════════════
        //  LA PIEL — LA COPIA DEL ARMA (SombraPaginaEterno.DrawTodo,
        //  palabra por palabra: la página original — MASA LISA, sin
        //  ojos, sin colmillos — solo cambia la RAÍZ: el dios, no el libro)
        // ════════════════════════════════════════════════════════════
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;

            NPC jefe = Main.npc[DueñoJefe];
            if (jefe == null || !jefe.active) return false;

            VFXCore.CerrarLoteSiAbierto();
            try { DrawTodo(); }
            catch (System.Exception exRegistro)
            { global::AethonMod.Content.Systems.RegistroSistema.Fallo("SombraPaginaJefe.Dibujo", exRegistro); }
            finally { VFXCore.ReabrirLoteVanilla(); }

            return false;   // TODO lo dibuja esta rutina
        }

        private void DrawTodo()
        {
            float tiempo = Main.GlobalTimeWrappedHourly;
            int semilla = Semilla + Indice * 23 + 9;

            // LA RAÍZ DEL DIOS (el único cambio del arma: el libro flotante
            // del jugador es del ARMA — aquí la página nace del CENTRO del dios)
            Vector2 raiz = Main.npc[DueñoJefe].Center;

            // === LA COLUMNA VIVA (el hilillo del festín — como la del arma,
            //     delgada: esta página es un hilo de hambre). v6.202: con la
            //     HOLGURA del jefe (0.25 — la espina más larga de la casa
            //     ondea; el arma del jugador sigue con la suya intacta) ===
            Vector2[] col = SombrasLib.ColumnaViva(raiz, Projectile.Center, tiempo, semilla, 16, 0.22f,
                gancho: 0.5f, holgura: 0.25f);

            // === LA MASA LISA Y NEGRA (la original v6.152 del arma: SIN ojos,
            //     SIN colmillos, SIN líneas rojas — tinta negra que fluye).
            //     v6.202: el FILO DEFINIDO — la masa a plena opacidad y la
            //     bruma REDUCIDA (la visión leía los hilos difusos: ahora el
            //     trazo central es tinta NÍTIDA y el vaho solo el halo) ===
            SombrasLib.Masa(col, 6f, 10f, 1f, semilla, tiempo, grosorCentro: 30f, lisa: true);

            // === LA BRUMA NEGRA (el halo de la página — un tercio menos:
            //     el hilo se LEE, el vaho acompaña) ===
            SombrasLib.BrumaColumna(col, 26f, 0.35f, tiempo, semilla, 9);
            SombrasLib.BrumaColumna(col, 17f, 0.26f, tiempo, semilla + 71, 6);

            // === LA PUNTA: la cabeza de bruma hacia la presa ===
            Vector2 punta = col[col.Length - 1];
            Vector2 rumbo = (col[col.Length - 1] - col[Math.Max(col.Length - 4, 0)])
                .SafeNormalize(Projectile.rotation.ToRotationVector2());
            float vigor = 0.85f + 0.15f * MathF.Sin(tiempo * 8f);
            SombrasLib.CabezaDeBruma(punta, rumbo, vigor, 1f, tiempo, semilla + 13);
            SombrasLib.Bruma(punta, 32f, 0.5f, tiempo, semilla + 31,
                new Vector2(MathF.Sin(tiempo * 0.9f) * 10f, -14f));
        }

        // ════════════════════════════════════════════════════════════
        //  LA RED — el estado de la sombra viaja entero
        // ════════════════════════════════════════════════════════════
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(Indice);
            writer.Write(Total);
            writer.Write(DueñoJefe);
            writer.Write(Semilla);
            writer.Write(ModoSombra);
            writer.Write(RelojLatigo);
        }
        public override void ReceiveExtraAI(BinaryReader reader)
        {
            Indice = reader.ReadInt32();
            Total = reader.ReadInt32();
            DueñoJefe = reader.ReadInt32();
            Semilla = reader.ReadInt32();
            ModoSombra = reader.ReadByte();
            RelojLatigo = reader.ReadInt32();
        }
    }
}
