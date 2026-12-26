using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using AethonModPrueba.Content.VFX;
using AethonModPrueba.Content.Effects;

namespace AethonModPrueba.Content.Projectiles.Cosmic
{
    /// <summary>
    /// v5.97 — UNA SOLA EXPLOSIÓN FINAL (petición del usuario: “el sol y el
    /// agujero negro tienen dos, digamos explosiones al terminar, solo deben
    /// tener una donde suceda todo. Los anillos RGB del agujero negro quedan
    /// mal, lo mejor es un anillo de lente gravitacional”):
    ///   - AGUJERO NEGRO: la explosión YA NO es la onda cromática RGB + el
    ///     anillo de Einstein al final — ES EL ANILLO DE EINSTEIN MISMO: una
    ///     única onda StyleEinstein con el daño COMPLETO del agujero, con el
    ///     FLASH DE LIBERACIÓN en el centro (la luz del colapso escapando,
    ///     dibujado por la propia onda durante sus primeros ticks) y las
    ///     franjas R/B sutiles del lente. Nada de RGB fuerte, nada de segunda
    ///     explosión: TODO sucede dentro del anillo de lente gravitacional.
    ///   - SOL: la explosión ya no son 3 ondas de fuego + 1 onda de lente —
    ///     es UNA SOLA onda StyleNova: el frente de espaciotiempo QUE LLEVA
    ///     EL FUEGO — triple anillo ardiente (FireRing) + frente fino blanco
    ///     + aberración CÁLIDA (oro/exterior, brasa/interior — nada de RGB:
    ///     la nova dispersa luz de FUEGO) — registrada como fuente del
    ///     SistemaLenteDeAgujeroNegro → el fondo se curva a su paso. Daño de la nova
    ///     COMPLETO en la banda + quemadura 10 s.
    ///   - OJO DEL VACÍO: su GRITO también se unificó — el desgarro (anillo
    ///     de Einstein carmesí) ES el grito: una sola onda con el daño del
    ///     colapso COMPLETO (la vieja pareja cromática-inversa + anillo se
    ///     eliminó).
    ///
    /// v5.96 — ESTILO 4: EL ANILLO DE EINSTEIN + EL CAMPO DE FUERZA SE VA.
    /// Petición del usuario: “creo que es mejor que quites el campo de fuerza
    /// de las columnas, se ve mejor si eso. En su lugar, al final de las
    /// explosiones debe crear un lente gravitacional en forma de anillo que se
    /// expanda”. (1) La burbuja Perlin/ForceField vanilla que cabalgaba la onda
    /// cromática se ELIMINÓ por completo (textura, shader, bloque de dibujado y
    /// el localAI[0] que pasaba el radio del escudo). (2) En su lugar: cuando
    /// la onda cromática del agujero TERMINA de expandirse (el final de la
    /// explosión), engendra una onda StyleEinstein — un anillo de lente
    /// gravitacional PURO: frente fino blanco incandescente, franjas R/B
    /// juntas (1.8%), halo interior pálido, imagen secundaria tenue — que se
    /// expande MÁS RÁPIDO que la materia (26 px/tick, expansión casi lineal)
    /// y curva el FONDO del juego a su paso (fuente del SistemaLenteDeAgujeroNegro
    /// con radio que abraza al anillo). Daña con banda fina (0.88-1.06·frente)
    /// + ShadowFlame. (v5.97: ya no nace “al final” — ES la explosión.)
    ///
    /// v5.95 — LLEGA EL ESTILO 3 (ONDA DE LENTE): onda expansiva creada CON
    /// LENTE gravitacional y una LIGERA distorsión cromática RGB (petición del
    /// usuario: "en ambas explosiones del sol y agujero negro también debe
    /// haber una onda expansiva creada con lente gravitacional que tenga una
    /// ligera distorsión cromática en rgb"). La lanza el sol al explotar (y la
    /// cromática del agujero ya cumplía ese papel: lente + franjas R/G/B).
    ///
    /// v5.95 — FIX CRÍTICO DEL ERROR DEL AGUJERO NEGRO (IndexOutOfRange en el
    /// client.log): v5.94 guardaba el radio de la burbuja de destrucción en
    /// `Projectile.ai[3]`, pero el array `ai` de tModLoader SOLO TIENE 3
    /// RANURAS (índices 0-2) → IndexOutOfRangeException en BlackHoleProjectile.
    /// OnKill (escritura) y en DrawWaveVisual (lectura) — la burbuja del campo
    /// de fuerza JAMÁS llegó a dibujarse y el OnKill abortó antes de los
    /// sonidos/dusts/temblor. Ahora el radio viaja en `localAI[0]` (visual de
    /// cliente: lo fija el OnKill del agujero en la misma máquina) con fallback
    /// DETERMINISTA derivado del radio máximo sincronizado (ai[2]×0.22).
    /// (v5.96: todo este mecanismo quedó obsoleto — la burbuja ya no existe.)
    ///
    /// v5.95 — EL CAMPO DE FUERZA ES LA ONDA EXPANSIVA: la burbuja Perlin/
    /// ForceField VANILLA ya no es un escudo estático en vida — ES el cuerpo de
    /// la onda: parte del radio del escudo al morir y CABALGA el frente de la
    /// onda expandiéndose con él mientras se desvanece (petición del usuario:
    /// "el campo de fuerza debe ser usado como onda expansiva").
    ///
    /// v5.94 — LA ONDA CROMÁTICA ES EL ESCUDO DESTRUIDO: además de las
    /// franjas R/G/B de aberración, la onda dibuja la BURBUJA de ruido Perlin
    /// con el shader ForceField VANILLA de Terraria (el mismo de las Columnas
    /// Lunares) con los parámetros EXACTOS de la animación de destrucción del
    /// escudo del juego. (v5.96: burbuja eliminada — ver arriba.)
    /// Radios: ondas de fuego del sol 240/300/360, cromática 420, lente 400,
    /// anillo de Einstein 520.
    ///
    /// OndaDeChoqueCosmicaProyectil — onda expansiva con daño real por frente de onda.
    ///
    /// v5.92 — FIX del error del sol: "Begin has been called before calling
    /// End" (InvalidOperationException en PreDraw). Causa raíz: las ondas de
    /// fuego del sol nacen con retardo escalonado (edades -8/-16); en el tick
    /// EXACTO en que el retardo expira (edad 0) el frente mide 0 px y
    /// DrawWaveVisual devolvía SIN tocar el spriteBatch — pero el PreDraw
    /// restauraba el batch con un Begin INCONDICIONAL, re-abriendo el batch
    /// del juego YA ABIERTO. La excepción abortaba el dibujado de TODOS los
    /// proyectiles del frame (2 "Excepción silenciosa" por explosión del sol
    /// en el client.log). FIX: DrawWaveVisual ahora devuelve si tomó el batch
    /// (false = no lo tocó / true = lo dejó CERRADO) y el PreDraw solo
    /// restaura cuando corresponde.
    ///
    /// v5.88 — Fix del MissingResourceException: textura propia añadida
    /// (InvisiblePixel 1x1 — el dibujado es 100% manual vía DrawWaveVisual)
    /// y NewInstance con array de golpes fresco por onda.
    ///
    /// v5.90 — Los frentes de onda del arsenal cósmico:
    ///
    ///   ESTILO 0 — ONDA CROMÁTICA (LA explosión final del agujero negro):
    ///     Anillo RGB (aberración cromática real: los canales R/G/B se separan
    ///     radialmente) que se expande desde el centro. Se registra como fuente
    ///     del SistemaLenteDeAgujeroNegro → el FONDO del juego se distorsiona a su paso
    ///     ("distorsiona un poco"). Desde la v5.90 es la ÚNICA onda del agujero:
    ///     nace en OnKill (cuando el agujero termina de evaporarse) con el daño
    ///     COMPLETO del proyectil.
    ///     v5.91 — Daña A MEDIDA QUE AVANZA: cada NPC dentro de la BANDA del
    ///     frente recibe daño cada 0.1 s (6 ticks) mientras la onda lo barre.
    ///     v5.91 — TRANSPARENTE: los anillos RGB bajaron de alpha 230 → 140 y
    ///     el núcleo blanco de 150 → 95 (petición del usuario).
    ///
    ///   ESTILO 1 — ONDA CROMÁTICA INVERSA (LEGADO, sin uso desde v5.90):
    ///     Nace en el radio máximo y CONVERGE hacia el centro (el frente barre
    ///     el daño hacia dentro). El desfase de color está invertido (azul por
    ///     delante de rojo) y también distorsiona el fondo al pasar. Conservada
    ///     como parte del arsenal por si un arma futura la invoca (las 3 ondas
    ///     inversas de la implosión v5.86 se eliminaron a petición del usuario).
    ///
    ///   ESTILO 2 — ONDA DE FUEGO (nova final del sol / BastonDeSupernova):
    ///     Triple anillo ardiente (rojo/naranja/amarillo) + llamas a lo largo
    ///     del frente. v5.91 — Daña A MEDIDA QUE AVANZA cada 0.1 s (6 ticks)
    ///     mientras el frente barre al enemigo, y aplica QUEMADURA de 10 s
    ///     (OnFire, 600 ticks — antes 5 s) a cada golpe.
    ///
    ///   ESTILO 3 — ONDA DE LENTE (LEGADO desde v5.97 — sustituida por la
    ///     StyleNova del sol): anillo blanco tenue + franjas R/G/B LIGERAS
    ///     (×0.65); fuente del sistema de lente → curva el fondo a su paso.
    ///     Conservada como estilo disponible para armas futuras.
    ///
    ///   ESTILO 4 — ANILLO DE EINSTEIN (v5.96 → LA explosión del agujero en
    ///     v5.97): frente fino blanco incandescente + franjas R/B al 1.8% +
    ///     halo interior pálido + imagen secundaria + FLASH DE LIBERACIÓN en
    ///     el centro durante los primeros ticks. Banda de daño fina
    ///     (0.88-1.06·frente) con ShadowFlame. Expansión casi lineal a 26
    ///     px/tick (radio 520). El OJO DEL VACÍO también muere con este anillo
    ///     (su GRITO es el desgarro).
    ///
    ///   ESTILO 5 — ONDA NOVA DE LENTE (v5.97 — LA explosión del sol):
    ///     la UNICA onda de la muerte del sol: el frente de espaciotiempo
    ///     LLEVA EL FUEGO — triple anillo ardiente (FireRing) + frente fino
    ///     blanco + aberración CÁLIDA (oro por fuera, brasa por dentro) +
    ///     fuente del SistemaLenteDeAgujeroNegro (curva el fondo). Daño de la nova
    ///     COMPLETO en la banda 0.72-1.02·frente cada 0.1 s + quemadura 10 s.
    ///
    /// Campos AI:
    ///   ai[0] = edad (negativa = retardo escalonado aún activo)
    ///   ai[1] = estilo (0 cromática / 1 cromática inversa / 2 fuego)
    ///   ai[2] = radio máximo en píxeles
    ///   duración = derivada del radio (maxR/20 ticks ≈ frente de ~40 px/tick)
    ///   (la API de NewProjectile solo acepta 3 slots de ai: la duración se
    ///   deriva de forma determinista para que todas las máquinas coincidan)
    ///
    /// RENDER: los estilos 0/1/3/4/5 se dibujan ENCIMA de la lente gravitacional
    /// (el SistemaLenteDeAgujeroNegro los pinta tras compositar la distorsión), de
    /// modo que la lente nunca deforma sus propios anillos. El estilo 2 se
    /// dibuja en el pase normal del mundo (legado — desde v5.97 nada lo invoca).
    /// </summary>
    public class OndaDeChoqueCosmicaProyectil : ModProjectile
    {
        /// <summary>Estilo: onda cromática expansiva.</summary>
        public const float StyleChromatic = 0f;

