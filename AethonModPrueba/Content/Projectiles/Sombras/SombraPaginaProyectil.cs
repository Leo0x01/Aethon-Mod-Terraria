using System;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.Mounts;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Globals;

namespace AethonModPrueba.Content.Projectiles.Sombras
{
    /// <summary>
    /// SOMBrapaginaPROJECTILE — v6.50.62 — ARMA 3: LA SOMBRA DE LA PÁGINA.
    /// v6.50.64 — LA BRUMA NEGRA: todo el cuerpo y la boca exhalan puﬀs
    /// vivos (BrumaColumna + BrumaBoca) — la petición del usuario.
    ///
    /// v6.50.68 — LA LETRA DEL USUARIO, DOS CIRUGÍAS (el resto INTACTO):
    /// (1) «la base del tentáculo nace en el suelo bajo el jugador y no
    /// sobre el jugador como debe ser» → LA RAÍZ ES EL CUERPO DEL
    /// PORTADOR (MountedCenter): el tentáculo SALE DEL JUGADOR esté donde
    /// esté — el charco queda como su SOMBRA proyectada en el suelo
    /// (mero decorado, ya no es el origen). (2) «la boca deja mucho que
    /// desear… la boca y el tentáculo deben ser uno solo… en vez de boca
    /// una masa de bruma negra cubre la totalidad de un jefe y nace del
    /// tentáculo hacia el jefe» → LAS FAUCES PROCEDURALES FUERON
    /// RETIRADAS: la punta se disuelve en LA CABEZA DE BRUMA (caza) y al
    /// morder EL DEVORADOR — la masa de bruma negra y espesa que cubre
    /// TODO el jefe, nace de la punta REAL de la columna y traga con
    /// pulso mientras las almas vuelven al portador por el cuerpo.
    ///
    /// «La misma arma, pero SOLO POR CÓDIGO»: cero sprites — ni uno.
    /// El tentáculo COMPLETO nace, caza, muerde y disipa dibujado con
    /// los pinceles del motor (Carne + Colmillo + Ventosa + EfectoDeBruma vía
    /// la LibreriaDeSombras): la masa negra muscular, los ojos que se abren DE
    /// GOLPE y miran, el borde de energía que fluye y la bruma que come
    /// la luz.
    ///
    /// Mismo comportamiento que el ARMA 1 (emerge del jugador → caza al
    /// jefe a cualquier distancia → muerde y drena 2.5%/6t → a 1 HP el
    /// motor del festín, estilo 3).
    ///
    /// v6.189 — LOS BRAZOS DEL DOCTOR OCTOPUS: la sombra del DESPERTAR
    /// (DeDespertar, 119/120) ya no es un látigo anclado: es UN brazo de
    /// la manada (4 en el 119 · 6 en el 120) colgado del hombro del
    /// portador — cadena de 5 nodos, órbita que respira, latigazos
    /// escalonados. La sombra de caza del arma sigue EXACTA (la letra de
    /// la v6.188 tocaba solo a la del despertar). La causa raíz del «no
    /// vuelve a salir» estaba en el guardián de la caza (ver AI).
    ///
    /// v6.191 (N7) — LA MANADA VUELVE A SALIR (la letra: «las Sombras de la
    /// página del despertar 119 y 120 no aparecen mejora sus probabilidades
    /// a 5% por cada ataque y recordar como debe ser su animacion y daño de
    /// ataque, ademas revisa si tienen algun bug, ya que no aparecen»): la
    /// manada es UN ataque — el 2 % fijo por segundo lo reparte el PRIMER
    /// brazo (zona de 260 px) y todos rematan con el latigazo (el enemigo
    /// que toca la cadena recibe el mismo golpe, sin repetir en el mismo
    /// segundo); el golpe SE VE (texto de combate); el brazo nace al 45 %
    /// de alfa (antes invisible 10 t), el doble de grueso, con anillo de
    /// nacimiento; el latigazo dura 22-34 t (antes 10-16: un parpadeo) y
    /// deja estela. El espejo: tools/sim_sombras_v6191.py.
    ///
    /// v6.195 (T2) — LAS SOMBRAS DEL PORTADOR: salen DEL JUGADOR (la raíz es
    /// su cuerpo), 1 en el despertar 119 y 5 en el 120, y VUELVEN A VERSE:
    /// el cuerpo de tinta del arma vestido con la tira de página (en la
    /// v6.194 la caza nueva se dibujaba con la cadena vieja del
    /// brazo-octopus, que ya nadie actualizaba: la sombra cazaba sin
    /// verse). La probabilidad de que salgan la manda el contador invisible
    /// del portador (GrimorioEterno.Shoot + JugadorCazaJefes).
    /// </summary>
    public class SombraPaginaProyectil : ModProjectile
    {
        // ================================================================
        //  v6.185 — LA SOMBRA HEREDADA (la letra del ataque básico del
        //  grimorio, 119/120): la sombra que nace del disparo de la
        //  estrella muerde con EL DAÑO DEL DISPARO (todo el ataque base
        //  acumulado + el cálculo del grimorio — el parámetro `damage` del
        //  Shoot) y, a los 120, aplica QUEMADURA DEL VACÍO (10 s) con cada
        //  mordida. La sombra del arma de siempre no los lleva (su
        //  fórmula GolpeDeLaSombra queda INTACTA). Viajan por SendExtraAI.
        // ================================================================
        /// <summary>El daño heredado del disparo (0 = la fórmula de siempre).</summary>
        public int DanoHeredado;

        /// <summary>¿La mordida aplica Quemadura del Vacío? (120+)</summary>
        public bool QuemaduraHeredada;

        // ================================================================
        //  v6.188 — LA SOMBRA DEL DESPERTAR (119/120) (la letra: «estas
        //  sombras de la página al ser invocadas deben permanecer en su punto
        //  de aparición al menos 5 segundos atacando a lo que sea; su ataque
        //  dura 5 segundos y hace daño fijo en cada segundo, el 2 % de la
        //  vida máxima del enemigo; y una vez que aparece no volverá a
        //  aparecer hasta dentro de 10 minutos»). El punto de aparición viaja
        //  en AnclaSombra; la sombra nace ahí creciendo y PERMANECE latigando
        //  a los cercanos 300 t — cada 60 t, 2 % de la vida MÁXIMA a todo
        //  enemigo a ≤260 px del ancla (daño directo en la autoridad).
        // ================================================================
        public bool DeDespertar;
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
        //  600 px (o hacia delante) a 320–420 px y vuelve en 22–34 ticks (v6.191:
        //  antes 10–16, un parpadeo). La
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
        internal const int LatigoVueltaMin = 22;       // v6.191 (N7): vuelve en 22 …
        internal const int LatigoVueltaRango = 12;     // … a 34 ticks (antes 10-16: un parpadeo)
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

        // === v6.191 (N7) — EL DAÑO FIJO DE LA LETRA Y EL LIBRO DEL LATIGAZO ===
        internal const int PulsoCadaTicks = 60;        // «hace daño fijo en cada segundo»
        internal const float RadioPulso = 260f;        // … a todo enemigo a ≤260 px del portador
        internal const float PorcentajePulso = 0.02f;  // «el 2 % de la vida máxima del enemigo»
        internal const float AnchoTajo = 18f;          // el grosor de prueba del latigazo (px)
        internal const int EstelaLatigoTicks = 14;     // la estela que deja el tajo al volver

        private readonly Vector2[] _nodo = new Vector2[NodosBrazo];
        private Vector2 _cabezaLibre;
        private bool _latigazoActivo;
        private bool _cadenaNacio;
        private bool _latigoPrev;                      // v6.191: el latigazo del tick anterior (libro)
        private Vector2 _rumboLatigo = Vector2.UnitX;  // v6.191: hacia dónde y hasta dónde latió
        private float _distLatigo;
        private int _finLatigo = -999;                 // v6.191: el tick en que volvió el último latigazo
        /// <summary>v6.191 — EL RELOJ DE LA MANADA: en qué tick de juego recibió cada
        /// enemigo, por última vez, el golpe fijo de ESTE dueño ([npc, dueño] →
        /// tick). Un enemigo jamás cobra dos veces el 2 % en el mismo segundo, ni
        /// por el pulso de zona y el latigazo a la vez, ni por dos brazos que lo
        /// latiguen en el mismo tick (la manada es UN ataque: 2 %/s en total).</summary>
        private static readonly int[,] _pulsoManada = new int[Main.maxNPCs, 255];

        public override void SendExtraAI(System.IO.BinaryWriter writer)
        {
            writer.Write(DanoHeredado);
            writer.Write(QuemaduraHeredada);
            writer.Write(DeDespertar);
            writer.Write(AnclaSombra.X);
            writer.Write(AnclaSombra.Y);
            writer.Write(IndiceBrazo);      // v6.189: la manada (índice · tamaño · semilla)
            writer.Write(TotalBrazos);
            writer.Write(SemillaBrazos);
        }

