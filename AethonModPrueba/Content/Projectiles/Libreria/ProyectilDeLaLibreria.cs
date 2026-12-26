using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Mounts;
using AethonModPrueba.Content.VFX;

namespace AethonModPrueba.Content.Projectiles.Libreria
{
    /// <summary>
    /// ProyectilDeLaLibreria — v6.221 — LA BASE DE LOS PROYECTILES DE LAS ARMAS
    /// DE LA LIBRERÍA DE EFECTOS.
    ///
    /// LA LETRA: «con lo nuevo crea nuevas armas, luego ponlas en una bolsa y
    /// dasela al jugador». «Lo nuevo» es la librería de estelas de la v6.220:
    /// cada arma de esta familia lleva UNA RECETA de la librería registrada en
    /// SistemaDeEstelas (la estela se pinta sola detrás de los personajes,
    /// en PostDrawTiles), y su núcleo se dibuja aquí con el contrato de lotes
    /// de la casa: TODO PreDraw termina con el lote de vanilla ABIERTO.
    ///
    /// El daño manual usa la firma REAL del motor (la misma de la mascota del
    /// Mini Estallido y de la pareja del Aethon Menor):
    /// npc.StrikeNPC(new NPC.HitInfo { … }, fromNet: false, noPlayerInteraction: true).
    /// v6.224: como ese daño no pasa por el pipeline del jugador, el +10 % de
    /// Andar Estelar se aplica aquí a mano (JugadorAndarEstelar.DañoEstelar).
    /// </summary>
    public abstract class ProyectilDeLaLibreria : ModProjectile
    {
        /// <summary>El color de la luz del proyectil y de su resplandor.</summary>
        protected abstract Color Tinte { get; }

        /// <summary>La luz que deja el proyectil (la llama su IA).</summary>
        protected void Iluminar(float fuerza)
        {
            Lighting.AddLight(Projectile.Center, Tinte.R / 255f * fuerza,
                Tinte.G / 255f * fuerza, Tinte.B / 255f * fuerza);
        }

        /// <summary>
        /// El núcleo dibujado por el mod: el resplandor suave (SoftGlow, de la
        /// librería) en el lote ADITIVO de la casa y el sprite girado sobre el
        /// lote de vanilla. Devuelve false: el dibujo del proyectil es nuestro.
        /// </summary>
        protected bool DibujarNucleo(float rotacion, float escala = 1f)
        {
            if (Main.dedServ) return false;
            Texture2D textura = Terraria.GameContent.TextureAssets.Projectile[Projectile.type].Value;
            Vector2 pantalla = Projectile.Center - Main.screenPosition;
            Vector2 eje = new Vector2(textura.Width, textura.Height) * 0.5f;

            // EL RESPLANDOR: lote aditivo de la casa, y vuelta al de vanilla.
            VFXCore.AbrirAdditive();
            Texture2D brillo = VFXCore.SoftGlow;
            if (brillo != null && !brillo.IsDisposed)
            {
                float lado = System.Math.Max(textura.Width, textura.Height) * 2.4f * escala;
                Main.spriteBatch.Draw(brillo, pantalla, null, VFXCore.TintAlfa(Tinte, 0.5f), 0f,
                    new Vector2(brillo.Width, brillo.Height) * 0.5f, lado / brillo.Width,
                    SpriteEffects.None, 0f);
            }
            VFXCore.RestaurarLoteVanilla();

            // EL CUERPO: sobre el lote de vanilla, como siempre.
            Main.spriteBatch.Draw(textura, pantalla, null, Color.White, rotacion, eje, escala,
                SpriteEffects.None, 0f);
            return false;
        }

        /// <summary>El enemigo vivo más cercano al proyectil dentro de «radio»
        /// px (o null si no hay ninguno).</summary>
        protected NPC PresaMasCercana(float radio)
        {
            NPC mejor = null;
            float mejorDistancia = radio;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !VFXCore.EsObjetivo(n)) continue;
                float distancia = Vector2.Distance(n.Center, Projectile.Center);
                if (distancia < mejorDistancia)
                {
                    mejorDistancia = distancia;
                    mejor = n;
                }
            }
            return mejor;
        }

        /// <summary>
        /// El golpe manual de la casa: daño fijo, sin crítico, sin pasar por el
        /// pipeline del jugador (noPlayerInteraction: true). En un cliente
        /// multijugador no se golpea (el daño lo resuelve el servidor).
        /// «clase» es mágica si no se dice otra cosa (el barrido es melee).
        /// v6.224: es de instancia y multiplica por el factor de Andar Estelar
        /// del dueño (+10 % si anda, está presentado o va montado), así el
        /// bono del grimorio también se ve en los golpes manuales.
        /// </summary>
        protected void Golpear(NPC objetivo, int daño, float retroceso, Vector2 desde,
            DamageClass clase = null)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            int golpe = JugadorAndarEstelar.DañoEstelar(Main.player[Projectile.owner], daño);
            objetivo.StrikeNPC(new NPC.HitInfo
            {
                Damage = golpe,
                SourceDamage = golpe,
                DamageType = clase ?? DamageClass.Magic,
                Knockback = retroceso,
                HitDirection = (objetivo.Center.X < desde.X) ? -1 : 1,
                Crit = false,
            }, fromNet: false, noPlayerInteraction: true);
            objetivo.netUpdate = true;
        }
    }
}