        /// <summary>Estilo: onda cromática inversa (convergente).</summary>
        public const float StyleChromaticInverse = 1f;

        /// <summary>Estilo: onda de fuego (con quemadura).</summary>
        public const float StyleFire = 2f;

        /// <summary>
        /// v5.95 — Estilo: ONDA DE LENTE gravitacional (explosión del sol).
        /// Franjas R/G/B LIGERAS (separación ×0.65 de la cromática) + anillo
        /// blanco tenue en el frente; se registra como fuente del
        /// SistemaLenteDeAgujeroNegro → el FONDO del juego se curva a su paso.
        /// </summary>
        public const float StyleLens = 3f;

        /// <summary>
        /// v5.96 — Estilo: ANILLO DE EINSTEIN. Petición del usuario: “en cuanto
        /// al agujero negro… quita el campo de fuerza de las columnas… en su
        /// lugar, al final de las explosiones debe crear un lente gravitacional
        /// en forma de anillo que se expanda”. La onda cromática del agujero, AL
        /// TERMINAR de expandirse (final de la explosión), engendra este anillo:
        /// un frente FINO y brillante (la luz de todo lo que había detrás, doblada
        /// en un círculo perfecto) con franjas R/G/B MUY juntas (la imagen
        /// lensada se dispersa en su borde), registrado como fuente del
        /// SistemaLenteDeAgujeroNegro → EL FONDO del juego se curva a su paso. El
        /// ForceField vanilla (burbuja Perlin de las Columnas) se ELIMINÓ de la
        /// onda cromática: el anillo de Einstein lo sustituye.
        /// v5.97 — YA NO NACE “AL FINAL”: ES LA EXPLOSIÓN MISMA (petición del
        /// usuario: “solo deben tener una [explosión] donde suceda todo. Los
        /// anillos RGB del agujero negro quedan mal, lo mejor es un anillo de
        /// lente gravitacional”) — el OnKill del agujero lo invoca directamente
        /// con el daño COMPLETO, y la propia onda dibuja además el FLASH DE
        /// LIBERACIÓN central durante sus primeros ticks (la luz del colapso
        /// escapando). El GRITO del Ojo del Vacío es también este anillo (el
        /// desgarro de la realidad).
        /// </summary>
        public const float StyleEinstein = 4f;

