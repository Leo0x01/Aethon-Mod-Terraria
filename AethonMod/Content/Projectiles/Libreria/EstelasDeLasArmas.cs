using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonMod.Content.Buffs;
using AethonMod.Content.Dusts;
using AethonMod.Content.VFX;

namespace AethonMod.Content.Projectiles.Libreria
{
    /// <summary>
    /// Las armas de ESTELA de la librería combinada de la v6.222 (primera
    /// mitad: de la Chispa Rúnica al Relámpago Encadenado).
    ///
    /// LA LETRA: «crea nuevas armas al menos 20 con esta nueva librería
    /// combinada y asegúrate de que cada arma se comporte diferente e incluye
    /// la mayor cantidad de efectos posibles». Cada una de estas estelas usa
    /// la librería de una forma distinta a las siete armas de la v6.221:
    ///
    ///   1. LA CHISPA RÚNICA       — vuela, entra en órbita alrededor de su
    ///                               presa girando y golpeando, y sale
    ///   2. EL FUEGO FATUO         — meandro lento que quema con la única
    ///                               quemadura del mod (vacío exterior)
    ///   3. EL ABANICO DE PLUMAS   — tres plumas que frenan, esperan y se
    ///                               lanzan sobre el enemigo
    ///   4. LA JABALINA DE ESCARCHA — dardo rapidísimo que hiela y congela
    ///                               el instante del golpe
    ///   5. EL RELÁMPAGO ENCADENADO — el rayo viaja de cuerpo en cuerpo
    ///                               (se teletransporta al siguiente)
    ///
    /// La estela de cada una se registra en SistemaDeEstelas; el dibujo y la
    /// luz son los de la base (<see cref="ProyectilDeLaLibreria"/>).
    /// </summary>

    /// <summary>
    /// La Chispa Rúnica: un glifo dorado que vuela en línea recta con un
    /// vaivén corto, busca al enemigo más cercano, ENTRA EN ÓRBITA alrededor
    /// de él (un círculo completo y medio, golpeando cada vez que lo roza) y
    /// sale disparada en la tangente para volver a empezar.
    /// </summary>
    public class ChispaRunicaProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Los ticks de vuelo recto antes de buscar una presa.</summary>
        public const int Vuelo = 34;

        /// <summary>Los ticks que dura cada órbita.</summary>
        public const int Gira = 46;

        /// <summary>El radio de la órbita (px).</summary>
        public const float Radio = 64f;

        /// <summary>Los radianes que recorre la chispa por tick de órbita.</summary>
        public const float VueltasPorTick = 0.3f;

        /// <summary>La velocidad de crucero (px por tick).</summary>
        public const float Corre = 15f;

        /// <summary>Hasta dónde busca a su presa (px).</summary>
        public const float Busca = 460f;

        /// <summary>Cada cuántos ticks puede golpear al mismo enemigo.</summary>
        public const int CadaCuantoGolpea = 14;

        private int _presa = -1;
        private int _sentido = 1;

