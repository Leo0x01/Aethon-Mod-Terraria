using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.VFX
{
    /// <summary>Efectos.Recursos — la antigua DefinitivasLib, dentro de la librería única.</summary>
    public static partial class Efectos
    {
        /// <summary>
        /// DEFINITIVASLIB — v6.54.6 — LA LIBRERÍA DE LA BOLSA DE LAS ARMAS
        /// DEFINITIVAS, LA REFORMA («El Veredicto de Aethon»: LAS CINCO
        /// SENTENCIAS que eligió el usuario, cada una con sus SIETE CAPAS
        /// de efectos).
        ///
        /// Nace de LA INVESTIGACIÓN PROFUNDA que pidió el usuario: «investiga
        /// a todos los jefes y armas finales de los mods más populares y de los
        /// visualmente más hermosos… sus técnicas y texturas usadas». Las
        /// conclusiones aplicadas aquí (Task 2-a/2-b del worklog):
        ///
        ///   · EL RAYO DE FUSIÓN estudiado en su fuente (Task 2-b): cono de
        ///     3500 px con ANCHO CRECIENTE (progress^0.8 · cbrt · K ·
        ///     (1.1 + cos(Time)·0.08)), núcleo blanco, gradiente ANIMADO con
        ///     offset por distancia, los CUATRO HALOS APILADOS (14×·5×·4×·2×),
        ///     15 partículas/frame a lo largo del canal y shake constante —
        ///     ahora ES EL PRISMA PRIMORDIAL (el ataque definitivo).
        ///   · Los trails primitivos del género (aquí Efectos.Cintas con perfil
        ///     gaussiano), los haces que convergen,
        ///     el partidor.
        ///   · El patrón de rotación de sentencias (retirado con el Testamento, v6.56.3).
        ///   · Las armas de arquitectura única.
        ///   · Premiar el golpe con proyectiles secundarios (las
        ///     ramas de la ira).
        ///
        /// LO QUE VIVE AQUÍ: la paleta del Juicio (el gradiente animado de la
        /// luz primordial), el buscador de presas, la colisión de CONO propia
        /// (la del haz de referencia usa una extensión que aquí no existe),
        /// el giro de ángulo con tope, los accesos null-safe a las texturas
        /// procedurales y el estado compartido de la corona (la sentencia
        /// que toca).
        /// </summary>
        public static partial class Recursos
        {
            // ==================================================================
            //  LA PALETA DEL JUICIO — el gradiente animado de la luz primordial
            // ==================================================================

            /// <summary>El ORO del alba — el color base del grimorio.</summary>
            public static readonly Color Oro = new(255, 214, 120);

            /// <summary>El ÁMBAR del fuego primordial.</summary>
            public static readonly Color Ambar = new(255, 158, 64);

            /// <summary>El BLANCO CÁLIDO del núcleo (nunca blanco puro salvo venas).</summary>
            public static readonly Color BlancoCalido = new(255, 248, 235);

            /// <summary>El VIOLETA de la tinta viva del libro.</summary>
            public static readonly Color Violeta = new(176, 118, 255);

            /// <summary>El CIAN del firmamento.</summary>
            public static readonly Color Cian = new(120, 220, 255);

            private static readonly Color[] _paradasJuicio =
            {
                new Color(255, 214, 120),   // oro
                new Color(255, 158, 64),    // ámbar
                new Color(255, 248, 235),   // blanco cálido
                new Color(176, 118, 255),   // violeta
                new Color(120, 220, 255),   // cian
            };

            // (v6.56.3 — LAS PALETAS DE LA ESCALERA: la letra del usuario: «el
            // rayo del juicio, rayo del veredicto y rayo del alba son exactamente
            // iguales» — compartían renderizador Y paleta. Cada PELDAÑO recupera
            // SU alma; el Juicio conserva el arcoíris de la casa. LA PALETA DEL
            // ALBA (_paradasAlba) murió con su lector GradienteAlba en la purga
            // v6.80; LA DEL VEREDICTO (_paradasVeredicto + GradienteVeredicto)
            // sobrevivió a la v6.80 gracias a la Bolsa del Crecimiento y murió
            // con ELLA en la purga v6.81 — la letra: «son todas basura y nada
            // creativa». La tarde-vuelta-noche descansa.)

            /// <summary>
            /// EL GRADIENTE DEL JUICIO: cicla suave oro → ámbar → blanco →
            /// violeta → cian → oro… (la receta del gradiente Oil de la referencia,
            /// con la identidad cromática del grimorio). <paramref name="t"/>
            /// en vueltas (1.0 = un ciclo completo).
            /// </summary>
            public static Color GradienteJuicio(float t)
            {
                t = t - MathF.Floor(t);
                float x = t * _paradasJuicio.Length;
                int i = (int)x;
                int j = (i + 1) % _paradasJuicio.Length;
                return Color.Lerp(_paradasJuicio[i], _paradasJuicio[j], x - i);
            }

            /// <summary>El contrato de alfa de la casa (rgb premultiplicado).</summary>
            public static Color Alfa(Color c, float f)
            {
                f = MathHelper.Clamp(f, 0f, 1f);
                return new Color((byte)(int)(c.R * f + 0.5f), (byte)(int)(c.G * f + 0.5f),
                    (byte)(int)(c.B * f + 0.5f), (byte)(int)(255 * f + 0.5f));
            }

            /// <summary>La fracción de siempre (0..1).</summary>
            public static float Frac(float x) => x - MathF.Floor(x);

            // ==================================================================
            //  LOS HELPERS DE JUEGO
            // ==================================================================

            /// <summary>
            /// EL BUSCADOR DE PRESAS (el contrato de las fauces, ahora de las
            /// sentencias): jefes a CUALQUIER distancia; sin jefes, la chusma
            /// más cercana en 1800 px.
            /// </summary>
            public static NPC BuscarPresa(Vector2 desde, bool soloJefes)
            {
                NPC mejor = null;
                float mejorD = soloJefes ? float.MaxValue : 1800f * 1800f;
                for (int i = 0; i < Main.maxNPCs; i++)
                {
                    NPC n = Main.npc[i];
                    if (n == null || !n.active || n.life <= 0 || n.dontTakeDamage) continue;
                    if (n.friendly || n.townNPC) continue;
                    if (soloJefes && !(n.boss || NPCID.Sets.ShouldBeCountedAsBoss[n.type])) continue;
                    if (!soloJefes && (n.boss || NPCID.Sets.ShouldBeCountedAsBoss[n.type])) continue;
                    float d = Vector2.DistanceSquared(n.Center, desde);
                    if (d < mejorD) { mejorD = d; mejor = n; }
                }
                return mejor;
            }

            /// <summary>
            /// LA COLISIÓN DE CONO — la receta del rayo de fusión sin
            /// extensiones ajenas: el punto del hitbox proyectado sobre el
            /// eje del cono debe caer dentro del largo, y su distancia
            /// perpendicular debe caber en el semiancho creciente
            /// (dist·tan(semiángulo) + el radio del propio hitbox).
            /// </summary>
            public static bool Cono(Rectangle hitbox, Vector2 origen, float largo, float angulo, float semiangulo)
            {
                Vector2 dir = new(MathF.Cos(angulo), MathF.Sin(angulo));
                Vector2 c = hitbox.Center();
                Vector2 v = c - origen;
                float along = v.X * dir.X + v.Y * dir.Y;
                float radioH = MathF.Max(hitbox.Width, hitbox.Height) * 0.5f;
                if (along < -radioH || along > largo + radioH) return false;
                float perp = MathF.Abs(v.X * -dir.Y + v.Y * dir.X);
                float semi = along > 0f ? along * MathF.Tan(semiangulo) : semiangulo * 60f;
                return perp <= semi + radioH;
            }

            /// <summary>El Sonar blindado de la casa (jamás tumba el frame).</summary>
            public static void Sonar(Terraria.Audio.SoundStyle estilo, Vector2 pos)
            {
                try { Terraria.Audio.SoundEngine.PlaySound(estilo, pos); } catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("Efectos.Recursos", exRegistro); }
            }

            // (v6.81 — DeGolpe purgado con la Bolsa del Crecimiento: sus 7
            // llamadores vivos eran los proyectiles del Crecimiento y la purga
            // lo dejó huérfano. LibreriaDeSombras.DeGolpe — la versión con ~30
            // usuarios — sigue VIVA, intacta.)

            // ==================================================================
            //  LAS TEXTURAS PROCEDURALES (accesos null-safe, el patrón VFXCore)
            // ==================================================================

            private static Texture2D _star;

            /// <summary>LA ESTRELLA de 4 puntas (núcleo caliente) — las notas del réquiem, las runas y sellos del testamento, las pestañas del prisma.</summary>
            public static Texture2D TexStar => Pedir(ref _star, "AethonModPrueba/Content/Effects/Procedural/Estrella");

            private static Texture2D Pedir(ref Texture2D campo, string ruta)
            {
                try
                {
                    if (campo == null || campo.IsDisposed)
                        campo = ModContent.Request<Texture2D>(ruta, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value;
                    return campo;
                }
                catch { return null; }
            }

            // ==================================================================
            //  v6.54.7 — EL ACCESO CACHEADO A LAS TEXTURAS DE RUIDO + EL HAZ
            //  DE FUSIÓN TEXTURIZADO (LA PILA DE SEIS PASADAS).
            //
            //  LA LETRA: «siento que a las armas les faltan más capas de
            //  efectos visuales… el prisma primordial deja mucho que desear,
            //  no le llega ni a los pies a los ataques como el rayo de fusión
            //  o otros jefes con rayos destructores… vuelve a darle una
            //  revisada a las armas y una investigación a los rayos
            //  destructores de otros mods y aprende nuevas técnicas».
            //
            //  LA AUTOPSIA: las fundas de la .54.6 eran FILAMENTOS DE COLOR
            //  SÓLIDO (Efectos.Cintas.FilamentoEnLote) — el perfil gaussiano sin
            //  textura. El rayo de fusión DE REFERENCIA multiplica CUATRO texturas
            //  en el shader (cuerpo fBm · segundo ruido · glow · bits de
            //  chispas, estudiado en su fuente): el «hervir» vive en ESA
            //  multiplicación, no en el color. LA CURA: la pila de seis
            //  pasadas texturizadas (Efectos.Cintas.FajaTexturadaEnLote — el ruido
            //  AVANZA por las UVs a velocidades DISTINTAS por capa: dos ruidos
            //  cruzándose = la carne que hierve), más las técnicas NUEVAS de
            //  la investigación (Task 78-a): el flicker inconmensurable, la
            //  aberración cromática de bordes, los pinchos de difracción
            //  anamórficos y el fade de lente por nodo.
            // ==================================================================

            private static readonly System.Collections.Generic.Dictionary<string, Texture2D> _cacheTex = new();

            /// <summary>Acceso cacheado y null-safe a CUALQUIER textura del mod por ruta (viva entre frames, muerta al dispose).</summary>
            public static Texture2D Tex(string ruta)
            {
                if (_cacheTex.TryGetValue(ruta, out Texture2D t) && t != null && !t.IsDisposed) return t;
                try { t = ModContent.Request<Texture2D>(ruta, ReLogic.Content.AssetRequestMode.ImmediateLoad).Value; }
                catch { t = null; }
                _cacheTex[ruta] = t;
                return t;
            }

            // ================================================================
            //  v6.54.8 — LA CURA DE LOS PICOS (Task 79-a + la letra del
            //  usuario: «todo tiene esos picos... esa fea textura de picos
            //  no ayuda en nada... el rayo de fusión tiene varias capas,
            //  como distorsión, desenfoque, ruido perlin entre otras
            //  tecnicas»). La autopsia: RuidoTinta era «bandas de fBm en U»
            //  — GEOMETRÍA ANGULAR que al fluir por el haz se veía como
            //  PICOS APILADOS (el VLM lo confirmó sobre el collage); y
            //  RayoConcentrado_2 era una gaussiana casi sin detalle (0
            //  transiciones) — el «segundo ruido» de la referencia tiene 487
            //  colores y el 22 % saturado. LA CURA: las cuatro texturas de
            //  PLASMA de la receta del informe 79-a (fBm Perlin tileable con
            //  domain warping ±6px, envolvente suave en V que SIEMPRE manda
            //  sobre el ruido, blur direccional 0.5px, TODO EN GRISES — el
            //  color es 100 % runtime). Test anti-picos en tools/
            //  gen_plasma_v6548.py: peine=0, pendiente −1.5 — CERO picos
            //  por construcción.
            // ================================================================

            /// <summary>
            /// LA CARNE del haz — CarnePlasma (v6.54.8): plasma fBm orgánico
            /// con el núcleo saturado a lo largo de TODO el canal (la fila
            /// central de la referencia está a 0.81..1.00) y los tonos medios
            /// VIVIENDO dentro de la banda. Gris — el color va en runtime.
            /// </summary>
            public static Texture2D TexRuido => Tex("AethonModPrueba/Content/Effects/Procedural/CarneDePlasma");

            /// <summary>
            /// EL SEGUNDO RUIDO — SegundoRuido (v6.54.8): más binario que la
            /// carne (52 % negro + 22 % saturado, ~64 niveles), como la
            /// segunda capa del haz de referencia. Con flujo más rápido las dos capas
            /// se CRUZAN y el haz HIERVE (el producto tex0·tex1).
            /// </summary>
            public static Texture2D TexRemolino => Tex("AethonModPrueba/Content/Effects/Procedural/SegundoRuido");

            /// <summary>
            /// LOS BITS — BitsChispa (v6.54.8): la máscara blanca de blobs
            /// duros de la referencia (uBits): ~16 blobs elongados 2-3:1 a lo
            /// largo, cobertura 12 %, bordes 2-4px. NUNCA se dibuja sola: se
            /// muestrea DOS veces con flujos distintos (el AND doble del
            /// shader) y se cruza con la carne — chispas dispersas.
            /// (v6.55.0 — la máscara regenerada: los blobs viven SOLO en el
            /// corazón V 0.32..0.68 — jamás asoman al borde de la tira.)
            /// </summary>
            public static Texture2D TexBits => Tex("AethonModPrueba/Content/Effects/Procedural/ChispaDeBits");

            /// <summary>
            /// LA RAMPA — RampaGlow (v6.54.8): el perfil de calor transversal
            /// (la funda que envuelve el canal). La usa el shader del haz
            /// concentrado como cuarta textura multiplicada.
            /// </summary>
            public static Texture2D TexRampa => Tex("AethonModPrueba/Content/Effects/Procedural/RampaDeResplandor");

            // ==================================================================
            //  v6.56.4 — HAZFUSIONESPINA, RETIRADA. La vía CPU de seis pasadas
            //  murió con 0 consumidores: la letra del usuario («solo debes
            //  adaptar el código del rayo concentrado 2 a las características
            //  de las armas con pico») mandó los conductos al CAMINO GPU del
            //  RC2 (el strip del proyectil + HazConcentradoShader, el borde
            //  fundido POR PÍXEL). Sus fórmulas viven en los llamadores
            //  (el perfil AnchoCono y el COLOR QUE VIAJA con el FADE DE
            //  LENTE, por nodo). La LECCIÓN completa de por qué la vía CPU
            //  no podía curar los picos, en Efectos.Cintas.cs (la reversión
            //  educada de la v6.56.3) y en el códice §5.4. (v6.56.9: la
            //  aberración por-tira que vivía en Efectos.Soles murió con
            //  la purga de la parte muerta de esa librería — auditoría §3.)
            // ==================================================================


            // ==================================================================
            //  v6.56.3 — EL ESTADO COMPARTIDO, RETIRADO: SentenciaActual solo lo
            //  avanzaba el Testamento (borrado por la letra del usuario) y nadie
            //  más lo leía — el dictador muerto no deja huérfanos. Si el tercer
            //  acto (HOJA-DE-RUTA Task 99) necesita sentencias compartidas, nace
            //  DERIVADA del ExtraAI ya sincronizado («computar, no sincronizar»).
            // ==================================================================
        }
    }
}