        /// <summary>
        /// v5.97 — Estilo: ONDA NOVA DE LENTE (LA explosión del sol). Petición
        /// del usuario: “el sol y el agujero negro tienen dos, digamos
        /// explosiones al terminar, solo deben tener una donde suceda todo”.
        /// La muerte del sol ya no suelta 3 ondas de fuego + 1 onda de lente:
        /// suelta ESTA — un único frente de espaciotiempo que LLEVA EL FUEGO:
        /// triple anillo ardiente (FireRing con su color propio) + frente fino
        /// blanco de choque + aberración CÁLIDA (oro por fuera, brasa por
        /// dentro — la nova dispersa LUZ DE FUEGO, no RGB). Fuente del
        /// SistemaLenteDeAgujeroNegro → el fondo del juego se curva a su paso. Daño
        /// de la nova COMPLETO en la banda + quemadura de 10 s.
        /// </summary>
        public const float StyleNova = 5f;

        /// <summary>
        /// v5.91 — Intervalo de daño por tick: 6 ticks = 0.1 segundos EXACTOS
        /// (petición del usuario: "daño en area y daño por cada 0.1 segundo").
        /// v6.50 — el golpe va por GolpeMotor (el cauce del motor) en modo
        /// bala (sin i-frames del NPC): cada tick de la banda registra su
        /// propio golpe limpio.
        /// </summary>
        private const int DamageTickInterval = 6;

        /// <summary>
        /// v5.91 — Próximo tick (edad de la onda) en el que cada NPC puede
        /// volver a recibir daño: mientras el frente de la onda lo BARRA, el
        /// enemigo recibe daño cada 0.1 s (antes era UN solo golpe por NPC en
        /// toda la vida de la onda — v5.90 usaba un bool[] de "ya golpeado").
        /// tML crea cada proyectil clonando el prototipo (MemberwiseClone):
        /// un array inicializado en el campo se COMPARTIRÍA entre todas las
        /// ondas simultáneas del mismo tipo. NewInstance le da a cada onda su
        /// propio array fresco.
        /// </summary>
        private int[] _nextHitAt = new int[Main.maxNPCs];

        /// <summary>
        /// v5.88/v5.91 — Cada proyectil nuevo recibe un array FRESCO de cooldowns.
        /// Sin esto, MemberwiseClone haría que todas las ondas activas del
        /// mismo tipo compartieran el MISMO array (bug de daño en cascada).
        /// </summary>
        public override ModProjectile NewInstance(Projectile entity)
        {
            OndaDeChoqueCosmicaProyectil inst = (OndaDeChoqueCosmicaProyectil)base.NewInstance(entity);
            inst._nextHitAt = new int[Main.maxNPCs];
            return inst;
        }