        public override void ReceiveExtraAI(System.IO.BinaryReader reader)
        {
            DanoHeredado = reader.ReadInt32();
            QuemaduraHeredada = reader.ReadBoolean();
            DeDespertar = reader.ReadBoolean();
            AnclaSombra = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            IndiceBrazo = reader.ReadInt32();      // v6.189: la manada
            TotalBrazos = reader.ReadInt32();
            SemillaBrazos = reader.ReadInt32();
        }

        private const byte FASE_EMERGER = 0;
        private const byte FASE_CAZA = 1;
        private const byte FASE_MORDISCO = 2;
        private const byte FASE_DISIPAR = 3;
        private const byte FASE_LATIGO = 4;    // v6.188 — la sombra del despertar: anclada, latigando 5 s
        // v6.145 — LA FASE MUÑECA (la fusión de la Sombra de Tinta):
        // disipa: REBOTA como la Muñeca Maldita (5 rebotes, cada uno
        // ×1,12 más rápido) y LUEGO se disipa con el estilo de siempre.

        private NPC Presa => Projectile.ai[0] <= 0 ? null : Main.npc[(int)Projectile.ai[0] - 1];

        public override string Texture => "AethonModPrueba/Content/Effects/Procedural/ResplandorSuave";

        public override void SetStaticDefaults() { }

        public override void SetDefaults()
        {
            Projectile.width = 56;
            Projectile.height = 56;
            Projectile.tileCollide = false;
            Projectile.friendly = true;
            Projectile.DamageType = DamageClass.Generic;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 900;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 25;
            Projectile.extraUpdates = 2;
            // (v6.189 N8: la vida verdadera del brazo se arma en el PRIMER
            //  tick del AI — el Shoot asigna DeDespertar DESPUÉS de
            //  NewProjectile, así que aquí todavía no se sabe)
        }

        /// <summary>
        /// v6.50.68 — LA RAÍZ ES EL JUGADOR (la letra del usuario: «la base
        /// del tentáculo nace en el suelo bajo el jugador y no sobre el
        /// jugador como debe ser»). El tentáculo SALE DEL CUERPO del
        /// portador — vuela, salta o camine: la base SIEMPRE está en él.
        /// </summary>
        private Vector2 RaizDeSombra(Player dueño)
        {
            // v6.195 (T2) — LAS SOMBRAS DEL PORTADOR SALEN DEL JUGADOR: su
            //     raíz es el CUERPO del portador (el que despertó 120 ya no
            //     es humano: sus sombras nacen de él), nunca el ancla del
            //     disparo ni el libro flotante en caza.
            if (DeDespertar) return dueño.MountedCenter;
            // v6.188 — la sombra del despertar nacía y vivía en SU ancla
            //     (desde la v6.195 el disparo ya no la arma: queda a cero)
            if (AnclaSombra != Vector2.Zero) return AnclaSombra;
            // v6.165 — LA RAÍZ ES EL LIBRO EN CAZA (la letra: «cuando
            // el grimorio esta en fase de caza, todos los ataques
            // deben salir del grimorio pero no lo hacen, salen del
            // jugador»): si el Eterno tiene su ESPÍRITU FLOTANTE en
            // modo caza, la sombra nace DEL LIBRO (su centro vivo),
            // no del jugador. La búsqueda es barata (un pase sobre los
            // proyectiles, solo cuando la sombra RE-ENRAÍZA) y se
            // protege con try — si no hay libro fuera, la raíz de
            // siempre (el portador).
            try
            {
                int tipoFlotante = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.Nervioso.GrimorioNerviosoFlotante>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p == null || !p.active || p.type != tipoFlotante ||
                        p.owner != Projectile.owner) continue;
                    if (p.ai[0] == global::AethonModPrueba.Content.Projectiles.Nervioso
                        .GrimorioNerviosoFlotante.MODO_CAZA)
                        return p.Center;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SombraPaginaProyectil", exRegistro); }
            return dueño.MountedCenter;
        }

        /// <summary>v6.170 — EL LIBRO DE LA RAÍZ (el contrato de la
        /// sombra vieja, ahora también aquí): si un ESPÍRITU FLOTANTE
        /// en modo caza sostiene el tipo de SU libro en ai[2], esa es
        /// la boca que come; sin raíz, EL GRIMORIO DEL ETERNO (la
        /// sombra nueva nace de SU caza).</summary>
        private int TipoLibroDeLaRaiz()
        {
            try
            {
                int tipoFlotante = ModContent.ProjectileType
                    <global::AethonModPrueba.Content.Projectiles.Nervioso.GrimorioNerviosoFlotante>();
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p == null || !p.active || p.type != tipoFlotante ||
                        p.owner != Projectile.owner) continue;
                    if (p.ai[2] > 0f) return (int)p.ai[2];
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SombraPaginaProyectil", exRegistro); }
            return ModContent.ItemType
                <global::AethonModPrueba.Content.Weapons.GrimorioEterno>();
        }

        /// <summary>
        /// v6.50.68 — LA SOMBRA PROYECTADA del portador en el suelo (solo
        /// decorado: el charco de siempre, pero YA NO ES el origen del
        /// tentáculo — es la sombra que el portador echa al volar).
        /// </summary>
        private float tiempoL() => Main.GlobalTimeWrappedHourly;
        private Vector2 SombraProyectada(Player dueño)
        {
            Vector2 c = dueño.MountedCenter + new Vector2(0, dueño.height * 0.45f);
            int tx = (int)(c.X / 16f), ty = (int)(c.Y / 16f);
            int pasos = 0;
            while (pasos < 34 && !WorldGen.SolidTile(tx, ty)) { ty++; pasos++; }
            Vector2 suelo = new Vector2(tx * 16f + 8f, ty * 16f - 4f);
            return pasos < 34 ? suelo : c;
        }

        /// <summary>v6.153 — LAS SOMBRAS CONCENTRADAS (la letra:
        /// «o aumentar el daño que le hace a un solo enemigo si usa
        /// todas las sombras de la pagina que posea en ese momento»):
        /// el disparo del arma original con el Eterno en el inventario
        /// GASTA todas las sombras libres del grimorio sobre SU presa —
        /// viaja en localAI[0] (≥1 = concentrada) y multiplica el
        /// drenaje ×(1+n). Las sombras SE VEN: n hilillos extra nacen
        /// del libro hacia la presa mientras dure la mordida.</summary>
        private int SombrasConcentradas => (int)Projectile.localAI[0];

        public override void AI()
        {
            // v6.189 (N8) — LA VIDA VERDADERA DEL BRAZO, armada al nacer: el
            //     Shoot pone timeLeft = 300 PERO el proyectil corre 3 pasos
            //     de IA por tick (extraUpdates = 2 y timeLeft baja UNO por
            //     PASO): los 300 se lo comían en 100 TICKS (1,67 s — el brazo
            //     moría ANTES de desplegarse del todo: «parecen que no
            //     aparecen mientras ataco»). Mientras siga naciendo (fase
            //     EMERGER) el brazo del despertar lleva SUS 5 s de verdad
            //     (900 pasos = 300 ticks — la letra: «duran 5 segundos de
            //     vida»); el paso EMERGER→LATIGO lo hace el switch de siempre.
            // v6.194 (T1) — los 5 s de la letra son de CAZA: mientras
            // nace o caza, el reloj no la mata antes de tiempo (en la
            // mordida el reloj corre normal: la fauce saborea y suelta)
            if (DeDespertar && (Projectile.ai[1] == (byte)FASE_EMERGER || Projectile.ai[1] == (byte)FASE_CAZA)
                && Projectile.timeLeft < 900)
                Projectile.timeLeft = 900;

            Projectile.ai[2]++;
            float t = Projectile.ai[2];
            NPC presa = Presa;
            Player dueño = Main.player[Projectile.owner];
            byte fase = (byte)Projectile.ai[1];

            bool presaValida = presa != null && presa.active && presa.life > 0;
            // v6.189 — LA CAUSA RAÍZ DEL «NO VUELVE A SALIR» (la letra:
            //     «despues de activarla 1 vez la sombra de la pagina del
            //     despertar 119 y 120 para el jugador no vuelve a salir»):
            //     la sombra del despertar nace SIN presa (ai[0] = 0 — su daño
            //     es el pulso del 2 %) y este guardián de la caza la mandaba
            //     a DISIPAR en su PRIMER tick de IA: jamás llegaba al látigo.
            //     El brazo no caza: vive de su hombro y no pasa por aquí.
            // v6.194 (T1) — TODAS CAZAN (la letra: «su forma de ataque es
            //     la Sombras 119/120, los tentáculos que el jugador tiene
            //     ahora no son correctos, la referencia es el arma la
            //     sombra de la página»): si la presa murió (o la sombra
            //     nació sin una), RE-BUSCA la viva más cercana al portador
            //     y SIGUE CAZANDO — la caza no se rinde (v6.167), para el
            //     arma, la de caza Y la del despertar por igual.
            if (fase != FASE_DISIPAR && fase != FASE_MORDISCO && !presaValida &&
                Main.netMode != NetmodeID.MultiplayerClient)
            {
                NPC nueva = null;
                float mejorD = 1250f * 1250f;
                Vector2 desde = dueño != null && dueño.active ? dueño.Center : Projectile.Center;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || n.life <= 0 || n.friendly ||
                        n.townNPC || n.dontTakeDamage) continue;
                    float d = Vector2.DistanceSquared(n.Center, desde);
                    if (d < mejorD) { mejorD = d; nueva = n; }
                }
                if (nueva != null)
                {
                    Projectile.ai[0] = nueva.whoAmI + 1;
                    presa = nueva;
                    presaValida = true;
                    if (fase == FASE_EMERGER && t > 8)
                    {
                        // ya emergió lo suficiente: directo a CAZA
                        Projectile.ai[1] = FASE_CAZA;
                        fase = FASE_CAZA;
                        Projectile.ai[2] = 0;
                        t = 0;
                    }
                }
                else
                {
                    Projectile.ai[1] = FASE_DISIPAR;
                    Projectile.ai[2] = 0;
                    fase = FASE_DISIPAR;
                    t = 0;
                }
            }

