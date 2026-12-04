// ============================================================================
//  TentaculoSelladoProjectile — v6.200 — EL TENTÁCULO DEL DIOOS SELLADO.
//
//  LA CARTA (textual): «asegurarte de que los tentaculos sombras de la
//  pagina que usa Aethon sellado, no aparezcan desde el jugador y
//  ataquen al mismo jefe ya que cuando el jefe lanza un ataque con sus
//  tentaculos en vez de salir del jefe y dañar al jugador, estos salen
//  del jugador y dañan al jefe».
//
//  LA CAUSA RAÍZ (la autopsia de la v6.199): los tentáculos del jefe
//  ERAN el proyectil del ARMA (SombraPaginaProjectile) con hostile=true
//  a la fuerza. Ese proyectile está construido para CAZAR NPCs (su
//  presa es Main.npc[ai[0]-1] y su re-búsqueda busca el NPC vivo más
//  cercano AL JUGADOR) y su daño lo firma el Player owner — así que al
//  prestarlo al jefe: (1) su re-búsqueda encontraba al PROPIO Aethon
//  como presa y lo mordía, (2) su raíz era el CUERPO DEL JUGADOR
//  (RaizDeSombra lee a Main.player[owner]) y (3) su dibujo de brazo
//  esperaba a un dueño Player. Un préstamo envenenado de punta a punta.
//
//  LA CURA: un proyectil PROPIO del jefe — la MISMA PIEL de la casa
//  (la cuerpa de tinta: SombrasLib.ColumnaViva — la física verlet del
//  látigo del GIF del usuario) pero IA DE JEFE de verdad:
//    · NACE del CENTRO del jefe (su raíz lo SIGUE tick a tick)
//    · PERSIGUE AL JUGADOR (Main.player[ai[1]] — jamás a un NPC)
//    · Su daño es hostil (no usa el owner del jugador)
//    · Se dibuja con SU propia cuerda (la del arma no se toca)
// ============================================================================

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonMod.Content.Projectiles.Jefes
{
    public class TentaculoSelladoProjectile : ModProjectile
    {
        public override string Texture => "AethonMod/Content/Effects/Procedural/SoftGlow";

        // ── EL ESTADO (todo viaja por la red) ──
        /// <summary>El índice de ESTE tentáculo en la corona (para el ángulo).</summary>
        public int Indice;
        /// <summary>¿Cuántos tentáculos tiene la corona?</summary>
        public int Total;
        /// <summary>El whoAmI del jefe dueño (la raíz lo sigue).</summary>
        public int DueñoJefe;
        /// <summary>La semilla de la corona (determinista en la red).</summary>
        public int Semilla;
        /// <summary>El modo del tentáculo: 0 ORBITAR (la corona) · 1 LATIGAZO (se lanza sobre la presa en hélice).</summary>
        public byte ModoTentaculo;
        /// <summary>El reloj del latigazo (crece en modo 1).</summary>
        public int RelojLatigo;

        private const byte MODO_ORBITAR = 0;
        private const byte MODO_LATIGAZO = 1;

        // ── LOS COLORES DE LA CASA (negro y morado en distintos tonos) ──
        private static readonly Color TintaNegra = new(12, 6, 14);
        private static readonly Color MoradoFondo = new(84, 34, 122);
        private static readonly Color MoradoVivo = new(168, 96, 234);
        private static readonly Color MoradoPunta = new(224, 176, 255);

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.hostile = true;       // EL JEFE MANDA: daña al jugador
            Projectile.friendly = false;     // JAMÁS daña a un NPC (jamás al jefe)
            Projectile.tileCollide = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 60 * 60 * 30;   // vive con la pelea (el jefe lo retira)
            Projectile.netImportant = true;
        }

        // ════════════════════════════════════════════════════════════
        //  LA IA — la corona orbital + el latigazo en hélice
        // ════════════════════════════════════════════════════════════
        public override void AI()
        {
            NPC jefe = Main.npc[DueñoJefe];
            // EL JEFE MURIÓ: el tentáculo se disuelve
            if (jefe == null || !jefe.active || jefe.life <= 0)
            {
                Projectile.Kill();
                return;
            }

            // v6.201: sin presa válida no hay a quién morder (guardia de jefe.target)
            if (jefe.target < 0 || jefe.target >= Main.maxPlayers) { Projectile.Kill(); return; }
            Player presa = Main.player[jefe.target];
            if (presa == null || !presa.active || presa.dead) return;

            float tiempo = Main.GlobalTimeWrappedHourly;
            int N = System.Math.Max(1, Total);
            int i = System.Math.Clamp(Indice, 0, N - 1);
            float agresivo = jefe.life * 3 < jefe.lifeMax ? 1.35f : 1f;   // fase 3: errático

            RelojLatigo++;

            if (ModoTentaculo == MODO_ORBITAR)
            {
                // LA CORONA: cada tentáculo en SU ángulo alrededor del jefe,
                // la punta orbita en hélice y RESPIRA hacia la presa
                float ang = i * 6.2831853f / N + tiempo * 0.9f * agresivo;
                float radio = (150f + 55f * System.MathF.Sin(tiempo * 0.7f + i * 1.3f)) * agresivo;
                Vector2 punta = jefe.Center + new Vector2(System.MathF.Cos(ang), System.MathF.Sin(ang)) * radio;
                punta += (presa.Center - punta) * 0.18f;   // la presa ATRAE la punta
                Projectile.Center = Vector2.Lerp(Projectile.Center, punta, 0.14f);
            }
            else
            {
                // EL LATIGAZO: se LANZA sobre la presa en HÉLICE (la carta:
                // «formando espirales para atacarlo, lanzando sus sombras»)
                float duracion = 70;
                float avance = System.Math.Clamp(RelojLatigo / duracion, 0f, 1f);
                float ang = i * 6.2831853f / N + tiempo * 2.2f;
                // la hélice SE CIERRA conforme avanza: arranca ancha y cae sobre la presa
                float radio = (220f + 60f * agresivo) * (1f - avance * 0.92f);
                Vector2 nucleo = Vector2.Lerp(jefe.Center, presa.Center, avance);
                Vector2 punta = nucleo + new Vector2(System.MathF.Cos(ang), System.MathF.Sin(ang)) * radio;
                Projectile.Center = Vector2.Lerp(Projectile.Center, punta, 0.30f);
                // al terminar el látigo: vuelve a la corona
                if (RelojLatigo >= duracion)
                {
                    ModoTentaculo = MODO_ORBITAR;
                    RelojLatigo = 0;
                    Projectile.netUpdate = true;
                }
            }

            // LA ROTACIÓN de la cabeza (hacia la presa siempre)
            Projectile.rotation = (presa.Center - Projectile.Center).ToRotation();
        }

        /// <summary>EL LATIGAZO lo ordena el jefe (el modo 1: lanzarse sobre la presa).</summary>
        public void LanzarLatigazo()
        {
            if (ModoTentaculo == MODO_ORBITAR)
            {
                ModoTentaculo = MODO_LATIGAZO;
                RelojLatigo = 0;
                Projectile.netUpdate = true;
            }
        }

        // ════════════════════════════════════════════════════════════
        //  LA PIEL — la cuerpa de tinta de la casa (la MISMA del arma:
        //  SombrasLib.ColumnaViva — la física verlet del látigo) pero
        //  dibujada por ESTE proyectil (raíz: el jefe · cabeza: él).
        // ════════════════════════════════════════════════════════════
        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;

            if (DueñoJefe < 0 || DueñoJefe >= Main.npc.Length) return false;
            NPC jefe = Main.npc[DueñoJefe];
            if (jefe == null || !jefe.active) return false;

            float tiempo = Main.GlobalTimeWrappedHourly;
            Vector2 raiz = jefe.Center;
            Vector2 cabeza = Projectile.Center;

            // v6.201 — EL CONTRATO DEL LOTE (la cura del cierre del juego): al entrar se
            // cierra el lote de vanilla, TODO se dibuja con los helpers de la
            // casa (cada uno abre y cierra el suyo) y el lote de vanilla se
            // REABRE en el finally. Antes la cabeza eran dos dibujos crudos
            // con el lote cerrado: tML desactivaba el proyectil y el End
            // final de Main.DrawProjectiles tiraba el juego abajo.
            global::AethonMod.Content.VFX.VFXCore.CerrarLoteSiAbierto();
            try
            {
                // LA CUERDA VIVA (verlet): la misma del arma del jugador —
                // nace del jefe, ondea con inercia, la punta persigue.
                // v6.201 — LA HOLGURA: el tentáculo del jefe es la espina más
                // LARGA de la casa y, con la cuerda tensa (holgura 0), en foto
                // fija se leía como varillas rectas: ahora su cuerda ocupa el
                // 75 % de la distancia (el resto es ONDA) y cada tentáculo
                // arrastra un GANCHO fijo hacia su lado — la curva se lee
                // incluso quieto. El resto de llamadas de la librería NO
                // cambian (holgura por defecto 0 = cuerda tensa de siempre).
                float dist = Vector2.Distance(raiz, cabeza);
                int puntos = (int)System.Math.Clamp(dist / 26f, 10, 22);
                float lado = Indice % 2 == 0 ? 1f : -1f;   // ganchos alternos: la corona nunca es un peine
                Vector2[] col = global::AethonMod.Content.VFX.SombrasLib.ColumnaViva(
                    raiz, cabeza, tiempo, Semilla + Indice * 31, puntos,
                    ModoTentaculo == MODO_LATIGAZO ? 0.34f : 0.20f,
                    lado * (0.55f + 0.25f * System.MathF.Sin(tiempo * 1.7f + Indice)),
                    holgura: 0.25f);

                // TRES CAPAS (los colores de la casa: negro y morado)
                global::AethonMod.Content.VFX.SombrasLib.MasaAbismo(col,
                    16f, 3.5f, 0.92f, Semilla + Indice * 17, tiempo, 11f);   // el cuerpo
                global::AethonMod.Content.VFX.SombrasLib.Masa(col,
                    8.5f, 2.0f, 0.85f, Semilla + Indice * 23, tiempo, 5f);   // el núcleo vivo

                // LA CABEZA: lotes propios de la casa (jamás un dibujo crudo)
                Texture2D disco = global::AethonMod.Content.VFX.SombrasLib.OjoAbismo;
                if (disco != null)
                {
                    float pulso = 1f + 0.12f * System.MathF.Sin(tiempo * 3.1f + Indice * 2.1f);
                    global::AethonMod.Content.VFX.VFXCore.Begin();
                    global::AethonMod.Content.VFX.VFXCore.Quad(cabeza, TintaNegra * 0.95f,
                        disco.Size() * (1.15f * pulso), Projectile.rotation, disco);
                    global::AethonMod.Content.VFX.VFXCore.FlushAlpha();
                }
                Texture2D ojo = global::AethonMod.Content.VFX.SombrasLib.ColmilloAbismo;
                if (ojo != null)
                {
                    global::AethonMod.Content.VFX.VFXCore.Begin();
                    global::AethonMod.Content.VFX.VFXCore.Quad(cabeza, MoradoVivo * 0.9f,
                        ojo.Size() * 0.55f, Projectile.rotation, ojo);
                    global::AethonMod.Content.VFX.VFXCore.FlushAdditive();
                }
            }
            catch (System.Exception exRegistro)
            {
                global::AethonMod.Content.Systems.RegistroSistema.Fallo("TentaculoSellado.Dibujo", exRegistro);
            }
            finally
            {
                global::AethonMod.Content.VFX.VFXCore.ReabrirLoteVanilla();
            }

            return false;   // TODO lo dibuja esta rutina
        }

        // ════════════════════════════════════════════════════════════
        //  LA RED — el estado del tentáculo viaja entero
        // ════════════════════════════════════════════════════════════
        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(Indice);
            writer.Write(Total);
            writer.Write(DueñoJefe);
            writer.Write(Semilla);
            writer.Write(ModoTentaculo);
            writer.Write(RelojLatigo);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            Indice = reader.ReadInt32();
            Total = reader.ReadInt32();
            DueñoJefe = reader.ReadInt32();
            Semilla = reader.ReadInt32();
            ModoTentaculo = reader.ReadByte();
            RelojLatigo = reader.ReadInt32();
        }
    }
}