        private float Age { get => Projectile.ai[0]; set => Projectile.ai[0] = value; }
        private float Style => Projectile.ai[1];
        private float MaxRadius => Projectile.ai[2];

        /// <summary>Duración derivada del radio: frente de ~40 px/tick de pico.</summary>
        private float Duration => DurationOf(MaxRadius, Style);

        public override void SetStaticDefaults()
        {
            Main.projFrames[Projectile.type] = 1;
        }

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.tileCollide = false;
            // Daño manual por frente de onda (GolpeMotor, v6.50): sin colisión vanilla.
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Magic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 90;
            Projectile.light = 0f;
            Projectile.alpha = 0;
            Projectile.aiStyle = -1;
            Projectile.ignoreWater = true;

            // tML reutiliza instancias clonadas del prototipo: además del
            // array fresco de NewInstance, se limpia por si el clon se recicla.
            Array.Clear(_nextHitAt, 0, _nextHitAt.Length);
        }

        public override bool? CanCutTiles() => false;
        public override bool? CanDamage() => false;

        // ================================================================
        //  AI — frente de onda, daño y soporte visual
        // ================================================================
        public override void AI()
        {
            try
            {
                float age = Age;
                Age += 1f;

                // Retardo escalonado (ondas en secuencia): invisible e inofensiva.
                if (age < 0f)
                    return;

                float progress = MathHelper.Clamp(age / Math.Max(Duration, 1f), 0f, 1f);
                float front = FrontRadius(age, Style, MaxRadius);

                // === DAÑO POR FRENTE DE ONDA — v6.50 — GolpeMotor (el
                //     cauce del motor: crítica real, varianza, on-hit y
                //     sync MP del propio motor) ===
                ApplyWaveDamage(front);

                // === SOPORTE VISUAL (solo cliente) ===
                if (Main.netMode != NetmodeID.Server)
                {
                    if (Style == StyleFire || Style == StyleNova)
                        SpawnFireFrontDusts(front, progress);
                    else
                        SpawnChromaticFrontSparks(front, progress);
                }

                // === LUZ ===
                float alpha = WaveAlpha(age, Math.Max(Duration, 1f));
                // v6.51.3 — LA NOVA YA NO LAVA EL BIOMA (la letra: «la
                // explosión del sol sigue cambiando la iluminación o el
                // filtro usado… modifica la explosion final del sol
                // runico»): la luz de la nova se ADOMA (1,8 → 1,0) para
                // que el fogonazo respire DENTRO del eclipse del festín y
                // no lo tiña de blanco un segundo entero. (La causa raíz
                // del filtro apagado — la lente — murió en
                // SistemaLenteDeAgujeroNegro: la nova ya no puede borrar el filtro.)
                if (Style == StyleFire || Style == StyleNova)
                    Lighting.AddLight(Projectile.Center,
                        new Vector3(1f, 0.55f, 0.2f) *
                        (Style == StyleNova ? 1.0f : 1.8f) * alpha);
                else if (Style == StyleLens)
                    // v5.95 — onda de lente del sol: luz cálida blanquecina.
                    Lighting.AddLight(Projectile.Center,
                        new Vector3(1f, 0.9f, 0.7f) * 1.1f * alpha);
                else if (Style == StyleEinstein)
                    // v5.96 — anillo de Einstein: luz pálida fría (la luz lensada).
                    Lighting.AddLight(Projectile.Center,
                        new Vector3(0.9f, 0.92f, 1f) * 1.4f * alpha);
                else
                    Lighting.AddLight(Projectile.Center,
                        new Vector3(0.6f, 0.5f, 1f) * 0.9f * alpha);

                // Frente completado → la onda se disipa.
                if (age >= Duration)
                {
                    // (v5.96: aquí la onda cromática engendraba el ANILLO DE
                    // EINSTEIN al terminar de expandirse. v5.97 — ELIMINADO:
                    // petición del usuario, “solo deben tener UNA explosión
                    // donde suceda todo” — el anillo de Einstein YA ES la
                    // explosión del agujero (lo invoca su OnKill directamente
                    // con el daño completo); la onda cromática RGB dejó de
                    // invocarse (“los anillos RGB del agujero negro quedan
                    // mal, lo mejor es un anillo de lente gravitacional”).)
                    Projectile.Kill();
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("OndaDeChoqueCosmicaProyectil", exRegistro); }
        }

        // ================================================================
        //  FRENTE DE ONDA (compartido con el sistema de lente)
        // ================================================================

        /// <summary>Radio del frente en píxeles, o -1 si aún retrasada/inactiva.</summary>
        public static float GetFrontRadius(Projectile p)
        {
            if (p == null || !p.active) return -1f;
            float age = p.ai[0];
            if (age < 0f) return -1f;
            return FrontRadius(age, p.ai[1], p.ai[2]);
        }

        /// <summary>Progreso 0..1 del frente (o -1 si retrasada).</summary>
        public static float GetProgress(Projectile p)
        {
            if (p == null || !p.active) return -1f;
            float age = p.ai[0];
            if (age < 0f) return -1f;
            return MathHelper.Clamp(age / DurationOf(p.ai[2], p.ai[1]), 0f, 1f);
        }

        /// <summary>Duración del frente derivada del radio máximo (determinista).
        /// v5.96 — el ANILLO DE EINSTEIN viaja MÁS RÁPIDO que las ondas de
        /// materia (26 px/tick de pico vs 20): es el ripple del espaciotiempo
        /// mismo, no la materia eyectada.</summary>
        private static float DurationOf(float maxR, float style = 0f)
        {
            float speed = style == StyleEinstein ? 26f : 20f;
            return Math.Max(maxR / speed, 10f);
        }

        private static float FrontRadius(float age, float style, float maxR)
        {
            float duration = DurationOf(maxR, style);
            float p = MathHelper.Clamp(age / duration, 0f, 1f);
            if (style == StyleChromaticInverse)
            {
                // Convergencia acelerada: nace en maxR y colapsa hacia el centro.
                return maxR * (1f - p * p);
            }
            if (style == StyleEinstein)
            {
                // v5.96 — ANILLO DE EINSTEIN: expansión CASI LINEAL (velocidad
                // constante — un ripple luminoso no frena: se diluye). El
                // leve ease inicial evita el salto brusco del primer frame.
                return maxR * MathHelper.Clamp(p * (1f - 0.12f * p), 0f, 1f);
            }
            // Expansión ease-out: arranque veloz, frenado al final.
            return maxR * (1f - (1f - p) * (1f - p));
        }

        /// <summary>Envolvente de alpha: aparición rápida + desvanecimiento final.</summary>
        private static float WaveAlpha(float age, float duration)
        {
            float fadeIn = Utils.GetLerpValue(0f, duration * 0.15f, age, true);
            float fadeOut = 1f - Utils.GetLerpValue(duration * 0.7f, duration, age, true);
            return Math.Min(fadeIn, fadeOut);
        }

        // ================================================================
        //  DAÑO — v5.91: el frente BARRA a los NPC dañando cada 0.1 s
        // ================================================================
        // La zona activa es la BANDA del anillo visible (el frente de la onda
        // "a medida que avanza"): cualquier enemigo dentro de ella recibe
        // daño de área cada DamageTickInterval ticks (0.1 s exactos). La onda
        // expansiva nace en el centro (radio 0) y barre hacia fuera → todo
        // el área del disco queda cubierta; la convergente barre hacia dentro.
        private void ApplyWaveDamage(float front)
        {
            // Banda de daño = grosor del anillo visible que avanza.
            float bandInner, bandOuter;
            if (Style == StyleEinstein)
            {
                // v5.96 — ANILLO DE EINSTEIN: banda FINA y pegada al frente —
                // el anillo es delgado (la luz lensada se concentra en un
                // círculo): solo daña lo que el borde del anillo TOCA.
                bandInner = front * 0.88f;
                bandOuter = front * 1.06f;
            }
            else if (Style == StyleNova)
            {
                // v5.97 — ONDA NOVA DE LENTE: banda ANCHA como la vieja onda
                // de fuego (el cuerpo ardiente del frente, 0.72-1.02·frente) —
                // la nova lleva el fuego y TODO sucede en esta única onda.
                bandInner = front * 0.72f;
                bandOuter = front * 1.02f;
            }
            else if (Style == StyleChromaticInverse)
            {
                // Convergente: el frente baja hacia el centro — la banda va
                // POR DELANTE del frente (entre el frente y el radio exterior).
                bandInner = front * 0.98f;
                bandOuter = front * 1.25f;
            }
            else
            {
                // Expansiva: la banda va POR DETRÁS del frente — coincide con
                // los anillos dibujados (front, 0.93·front, 0.86·front, 0.8·front
                // en fuego; fringe ±7 px en cromática) más un margen de barrido.
                bandInner = front * 0.72f;
                bandOuter = front * 1.02f;
            }
            if (bandOuter < 4f) return; // frente aún diminuto: nada que barrer

            int ageNow = (int)Age;
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                // Cooldown de 0.1 s por NPC: "daño por cada 0.1 segundo".
                if (ageNow < _nextHitAt[i]) continue;
                NPC npc = Main.npc[i];
                if (npc == null || !VFXCore.EsObjetivo(npc)) continue;

                float dist = (npc.Center - Projectile.Center).Length();
                if (dist < bandInner || dist > bandOuter) continue;
                _nextHitAt[i] = ageNow + DamageTickInterval;

                // El empuje del frente: hacia fuera en expansivas, hacia el
                // centro en la inversa (la implosión arrastra hacia dentro).
                // La DIRECCIÓN la computa el cauce del motor (v6.50).
                float knockBack;
                if (Style == StyleChromaticInverse)
                    knockBack = -4f;
                else
                    knockBack = (Style == StyleFire || Style == StyleNova) ? 5f : 6f;

                Content.Systems.GolpeMotor.Golpear(Projectile, npc, Projectile.damage, knockBack, true);

                // v5.96 — el anillo de Einstein aplica ShadowFlame (la luz
                // lensada quema el alma, no la carne). (Buff de servidor.)
                if (Style == StyleEinstein && Main.netMode != NetmodeID.MultiplayerClient)
                    npc.AddBuff(BuffID.ShadowFlame, 240);

                // La onda de fuego aplica QUEMADURA de 10 s (v5.91: era 5 s).
                // v5.97 — la ONDA NOVA también (es la nova del sol: una sola
                // explosión donde sucede TODO). (Buff de servidor.)
                if ((Style == StyleFire || Style == StyleNova) && Main.netMode != NetmodeID.MultiplayerClient)
                    npc.AddBuff(BuffID.OnFire, 600);
            }
        }