        protected override Color Tinte => new Color(255, 208, 96);

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 4;
            Projectile.timeLeft = 200;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;      // la chispa cruza los muros para llegar a su órbita
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = CadaCuantoGolpea;
        }

        public override void AI()
        {
            float reloj = ++Projectile.ai[1];

            // LA ÓRBITA: la chispa recorre el círculo alrededor de su presa.
            if (Projectile.ai[0] == 2f)
            {
                NPC presa = Presa();
                if (presa == null || reloj >= Gira)
                {
                    Salir(presa);
                    return;
                }
                Projectile.ai[2] += VueltasPorTick * _sentido;
                Vector2 punto = presa.Center + new Vector2(
                    MathF.Cos(Projectile.ai[2]), MathF.Sin(Projectile.ai[2])) * Radio;
                Projectile.velocity = punto - Projectile.Center;
                Projectile.rotation = Projectile.ai[2] + MathHelper.PiOver2;
                Chispas(1);
                Iluminar(0.5f);
                return;
            }

            // LA BUSCA: vuela hacia la presa hasta estar a distancia de órbita.
            if (Projectile.ai[0] == 1f)
            {
                NPC presa = Presa();
                if (presa == null)
                {
                    Salir(null);
                    return;
                }
                float deseado = (presa.Center - Projectile.Center).ToRotation();
                float rumbo = Utils.AngleLerp(Projectile.velocity.ToRotation(), deseado, 0.25f);
                Projectile.velocity = rumbo.ToRotationVector2() * (Corre * 1.25f);
                Projectile.rotation = rumbo + MathHelper.PiOver2;
                if (Vector2.Distance(presa.Center, Projectile.Center) <= Radio + 24f)
                {
                    Projectile.ai[0] = 2f;
                    Projectile.ai[1] = 0f;
                    Projectile.ai[2] = (Projectile.Center - presa.Center).ToRotation();
                    Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122.WithPitchOffset(0.55f), Projectile.Center);
                }
                Iluminar(0.4f);
                return;
            }

            // EL VUELO: recto con un vaivén corto, como una chispa que salta.
            Projectile.velocity = Projectile.velocity.RotatedBy(MathF.Sin(reloj * 0.5f) * 0.02f);
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
            if (reloj % 5f == 0f) Chispas(1);
            if (reloj >= Vuelo && PresaMasCercana(Busca) != null)
            {
                Projectile.ai[0] = 1f;
                Projectile.ai[1] = 0f;
                // El sentido de la vuelta sale de la identidad del proyectil:
                // todas las máquinas calculan el mismo.
                _sentido = (Projectile.identity & 1) == 0 ? 1 : -1;
            }
            Iluminar(0.4f);
        }

        /// <summary>La presa de la órbita: la que tenía si sigue viva, o la más cercana.</summary>
        private NPC Presa()
        {
            NPC propia = _presa >= 0 ? Main.npc[_presa] : null;
            if (propia != null && propia.active && VFXCore.EsObjetivo(propia)) return propia;
            NPC otra = PresaMasCercana(Busca);
            if (otra != null) _presa = otra.whoAmI;
            return otra;
        }

        /// <summary>El fin de una órbita: la chispa sale por la tangente.</summary>
        private void Salir(NPC presa)
        {
            Projectile.ai[0] = 0f;
            Projectile.ai[1] = 0f;
            float tangente = Projectile.ai[2] + MathHelper.PiOver2 * _sentido;
            Projectile.velocity = tangente.ToRotationVector2() * Corre;
            if (presa != null) Chispas(4);
        }

        /// <summary>Las chispas rúnicas de la librería (solo en cliente).</summary>
        private void Chispas(int cantidad)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < cantidad; i++)
            {
                PolvoDeLaLibreria.Soltar<PolvoChispaRunica>(
                    Projectile.Center + Main.rand.NextVector2Circular(6f, 6f),
                    Main.rand.NextVector2Circular(1.4f, 1.4f), Tinte, Main.rand.NextFloat(0.5f, 0.9f));
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Chispas(7);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.35f, Tinte);
        }

        public override void OnKill(int timeLeft)
        {
            Chispas(14);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.4f, Tinte);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }

    /// <summary>
    /// El Fuego Fatuo: una llama verde-agua que camina despacio dibujando
    /// meandros, atraviesa los bloques y quema a todo el que se le acerca con
    /// la ÚNICA quemadura del mod (QuemaduraVacioExterior). No estalla ni
    /// persigue: invita al enemigo a acercarse.
    /// </summary>
    public class FuegoFatuoProyectil : ProyectilDeLaLibreria
    {
        /// <summary>La velocidad del meandro (px por tick).</summary>
        public const float Corre = 5.5f;

        /// <summary>El radio del aura que quema (px).</summary>
        public const float RadioDelAura = 78f;

        /// <summary>Cada cuántos ticks cobra el aura.</summary>
        public const int CadaCuanto = 16;

        /// <summary>Los ticks de quemadura del vacío que deja.</summary>
        public const int TicksDeQuemadura = 180;

        /// <summary>La parte del daño que cobra el aura (el roce cobra entero).</summary>
        public const float DanoDelAura = 0.4f;

        /// <summary>La amplitud del meandro (radianes): la llama se aparta
        /// hasta unos 35 px a uno y otro lado de su rumbo de salida.</summary>
        public const float Meandro = 0.45f;

        /// <summary>La velocidad del vaivén del meandro (radianes por tick).</summary>
        public const float Vaiven = 0.07f;

        private float _rumbo;
        private bool _rumboFijado;

        protected override Color Tinte => new Color(120, 230, 200);

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = -1;        // el daño es por roce y por aura: no muere al herir
            Projectile.timeLeft = 300;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;   // el fuego fatuo atraviesa los muros
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = CadaCuanto;
        }

        public override void AI()
        {
            float reloj = ++Projectile.ai[0];

            // EL RUMBO DE SALIDA: se lee una sola vez, de la velocidad con la
            // que nació la llama (en todas las máquinas es la misma).
            if (!_rumboFijado)
            {
                _rumbo = Projectile.velocity.ToRotation();
                _rumboFijado = true;
            }

            // EL MEANDRO: la llama ondula alrededor de SU rumbo de salida, sin
            // sorteo alguno (todas las máquinas dibujan el mismo paseo). El
            // rumbo de salida es el eje: si la curva se sumara tick a tick
            // sobre la dirección ya curvada, la llama no avanzaría hacia donde
            // se apuntó: daría vueltas alrededor del jugador.
            float rumbo = _rumbo + MathF.Cos(reloj * Vaiven) * Meandro;
            Projectile.velocity = new Vector2(MathF.Cos(rumbo), MathF.Sin(rumbo)) * Corre;
            Projectile.rotation = rumbo + MathHelper.PiOver2;

            if (!Main.dedServ && reloj % 7f == 0f)
            {
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(
                    Projectile.Center + Main.rand.NextVector2Circular(5f, 5f),
                    new Vector2(Main.rand.NextFloat(-0.5f, 0.5f), Main.rand.NextFloat(-1.2f, -0.4f)),
                    Tinte, 0.6f);
            }
            Iluminar(0.6f);

            // EL AURA: cada dieciséis ticks quema a todo el que está cerca.
            if (reloj % CadaCuanto != 0f) return;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || !VFXCore.EsObjetivo(n)) continue;
                float distancia = Vector2.Distance(n.Center, Projectile.Center);
                if (distancia > RadioDelAura + Math.Max(n.width, n.height) * 0.5f) continue;
                Golpear(n, (int)(Projectile.damage * DanoDelAura), 1f, Projectile.Center);
                n.AddBuff(ModContent.BuffType<QuemaduraVacioExterior>(), TicksDeQuemadura);
                LibreriaDeImpactos.Golpe(n.Center, 0.2f, Tinte, suave: true, destello: false);
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(ModContent.BuffType<QuemaduraVacioExterior>(), TicksDeQuemadura);
        }

        public override void OnKill(int timeLeft)
        {
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.5f, Tinte);
            if (Main.dedServ) return;
            for (int i = 0; i < 16; i++)
            {
                PolvoDeLaLibreria.Soltar<PolvoBrasaDeHaz>(Projectile.Center,
                    Main.rand.NextVector2Circular(3f, 3f), Tinte, Main.rand.NextFloat(0.5f, 1f));
            }
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }

    /// <summary>
    /// La pluma del Abanico: sale disparada, FRENA hasta quedarse quieta en
    /// el aire, espera latiendo mientras elige a su presa, y se lanza sobre
    /// ella como una flecha. Tres plumas por uso.
    /// </summary>
    public class AbanicoDePlumasProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Los ticks que tarda en frenarse.</summary>
        public const int Frena = 14;

        /// <summary>Los ticks que pasa quieta, esperando.</summary>
        public const int Espera = 34;

        /// <summary>La velocidad del embiste (px por tick).</summary>
        public const float CorreDelEmbiste = 26f;

        /// <summary>La velocidad máxima del embiste.</summary>
        public const float TopeDelEmbiste = 34f;

        /// <summary>Hasta dónde elige a su presa (px).</summary>
        public const float Busca = 540f;

        protected override Color Tinte => new Color(255, 246, 214);

        /// <summary>Verdadero cuando la pluma ya se lanzó.</summary>
        public bool Embistio => Projectile.ai[1] != 0f;

        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 150;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;
        }

        public override void AI()
        {
            float reloj = ++Projectile.ai[0];

            // EL EMBISTE: ya eligió; corre derecha y cada vez más rápido.
            if (Projectile.ai[1] != 0f)
            {
                Projectile.velocity *= 1.01f;
                if (Projectile.velocity.Length() > TopeDelEmbiste)
                    Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * TopeDelEmbiste;
                Projectile.rotation = Projectile.velocity.ToRotation();
                Iluminar(0.4f);
                return;
            }

            // LA SALIDA: frena hasta quedarse quieta.
            if (reloj <= Frena)
            {
                Projectile.velocity *= 0.84f;
                Projectile.rotation = Projectile.velocity.ToRotation();
                Iluminar(0.35f);
                return;
            }

            // LA ESPERA: quieta en el aire, latiendo, apuntando a su presa.
            Projectile.velocity *= 0.86f;
            NPC presa = PresaMasCercana(Busca);
            float deseado = presa != null ? (presa.Center - Projectile.Center).ToRotation() : Projectile.rotation;
            Projectile.rotation = Utils.AngleLerp(Projectile.rotation, deseado, 0.18f);
            Projectile.Center += new Vector2(0f, MathF.Sin(reloj * 0.45f) * 0.5f);
            if (!Main.dedServ && reloj % 6f == 0f)
            {
                PolvoDeLaLibreria.Soltar<PolvoPlumaDeLuz>(Projectile.Center,
                    Main.rand.NextVector2Circular(0.6f, 0.6f), Tinte, Main.rand.NextFloat(0.4f, 0.7f));
            }
            if (reloj >= Frena + Espera)
            {
                Projectile.ai[1] = 1f;
                Projectile.velocity = Projectile.rotation.ToRotationVector2() * CorreDelEmbiste;
                Terraria.Audio.SoundEngine.PlaySound(SoundID.Item1.WithPitchOffset(0.45f), Projectile.Center);
            }
            Iluminar(0.35f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            Plumas(8);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.3f, Tinte);
        }

        public override void OnKill(int timeLeft)
        {
            Plumas(5);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.25f, Tinte);
        }

        private void Plumas(int cantidad)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < cantidad; i++)
            {
                PolvoDeLaLibreria.Soltar<PolvoPlumaDeLuz>(Projectile.Center,
                    Main.rand.NextVector2Circular(2.2f, 2.2f), Tinte, Main.rand.NextFloat(0.5f, 1.1f));
            }
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }

    /// <summary>
    /// La Jabalina de Escarcha: el proyectil más rápido de la librería. Cada
    /// tres ticks deja un fragmento de hielo, hiela a quien atraviesa
    /// (Escarcha de vanilla) y congela el instante del golpe dos ticks.
    /// </summary>
    public class JabalinaDeEscarchaProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Los ticks de Escarcha que deja en el enemigo.</summary>
        public const int TicksDeEscarcha = 180;

        /// <summary>El hit-stop del golpe (solo un jugador).</summary>
        public const int CongelaElGolpe = 2;

        protected override Color Tinte => new Color(150, 215, 255);

        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 45;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation();
            if (!Main.dedServ && ++Projectile.ai[0] % 3f == 0f)
            {
                PolvoDeLaLibreria.Soltar<PolvoFragmentoDeEstela>(
                    Projectile.Center + Main.rand.NextVector2Circular(4f, 4f),
                    -Projectile.velocity * 0.04f + Main.rand.NextVector2Circular(0.8f, 0.8f),
                    Tinte, 0.7f);
            }
            Iluminar(0.55f);
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            target.AddBuff(BuffID.Frostburn, TicksDeEscarcha);
            LibreriaDeTiempos.Congelar(CongelaElGolpe);
            Esquirlas(8);
        }

        public override void OnKill(int timeLeft)
        {
            Esquirlas(14);
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.45f, Tinte);
            Terraria.Audio.SoundEngine.PlaySound(SoundID.Shatter, Projectile.Center);
        }

        private void Esquirlas(int cantidad)
        {
            if (Main.dedServ) return;
            for (int i = 0; i < cantidad; i++)
            {
                PolvoDeLaLibreria.Soltar<PolvoFragmentoDeEstela>(Projectile.Center,
                    Main.rand.NextVector2Circular(3f, 3f), Tinte, Main.rand.NextFloat(0.5f, 1.1f));
            }
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }

    /// <summary>
    /// El Relámpago Encadenado: un rayo dorado que corre en zigzag y, cada
    /// vez que atraviesa un cuerpo, SE TELETRANSPORTA al siguiente cuerpo que
    /// no ha visitado (hasta cinco cuerpos), dejando el arco de la librería
    /// dibujado entre los dos.
    /// </summary>
    public class RelampagoEncadenadoProyectil : ProyectilDeLaLibreria
    {
        /// <summary>Hasta qué cuerpo salta (px).</summary>
        public const float Salto = 360f;

        /// <summary>Los cuerpos que recorre antes de morir.</summary>
        public const int Cuerpos = 5;

        /// <summary>La velocidad del zigzag (px por tick).</summary>
        public const float Corre = 20f;

        /// <summary>La amplitud del zigzag (radianes).</summary>
        public const float Zigzag = 0.85f;

        /// <summary>El avance de la fase del zigzag (radianes por tick).</summary>
        public const float Fase = 0.5f;

        /// <summary>
        /// El semiancho de la banda que barre la chispa (px): la amplitud de
        /// su zigzag (20 px por tick, 0,85 rad, una fase de 0,5 por tick).
        /// </summary>
        public const float Banda = 36f;

        private readonly bool[] _vistos = new bool[Main.maxNPCs];
        private int _saltos;
        private Vector2 _origen;
        private bool _origenFijado;

        /// <summary>Los saltos que ya dio.</summary>
        public int SaltosDados => _saltos;

        protected override Color Tinte => new Color(255, 236, 170);

        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = Cuerpos;
            Projectile.timeLeft = 110;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = false;   // el rayo cruza los muros
        }

        public override void AI()
        {
            // EL ZIGZAG: el rumbo general vive en ai[2] y la chispa oscila
            // alrededor de él sin sorteo (todas las máquinas, el mismo rayo).
            if (!_origenFijado)
            {
                _origen = Projectile.Center;
                _origenFijado = true;
            }
            float fase = Projectile.ai[1] + Fase;
            Projectile.ai[1] = fase;
            float rumbo = Projectile.ai[2] + MathF.Sin(fase) * Zigzag;
            Projectile.velocity = new Vector2(MathF.Cos(rumbo), MathF.Sin(rumbo)) * Corre;
            Projectile.rotation = Projectile.velocity.ToRotation();
            Iluminar(0.6f);
        }

        /// <summary>
        /// LA BANDA DEL RAYO: la chispa teje a uno y otro lado de su rumbo
        /// general (hasta unos 34 px) y su casilla mide 12 px. Mirando solo la
        /// casilla, el cuerpo puesto justo delante del jugador se quedaba sin
        /// golpe las más de las veces (la chispa pasaba de largo en el extremo
        /// de su vaivén). Hiere a todo cuerpo que toque la banda que el rayo
        /// ya recorrió: lo que el rayo barre, el rayo hiere.
        /// </summary>
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 eje = new Vector2(MathF.Cos(Projectile.ai[2]), MathF.Sin(Projectile.ai[2]));
            Vector2 alBlanco = targetHitbox.Center() - (_origenFijado ? _origen : Projectile.Center);
            float radio = MathF.Max(targetHitbox.Width, targetHitbox.Height) * 0.5f;
            float recorrido = Vector2.Dot(Projectile.Center - (_origenFijado ? _origen : Projectile.Center), eje);
            float largo = Vector2.Dot(alBlanco, eje);
            // el cuerpo donde acaba de nacer (o saltar) cuenta: está alrededor del origen
            if (largo < -radio || largo > recorrido + radio) return false;
            float lateral = MathF.Abs(alBlanco.X * eje.Y - alBlanco.Y * eje.X);
            return lateral <= Banda + radio;
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => Saltar(target);

        /// <summary>El salto al siguiente cuerpo sin visitar.</summary>
        private void Saltar(NPC herido)
        {
            if (herido.whoAmI >= 0 && herido.whoAmI < _vistos.Length) _vistos[herido.whoAmI] = true;
            NPC siguiente = null;
            float masCerca = Salto;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC n = Main.npc[i];
                if (n == null || _vistos[i] || !VFXCore.EsObjetivo(n)) continue;
                float distancia = Vector2.Distance(n.Center, herido.Center);
                if (distancia < masCerca)
                {
                    masCerca = distancia;
                    siguiente = n;
                }
            }
            if (siguiente == null) return;

            _vistos[siguiente.whoAmI] = true;
            _saltos++;
            Projectile.Center = siguiente.Center + Main.rand.NextVector2Circular(6f, 6f);
            _origen = Projectile.Center;   // la banda vuelve a nacer en el cuerpo nuevo
            Projectile.netUpdate = true;

            if (!Main.dedServ)
            {
                SistemaDeRayos.Lanzar(ParametrosDeRayo.Arco(herido.Center, siguiente.Center),
                    (uint)(Main.GameUpdateCount + _saltos), siguiente.Center, siguiente.Center - herido.Center,
                    Tinte, Color.White, 10f, 14, AnimacionDeRayo.Arco, true, Projectile.owner);
                LibreriaDeImpactos.Golpe(siguiente.Center, 0.5f, Tinte);
            }
            Terraria.Audio.SoundEngine.PlaySound(
                SoundID.Item122.WithPitchOffset(0.2f + _saltos * 0.08f), siguiente.Center);
        }

        public override void OnKill(int timeLeft)
        {
            LibreriaDeImpactos.Golpe(Projectile.Center, 0.4f, Tinte);
        }

        public override bool PreDraw(ref Color lightColor) => DibujarNucleo(Projectile.rotation);
    }
}