            switch (fase)
            {
                case FASE_EMERGER:
                {
                    // v6.194 (T1) — LA FORMA DEL ARMA (la letra: «su forma de
                    //     ataque es la Sombras 119/120, los tentáculos que el
                    //     jugador tiene ahora no son correctos, la referencia
                    //     es el arma la sombra de la página […] solo toma su
                    //     forma de atacar y dasela al jugador»): la sombra del
                    //     despertar EMERGE como el arma — de la SOMBRA DEL
                    //     SUELO del portador, rumbo al enemigo — y pasa a
                    //     CAZA (la persecución del arma), no a la guardia de
                    //     los brazos-octopus (la FASE_LATIGO muere para el
                    //     despertar; el ARMA no se toca).
                    // v6.199 — EL NACIMIENTO EN ESPIRAL (la letra: «al llegar
                    //     a despertar 120 el jugador puede usar 5 sombras de
                    //     la pagina, estas deben aparecer en espiral
                    //     lanzandose sobre uno o mas enemigos»): cada brazo
                    //     nace en SU ángulo de la coronilla (i·2π/N) y viaja
                    //     por una HÉLICE que gira mientras se despliega — la
                    //     manada entera es una espiral que se lanza sobre la
                    //     presa, no cinco líneas paralelas. (El 119 con UNA
                    //     sombra sale recto como siempre: la espiral es del
                    //     rebaño.)
                    Vector2 raiz = RaizDeSombra(dueño);
                    Vector2 rumbo = presa != null
                        ? (presa.Center - raiz).SafeNormalize(-Vector2.UnitY)
                        : -Vector2.UnitY;
                    float avance = LibreriaDeSombras.DeGolpe(t / 26f);
                    if (TotalBrazos >= 2)
                    {
                        // EL ÁNGULO DE LA CORONILLA: cada brazo sale de SU
                        // ranura alrededor del portador y la hélice gira
                        // (0,22 rad/t) mientras el brazo se despliega
                        int N = System.Math.Max(2, TotalBrazos);
                        int i = System.Math.Clamp(IndiceBrazo, 0, N - 1);
                        float ang = i * 6.2831853f / N + t * 0.22f;
                        float radio = (26f + 130f * avance) * (1f - avance * 0.45f);
                        // el centro de la espiral AVANZA hacia la presa
                        Vector2 nucleo = raiz + rumbo * (34f + 150f * avance);
                        Projectile.Center = nucleo + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * radio;
                        Projectile.rotation = (presa != null
                            ? (presa.Center - Projectile.Center).ToRotation()
                            : ang + MathHelper.PiOver2);
                    }
                    else
                    {
                        Projectile.Center = raiz + rumbo * (30f + 170f * avance);
                        Projectile.rotation = rumbo.ToRotation();
                    }
                    if (t == 3) Sonar(SoundID.Item122.WithPitchOffset(-0.45f).WithVolumeScale(0.75f), Projectile.Center);
                    // v6.188 — la del despertar, tras nacer, se queda en SU ancla
                    if (t >= 26)
                    {
                        Projectile.ai[1] = (byte)FASE_CAZA;   // v6.194 (T1): TODAS cazan
                        Projectile.ai[2] = 0;
                    }
                    break;
                }
                case FASE_LATIGO:
                {
                    // v6.194 (T1) — LA GUARDIA OCTOPUS MURIÓ para el despertar
                    //     (la letra: la referencia es EL ARMA — emergen del
                    //     suelo, PERSIGUEN y MUERDEN). Este case ya solo existe
                    //     para re-encauzar sombras VIEJAS en tránsito por la red:
                    //     a la caza, como todas.
                    Projectile.ai[1] = (byte)FASE_CAZA;
                    Projectile.ai[2] = 0;
                    break;
                }
                case FASE_CAZA:
                {
                    if (presa != null && presaValida)
                    {
                        Vector2 hacia = (presa.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
                        float dist = Vector2.Distance(presa.Center, Projectile.Center);
                        float vel = MathHelper.Clamp(dist * 0.05f, 20f, 52f);
                        float actual = Projectile.velocity.ToRotation();
                        float deseado = hacia.ToRotation();
                        float giro = MathHelper.WrapAngle(deseado - actual);
                        // v6.199 — LA CAZA EN HÉLICE (la letra: la manada
                        //     «lanzandose sobre uno o mas enemigos» en
                        //     espiral): cada brazo viaja GIRANDO alrededor
                        //     del rumbo a su presa — el radio de giro se
                        //     cierra conforme acerca (la espiral de la
                        //     carta del guardián, ahora del jugador)
                        if (TotalBrazos >= 2 && DeDespertar)
                        {
                            int N = System.Math.Max(2, TotalBrazos);
                            int i = System.Math.Clamp(IndiceBrazo, 0, N - 1);
                            float faseEsp = t * 0.20f + i * 6.2831853f / N;
                            float radioEsp = MathHelper.Clamp(dist * 0.35f, 40f, 170f)
                                * (1f - MathHelper.Clamp(1f - dist / 600f, 0f, 0.75f));
                            Vector2 lateral = new Vector2(-hacia.Y, hacia.X)
                                * MathF.Sin(faseEsp) * radioEsp * 0.10f;
                            float objetivo = (presa.Center + lateral - Projectile.Center)
                                .ToRotation();
                            float giroEsp = MathHelper.WrapAngle(objetivo - actual);
                            Projectile.velocity = (actual + MathHelper.Clamp(giroEsp, -0.30f, 0.30f))
                                .ToRotationVector2() * vel;
                            Projectile.rotation = (presa.Center - Projectile.Center).ToRotation();
                        }
                        else
                        {
                            Projectile.velocity = (actual + MathHelper.Clamp(giro, -0.26f, 0.26f)).ToRotationVector2() * vel;
                            Projectile.rotation = deseado;
                        }

                        // v6.50.69 — LA MARCA CONTINUA (la letra: «a veces La
                        // Sombra de la Página no se activa y no hace el acto
                        // de devoración con los jefes»): mientras el tentáculo
                        // TIENE UN JEFE como presa, la marca se REFRESCA — si
                        // OTRA cosa (esbirro, otro jugador, un DoT) le inflige
                        // el golpe mortal, la muerte SIGE SIENDO NUESTRA y el
                        // festín arranca igual. Antes la marca solo vivía en el
                        // golpe mortal NUESTRO: si otro lo mataba, el jefe se
                        // moría «normal» y el usuario veía que NO se activaba
                        if (t % 15f == 0f && FaucesGlobalNPC.EsJefe(presa))
                            FaucesGlobalNPC.Marcar(presa, 3);

                        if (Projectile.Hitbox.Intersects(presa.Hitbox))
                        {
                            Projectile.ai[1] = FASE_MORDISCO;
                            Projectile.ai[2] = 0;
                            Sonar(SoundID.NPCHit9.WithPitchOffset(-0.35f).WithVolumeScale(0.9f), Projectile.Center);
                        }
                    }
                    if (t > 600) { Projectile.ai[1] = FASE_DISIPAR; Projectile.ai[2] = 0; }
                    break;
                }
                case FASE_MORDISCO:
                {
                    if (presa != null && presa.active && presa.life > 0)
                    {
                        // v6.50.110 — SI EL FESTÍN DE LAS FAUCES TOMÓ LA
                        // PRESA (LA PRIMERA CENA del Eterno o la devoración
                        // clásica): SOLTARLA — ese festín la termina con SU
                        // cine y SU loot (el EnFauces cubre también al
                        // dueño del pool de un worm)
                        if (FaucesGlobalNPC.EnFauces(presa))
                        {
                            Projectile.ai[1] = FASE_DISIPAR;
                            Projectile.ai[2] = 0;
                            break;
                        }
                        Projectile.Center = presa.Center;
                        Projectile.rotation = (presa.Center - RaizDeSombra(dueño)).ToRotation();

                        // v6.50.69 — LA MARCA CONTINUA mientras MUERDE (cada
                        // 5 t): el golpe mortal de CUALQUIER fuente durante la
                        // mordida también dispara la devoración
                        if (t % 5f == 0f && FaucesGlobalNPC.EsJefe(presa))
                            FaucesGlobalNPC.Marcar(presa, 3);

                        // v6.199 — EL RITMO DE LA 120: cada 2 segundos
                        //     (120 t) por sombra — el resto de las sombras
                        //     sigue mordiendo cada 6 t (su letra original).
                        int ritmoMordida = (DeDespertar && TotalBrazos >= 2) ? 120 : 6;
                        if (Main.netMode != NetmodeID.MultiplayerClient && t > 18 && t % ritmoMordida == 0)
                        {
                            NPC dueñoPool = FaucesGlobalNPC.DueñoDelPool(presa);
                            if (dueñoPool != null && dueñoPool.active && dueñoPool.life > 1)
                            {
                                // v6.160 — LA FÓRMULA DE LAS SOMBRAS DEL
                                // ETERNO (la letra: «por ultima vez
                                // asegurate de que todas las sombras de
                                // las paginas que use el grimorio del
                                // eterno en cualquier actividad sea la
                                // nueva»): el drenaje de la mordida es
                                // LA CUENTA NUEVA (GolpeDeLaSombra — 1 +
                                // invocación total + mágico total − 5%
                                // vidaMax + 1% manáMax) × (1 + sombras
                                // concentradas — la concentración de la
                                // v6.153 sigue apretando CON la mordida).
                                // v6.185 — LA SOMBRA HEREDADA muerde con el daño del
                                //     disparo (sin el piso de 25 ni la concentración:
                                //     el cálculo ya venía hecho del grimorio).
                                float base_ = DanoHeredado > 0
                                    ? DanoHeredado
                                    : global::AethonModPrueba.Content.Projectiles
                                        .Nervioso.SombraPaginaEterno.GolpeDeLaSombra(
                                            dueño, dueñoPool);
                                // v6.224 — EL FACTOR DE ANDAR ESTELAR: cuando el daño
                                //     viene hecho de casa (DanoHeredado), se multiplica
                                //     aquí; cuando nace de la fórmula de la sombra, el
                                //     factor ya entró dentro de GolpeDeLaSombra.
                                float quitar = DanoHeredado > 0
                                    ? base_ * JugadorAndarEstelar.FactorEstelar(dueño)
                                    : MathF.Max(base_, 25f) * (1f + SombrasConcentradas);
                                // v6.199 — LA MORDIDA DEL 120 (la letra: «la
                                //     sombra 120 que usa el jugador debe hacer
                                //     un daño de 1% cada 2 segundo por sombra
                                //     […] el contador actual de uso que no se
                                //     debe tocar»): las sombras del despertar
                                //     120 NO muerden con el daño acumulado —
                                //     muerden con EL CUENTO NUEVO: 1 % de la
                                //     vida MÁXIMA de la presa CADA 2 SEGUNDOS
                                //     POR SOMBRA (el ritmo del drenaje de la
                                //     espiral del guardián, v6.195 — la firma
                                //     de las sombras de la página). El contador
                                //     de uso (JugadorCazaJefes) NO se toca.
                                if (DeDespertar && TotalBrazos >= 2)
                                {
                                    base_ = dueñoPool.lifeMax * 0.01f;
                                    quitar = MathF.Max(1f, base_);
                                }
                                // v6.185 — LA QUEMADURA DEL VACÍO (120+): la mordida
                                //     de cada 6 t la enciende (10 s).
                                if (QuemaduraHeredada && Main.netMode != NetmodeID.MultiplayerClient)
                                {
                                    try
                                    {
                                        int q = ModContent.BuffType<global::AethonModPrueba.Content.Buffs.QuemaduraVacioExterior>();
                                        if (q > 0 && !dueñoPool.HasBuff(q)) dueñoPool.AddBuff(q, 600);
                                    }
                                    catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SombraPagina.Quemadura", exRegistro); }
                                }
                                if (dueñoPool.life - quitar <= 1f)
                                {
                                    // v6.167 — EL JEFE CENA, LA CHUSMA MUERE:
                                    // el festín cinematográfico es de JEFES
                                    // (Iniciar hace SU guard); la chusma que
                                    // llega al final de la mordida recibe EL
                                    // GOLPE MORTAL de una vez (checkDead) y
                                    // suelta SU absorbida de siempre — nada
                                    // de zombis congelados a 1 HP.
                                    if (FaucesGlobalNPC.EsJefe(dueñoPool) ||
                                        FaucesGlobalNPC.EsSegmentoDeGusano(dueñoPool))
                                        FaucesGlobalNPC.Iniciar(dueñoPool, 3);
                                    else
                                    {
                                        // v6.170 — LA CAZA ALIMENTA (la
                                        // letra: «el grimorio deberia
                                        // perder porcentajes de hambre
                                        // mientras caza […] solo
                                        // investiga porque el grimorio
                                        // del eterno no baja su hambre
                                        // al cazar»): LA CAUSA — este
                                        // camino mataba la chusma con
                                        // checkDead() SIN pasar por la
                                        // absorción: la sombra VIEJA
                                        // (SombraPaginaCaza) llamaba
                                        // AbsorberPresa (la que baja el
                                        // hambre) y la NUEVA no — desde
                                        // la v6.161 la caza del Eterno
                                        // comía SIN mover el medidor.
                                        // LA CURA: el golpe mortal de
                                        // la chusma pasa por LA
                                        // ABSORCIÓN DEL LIBRO (come:
                                        // baja hambre — o la ENGRE si
                                        // es de estatua, +0,1% — y
                                        // cobra SU XP; el festín de los
                                        // jefes sigue en las fauces).
                                        bool deEstatua = false;
                                        try { deEstatua = dueñoPool.SpawnedFromStatue; } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SombraPaginaProyectil", exRegistro); }
                                        if (!deEstatua)
                                        {
                                            global::AethonModPrueba.Content.Weapons
                                                .GrimorioHambrientoNervioso.AbsorberPresa(
                                                    dueñoPool, dueño, TipoLibroDeLaRaiz());
                                        }
                                        else
                                        {
                                            dueñoPool.life = 0;
                                            dueñoPool.checkDead();
                                            dueñoPool.netUpdate = true;
                                        }
                                    }
                                    // v6.194 (T1) — la del despertar NO se
                                    // disipa tras morder: si le quedan sus 5 s,
                                    // RE-EMERGE y caza otra presa (la forma del
                                    // arma en BUCLE hasta agotar el reloj)
                                    if (DeDespertar && Projectile.timeLeft > 90)
                                    {
                                        Projectile.ai[1] = (byte)FASE_EMERGER;
                                        Projectile.ai[2] = 0;
                                        Projectile.ai[0] = 0;   // sin presa: la re-búsqueda encuentra la siguiente
                                    }
                                    else
                                    {
                                        Projectile.ai[1] = FASE_DISIPAR;
                                        Projectile.ai[2] = 0;
                                    }
                                    break;
                                }
                                dueñoPool.life -= (int)quitar;
                                dueñoPool.netUpdate = true;
                                if (t % 36 == 0)
                                    Sonar(SoundID.NPCHit9.WithPitchOffset(-0.1f).WithVolumeScale(0.5f), Projectile.Center);
                            }
                        }
                    }
                    else { Projectile.ai[1] = FASE_DISIPAR; Projectile.ai[2] = 0; }
                    // v6.194 (T1) — el reloj manda también en la mordida: la
                    //     del despertar suelta la presa al agotar sus 5 s
                    if (DeDespertar && Projectile.timeLeft <= 2)
                    { Projectile.ai[1] = FASE_DISIPAR; Projectile.ai[2] = 0; }
                    break;
                }
                case FASE_DISIPAR:
                {
                    if (t == 1) Sonar(SoundID.Item122.WithPitchOffset(0.2f).WithVolumeScale(0.3f), Projectile.Center);
                    Projectile.velocity *= 0.92f;
                    if (t >= 44) Projectile.Kill();
                    break;
                }
            }

            if (Main.netMode != NetmodeID.Server && Projectile.ai[1] <= FASE_CAZA && Main.rand.NextBool(6))
            {
                int d = Dust.NewDust(Projectile.Center - new Vector2(24, 24), 48, 48,
                    DustID.Shadowflame, 0f, -0.3f, 128, default, 0.55f);
                Main.dust[d].noGravity = true;
            }
        }