        // ================================================================
        //  DUSTS DE APOYO
        // ================================================================

        /// <summary>LLamas vivas a lo largo del frente de la onda de fuego.</summary>
        private void SpawnFireFrontDusts(float front, float progress)
        {
            int count = 4;
            for (int i = 0; i < count; i++)
            {
                float angle = Main.rand.NextFloat(0f, MathHelper.TwoPi);
                Vector2 pos = Projectile.Center + new Vector2(
                    (float)Math.Cos(angle) * front,
                    (float)Math.Sin(angle) * front);
                Vector2 vel = new Vector2(
                    (float)Math.Cos(angle) * Main.rand.NextFloat(1.5f, 3.5f),
                    (float)Math.Sin(angle) * Main.rand.NextFloat(1.5f, 3.5f));
                Color color = Main.rand.NextBool(2)
                    ? new Color(255, 170, 60)
                    : new Color(255, 100, 30);
                Dust d = Dust.NewDustPerfect(pos, DustID.GoldFlame, vel, 220, color, 1.2f);
                d.noGravity = true;
                d.fadeIn = 0f;
            }
        }

        /// <summary>Chispas blancas escasas sobre el frente cromático.</summary>
        private void SpawnChromaticFrontSparks(float front, float progress)
        {
            if (!Main.rand.NextBool(2)) return;
            float angle = Main.rand.NextFloat(0f, MathHelper.TwoPi);
            Vector2 pos = Projectile.Center + new Vector2(
                (float)Math.Cos(angle) * front,
                (float)Math.Sin(angle) * front);
            Dust d = Dust.NewDustPerfect(pos, DustID.Enchanted_Gold,
                Vector2.Zero, 200, new Color(230, 220, 255), 0.6f);
            d.noGravity = true;
            d.fadeIn = 0.2f;
        }

