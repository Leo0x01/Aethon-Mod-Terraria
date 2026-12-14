using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace AethonMod.Content.Dusts
{
    /// <summary>
    /// PolvoDeLaLibreria — v6.222 — LA BASE DE LOS POLVOS DE LA LIBRERÍA ÚNICA.
    ///
    /// LA LETRA: «crea nuevas texturas de polvo o dust para usar como efectos
    /// de polvo, también analiza las texturas para asegurarte de que no tengan
    /// rectángulos planos o estén mal implementadas».
    ///
    /// Los seis polvos de esta familia comparten la tubería de la casa (la de
    /// PolvoEstrellaVacio) y cambian solo lo que los hace distintos: cómo se
    /// MUEVEN. Sus texturas son MÁSCARAS BLANCAS con la forma en el alfa
    /// (gen_texturas_v6222.py): una brasa de cuatro puntas, un glifo rúnico,
    /// una esquirla, una bocanada de tinta, un aro fino y una pluma. Ninguna
    /// es un rectángulo ni un círculo plano, y todas mueren antes del borde
    /// del lienzo (el alfa en los cuatro bordes es cero: nada se ve cortado).
    ///
    /// Tuberías: el Update devuelve FALSE (toda la física es manual) y el
    /// PreDraw devuelve FALSE (el dibujo es manual sobre el lote de polvos de
    /// vanilla, que va en alpha blend: el tinte se PREmultiplica por el fundido
    /// para que no dibuje aditivo).
    /// </summary>
    public abstract class PolvoDeLaLibreria : ModDust
    {
        /// <summary>El marco es la textura entera: las medidas se leen del
        /// archivo, nunca se escriben a mano.</summary>
        public override void OnSpawn(Dust dust)
        {
            dust.frame = ModContent.Request<Texture2D>(Texture).Value.Bounds;
            dust.noGravity = true;
            dust.noLight = true;              // la luz la emite cada Update
            if (dust.alpha < 0) dust.alpha = 0;
        }

        /// <summary>EL FUNDIDO de la casa: devuelve false cuando el polvo ya
        /// murió (se apagó o se encogió del todo).</summary>
        protected static bool Fundir(Dust dust, int alfaPorTick, float encogePorTick)
        {
            dust.alpha += alfaPorTick;
            dust.scale *= encogePorTick;
            if (dust.alpha >= 255 || dust.scale < 0.05f)
            {
                dust.active = false;
                return false;
            }
            return true;
        }

        /// <summary>LA LUZ del polvo, con su color y su fundido.</summary>
        protected static void Luz(Dust dust, float fuerza)
        {
            if (dust.noLightEmittence) return;
            float fundido = MathHelper.Clamp(1f - dust.alpha / 255f, 0f, 1f);
            float k = fuerza * fundido * MathHelper.Clamp(dust.scale, 0.2f, 2f);
            Lighting.AddLight(dust.position, dust.color.R / 255f * k,
                dust.color.G / 255f * k, dust.color.B / 255f * k);
        }

        /// <summary>Suelta un polvo de la familia «T» en «posicion».</summary>
        public static void Soltar<T>(Vector2 posicion, Vector2 velocidad, Color color, float escala) where T : ModDust
        {
            Dust.NewDustPerfect(posicion, ModContent.DustType<T>(), velocidad, 0, color, escala);
        }

        /// <summary>v6.224 — Suelta UNA RUNA DEL HAZ con su lámina (0-11)
        /// elegida: cada polvo del haz de la Ira es un glifo DISTINTO del
        /// abecedario de la casa, del color del tramo del conducto donde
        /// nació. La lámina viaja en el customData DEL POLVO (una instancia
        /// de ModDust por tipo la compartirían todos: el dato es del polvo,
        /// no del tipo).</summary>
        public static void SoltarRuna(Vector2 posicion, Vector2 velocidad, Color color,
            float escala, int lamina)
        {
            Dust d = Dust.NewDustPerfect(posicion, ModContent.DustType<PolvoRunaDelHaz>(),
                velocidad, 0, color, escala);
            if (d != null && d.active)
                d.customData = Math.Clamp(lamina, 0, 11);
        }

        public override bool PreDraw(Dust dust)
        {
            Texture2D tex = ModContent.Request<Texture2D>(Texture).Value;
            if (tex == null || tex.IsDisposed) return false;

            float fundido = MathHelper.Clamp(1f - dust.alpha / 255f, 0f, 1f);
            // El tinte PREmultiplicado por el fundido: en el lote alpha blend de
            // FNA (One, InvSourceAlpha) esto es un fundido de verdad; un color
            // con A=0 dibujaría aditivo.
            Color tinte = new Color(dust.color.R, dust.color.G, dust.color.B, 255) * fundido;
            Main.spriteBatch.Draw(tex, dust.position - Main.screenPosition, dust.frame, tinte, dust.rotation,
                new Vector2(dust.frame.Width, dust.frame.Height) * 0.5f, dust.scale,
                SpriteEffects.None, 0f);
            return false;
        }
    }

    /// <summary>
    /// PolvoBrasaDeHaz — v6.222 — LA BRASA DEL CONDUCTO: una estrella de cuatro
    /// puntas afiladas (sin disco alrededor) que suelta el plasma de los haces
    /// mientras disparan. Sube como una brasa, frena, gira despacio y se
    /// apaga en menos de un segundo.
    /// </summary>
    public class PolvoBrasaDeHaz : PolvoDeLaLibreria
    {
        public override string Texture => "AethonMod/Content/Dusts/PolvoBrasaDeHaz";

        public override bool Update(Dust dust)
        {
            dust.position += dust.velocity;
            dust.velocity *= 0.95f;
            dust.velocity.Y -= 0.03f;                       // el fuego sube
            dust.rotation += 0.06f * (dust.velocity.X >= 0f ? 1f : -1f);
            // EL PARPADEO: la brasa late mientras se apaga.
            dust.scale *= 1f + 0.05f * MathF.Sin(Main.GameUpdateCount * 1.7f + dust.position.X * 0.1f);
            if (!Fundir(dust, 5, 0.985f)) return false;
            Luz(dust, 0.22f);
            return false;
        }
    }

    /// <summary>
    /// PolvoChispaRunica — v6.222 — LA CHISPA RÚNICA: un glifo de tres trazos
    /// (una letra que arde). Vuela recto y rápido, gira sobre sí mismo
    /// frenando y se consume en media segunda.
    /// </summary>
    public class PolvoChispaRunica : PolvoDeLaLibreria
    {
        public override string Texture => "AethonMod/Content/Dusts/PolvoChispaRunica";

        public override bool Update(Dust dust)
        {
            dust.position += dust.velocity;
            dust.velocity *= 0.93f;
            dust.rotation += 0.28f * dust.velocity.Length() * 0.08f;
            if (!Fundir(dust, 6, 0.985f)) return false;
            Luz(dust, 0.3f);
            return false;
        }
    }

    /// <summary>
    /// PolvoChispaTardia — v6.223 — LA CHISPA TARDÍA: el reloj invertido del
    /// Metrónomo Tardío (el arma única de la v6.223, basada en el Delayed
    /// Tardus Metron de Asuka R♯ de Guilty Gear). Soltarla cerca del núcleo
    /// mientras el cubo vuela; cuando las caras se cierran, la esfera la
    /// escupe en abanico con las esquirlas del estallido.
    /// </summary>
    public class PolvoChispaTardia : PolvoDeLaLibreria
    {
        public override string Texture => "AethonMod/Content/Dusts/PolvoChispaTardia";

        public override bool Update(Dust dust)
        {
            dust.position += dust.velocity;
            dust.velocity *= 0.95f;
            // el péndulo del reloj invertido: va y viene mientras se apaga
            dust.rotation += MathF.Sin(dust.alpha * 0.25f) * 0.18f;
            if (!Fundir(dust, 5, 0.982f)) return false;
            Luz(dust, 0.3f);
            return false;
        }
    }

    /// <summary>
    /// PolvoFragmentoDeEstela — v6.222 — LA ESQUIRLA DE ESTELA: una astilla
    /// larga y puntiaguda que se desprende de las estelas de luz. Siempre
    /// mira hacia donde vuela (se lee como un trazo en movimiento).
    /// </summary>
    public class PolvoFragmentoDeEstela : PolvoDeLaLibreria
    {
        public override string Texture => "AethonMod/Content/Dusts/PolvoFragmentoDeEstela";

        public override bool Update(Dust dust)
        {
            dust.position += dust.velocity;
            dust.velocity *= 0.90f;
            if (dust.velocity.LengthSquared() > 0.01f) dust.rotation = dust.velocity.ToRotation();
            if (!Fundir(dust, 9, 0.97f)) return false;
            return false;
        }
    }

    /// <summary>
    /// PolvoHumoDeTinta — v6.222 — LA BOCANADA DE TINTA: un copo irregular de
    /// siete lóbulos con grano (nunca un cuadrado). Sale empujado, frena en
    /// seco, se hace grande flotando y tarda dos segundos en disolverse. Con
    /// un color oscuro viste de humo la tinta y el eclipse.
    /// </summary>
    public class PolvoHumoDeTinta : PolvoDeLaLibreria
    {
        public override string Texture => "AethonMod/Content/Dusts/PolvoHumoDeTinta";

        public override bool Update(Dust dust)
        {
            dust.position += dust.velocity;
            dust.velocity *= 0.90f;
            dust.velocity.Y -= 0.008f;                     // el humo flota
            dust.scale *= 1.014f;                          // y se abre
            dust.rotation += 0.004f * (dust.scale > 1f ? 1f : -1f);
            if (!Fundir(dust, 2, 1f)) return false;
            return false;
        }
    }

    /// <summary>
    /// PolvoAnilloDeOnda — v6.222 — EL ANILLO DE ONDA: un aro fino con el
    /// aliento por fuera. Nace pequeño, se abre rápido y se apaga: es la onda
    /// que deja un golpe o el latido de la Ira de la Marea.
    /// </summary>
    public class PolvoAnilloDeOnda : PolvoDeLaLibreria
    {
        public override string Texture => "AethonMod/Content/Dusts/PolvoAnilloDeOnda";

        public override bool Update(Dust dust)
        {
            dust.position += dust.velocity;
            dust.velocity *= 0.80f;
            dust.scale += 0.07f;
            if (!Fundir(dust, 8, 1f)) return false;
            Luz(dust, 0.12f);
            return false;
        }
    }

    /// <summary>
    /// PolvoPlumaDeLuz — v6.222 — LA PLUMA DE LUZ: un eje con nueve pares de
    /// barbas. Cae despacio meciéndose de lado a lado (como una pluma de
    /// verdad) y dura segundo y medio.
    /// </summary>
    public class PolvoPlumaDeLuz : PolvoDeLaLibreria
    {
        public override string Texture => "AethonMod/Content/Dusts/PolvoPlumaDeLuz";

        public override bool Update(Dust dust)
        {
            dust.position += dust.velocity;
            // EL MECEO: la pluma se desliza a un lado y al otro mientras cae.
            float edad = dust.alpha;                       // el alfa es su reloj
            dust.velocity.X = MathF.Sin(edad * 0.16f) * 0.7f;
            if (dust.velocity.Y < 0.45f) dust.velocity.Y += 0.012f;
            dust.rotation = dust.velocity.ToRotation();
            if (!Fundir(dust, 3, 1f)) return false;
            Luz(dust, 0.18f);
            return false;
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  v6.222 — LAS RUNAS PEQUEÑAS DEL RECUERDO (la carta: polvos con
    //  texturas de runas pequeñas DISTINTAS). Tres glifos nuevos, cada uno
    //  con SU movimiento: la ChispaRúnica de arriba ya existía (un glifo de
    //  tres trazos que gira); estas son OTRAS runas, con otros gestos.
    // ══════════════════════════════════════════════════════════════════

    /// <summary>
    /// PolvoRunaMenor — v6.222 — LA RUNA MENOR: un glifo angular de cuatro
    /// trazos (la letra que arde). Deriva en espiral lenta — como si la
    /// palabra cayera girando por la página del aire — y se apaga en un
    /// segundo.
    /// </summary>
    public class PolvoRunaMenor : PolvoDeLaLibreria
    {
        public override string Texture => "AethonMod/Content/Dusts/PolvoRunaMenor";

        public override bool Update(Dust dust)
        {
            dust.position += dust.velocity;
            // LA ESPIRAL: la runa frena y su deriva se curva sola (la
            // velocidad entera gira un poquito cada tick).
            dust.velocity = dust.velocity.RotatedBy(0.06f) * 0.96f;
            dust.rotation += 0.045f;
            if (!Fundir(dust, 4, 0.988f)) return false;
            Luz(dust, 0.24f);
            return false;
        }
    }

    /// <summary>
    /// PolvoRunaCirculo — v6.222 — LA RUNA DEL CÍRCULO: un glifo encerrado en
    /// un aro abierto (la runa que LATE). Flota casi quieta, latiendo en
    /// talla y en luz, y tarda más que sus hermanas en disolverse: es la runa
    /// que el Recuerdo deja ESCRITA en el aire.
    /// </summary>
    public class PolvoRunaCirculo : PolvoDeLaLibreria
    {
        public override string Texture => "AethonMod/Content/Dusts/PolvoRunaCirculo";

        public override bool Update(Dust dust)
        {
            dust.position += dust.velocity;
            dust.velocity *= 0.92f;
            // EL LATIDO: la talla y la luz respiran al mismo compás.
            float late = 1f + 0.10f * MathF.Sin(Main.GameUpdateCount * 0.22f + dust.position.X * 0.05f);
            dust.scale *= late;
            dust.rotation += 0.012f;
            if (!Fundir(dust, 3, 0.994f)) return false;
            Luz(dust, 0.26f);
            return false;
        }
    }

    /// <summary>
    /// PolvoRunaDoble — v6.222 — LA RUNA DOBLE: dos glifos gemelos enlazados
    /// por un travesaño (la runa que CAE). Cae lento con vaivén de lado a
    /// lado, como una hoja escrita por las dos caras, y se apaga al llegar
    /// abajo.
    /// </summary>
    public class PolvoRunaDoble : PolvoDeLaLibreria
    {
        public override string Texture => "AethonMod/Content/Dusts/PolvoRunaDoble";

        public override bool Update(Dust dust)
        {
            dust.position += dust.velocity;
            // EL VAIVÉN: la runa cae meciéndose (de pie, sin tumbarse: se LEE).
            float edad = dust.alpha;
            dust.velocity.X = MathF.Sin(edad * 0.11f) * 0.5f;
            if (dust.velocity.Y < 0.55f) dust.velocity.Y += 0.010f;
            dust.rotation = MathF.Sin(edad * 0.11f) * 0.25f;   // el mece, sin girar del todo
            if (!Fundir(dust, 3, 0.992f)) return false;
            Luz(dust, 0.20f);
            return false;
        }
    }

    // ══════════════════════════════════════════════════════════════════
    //  v6.224 — LAS RUNAS DIMINUTAS DEL HAZ DE LA IRA (la carta: «me
    //  parece buena idea que el ataque ira de un ser exterior del
    //  grimorio tenga pequeñas partículas de polvo en su haz, pero que
    //  este polvo sean diferentes runas muy pequeñas, al menos 10 tipos
    //  diferentes con el color correspondiente del ataque ira de un
    //  ser exterior»). DOCE glifos del abecedario horneado de la casa
    //  (AbecedarioRunas.png — los círculos del dios), recortados por
    //  scripts/gen_runas_del_haz_v6224.py a láminas de 22×26. El color
    //  lo pone quien las suelta: el motor del haz las tiñe con la
    //  PALETA DE LA IRA a lo largo del conducto (PerfilDeHaz.ColorEn),
    //  así el polvo es «del color correspondiente» en cada tramo.
    // ══════════════════════════════════════════════════════════════════

    /// <summary>
    /// PolvoRunaDelHaz — v6.224 — LA RUNA DEL HAZ: un glifo diminuto del
    /// abecedario que viaja por el conducto de la Ira. Nace dentro del
    /// plasma, deriva LENTA por el haz (casi sin fuerzas: la runa flota en
    /// la luz) y se lee un instante antes de apagarse. La LÁMINA de cada
    /// polvo viaja en su customData (doce texturas:
    /// PolvoRunaDelHaz0Lamina…11Lamina), así cada polvo es una runa
    /// DISTINTA.
    /// </summary>
    public class PolvoRunaDelHaz : PolvoDeLaLibreria
    {
        /// <summary>La lámina de la runa «cual» (0-11): una textura por
        /// glifo del abecedario (la carta: «al menos 10 tipos
        /// diferentes»).</summary>
        public static string LaminaDe(int cual)
            => "AethonMod/Content/Dusts/PolvoRunaDelHaz" + Math.Clamp(cual, 0, 11) + "Lamina";

        /// <summary>La lámina de ESTE polvo: el entero que dejó el
        /// lanzador en customData (−1: la primera lámina).</summary>
        private static int LaminaDe(Dust dust)
            => dust.customData is int n ? n : 0;

        public override string Texture => LaminaDe(0);

        public override bool Update(Dust dust)
        {
            dust.position += dust.velocity;
            // LA DERIVA LENTA: la runa casi no se mueve — flota en el plasma,
            // frena suave y mece su rotación como una página suelta.
            dust.velocity *= 0.94f;
            dust.rotation += 0.03f * MathF.Sin(dust.alpha * 0.09f);
            if (!Fundir(dust, 4, 0.986f)) return false;
            Luz(dust, 0.30f);      // la runa brilla más que el polvo común
            return false;
        }

        /// <summary>El dibujo propio de la LÁMINA de esta runa (el Texture
        /// estático solo nombra la primera para el autoload de tML).</summary>
        public override bool PreDraw(Dust dust)
        {
            Texture2D tex = ModContent.Request<Texture2D>(LaminaDe(LaminaDe(dust))).Value;
            if (tex == null || tex.IsDisposed) return false;
            float fundido = MathHelper.Clamp(1f - dust.alpha / 255f, 0f, 1f);
            Color tinte = new Color(dust.color.R, dust.color.G, dust.color.B, 255) * fundido;
            Main.spriteBatch.Draw(tex, dust.position - Main.screenPosition, null, tinte, dust.rotation,
                new Vector2(tex.Width, tex.Height) * 0.5f, dust.scale,
                SpriteEffects.None, 0f);
            return false;
        }
    }
}