        // ------------------------------------------------------------------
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
                _rumboLatigo = dir;                    // v6.191: el libro del latigazo (la estela)
                _distLatigo = dist;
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

            // === EL DAÑO FIJO DE LA LETRA (v6.188 · v6.191 N7) ===
            //     «su ataque dura 5 segundos y hace daño fijo en cada segundo, el
            //     2 % de la vida máxima del enemigo». LA MANADA ES UN SOLO ATAQUE:
            //     el PRIMER brazo reparte el 2 % a todo enemigo a ≤260 px del
            //     portador (pulsos en 60·120·180·240·300 = cinco = el 10 % de la
            //     vida máxima por aparición) y TODOS los brazos rematan con el
            //     latigazo: el enemigo cuya caja toca la cadena mientras latiga
            //     recibe el MISMO golpe fijo — sin pasar dos veces por el mismo
            //     enemigo en el mismo segundo (el reloj _pulsoManada, por dueño).
            //     La v6.190 daba a cada brazo SU 2 % (4-6 brazos = 8-12 %/s, algo
            //     que nadie llegó a ver) y el latigazo atravesaba al enemigo sin
            //     tocarlo: de ahí el «recordar cómo debe ser su daño de ataque».
            //     A los 120, la QUEMADURA DEL VACÍO de 10 s con cada golpe (la
            //     letra del 120: «quemadura del vacio que durara 10 segundos»).
            TickAnio++;
            bool autoridad = Main.netMode != NetmodeID.MultiplayerClient;
            int quemadura = QuemaduraHeredada
                ? ModContent.BuffType<global::AethonModPrueba.Content.Buffs.QuemaduraVacioExterior>() : 0;
            if (IndiceBrazo == 0 && TickAnio >= PulsoCadaTicks)
            {
                TickAnio = 0;
                if (autoridad)
                {
                    for (int j = 0; j < Main.maxNPCs; j++)
                    {
                        NPC n = Main.npc[j];
                        if (!EsHerible(n)) continue;
                        if (Vector2.DistanceSquared(n.Center, hombro) > RadioPulso * RadioPulso) continue;
                        GolpeFijoDeLaSombra(n, quemadura);
                    }
                }
                if (!Main.dedServ)
                    Sonar(SoundID.NPCHit9.WithPitchOffset(-0.25f).WithVolumeScale(0.6f), Projectile.Center);
            }
            if (_latigazoActivo && autoridad)
                TajoDelLatigazo(quemadura);