        // ================================================================
        //  RENDER
        // ================================================================
        public override bool PreDraw(ref Color lightColor)
        {
            // Retardo escalonado (ondas en secuencia): invisible e inofensiva.
            if (Age < 0f) return false;

            // Las ondas cromáticas, de lente, el anillo de Einstein y la nova
            // de lente los pinta el sistema de lente ENCIMA de la distorsión
            // (para que la lente no las deforme a ellas). Si la lente no está
            // activa, caemos al dibujado normal del mundo.
            if ((Style == StyleChromatic || Style == StyleChromaticInverse ||
                 Style == StyleLens || Style == StyleEinstein ||
                 Style == StyleNova) &&
                SistemaLenteDeAgujeroNegro.LensActive)
                return false;

            // v5.92 — FIX del error del sol ("Begin has been called before
            // calling End"): DrawWaveVisual SOLO toma el spriteBatch cuando
            // el frente ya es visible (front > 1 px). En el tick EXACTO en que
            // expira el retardo escalonado (edad 0 → frente 0 px) devolvía sin
            // tocar el batch, y el Begin de restauración INCONDICIONAL de la
            // v5.91 re-abría el batch del juego YA ABIERTO →
            // InvalidOperationException que abortaba el dibujado de TODOS los
            // proyectiles del frame ("Excepción silenciosa" ×2 por explosión
            // del sol: sus ondas de fuego nacen con retardos de -8 y -16
            // ticks; la onda cromática del agujero nace SIN retardo y por eso
            // nunca lo disparó). Ahora restauramos SOLO si la onda tomó el
            // batch (y lo dejó CERRADO); si no, el batch sigue exactamente
            // como tML lo dejó → nada que hacer.
            DrawWaveVisual(Projectile, true);

            // v6.50.11 — CURACIÓN con sonda: sustituye al restore condicional
            // v5.92 con la MISMA semántica sin contabilidad — si la onda no
            // tocó el lote (frente de 0 px), el lote sigue ABIERTO y la sonda
            // hace no-op; si lo tomó, se reabre vanilla. SIEMPRE válido.
            VFXCore.ReabrirLoteVanilla();
            return false;
        }

