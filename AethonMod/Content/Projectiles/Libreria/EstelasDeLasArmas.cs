using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Dusts;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// Los proyectiles del SET NUEVO de armas de estela (v6.224).
    ///
    /// LA LETRA: «las nuevas armas se ven horribles borralas todas […] y
    /// crea un nuevo set de armas, asegurate de usar texturas diferentes
    /// siempre usas las mismas y tenemos muchas texturas en el proyecto
    /// para elegir para nuevas armas».
    ///
    /// El set viejo (las veintisiete de la v6.221–v6.223) se retiró entero;
    /// este es EL SET NUEVO: DIEZ proyectiles, cada uno con UNA CONDUCTA
    /// DISTINTA y con UNA TEXTURA DEL PROYECTO QUE NINGUNA CLASE USABA (las
    /// que quedaron guardadas en Projectiles/Libreria y Effects/Procedural
    /// cuando las armas viejas se retiraron, y los dibujos nuevos de esta
    /// carpeta):
    ///
    ///   1. EL VEREDICTO DEL ALBA          — el ANILLO que gira alrededor de
    ///                                        su presa mientras esta vive
    ///   2. EL TRUENO DEL ECO              — el dardo que atraviesa y
    ///                                        vuelve a HERIR doce ticks
    ///                                        después (el eco)
    ///   3. LA COLUMNA DEL CIELO           — el rayo que CAE del cielo y
    ///                                        estalla al tocar el suelo
    ///   4. LOS OJOS DEL ESPEJO            — el ojo que RENACE detrás del
    ///                                        que lo recibió (cuatro veces)
    ///   5. LA VELA DEL ALBA               — la llama que PERSIGUE a su
    ///                                        presa virando poco a poco
    ///   6. EL CUERNO DE LA MAREA          — la onda lenta que EMPUJA a
    ///                                        los enemigos hacia un lado
    ///   7. EL RELOJ DE LAS DOS LUNAS     — la pesa que OSCILA colgada de
    ///                                        un hilo y barre el suelo
    ///   8. EL ABANICO DE PLUMAS           — la pluma que MAREA en S y
    ///                                        atraviesa las filas
    ///   9. EL PRISMA DE LOS SIETE ÁNGULOS — la nube lenta que hiere por
    ///                                        ROCE y va cambiando de color
    ///  10. EL ARPA DE ESTRELLAS           — la nota que REBOTA en los
    ///                                        muros, más agudo cada vez
    ///
    /// La estela de cada uno se registra en SistemaDeEstelas; el núcleo se
    /// dibuja con la base (<see cref="ProyectilDeLaLibreria"/>). El daño
    /// manual pasa por la base (Golpear), que ya aplica el +10 % de Andar
    /// Estelar del dueño.
    /// </summary>

    /// <summary>
    /// El Veredicto del Alba: el ANILLO solar que gira en órbita alrededor de
    /// su presa mientras esta vive, golpeándola cada vuelta; la presa muere y
    /// el anillo busca a la siguiente.
    /// </summary>
    public class VeredictoDelAlbaProyectil : ProyectilDeLaLibreria
    {
        /// <summary>El radio de la órbita (px).</summary>
        public const float Radio = 92f;

        /// <summary>Los radianes por tick de la órbita (una vuelta ~2,6 s).</summary>
        public const float GiroPorTick = 0.04f;

        /// <summary>Hasta dónde busca a su presa (px).</summary>
        public const float Busca = 500f;

        /// <summary>El dibujo del anillo: una de las texturas guardadas del set viejo.</summary>
        public override string Texture => "AethonMod/Content/Projectiles/Libreria/AnillosDelVacioProyectil";

        private int _presa = -1;
        private float _angulo;
        private float _recorrido;

        protected override Color Tinte => new Color(255, 214, 96);

        public override void SetDefaults()
        {
            Projectile.width = 26;
            Projectile.height = 26;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 300;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 16;
        }

        public override void AI()
        {
            NPC presa = _presa >= 0 && _presa < Main.maxNPCs ? Main.npc[_presa] : null;
            if (presa == null || !presa.active || !VFXCore.EsObjetivo(presa))
            {
                presa = PresaMasCercana(Busca);
                _presa = presa?.whoAmI ?? -1;
                _angulo = (Projectile.Center - (presa?.Center ?? Vector2.Zero)).ToRotation();
                _recorrido = 0f;    // la vuelta cuenta desde la presa NUEVA
            }
            if (presa != null)
            {
                _angulo += GiroPorTick;
                _recorrido += GiroPorTick;
                Vector2 punto = presa.Center + _angulo.ToRotationVector2() * Radio;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, punto - Projectile.Center, 0.18f);
                Projectile.rotation += GiroPorTick * 1.6f;
                // v6.224 — EL GOLPE DE CADA VUELTA: la órbita (92 px) nunca
                // cruza la caja del objetivo (26 px de anillo contra 20×44 de
                // presa: el anillo pasa DE LARGO) — así que el golpe de la
                // vuelta lo pone el anillo mismo al COMPLETARLA, con la
                // cadencia de localNPCHitCooldown (16) de por medio.
                if (_recorrido >= MathHelper.TwoPi)
                {
                    _recorrido -= MathHelper.TwoPi;
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        Golpear(presa, Projectile.damage, Projectile.knockBack, Projectile.Center);
                }
            }
            else
            {
                Projectile.velocity *= 0.98f;
                Projectile.rotation += 0.08f;
            }
            Iluminar(0.5f);
            if (!Main.dedServ && Main.rand.NextBool(5))
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(Projectile.Center,
                    -Projectile.velocity * 0.1f, Tinte, 0.6f);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }

    /// <summary>
    /// El Trueno del Eco: el dardo pesado que vuela en línea recta y atraviesa
    /// hasta ocho cuerpos. Cada enemigo golpeado vuelve a oír el trueno doce
    /// ticks después: la mitad del daño, otra vez.
    /// </summary>
    public class TruenoDelEcoProyectil : ProyectilDeLaLibreria
    {
        public const int Vida = 120;

        /// <summary>Los ticks que tarda en llegar el eco a cada enemigo golpeado.</summary>
        public const int RetardoDelEco = 12;

        /// <summary>La parte del daño que lleva el eco (la mitad).</summary>
        public const float DanoDelEco = 0.5f;

        /// <summary>El dibujo del dardo: una de las texturas guardadas del set viejo.</summary>
        public override string Texture => "AethonMod/Content/Projectiles/Libreria/RelampagoEncadenadoProyectil";

        /// <summary>Los ecos pendientes: a quién y cuántos ticks lleva esperando.</summary>
        private readonly List<(int quien, int ticks)> _ecos = new List<(int, int)>();

        protected override Color Tinte => new Color(150, 190, 255);

        public override void SetDefaults()
        {
            Projectile.width = 22;
            Projectile.height = 22;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 8;
            Projectile.timeLeft = Vida;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
        }

        public override void AI()
        {
            if (Projectile.ai[0] < 20f) Projectile.velocity *= 1.02f;     // aún está cogiendo empaque
            Projectile.rotation = Projectile.velocity.ToRotation();
            Iluminar(0.55f);
            if (!Main.dedServ && Main.rand.NextBool(4))
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(Projectile.Center,
                    -Projectile.velocity * 0.06f, Tinte, 0.7f);

            // LOS ECOS: cada uno cuenta sus ticks y, al cumplirse, hiere de nuevo.
            for (int i = _ecos.Count - 1; i >= 0; i--)
            {
                (int quien, int ticks) = _ecos[i];
                if (++ticks < RetardoDelEco)
                {
                    _ecos[i] = (quien, ticks);
                    continue;
                }
                _ecos.RemoveAt(i);
                NPC n = quien >= 0 && quien < Main.maxNPCs ? Main.npc[quien] : null;
                if (n != null && n.active && VFXCore.EsObjetivo(n))
                {
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        Golpear(n, Math.Max(1, (int)(Projectile.damage * DanoDelEco)), 1f, Projectile.Center);
                    if (!Main.dedServ)
                    {
                        PolvoDeLaLibreria.Soltar<PolvoAnilloDeOnda>(n.Center, Vector2.Zero, Tinte, 0.9f);
                        Terraria.Audio.SoundEngine.PlaySound(SoundID.Item93.WithPitchOffset(0.2f), n.Center);
                    }
                }
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            _ecos.Add((target.whoAmI, 0));
        }

        public override void OnKill(int timeLeft)
        {
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.3f, Tinte);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }

    /// <summary>
    /// La Columna del Cielo: el rayo que nace 900 px arriba de donde apuntó el
    /// arma y cae a toda velocidad; al tocar el suelo (o lo que sea) estalla:
    /// la mitad del daño a todo lo que haya en 60 px.
    /// </summary>
    public class ColumnaDelCieloProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Los ticks de separación entre los tres rayos de una columna.</summary>
        public const int EntreRayos = 9;

        /// <summary>Los ticks que dura la caída (los 900 px a 16 px por tick).</summary>
        public const int Cae = 54;

        /// <summary>La parte del daño que lleva el estallido.</summary>
        public const float DanoDelEstallido = 0.5f;

        /// <summary>El dibujo del rayo: una de las texturas guardadas del set viejo.</summary>
        public override string Texture => "AethonMod/Content/Projectiles/Libreria/JabalinaDeEscarchaProyectil";

        protected override Color Tinte => new Color(235, 240, 255);

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 2;
            Projectile.timeLeft = Cae + 30;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;
        }

        public override void AI()
        {
            // EL PRIMER TICK: sube al cielo y empieza a caer. La compuerta es
            // ai[1] (no ai[0]: esa lleva el escalonado i×9 de los tres rayos),
            // así los TRES rayos se alzan — cada uno 16 px más arriba por tick
            // de espera, y llegan al suelo escalonados cada 9 ticks.
            if (Projectile.ai[1] == 0f)
            {
                Projectile.ai[1] = 1f;
                Projectile.position.Y -= 900f + Projectile.ai[0] * 16f;
                Projectile.velocity = new Vector2(0f, 16f);
            }
            Projectile.rotation = Projectile.velocity.ToRotation() + MathF.PI / 2f;
            Iluminar(0.6f);
            if (!Main.dedServ && Main.rand.NextBool(3))
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(Projectile.Center, new Vector2(0f, -1.5f), Tinte, 0.8f);
        }

        public override void OnKill(int timeLeft)
        {
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.45f, Tinte);
            if (Main.netMode == NetmodeID.MultiplayerClient) return;
            int daño = Math.Max(1, (int)(Projectile.damage * DanoDelEstallido));
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && VFXCore.EsObjetivo(n)
                    && !(Vector2.Distance(n.Center, Projectile.Center) > 60f))
                    Golpear(n, daño, 3f, Projectile.Center);
            }
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }

    /// <summary>
    /// Los Ojos del Espejo: el ojo que se apaga al golpear… y renace detrás
    /// de quien lo recibió, disparado en sentido contrario. Cuatro
    /// renacimientos; el quinto es el último.
    /// </summary>
    public class OjosDelEspejoProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Los renacimientos que le quedan a cada ojo.</summary>
        public const int Renacers = 4;

        /// <summary>El dibujo del ojo: el procedente de la librería de efectos.</summary>
        public override string Texture => "AethonMod/Content/Effects/Procedural/OjoDivino";

        private float _ticks;

        protected override Color Tinte => new Color(220, 200, 255);

        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 3;
            Projectile.timeLeft = 190;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 18;
        }

        public override void AI()
        {
            _ticks += 1f;
            Projectile.velocity *= 0.985f;
            Projectile.rotation = MathF.Sin(_ticks * 0.11f) * 0.08f;
            Iluminar(0.45f);
            if (!Main.dedServ && Main.rand.NextBool(6))
                PolvoDeLaLibreria.Soltar<PolvoHumoDeTinta>(Projectile.Center, new Vector2(0f, -0.3f), Tinte, 0.7f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            // ai[1] lleva la cuenta de renacimientos (el renacido hereda la cuenta).
            if (Projectile.ai[1] >= Renacers || Main.netMode == NetmodeID.MultiplayerClient) return;
            Projectile.ai[1] += 1f;
            // v6.224 — RENACE DELANTE de quien lo recibió y SIGUE AVANZANDO (la
            // versión anterior nacía 150 px ATRÁS volando hacia atrás: el reflejo
            // se escapaba del espejo y no tocaba a nadie). El renacido vuela en
            // la MISMA dirección que el original, desde el otro lado de la presa:
            // la cadena recorre la fila. Con penetrate 1 la cadena muere donde
            // debe (cada ojo hiere una vez más, no infinito).
            Vector2 delante = target.Center + Projectile.velocity.SafeNormalize(Vector2.UnitX) * 150f;
            Projectile renacido = Projectile.NewProjectileDirect(Projectile.GetSource_FromThis(), delante,
                Projectile.velocity, Projectile.type, Projectile.damage, Projectile.knockBack, Projectile.owner,
                0f, Projectile.ai[1], 0f);
            if (renacido != null)
            {
                renacido.penetrate = 1;
                renacido.netUpdate = true;
            }
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(0f);
    }

    /// <summary>
    /// La Vela del Alba: la llama que persigue a su presa virando poco a poco
    /// hasta dar con ella.
    /// </summary>
    public class VelaDelAlbaProyectil : ProyectilDeLaLibreria
    {
        /// <summary>La velocidad de crucero (px por tick).</summary>
        public const float Corre = 11f;

        /// <summary>Lo que corrige su rumbo en cada tick (0 a 1).</summary>
        public const float Gana = 0.09f;

        /// <summary>Hasta dónde busca a su presa (px).</summary>
        public const float Busca = 620f;

        public const int Vida = 210;

        private float _ticks;

        protected override Color Tinte => new Color(255, 226, 150);

        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 24;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 2;
            Projectile.timeLeft = Vida;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 14;
        }

        public override void AI()
        {
            _ticks += 1f;
            NPC presa = PresaMasCercana(Busca);
            if (presa != null)
            {
                float rumbo = (presa.Center - Projectile.Center).ToRotation();
                float nuevo = Utils.AngleLerp(Projectile.velocity.ToRotation(), rumbo, Gana);
                Projectile.velocity = nuevo.ToRotationVector2() * Corre;
            }
            Projectile.rotation = MathF.Sin(_ticks * 0.17f) * 0.09f;
            Iluminar(0.6f);
            if (!Main.dedServ && Main.rand.NextBool(3))
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(Projectile.Center + new Vector2(0f, -10f),
                    new Vector2(0f, -0.9f), Tinte, 0.55f);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }

    /// <summary>
    /// El Cuerno de la Marea: la onda lenta que EMPUJA hacia delante a todo
    /// enemigo que esté en su frente; el arma del control.
    /// </summary>
    public class CuernoDeLaMareaProyectil : ProyectilDeLaLibreria
    {
        /// <summary>La velocidad de crucero (px por tick).</summary>
        public const float Corre = 4.5f;

        /// <summary>El empujón que lleva cada golpe.</summary>
        public const float Empuje = 6f;

        /// <summary>El ancho del frente que barre la onda (px a cada lado del eje).</summary>
        public const float AnchoDelFrente = 70f;

        protected override Color Tinte => new Color(96, 200, 255);

        public override void SetDefaults()
        {
            Projectile.width = 28;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 200;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 22;
        }

        public override void AI()
        {
            // v6.224 — EL EMPUJÓN VA HACIA DELANTE (la versión anterior sumaba
            // rumbo a TODO el que caía en la línea del eje — INCLUSO detrás de
            // la onda, y el de atrás salía disparado hacia delante pasando por
            // el frente). Ahora solo empuja a quien está DELANTE de la boca de
            // la onda (proyección al eje entre −24 y 140 px) y a su ancho.
            Projectile.rotation = Projectile.velocity.ToRotation();
            Iluminar(0.4f);
            if (Main.netMode == NetmodeID.MultiplayerClient || !(Projectile.velocity.LengthSquared() > 1f)) return;
            Vector2 rumbo = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n != null && n.active && VFXCore.EsObjetivo(n))
                {
                    Vector2 alNpc = n.Center - Projectile.Center;
                    float alEje = Vector2.Dot(alNpc, rumbo);
                    float alCostado = MathF.Abs(alNpc.X * -rumbo.Y + alNpc.Y * rumbo.X);
                    // La distancia al eje de la onda (el producto cruzado): si no pasa del ancho, empuja.
                    if (alEje >= -24f && alEje <= 140f && !(alCostado > AnchoDelFrente))
                        n.velocity += rumbo * 0.35f;
                }
            }
        }

        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            target.velocity += Projectile.velocity.SafeNormalize(Vector2.UnitX) * 0.6f;
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }

    /// <summary>
    /// El Reloj de las Dos Lunas: la pesa que cuelga de un hilo de 130 px y
    /// oscila en arco amplio, barriendo el suelo de un lado a otro.
    /// </summary>
    public class RelojDeLasDosLunasProyectil : ProyectilDeLaLibreria
    {
        /// <summary>El largo del hilo del que cuelga (px).</summary>
        public const float Hilo = 130f;

        /// <summary>Los ticks de una oscilación completa.</summary>
        public const float Periodo = 64f;

        /// <summary>La amplitud del arco (radianes a cada lado).</summary>
        public const float Amplitud = 1.1f;

        /// <summary>El dibujo de la pesa: una de las texturas guardadas del set viejo.</summary>
        public override string Texture => "AethonMod/Content/Projectiles/Libreria/ChispaRunicaProyectil";

        /// <summary>El punto de donde cuelga el hilo.</summary>
        private Vector2 _ancla;

        protected override Color Tinte => new Color(230, 200, 255);

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 240;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 12;
        }

        public override void AI()
        {
            if (Projectile.ai[0] == 0f)
            {
                Projectile.ai[0] = 1f;
                // v6.224 — LA PESA CUELGA DE VERDAD: el ancla es 130 px ENCIMA
                // del punto donde nace la pesa (la versión anterior la ponía
                // debajo: la pesa «flotaba» sobre el punto de disparo en vez de
                // colgar). La pesa vive SIEMPRE debajo del ancla y oscila alrededor.
                _ancla = Projectile.Center - new Vector2(0f, Hilo);
            }
            float fase = Projectile.timeLeft * (MathF.PI / 32f);
            float angulo = MathHelper.PiOver2 + MathF.Sin(fase) * Amplitud;
            Vector2 punto = _ancla + angulo.ToRotationVector2() * Hilo;
            Projectile.velocity = punto - Projectile.Center;
            Projectile.rotation = angulo - MathHelper.PiOver2;
            Iluminar(0.5f);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }

    /// <summary>
    /// El Abanico de Plumas: la pluma que marea en S mientras avanza y
    /// atraviesa las filas de enemigos de lado a lado.
    /// </summary>
    public class AbanicoDePlumasProyectil : ProyectilDeLaLibreria
    {
        /// <summary>La velocidad de crucero (px por tick), que nunca baja.</summary>
        public const float Corre = 13f;

        /// <summary>Lo que se desvía su rumbo en cada tick.</summary>
        public const float Amplitud = 0.55f;

        /// <summary>Los ticks de una S completa.</summary>
        public const float Periodo = 26f;

        protected override Color Tinte => new Color(210, 170, 255);

        public override void SetDefaults()
        {
            Projectile.width = 22;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 6;
            Projectile.timeLeft = 160;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 12;
        }

        public override void AI()
        {
            // v6.224 — LA S DE VERDAD: el rumbo de la mano se guarda UNA vez en
            // ai[1] al nacer, y la pluma marea alrededor de ÉL con la AMPLITUD
            // COMPLETA (±0,55 rad: el desvío real es ±32 px — la versión
            // anterior multiplicaba la amplitud por 0,09: un micro-temblor de
            // ±3 px que no cruzaba ninguna fila «de lado a lado»).
            if (Projectile.ai[1] == 0f) Projectile.ai[1] = Projectile.velocity.ToRotation() + 0.0001f;
            float fase = Projectile.ai[0]++ * (MathF.PI / 13f);
            float rapidez = MathF.Max(Corre, Projectile.velocity.Length());
            Projectile.velocity = (Projectile.ai[1] + MathF.Cos(fase) * Amplitud).ToRotationVector2() * rapidez;
            Projectile.rotation = Projectile.velocity.ToRotation();
            Iluminar(0.5f);
            if (!Main.dedServ && Main.rand.NextBool(5))
                PolvoDeLaLibreria.Soltar<PolvoHumoDeTinta>(Projectile.Center, -Projectile.velocity * 0.08f, Tinte, 0.55f);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }

    /// <summary>
    /// El Prisma de los Siete Ángulos: la nube lenta que flota donde la
    /// sueltan; todo lo que entra en su luz recibe el ángulo una y otra vez,
    /// y la nube va cambiando de color (los siete ángulos).
    /// </summary>
    public class PrismaDeLosSieteAngulosProyectil : ProyectilDeLaLibreria
    {
        /// <summary>El radio de la luz (px).</summary>
        public const float Radio = 90f;

        /// <summary>Cada cuántos ticks hiere a lo que tiene dentro.</summary>
        public const int CadaCuanto = 20;

        public const int Vida = 300;

        /// <summary>Los siete colores del prisma, por turno.</summary>
        public static readonly Color[] Angulos = new Color[]
        {
            new Color(255, 120, 120), new Color(255, 190, 90), new Color(250, 240, 120),
            new Color(120, 240, 140), new Color(110, 210, 255), new Color(150, 130, 255),
            new Color(230, 130, 255),
        };

        /// <summary>El dibujo de la nube: una de las texturas guardadas del set viejo.</summary>
        public override string Texture => "AethonMod/Content/Projectiles/Libreria/CometaDeTintaProyectil";

        private int _ticks;
        private Color _tinte = Angulos[0];

        protected override Color Tinte => _tinte;

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Vida;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;
            // v6.224 — SOLO EL ÁNGULO: sin inmunidad local y con la caja de
            // colisión APAGADA, la nube hiere solo con su ritmo de 20 ticks
            // (la versión anterior dejaba la caja vanilla 40×40 viva y el
            // muñeco recibía TAMBIÉN el choque de cada 10 ticks del juego).
            Projectile.usesLocalNPCImmunity = false;
            Projectile.localNPCHitCooldown = 0;
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox) => false;

        public override void AI()
        {
            _ticks++;
            Projectile.scale = 1f + 0.15f * MathF.Sin(_ticks * 0.05f);
            Projectile.velocity *= 0.96f;
            Projectile.rotation += 0.01f;
            _tinte = Angulos[_ticks / 34 % Angulos.Length];
            Iluminar(0.35f);
            if (Main.netMode != NetmodeID.MultiplayerClient && _ticks % CadaCuanto == 0)
            {
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n != null && n.active && VFXCore.EsObjetivo(n)
                        && !(Vector2.Distance(n.Center, Projectile.Center) > Radio))
                        Golpear(n, Projectile.damage, 2f, Projectile.Center);
                }
            }
            if (!Main.dedServ && Main.rand.NextBool(6))
                PolvoDeLaLibreria.Soltar<PolvoAnilloDeOnda>(Projectile.Center + Main.rand.NextVector2Circular(63f, 63f),
                    new Vector2(0f, -0.2f), _tinte, 0.5f);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation, 1.4f);
    }

    /// <summary>
    /// El Arpa de Estrellas: la nota que rebota en los muros como una
    /// partitura viva; siete rebotes y cada uno suena más agudo.
    /// </summary>
    public class ArpaDeEstrellasProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Los rebotes que da antes de apagarse contra un muro.</summary>
        public const int Rebotes = 7;

        private int _saltos;

        protected override Color Tinte => new Color(255, 226, 170);

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 4;
            Projectile.timeLeft = 240;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 12;
        }

        public override void AI()
        {
            Projectile.rotation += 0.06f;
            Iluminar(0.45f);
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            if (_saltos < Rebotes)
            {
                _saltos++;
                if (Projectile.velocity.X != oldVelocity.X) Projectile.velocity.X = -oldVelocity.X;
                if (Projectile.velocity.Y != oldVelocity.Y) Projectile.velocity.Y = -oldVelocity.Y;
                if (!Main.dedServ)
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item26.WithPitchOffset(-0.3f + _saltos * 0.09f), Projectile.Center);
                return false;
            }
            return true;
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }
}