            // === v6.191 (N7) — EL LIBRO DEL LATIGAZO: el chasquido suena UNA vez al
            //     arrancar y, al volver, queda el tick para la ESTELA del dibujo ===
            if (_latigazoActivo && !_latigoPrev && !Main.dedServ)
                Sonar(SoundID.Item122.WithPitchOffset(0.18f).WithVolumeScale(0.4f), Projectile.Center);
            if (!_latigazoActivo && _latigoPrev)
                _finLatigo = t;   // la estela del dibujo parte de aquí (el rumbo quedó guardado arriba)
            _latigoPrev = _latigazoActivo;

            // LOS 5 SEGUNDOS DE LA CASA: el pulso de los 300 corre primero
            //     (cinco pulsos = 10 %) y el brazo se apaga (timeLeft = 300
            //     también lo corta — R23: nada vive más de lo que debe)
            if (t >= 300) Projectile.Kill();
        }

        /// <summary>v6.191 (N7) — ¿Este NPC recibe el golpe fijo de la sombra? Los
        /// mismos filtros de la casa de siempre (vida máxima, hostil, que pueda
        /// recibir daño) más <c>immortal</c>: el muñeco de pruebas y las
        /// criaturas de estatua inmortales no se vacían tick a tick.</summary>
        private static bool EsHerible(NPC n)
            => n != null && n.active && n.lifeMax > 0 && !n.friendly && !n.dontTakeDamage && !n.immortal;

        /// <summary>v6.191 (N7) — EL GOLPE FIJO DE LA SOMBRA DEL DESPERTAR (la letra
        /// de la v6.188: «hace daño fijo en cada segundo, el 2 % de la vida máxima
        /// del enemigo»): daño directo en la autoridad — NO pasa por
        /// Projectile.Damage ni por StrikeNPC, así que la defensa no lo recorta
        /// y no hay inmunidad que se lo coma; un mismo enemigo no lo recibe dos
        /// veces en <see cref="PulsoCadaTicks"/> por el mismo dueño. El número
        /// aparece como texto de combate: sin él el golpe parecía no existir.</summary>
        private void GolpeFijoDeLaSombra(NPC n, int quemadura)
        {
            int ranuraDueño = Projectile.owner & 255;
            int ahora = unchecked((int)Main.GameUpdateCount);
            int ultimo = _pulsoManada[n.whoAmI, ranuraDueño];
            if (ultimo != 0 && ahora - ultimo < PulsoCadaTicks) return;   // ya cobró este segundo
            _pulsoManada[n.whoAmI, ranuraDueño] = ahora == 0 ? -1 : ahora;

            int dmg = System.Math.Max(1, (int)(n.lifeMax * PorcentajePulso));
            n.life -= dmg;
            n.netUpdate = true;
            n.life = System.Math.Max(0, n.life);
            if (quemadura != 0) n.AddBuff(quemadura, 600);
            if (n.life <= 0) n.checkDead();
            if (!Main.dedServ && n.active)
                CombatText.NewText(n.Hitbox, new Color(196, 130, 255), dmg);
        }

        /// <summary>v6.191 (N7) — EL LATIGAZO GOLPEA (la letra: «recordar cómo debe
        /// ser su animación y daño de ataque»): mientras el brazo latiga, su cadena
        /// es una vara rígida de 320–420 px — todo enemigo cuya caja cruza uno de
        /// sus cuatro segmentos recibe el golpe fijo. Así el brazo no vuelve a
        /// atravesar al enemigo sin tocarlo, y alcanza lo que la zona de 260 px
        /// no cubre: el que está a 300–400 px y ve venir el tajo, lo siente.</summary>
        private void TajoDelLatigazo(int quemadura)
        {
            float punto = 0f;
            for (int j = 0; j < Main.maxNPCs; j++)
            {
                NPC n = Main.npc[j];
                if (!EsHerible(n)) continue;
                Rectangle caja = n.Hitbox;
                bool tocado = false;
                for (int k = 1; k < NodosBrazo && !tocado; k++)
                    tocado = Collision.CheckAABBvLineCollision(caja.TopLeft(), caja.Size(),
                        _nodo[k - 1], _nodo[k], AnchoTajo, ref punto);
                if (tocado) GolpeFijoDeLaSombra(n, quemadura);
            }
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

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            // v6.194 (T1) — LA DEL DESPERTAR ES UNA CAZADORA del arma: su
            //     daño llega por el MISMO conducto que la del arma (la
            //     columna al vuelo + el MORDISCO con el daño heredado).
            //     (El viejo false del 2 % fijo murió con la guardia octopus.)
            if (Projectile.ai[1] != FASE_CAZA) return base.Colliding(projHitbox, targetHitbox);
            Player dueño = Main.player[Projectile.owner];
            Vector2 raiz = RaizDeSombra(dueño);
            Vector2[] col = LibreriaDeSombras.Columna(raiz, Projectile.Center,
                Main.GlobalTimeWrappedHourly, Projectile.whoAmI * 17 + 5, 10, 0.24f);
            float punto = 0f;
            for (int i = 1; i < col.Length; i++)
                if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                    col[i - 1], col[i], 8, ref punto))
                    return true;
            return false;
        }


        public override bool PreDraw(ref Color lightColor)
        {
            if (Main.netMode == NetmodeID.Server) return false;

            VFXCore.CerrarLoteSiAbierto();
            try { DrawTodo(); }
            catch (System.Exception exDibujo)
            {
                // v6.191 (N7) — EL ERROR SE CUENTA: antes este catch se tragaba la
                //     excepción en silencio y, si el dibujo fallaba, la sombra «no
                //     aparecía» sin dejar rastro. Ahora queda en el registro.
                global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SombraPagina.Dibujo", exDibujo);
                VFXCore.CerrarLoteSiAbierto();
            }
            VFXCore.ReabrirLoteVanilla();
            return false;
        }

        /// <summary>v6.161 — EL CIERRE SIN FUGAS (la autopsia de las
        /// sombras que no volvían): DOS gatos, una bolsa. (1) Si ESTA
        /// sombra nació de la CAZA del Eterno (localAI[1] = 1 — el
        /// flotante ya gastó SU contador al spawnedla), su muerte
        /// devuelve ESA sombra al alma del libro. (2) Si fue el
        /// disparo del ARMA con sombras CONCENTRADAS (localAI[0] > 0 —
        /// el gasto de la v6.153), TODAS las concentradas vuelven
        /// también. La fuga masiva dejó libros con cap 10 y solo 3
        /// libres PARA SIEMPRE — nunca más.</summary>
        public override void OnKill(int timeLeft)
        {
            try
            {
                // v6.189 (N8) — LOS BRAZOS DEL DESPERTAR JAMÁS DEVUELVEN
                //     SOMBRAS: el brazo no salió del ALMA del libro (lo pare
                //     el Shoot directamente) — devolverlo aquí le REGALABA
                //     una sombra gratis al contador de cada muerte (4-6 por
                //     aparición) y, con el contador en el tope, la siguiente
                //     PUERTA se cerraba: el dueño veía que «no vuelve a
                //     salir». Su vida es un préstamo del disparo, no un
                //     gasto del alma.
                if (DeDespertar) return;
                bool deCaza = Projectile.localAI[1] >= 1f;
                int n = SombrasConcentradas;
                if (!deCaza && n <= 0) return;
                Player dueño = Main.player[Projectile.owner];
                Item libro = global::AethonModPrueba.Content.Globals
                    .AlmaEternoGlobalItem.Activo(dueño);
                var alma = global::AethonModPrueba.Content.Globals
                    .AlmaEternoGlobalItem.De(libro);
                if (alma != null)
                {
                    int liberar = n + (deCaza ? 1 : 0);
                    alma.SombrasGastadas = System.Math.Max(0,
                        alma.SombrasGastadas - liberar);
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SombraPaginaProyectil", exRegistro); }
        }

        private void DrawTodo()
        {
            float tiempo = Main.GlobalTimeWrappedHourly;
            int semilla = Projectile.whoAmI * 17 + 5;
            Player dueño = Main.player[Projectile.owner];
            NPC presa = Presa;
            byte fase = (byte)Projectile.ai[1];
            float t = Projectile.ai[2];

            Vector2 raiz = RaizDeSombra(dueño);

            // === EL CHARCO — v6.50.68: ya NO es la raíz (el tentáculo nace
            // DEL JUGADOR): es la SOMBRA que el portador proyecta al suelo —
            // sutil, viva, pero decorado ===
            LibreriaDeSombras.Charco(SombraProyectada(dueño), 44f, 0.55f, tiempo, semilla);

            // v6.195 (T2) — LA SOMBRA DEL PORTADOR SE DIBUJA (la cura de un
            //     fallo real heredado de la v6.194): la forma de ataque pasó
            //     a la CAZA del arma, pero el dibujo del despertar seguía
            //     siendo el del brazo-octopus — una cadena que ya nadie
            //     actualizaba (PasoDelBrazo no se llama desde la v6.194) —
            //     y la sombra cazaba y mordía SIN VERSE: sólo quedaba su
            //     charco. Ahora: el cuerpo de tinta del arma (la columna que
            //     caza) vestido con LA TIRA DE PÁGINA de la v6.192 (son
            //     sombras de PÁGINA) — distintas de las del arma.
            if (DeDespertar)
            {
                DibujarSombraDelPortador(tiempo, semilla, raiz, presa, fase, t);
                return;
            }

            // === LA COLUMNA y LA MASA ===
            // v6.50.67 — LA COLUMNA VIVA: física de verlet con inercia y
            // ONDA VIAJERA (la letra del GIF del usuario) + el GANCHO de
            // la punta — la base también se hace FLUIDA
            // v6.154 — LA MANADA: cada sombra lleva SU PROPIA FASE —
            // el tiempo propio de ESTA instancia (whoAmI como semilla de
            // nacimiento + una deriva lenta): dos sombras del mismo
            // lanzamiento NUNCA ondean a la vez (la letra: «que todas
            // se muevan en momentos diferentes como una manada de
            // tentaculos»).
            float tiempoPropio = tiempo + (Projectile.whoAmI % 97) * 0.83f
                + MathF.Sin(tiempo * 0.31f + Projectile.whoAmI) * 0.45f;
            Vector2[] col = LibreriaDeSombras.ColumnaViva(raiz, Projectile.Center, tiempoPropio, semilla, 20, 0.24f, gancho: 0.5f);
            float disipa = fase == FASE_DISIPAR ? MathHelper.Clamp(1f - t / 44f, 0f, 1f) : 1f;
            // v6.50.71 — EL PERFIL FUSIFORME (la letra del usuario): la base
            // pegada al jugador MUY FINA (9 px) → se ENGORDA al centro (la
            // panza de 44 px) → vuelve a ser FINA en la punta que toca al
            // enemigo (13 px) — antes era un bíceps de 40 px naciendo del
            // cuerpo: un garrote, no un látigo
            // v6.152 — LA SOMBRA ORIGINAL TAMBIÉN ES LISA (la letra:
            //     «quita los ojo y colmillos, tambien vi que tiene
            //     lineas rojas, quitalas tambien dejando un tentaculo
            //     negro completo»): la Masa en modo liso (sin espinas
            //     de hueso, sin ventosas) — tinta negra que fluye.
            LibreriaDeSombras.Masa(col, 9f, 13f, 0.95f * disipa, semilla, tiempo,
                grosorCentro: 44f, lisa: true);

            // === LA BRUMA NEGRA DEL CUERPO (v6.50.64): el tentáculo
            // 100% código también EXHALA — puﬀs vivos a lo largo ===
            // v6.50.69 — MÁS BRUMA (la letra: «la cantidad de bruma en el
            // tentáculo no es suficiente, necesita más»): DOS CAPAS (16
            // puffs gruesos + 12 finos desfasados — antes una sola de 10)
            // y cada puff nace más gordo y crece más (BrumaColumna v2:
            // ×1.6 de crecimiento, 7 halos de aliento)
            LibreriaDeSombras.BrumaColumna(col, 46f, 0.62f * disipa, tiempo, semilla, 16);
            LibreriaDeSombras.BrumaColumna(col, 30f, 0.46f * disipa, tiempo, semilla + 97, 12);

            // === LOS OJOS (más ojos que el arma 1: la página es TODA ojos) ===
            // v6.146 — LA TINTA NO MIRA (la letra: «al arma quitale los
            // colmillos y ojos»): el MODO TINTA (ai[0]==1 — la Sombra de
            // Tinta) NO dibuja ojos ni boca — SOLO la masa lisa y la
            // bruma, MÁS DENSA (×1.35): la tinta es ciega, va a lo suyo.
            // (La boca procedural ya murió en v6.50.68 — solo quedaban
            // estos ojos.)
            Vector2 objetivo = presa != null && presa.active
                ? presa.Center
                : dueño.MountedCenter + Projectile.velocity * 30f;
            float presencia = fase == FASE_EMERGER ? LibreriaDeSombras.DeGolpe(t / 26f) : 1f;
            // v6.152 — LOS OJOS MURIERON EN LA SOMBRA ORIGINAL (la
            //     letra: «quita los ojo y colmillos… dejando un
            //     tentaculo negro completo»): ya NO hay ojos en NINGÚN
            //     modo — la sombra es TINTA CIEGA de punta a punta.
            //     En su lugar: la bruma densa que respiraba la tinta
            //     (ahora es de TODOS los modos — la página exhala).
            LibreriaDeSombras.BrumaColumna(col, 40f, 0.50f * disipa, tiempo, semilla + 41, 10);

            // === v6.50.68 — LA CABEZA ES BRUMA (la boca procedural RETIRADA
            // por la letra del usuario): TODO lo que era boca ahora vive EN LA
            // PUNTA REAL de la columna — cabeza y tentáculo son EL MISMO
            // CUERPO por construcción, jamás vuelve a haber separación ===
            Vector2 punta = col[col.Length - 1];
            Vector2 rumbo = (col[col.Length - 1] - col[Math.Max(col.Length - 4, 0)])
                .SafeNormalize(Projectile.rotation.ToRotationVector2());

            // v6.153 — LAS SOMBRAS CONCENTRADAS SE VEN (la letra: «que
            // se vea reflejado siempre que la use»): cada sombra gastada
            // sobre ESTA presa es UN HILO NEGRO más apretándola — nacen
            // del libro, orbitan la presa y aprietan al ritmo del
            // drenaje. El festín concentrado ES visible desde el cielo.
            int sombras = (int)Projectile.localAI[0];
            if (sombras > 0 && presa != null && presa.active && presa.life > 0)
            {
                for (int s = 0; s < sombras; s++)
                {
                    // v6.154 — CADA HILO, SU MOMENTO (la manada): fase
                    // propia por hilo — el tiempo de cada uno nace
                    // desfasado (s·0.7 + la identidad de la instancia):
                    // NO es una sola onda, son TANTAS como sombras, cada
                    // una apretando en SU instante.
                    float tS = tiempo + s * 0.7f + (Projectile.whoAmI % 53) * 0.37f
                        + MathF.Sin(tiempo * 0.5f + s * 2.3f) * 0.3f;
                    float angS = tS * (0.8f + 0.12f * (s % 3)) + s * MathHelper.TwoPi / Math.Max(1, sombras);
                    float radS = 46f + 12f * MathF.Sin(tS * 3f + s * 1.7f);
                    Vector2 anclaS = presa.Center + angS.ToRotationVector2() * radS;
                    Vector2[] colS = LibreriaDeSombras.ColumnaViva(raiz, anclaS, tS,
                        semilla + s * 37, 12, 0.18f, gancho: 0.6f);
                    LibreriaDeSombras.Masa(colS, 5f, 8f, 0.55f, semilla + s * 37, tS,
                        grosorCentro: 18f, lisa: true);
                }
            }

            if (fase == FASE_MORDISCO && presa != null && presa.active)
            {
                // EL DEVORADOR — la masa de bruma negra y espesa que CUBRE
                // LA TOTALIDAD del jefe, NACE del tentáculo y TRAGA con
                // pulso (las almas vuelven por el cuerpo)
                float hambre = MathHelper.Clamp(t / 26f, 0f, 1f);
                LibreriaDeSombras.Devorador(punta, presa, hambre, disipa, tiempo, semilla, col);

                // v6.152 — LA HERIDA ROJA MURIÓ (la letra: «tambien vi
                //     que tiene lineas rojas, quitalas tambien dejando
                //     un tentaculo negro completo»): la digestión ya no
                //     ARDE en rojo — la punta bruma NEGRA sobre el
                //     devorado (la cena es discreta).
                LibreriaDeSombras.CabezaDeBruma(punta, rumbo, 0.85f * disipa, disipa, tiempo, semilla + 13);
            }
            else
            {
                // LA CABEZA DE BRUMA — la punta disuelta en humo que respira
                // hacia la presa (el capullo al emerger, la nariz al cazar)
                float vigor = fase switch
                {
                    FASE_EMERGER => 0.35f + 0.55f * LibreriaDeSombras.DeGolpe(t / 26f),
                    FASE_CAZA => 0.85f + 0.15f * MathF.Sin(tiempo * 8f),
                    _ => 0.5f * disipa,
                };
                LibreriaDeSombras.CabezaDeBruma(punta, rumbo, vigor * disipa, disipa, tiempo, semilla);

                // v6.50.71 — MÁS BRUMA JUSTO EN LA PUNTA (la letra del
                // usuario): la punta que toca al enemigo exhala SU PROPIA
                // nube — más densa que la del cuerpo (el punto de
                // contacto HUMEA: es donde la página MUERDE)
                LibreriaDeSombras.Bruma(punta, 40f, 0.5f * disipa, tiempo, semilla + 31,
                    new Vector2(MathF.Sin(tiempo * 0.9f) * 10f, -14f));
            }
        }

        /// <summary>Los puntos con que se viste la tira de página (16 tramos:
        /// en una caza larga la banda de papel no se estira).</summary>
        private const int NodosTira = 17;
        private readonly Vector2[] _tira = new Vector2[NodosTira];

        /// <summary>La edad de dibujo de la sombra del portador, en PASOS de
        /// IA (3 por tick): las fases de la caza ponen ai[2] a cero y no
        /// sirven como reloj de nacimiento.</summary>
        private int _edadDibujo;

        /// <summary>v6.195 (T2) — LA SOMBRA DEL PORTADOR (la letra: salen del
        /// jugador, es algo especial, distinto de las sombras de página del
        /// grimorio). Se dibuja como lo que ES: el cuerpo de tinta del arma
        /// (la columna viva que caza desde el cuerpo del portador) vestido
        /// con LA TIRA DE PÁGINA de la v6.192 — la sombra de página de
        /// verdad, con su sombra de tinta, su filo violeta que ARDE al
        /// morder y su garra de tres picos de papel. La disciplina de lotes
        /// es la de la casa: los cuerpos abren y cierran los suyos, la tira
        /// termina con RestaurarLoteVanilla y el PreDraw reabrirá el lote
        /// vanilla.</summary>
        private void DibujarSombraDelPortador(float tiempo, int semilla, Vector2 raiz, NPC presa, byte fase, float t)
        {
            _edadDibujo++;
            float nace = MathHelper.Clamp(_edadDibujo / 30f, 0f, 1f);           // 10 ticks
            // timeLeft baja UNO por paso de IA: 135 pasos = 45 ticks de fundido
            float muere = MathHelper.Clamp(Projectile.timeLeft / 135f, 0f, 1f);
            float disipa = fase == FASE_DISIPAR ? MathHelper.Clamp(1f - t / 44f, 0f, 1f) : 1f;
            float alfa = nace * muere * disipa;
            if (alfa <= 0.02f) return;

            float tiempoPropio = tiempo + (Projectile.whoAmI % 97) * 0.83f
                + MathF.Sin(tiempo * 0.31f + Projectile.whoAmI) * 0.45f;
            Vector2[] col = LibreriaDeSombras.ColumnaViva(raiz, Projectile.Center, tiempoPropio, semilla, 20, 0.24f, gancho: 0.5f);
            int ultimo = col.Length - 1;

            // === (1) EL CUERPO DE TINTA — el mismo del arma (la referencia) ===
            LibreriaDeSombras.Masa(col, 9f, 13f, 0.95f * alfa, semilla, tiempo, grosorCentro: 44f, lisa: true);
            LibreriaDeSombras.BrumaColumna(col, 46f, 0.62f * alfa, tiempo, semilla, 16);
            LibreriaDeSombras.BrumaColumna(col, 30f, 0.46f * alfa, tiempo, semilla + 97, 12);

            // === (2) LA PÁGINA QUE LA VISTE — muestreada sobre la columna ===
            for (int k = 0; k < NodosTira; k++)
                _tira[k] = col[k * ultimo / (NodosTira - 1)];
            DibujarTiraDePagina(_tira, alfa, fase == FASE_MORDISCO ? 1f : 0f, _edadDibujo / 3f, tiempo, semilla);

            // === (3) LA PUNTA — la cabeza de bruma (y el devorador en la mordida) ===
            Vector2 punta = col[ultimo];
            Vector2 rumbo = (col[ultimo] - col[Math.Max(ultimo - 3, 0)]).SafeNormalize(Projectile.rotation.ToRotationVector2());
            float vigor = fase switch
            {
                FASE_EMERGER => 0.35f + 0.55f * LibreriaDeSombras.DeGolpe(t / 26f),
                FASE_CAZA => 0.85f + 0.15f * MathF.Sin(tiempo * 8f),
                _ => 0.5f * disipa,
            };
            if (fase == FASE_MORDISCO && presa != null && presa.active)
                LibreriaDeSombras.Devorador(punta, presa, MathHelper.Clamp(t / 26f, 0f, 1f), disipa, tiempo, semilla, col);
            LibreriaDeSombras.CabezaDeBruma(punta, rumbo, vigor * alfa, alfa, tiempo, semilla);
            LibreriaDeSombras.Bruma(punta, 40f, 0.5f * alfa, tiempo, semilla + 31,
                new Vector2(MathF.Sin(tiempo * 0.9f) * 10f, -14f));
        }

        /// <summary>v6.192 (T1) — EL BRAZO ES UNA PÁGINA (la letra: «esas
        /// Sombras 119/120, deben ser sombras de la pagina»). No es tinta
        /// genérica de cápsulas: es LA TIRA DE PÁGINA arrancada del grimorio
        /// — papel pergamino con su borde RASGADO (TiraPagina.png: 8 bandas
        /// con su desgarro propio, la escritura violeta del libro y manchas
        /// de haber vivido), la SOMBRA de tinta que el papel proyecta (lote
        /// alfa: el papel y su sombra son EL MISMO brazo — por eso es una
        /// SOMBRA de página) y la punta rasgada en TRES PICOS de papel (la
        /// garra es el desgarro, no hueso). La escritura CORRE por la tira.
        /// v6.195 (T2) — recibe los PUNTOS ya resueltos (la columna de caza
        /// de la sombra del portador): ya no lee la cadena del
        /// brazo-octopus.</summary>
        private void DibujarTiraDePagina(Vector2[] nodo, float alfa, float latigo, float edadTicks, float tiempo, int semilla)
        {
            int nodos = nodo.Length;
            Vector2 punta = nodo[nodos - 1];
            Vector2 rumbo = (nodo[nodos - 1] - nodo[Math.Max(nodos - 3, 0)]).SafeNormalize(Vector2.UnitX);

            // LA TEXTURA DE LA PÁGINA (cacheada por Efectos.Recursos.Tex)
            Texture2D papel = Efectos.Recursos.Tex("AethonModPrueba/Content/Effects/Procedural/TiraPagina");
            // v6.197 — LA SOMBRA DEL DESPERTAR ES NEGRA (la letra: «no
            // deben ser blancas, deben ser negras iguales al arma sombra
            // de la pagina»): la TiraPagina es clara (171,164,183 — se lee
            // BLANCA); cuando la sombra nace del JUGADOR (DeDespertar,
            // 119/120) el tinte del papel pasa por el NEGRO de tinta de la
            // casa — la página se vuelve TINTA: la humanidad ya no está.
            Color tintePagina = DeDespertar
                ? new Color(16, 10, 22)      // el negro-violeta de la tinta
                : Color.White;               // el pergamino de siempre
            if (papel == null)
            {
                DibujarBrazoTintaVieja(nodo, alfa, latigo);
                return;
            }

            // === (1) LA SOMBRA DE LA PÁGINA — lote ALFA: la tinta que el
            //     papel PROYECTA, desplazada del cuerpo (una página tiene
            //     sombra — es lo que la lee como papel y no como tira plana)
            Color sombraTinta = LibreriaDeSombras.Alfa(LibreriaDeSombras.HumoNegro, 0.62f * alfa);
            Vector2 despl = new Vector2(5f, 7f);   // la sombra cae abajo-derecha (la luz del mundo interior)
            VFXCore.Begin();
            for (int k = 1; k < nodos; k++)
            {
                float f = k / (float)(nodos - 1);
                float grosor = MathHelper.Lerp(15f, 5f, f) + 5f;
                VFXCore.Line(nodo[k - 1] + despl, nodo[k] + despl, sombraTinta, grosor * 1.5f);
            }
            VFXCore.FlushAlpha();

            // === (2) LA TIRA DE PAPEL — lote ALFA con QuadSrc: cada
            //     segmento muestrea SU banda de TiraPagina (8 bandas: el
            //     desgarro es DISTINTO en cada tramo). El renglón VIAJA:
            //     la banda avanza 1/8 cada 40 t (la escritura CORRE por la
            //     tira, como si la página se leyera sola). ===
            int correrBanda = (int)(edadTicks / 40f) % 8;
            VFXCore.Begin();
            for (int k = 1; k < nodos; k++)
            {
                Vector2 a = nodo[k - 1], b = nodo[k];
                float lenSeg = Vector2.Distance(a, b);
                float f = k / (float)(nodos - 1);
                float ancho = MathHelper.Lerp(26f, 13f, f) * (1f + 0.18f * latigo);
                int banda = ((k + correrBanda) % 8 + 8) % 8;
                Rectangle src = new Rectangle(banda * 32, 0, 32, 64);
                Color tintePapel = LibreriaDeSombras.Alfa(tintePagina, alfa);
                VFXCore.QuadSrc((a + b) * 0.5f, tintePapel, new Vector2(lenSeg, ancho),
                    (b - a).ToRotation(), papel, src);
                // LA JUNTA: un parche de la MISMA banda tapa la costura
                VFXCore.Quad(b, tintePapel, new Vector2(ancho * 0.7f, ancho),
                    (b - a).ToRotation(), papel);
            }
            VFXCore.FlushAlpha();

            // === (3) EL FILO DE TINTA — lote ADITIVO: el borde violeta fino
            //     del papel que ARDE al morder (la letra del grimorio se
            //     enciende cuando la sombra muerde) ===
            float brillo = 1f + 0.8f * latigo;
            Color halo = LibreriaDeSombras.Alfa(LibreriaDeSombras.Violeta, 0.24f * brillo * alfa);
            Color viva = LibreriaDeSombras.Alfa(LibreriaDeSombras.Violeta, 0.62f * brillo * alfa);
            VFXCore.Begin();
            for (int k = 1; k < nodos; k++)
            {
                float f = k / (float)(nodos - 1);
                VFXCore.Line(nodo[k - 1], nodo[k], halo, MathHelper.Lerp(30f, 14f, f) * (1f + 0.35f * latigo));
                VFXCore.Line(nodo[k - 1], nodo[k], viva, MathHelper.Lerp(3f, 1.6f, f));
            }
            VFXCore.FlushAdditive();

            // === (4) LA GARRA DE PAPEL RASGADO — el desgarro de la punta:
            //     TRES picos de papel (no hueso) que se abren y cierran
            //     (la página se rasga al morder) ===
            float abre = 0.5f + 0.12f * MathF.Sin(tiempo * 3.1f + VFXCore.Hash01(semilla, 1, 9) * 6.28f);
            float[] largoPua = { 20f, 30f, 20f };
            VFXCore.Begin();
            for (int p = 0; p < 3; p++)
            {
                Vector2 pua = punta + rumbo.RotatedBy((p - 1) * abre) * largoPua[p];
                Vector2 mid = (punta + pua) * 0.5f;
                float len = Vector2.Distance(punta, pua);
                Rectangle srcP = new Rectangle((((p * 3 + 2) % 8) + 8) % 8 * 32, 0, 32, 64);
                VFXCore.QuadSrc(mid, LibreriaDeSombras.Alfa(tintePagina, 0.95f * alfa),
                    new Vector2(len * 1.15f, 7f), (pua - punta).ToRotation(), papel, srcP);
            }
            VFXCore.FlushAlpha();

            // === (5) LOS ADITIVOS DE LA PUNTA — lote aditivo directo: el
            //     filo de las púas y la salpicadura de tinta del desgarro ===
            VFXCore.AbrirAdditive();
            for (int p = 0; p < 3; p++)
            {
                Vector2 pua = punta + rumbo.RotatedBy((p - 1) * abre) * largoPua[p];
                VFXCore.Line(punta, pua, halo, 9f);
                VFXCore.Line(punta, pua, viva, 1.8f);
            }
            VFXCore.RestaurarLoteVanilla();   // R49: Cerrar + Reabrir — jamás un End a mano
        }

        /// <summary>v6.192 (T1) — EL RESPALDO DE TINTA: si la textura de la
        /// página no cargara (vive en el .tmod: no debería pasar), el brazo
        /// cae al dibujo de tinta de la v6.191 — el brazo NUNCA desaparece.
        /// Mismo lote alfa + aditivo, sin textura. v6.195 (T2): dibuja los
        /// puntos que recibe (la columna de caza).</summary>
        private void DibujarBrazoTintaVieja(Vector2[] nodo, float alfa, float latigo)
        {
            int nodos = nodo.Length;
            Color tinta = LibreriaDeSombras.Alfa(LibreriaDeSombras.HumoNegro, 0.95f * alfa);
            VFXCore.Begin();
            for (int k = 1; k < nodos; k++)
            {
                float f = k / (float)(nodos - 1);
                float grosor = MathHelper.Lerp(15f, 5f, f) + 5f;
                VFXCore.Line(nodo[k - 1], nodo[k], tinta, grosor);
                VFXCore.Quad(nodo[k], tinta, grosor);
            }
            VFXCore.FlushAlpha();
            float brillo = 1f + 0.8f * latigo;
            Color halo = LibreriaDeSombras.Alfa(LibreriaDeSombras.Violeta, 0.24f * brillo * alfa);
            Color viva = LibreriaDeSombras.Alfa(LibreriaDeSombras.Violeta, 0.62f * brillo * alfa);
            VFXCore.Begin();
            for (int k = 1; k < nodos; k++)
            {
                float f = k / (float)(nodos - 1);
                VFXCore.Line(nodo[k - 1], nodo[k], halo, MathHelper.Lerp(28f, 12f, f) * (1f + 0.35f * latigo));
                VFXCore.Line(nodo[k - 1], nodo[k], viva, MathHelper.Lerp(4f, 2f, f));
            }
            VFXCore.FlushAdditive();
        }

        private static void Sonar(Terraria.Audio.SoundStyle estilo, Vector2 pos)
        {
            try { Terraria.Audio.SoundEngine.PlaySound(estilo, pos); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SombraPaginaProyectil", exRegistro); }
        }
    }
}