        /// <summary>
        /// Dibuja la onda completa (anillos con aberración cromática o triple
        /// anillo de fuego). Reutilizable desde el pase del mundo (PreDraw) y
        /// desde el pase posterior a la lente (SistemaLenteDeAgujeroNegro).
        /// <param name="endActiveBatch">true cuando existe un Begin del juego
        /// activo (pase del mundo); false en el hook de la lente (batch cerrado).</param>
        /// v5.92 — Ahora devuelve SI tomó el spriteBatch:
        ///   false = NO lo tocó (onda inactiva o frente aún invisible, p.ej.
        ///           edad 0 — el tick exacto en que expira el retardo
        ///           escalonado): el llamador NO debe restaurar nada;
        ///   true  = lo tomó y lo dejó CERRADO (End propio, o el defensivo
        ///           del catch): el llamador debe re-abrirlo con los
        ///           parámetros estándar de tML.
        /// (Antes devolvía void y el PreDraw restauraba el batch SIN SABER si
        /// esta función lo había tocado — la causa raíz del error del sol.)
        /// </summary>
        public static bool DrawWaveVisual(Projectile p, bool endActiveBatch)
        {
            try
            {
                if (p == null || !p.active || p.ai[0] < 0f) return false;

                float age = p.ai[0];
                float style = p.ai[1];
                float duration = DurationOf(p.ai[2], p.ai[1]);
                float front = FrontRadius(age, style, p.ai[2]);

                // v5.92 — Frente aún invisible (front <= 1 px): NO tocamos el
                // spriteBatch — el batch sigue exactamente como el llamador lo
                // dejó (abierto en el pase del mundo / cerrado en la lente).
                // Devolver void aquí dejaba el PreDraw creyendo que lo habíamos
                // cerrado → su Begin de restauración re-abría un batch YA
                // ABIERTO ("Begin has been called before calling End").
                if (front <= 1f) return false;

                float progress = MathHelper.Clamp(age / duration, 0f, 1f);
                float alpha = WaveAlpha(age, duration);

                // v5.94 — Texturas de ALTA CALIDAD (1024px): el Ring.png de
                // 64px se pixelaba al escalarlo al radio de la onda (hasta
                // 620px) y su anillo fino teñido se veía BLANCO plano.
                //   ring (fino)      — anillo blanco nítido (frentes de choque
                //                      y franjas de aberración cromática)
                //   fireRing         — llamas con COLOR propio (blanco-amarillo
                //                      → naranja → rojo en las puntas)
                //   softGlow         — halo radial suave (el glow del anillo
                //                      de Einstein, v5.96)
                Texture2D ring = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Effects/Procedural/Anillo").Value;
                Texture2D fireRing = ModContent.Request<Texture2D>(
                    "AethonModPrueba/Content/Effects/Procedural/AnilloDeFuego").Value;
                Vector2 drawPos = p.Center - Main.screenPosition;
                float ringUnit = ring.Width / 2f;
                float fireUnit = fireRing.Width / 2f;
                // El núcleo del Ring fino vive a 0.92 del radio de su textura:
                // factor de compensación para que un radio pedido R aparezca a R.
                float thinComp = 1f / 0.92f;

                // v6.50.11 — sonda: cierra el lote del juego SOLO si hay Begin
                // vivo (cero first-chance).
                if (endActiveBatch)
                    VFXCore.CerrarLoteSiAbierto();
                Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive,
                    SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone,
                    null, Main.GameViewMatrix.TransformationMatrix);

                if (style == StyleNova)
                {
                    // === v5.97 — ONDA NOVA DE LENTE (LA explosión del sol) ===
                    // Petición del usuario: “el sol y el agujero negro tienen
                    // dos, digamos explosiones al terminar, solo deben tener UNA
                    // donde suceda todo”. Un único frente de espaciotiempo QUE
                    // LLEVA EL FUEGO: el triple anillo ardiente de la vieja nova
                    // (FireRing con su color propio: núcleo blanco-amarillo →
                    // naranja → rojo) + el frente fino blanco de choque + la
                    // aberración CÁLIDA del lente (oro por fuera, brasa por
                    // dentro — la nova dispersa LUZ DE FUEGO, no RGB). El FONDO
                    // del mundo lo curva el SistemaLenteDeAgujeroNegro (fuente con
                    // radio de frente completo).
                    float fr = front * 0.03f * (1f - progress * 0.45f);

                    // Cuerpo ardiente: doble pasada de FireRing (profundidad).
                    DrawRing(fireRing, drawPos, front * 1.08f, fireUnit,
                        new Color(255, 255, 255, (byte)(alpha * 215f)));
                    DrawRing(fireRing, drawPos, front * 0.93f, fireUnit,
                        new Color(255, 225, 170, (byte)(alpha * 195f)));
                    // Frente fino blanco de choque caliente.
                    DrawRing(ring, drawPos, front * 0.97f * thinComp, ringUnit,
                        new Color(255, 250, 230, (byte)(alpha * 140f)));
                    // Aberración CÁLIDA del lente: oro por fuera, brasa dentro.
                    DrawRing(ring, drawPos, (front + fr) * thinComp, ringUnit,
                        new Color(255, 200, 90, (byte)(alpha * 110f)));
                    DrawRing(ring, drawPos, (front - fr) * thinComp, ringUnit,
                        new Color(255, 90, 50, (byte)(alpha * 110f)));
                }
                else if (style == StyleFire)
                {
                    // === ANILLO DE FUEGO (v5.93: FireRing.png con llamas reales) ===
                    // La textura trae el COLOR propio (núcleo blanco-amarillo
                    // incandescente → naranja → ROJO en las puntas de las
                    // lengüetas): dos pasadas de distinta escala dan cuerpo y
                    // profundidad, y el Ring fino blanco marca el frente de
                    // choque caliente. La FireRing lleva su núcleo a 0.80 del
                    // radio de la textura (fix del corte de borde) → las
                    // escalas ×1.08/×0.93 cubren la banda de daño 0.72-1.02·front.
                    DrawRing(fireRing, drawPos, front * 1.08f, fireUnit,
                        new Color(255, 255, 255, (byte)(alpha * 215f)));
                    DrawRing(fireRing, drawPos, front * 0.93f, fireUnit,
                        new Color(255, 225, 170, (byte)(alpha * 195f)));
                    DrawRing(ring, drawPos, front * 0.97f * thinComp, ringUnit,
                        new Color(255, 250, 230, (byte)(alpha * 140f)));
                }
                else if (style == StyleEinstein)
                {
                    // === v5.96 — ANILLO DE EINSTEIN (lente gravitacional) ===
                    // Petición del usuario: “al final de las explosiones debe
                    // crear un lente gravitacional en forma de anillo que se
                    // expanda”. La luz de todo lo que quedó detrás del colapso,
                    // doblada en un círculo perfecto: frente FINO y BLANCO
                    // incandescente (el anillo de Einstein puro), franjas R/B
                    // MUY juntas (la imagen lensada se dispersa justo en su
                    // borde — separación 1.8%, mucho más tight que la onda
                    // cromática), un halo interior pálido (la luz lensada
                    // esmealada por dentro) y una imagen secundaria tenue por
                    // fuera. El FONDO del mundo lo curva el SistemaLenteDeAgujeroNegro
                    // (está registrado como fuente con radio que ABRAZA al
                    // anillo).
                    // v5.97 — YA ES LA EXPLOSIÓN COMPLETA (no “el final”):
                    // durante sus primeros ticks dibuja además el FLASH DE
                    // LIBERACIÓN — la luz del colapso escapando del punto
                    // singular antes de que el anillo se la lleve (petición del
                    // usuario: “solo deben tener una explosión donde suceda
                    // TODO” — flash + anillo viven en la MISMA onda).
                    float fr = front * 0.018f * (1f - progress * 0.45f);

                    // FLASH DE LIBERACIÓN central (primeros ~16 ticks):
                    // brillo cálido que se apaga mientras el anillo despega.
                    // v6.50.27 — NOVABURST → DESTELLOFINAL (el reporte:
                    // «sigue siendo un círculo grande y liso»): un gradiente
                    // radial — por suave que muera — siempre se lee como un
                    // círculo; la liberación de la luz del colapso son RAYOS:
                    // la cruz de 8 brazos encajada en el anillo de Einstein.
                    if (age < 16f)
                    {
                        Texture2D novaTex = VFXCore.DestelloFinal;
                        if (novaTex != null && !novaTex.IsDisposed)
                        {
                            float flashT = MathHelper.Clamp(age / 16f, 0f, 1f);
                            float flashAlpha = (1f - flashT) * (1f - flashT);
                            float flashR = MathHelper.Lerp(170f, 70f, flashT);
                            float flashScale = flashR / (novaTex.Width * 0.5f);
                            Main.spriteBatch.Draw(novaTex, drawPos, null,
                                new Color(255, 246, 225, (byte)(alpha * flashAlpha * 235f)),
                                0f, new Vector2(novaTex.Width * 0.5f, novaTex.Height * 0.5f),
                                flashScale, SpriteEffects.None, 0f);
                        }
                    }

                    // Halo interior: la luz lensada acumulándose por dentro.
                    DrawRing(ring, drawPos, front * 0.945f, ringUnit,
                        new Color(255, 236, 190, (byte)(alpha * 60f)));
                    // Imagen secundaria: eco tenue por fuera.
                    DrawRing(ring, drawPos, front * 1.055f, ringUnit,
                        new Color(210, 225, 255, (byte)(alpha * 45f)));
                    // Franja AZUL interior (borde interno de la imagen).
                    DrawRing(ring, drawPos, (front - fr) * thinComp, ringUnit,
                        new Color(110, 180, 255, (byte)(alpha * 150f)));
                    // Franja ROJA exterior (borde externo).
                    DrawRing(ring, drawPos, (front + fr) * thinComp, ringUnit,
                        new Color(255, 110, 110, (byte)(alpha * 150f)));
                    // EL ANILLO: frente blanco incandescente.
                    DrawRing(ring, drawPos, front * thinComp, ringUnit,
                        new Color(255, 252, 244, (byte)(alpha * 230f)));
                }
                else
                {
                    // === ONDA CROMÁTICA / ONDA DE LENTE — aberración R/G/B ===
                    // v5.95 — la onda de LENTE (estilo 3) lleva la separación
                    // LIGERA (×0.65, petición del usuario: "ligera distorsión
                    // cromática en rgb") más un anillo blanco tenue marcando
                    // el frente. (v5.96: la burbuja de ForceField que cabalgaba
                    // la cromática se ELIMINÓ — petición del usuario; en su
                    // lugar, al final de la explosión nace el ANILLO DE EINSTEIN.)
                    bool isLensWave = style == StyleLens;
                    float fringe = front * (0.035f + 0.06f * progress) *
                                   (isLensWave ? 0.65f : 1f) *
                                   (style == StyleChromaticInverse ? -1f : 1f);

                    if (isLensWave)
                    {
                        // Anillo blanco tenue del frente (onda de lente del sol).
                        DrawRing(ring, drawPos, front * 1.02f * thinComp, ringUnit,
                            new Color(255, 245, 225, (byte)(alpha * 110f)));
                    }

                    // Franja ROJA exterior.
                    DrawRing(ring, drawPos, (front + fringe) * thinComp, ringUnit,
                        new Color(255, 60, 70, (byte)(alpha * 175f)));
                    // Franja VERDE al centro.
                    DrawRing(ring, drawPos, front * thinComp, ringUnit,
                        new Color(80, 255, 135, (byte)(alpha * 140f)));
                    // Franja AZUL interior.
                    DrawRing(ring, drawPos, (front - fringe) * thinComp, ringUnit,
                        new Color(75, 155, 255, (byte)(alpha * 175f)));
                }

                Main.spriteBatch.End();
                return true; // batch tomado y dejado CERRADO
            }
            catch
            {
                // v5.89/v5.92 — cierre defensivo solo si una excepción cortó el
                // Begin. Tras este End el batch queda CERRADO en TODOS los casos
                // (Begin interrumpido → lo cerramos; ya cerrado → el End lanza
                // y se ignora) → devolvemos true para que el llamador lo
                // re-abra con los parámetros estándar de tML.
                VFXCore.CerrarLoteSiAbierto();
                return true;
            }
        }

        /// <summary>Dibuja un anillo centrado en drawPos con el radio dado en píxeles.</summary>
        private static void DrawRing(Texture2D ring, Vector2 drawPos, float radiusPx,
            float ringUnit, Color color)
        {
            if (radiusPx <= 0.5f || color.A == 0) return;
            float scale = radiusPx / ringUnit;
            Main.spriteBatch.Draw(ring, drawPos, null, color, 0f,
                new Vector2(ring.Width * 0.5f, ring.Height * 0.5f), scale,
                SpriteEffects.None, 0f);
        }
    }
}
