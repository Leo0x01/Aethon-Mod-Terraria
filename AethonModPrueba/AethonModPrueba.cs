using System.IO; // BinaryReader (HandlePacket) — NO estaba muerto
using Terraria;
using Terraria.ModLoader;
using AethonModPrueba.Content.Systems;

namespace AethonModPrueba
{
    public class AethonModPrueba : Mod
    {
        public static AethonModPrueba Instance => ModContent.GetInstance<AethonModPrueba>();

        // v6.53.1 — EL REDIRECT DEL PUERTO DEL DIOS SE RETIRÓ con la
        // separación (la letra: el material del jefe es SOLO para
        // investigación y jamás debe salir en un lanzamiento — la copia
        // verbatim fue BORRADA del repositorio entero en la v6.54.0 — la
        // investigación de sus texturas terminó y la orden del usuario
        // se ejecutó: cero material ajeno en el repo). El
        // CreateDefaultContentSource vuelve a ser el de fábrica.

        public override void Load()
        {
            // Sistema simplificado: el SkillTree y el Codex fueron eliminados.
            // No hay inicializacion extra necesaria.

            // v6.50.13 — EL GUARDIÁN DE IDENTIDAD (la lección de "el jugador y
            // el mundo se corrompen"). En tModLoader el NOMBRE del mod es el
            // nombre de la CARPETA que contiene build.txt (ModCompile.
            // ReadBuildInfo: Path.GetFileName(modFolder), verificado contra el
            // IL del tML 2026.07.3.0) — no hay campo 'name' en build.txt que
            // pueda anclarlo. Los .plr/.twld guardan sus datos de mod por
            // ESE nombre: si este mod se compila desde una carpeta llamada de
            // otra forma, se convierte en un mod DISTINTO y todos los
            // personajes y mundos guardados con "AethonModPrueba" aparecen como
            // corruptos/faltantes. Mejor fallar AQUÍ, con instrucciones, que
            // huérfanar los guardados en silencio.
            //
            // v6.50.14 — EL MENSAJE SE ADAPTA A LA NUEVA ESTRUCTURA: el repo
            // ya NO es la carpeta del mod (v6.50.13); el mod vive en la
            // SUBCARPETA 'AethonModPrueba' del repo y ESA es la carpeta que debe
            // quedar como hija directa de ModSources (tML no escanea niveles
            // anidados — FindModSources: TopDirectoryOnly). El mensaje del
            // guardián ahora lo explica con el flujo correcto.
            if (Name != "AethonModPrueba")
                throw new System.Exception(
                    "[AethonModPrueba] La carpeta de este mod DE PRUEBA debe llamarse EXACTAMENTE 'AethonModPrueba' " +
                    "(en tModLoader el nombre del mod es el nombre de su carpeta de fuentes). " +
                    $"La actual es '{Name}'. La carpeta del mod es la SUBCARPETA 'AethonModPrueba' " +
                    "del repo (github.com/Leo0x01/Aethon-Mod-Terraria): cópiala DENTRO de " +
                    "ModSources con ese nombre exacto (o usa ACTUALIZAR-PRUEBA.bat / " +
                    "actualizar-prueba.sh, que lo hacen por ti) y vuelve a compilar " +
                    "(Develop Mods > Build & Reload). O descarga el AethonModPrueba.tmod oficial de " +
                    "https://github.com/Leo0x01/Aethon-Mod-Terraria/releases. Con otro nombre, " +
                    "tus personajes y mundos guardarían datos de un mod distinto y " +
                    "parecerían corruptos.");

            // v6.50.13 — EL SELLO DE VERSIÓN (para que el client.log siempre
            // muestre qué build corre: la 6.50.6 del usuario siguió cargando
            // semanas sin que ningún fix le llegara). Mod.Version viene del
            // build.txt empaquetado en el .tmod — es la verdad, no una
            // constante del código.
            Logger.Info($"AethonModPrueba {Version} (tML {TModLoaderVersion}) — VERSIÓN DE PRUEBA de github.com/Leo0x01/Aethon-Mod-Terraria");

            // v6.50.76 — CIELOLIB FUE ELIMINADA: su estilo de fondo de
            // SUBSUELO (SanctumUndergroundBackgroundStyle) metía las
            // texturas de cielo del Sagrario (1024×256) en los slots del
            // fondo de cueva — que exigen miniaturas 160×16/160×96
            // rebanadas en 16×16 — y dejaba los slots 3-6 en 0; con el
            // bioma activo en TODAS las cuevas (bandera de pruebas ON),
            // TODO fondo de cueva quedó roto (void negro + shards de las
            // columnas). La librería completa (CieloLib/CieloEscenas/
            // SanctumBackgroundStyle/Prisma de Paisajes + sus 12 texturas)
            // se retiró — el registro de slots de fondo que vivía aquí
            // murió con ella.

            // v6.92 — LA PURGA DE LAS INVESTIGACIONES: el Relicario y
            // los Grilletes de Andrómeda dejaron el mod por voluntad del
            // usuario — su keybind murió con ellos (aquí no se registra
            // nada: el mod ya NO tiene teclas propias).
        }

        public override void PostSetupContent()
        {
            // v6.50.91 — EL CÓDICE VIVO FUE BORRADO POR COMPLETO (la letra
            // del usuario: «El Codice Vivo lo puedes borrar por completo ya
            // no es necesario»): su registro de animación de ítem — el strip
            // de 8 frames que respiraba, el fix del orden (6, 8) de la .74 —
            // murió con él. Su levitación (el libro que se suelta y vela
            // flotando) vive ahora en el ESPÍRITU del Grimorio Nervioso
            // (Content/Projectiles/Nervioso/GrimorioNerviosoFlotante).
        }

        public override void Unload()
        {
            // v6.50.1 — EL BARRENDERO DE MEMORIA (el warning del client.log:
            // "AethonModPrueba mod class still using memory"). La auditoría P2-1
            // contó ~107 campos estáticos de assets (Asset<T>, Ref<Effect>,
            // Texture2D, BlendState, listas de delegados de render) en 43
            // archivos que JAMÁS se anulaban — cada uno es un ancla que
            // mantiene vivo el AssemblyLoadContext del mod tras la
            // descarga (los de ModProjectile ni siquiera TIENEN hook Unload:
            // por eso el barrendero es un barrido por reflexión y no 43
            // métodos a mano).
            //
            // v6.50.6 — EL CONTRATO DE ORDEN (la lección del client.log
            // v6.50.5, verificada en el fuente del tML 2026.07.3.0,
            // Mod.Internals.cs/UnloadContent): OnModUnload corre ANTES de
            // esto, pero Unload() (este barrendero) corre ANTES que los
            // Unload() de TODOS los ModSystem/content — NO al revés (el
            // texto v6.50.1 decía que "las limpiezas de los ModSystems ya
            // corrieron": falso). Consecuencia: todo lo que los Unload()
            // posteriores toquen de estos estáticos puede llegar VACÍO
            // (contenedor limpiado) o NULO (ancla mutable anulada) — los
            // métodos de limpieza (Reiniciar/Unload/Clear*) deben ser
            // nulo-seguros (?. y guards) y sus llamadas van envueltas: una
            // excepción que escape de un Unload de ModSystem la escala tML
            // a FATAL y reinicia el juego. Auditado en v6.50.6:
            // CieloLib.Reiniciar (?. — la librería fue ELIMINADA en
            // v6.50.76), PincelesDeBruma.Unload (guards),
            // LibreriaDeAuras/LibreriaDeResolucionMedia/BlackHoleLens (ya nulo-seguros) y
            // LibreriaDeEcos/LibreriaDeAudio/LibreriaDePyra/Efectos.Estelas/OcasoBurstFX/LibreriaDePulsos/
            // PantallaLib (contenedores readonly no-ancla, nunca barridos).
            //
            // v6.50.2 — FIX: el barrendero NO cubría lo que prometía:
            // (a) RenderTarget2D declarado como tal (y demás
            //     GraphicsResource) no era ancla → se quedaba vivo (y sin
            //     Dispose) tras la descarga;
            // (b) arrays de anclas (Texture2D[], Asset<Texture2D>[],
            //     jagged Texture2D[][]) mantenían TODOS sus elementos;
            // (c) diccionarios con valor-ancla
            //     (Dictionary<string, Asset<Texture2D>>) sostenían las
            //     entradas. Ahora se barren los tres, conservando TODO el
            // patrón defensivo (solo estáticos, try/catch POR CAMPO —
            // tML ya pudo descargar content entre medias).
            try
            {
                const System.Reflection.BindingFlags Flags =
                    System.Reflection.BindingFlags.Static |
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic;

                foreach (var tipo in GetType().Assembly.GetTypes())
                {
                    System.Reflection.FieldInfo[] campos;
                    try { campos = tipo.GetFields(Flags); }
                    catch { continue; } // tipos genéricos abiertos u otros raros

                    foreach (var campo in campos)
                    {
                        try
                        {
                            System.Type t = campo.FieldType;

                            // v6.50.5 — .NET 8 prohíbe por reflexión la
                            // escritura de campos initonly (static readonly):
                            // RtFieldInfo.SetValue lanza FieldAccessException
                            // (la traza del client.log v6.50.4 — _texturas/
                            // _capas/_puffs/_vapors). Para esos campos: los
                            // ELEMENTOS/entradas se limpian IGUAL (eso suelta
                            // casi todo el ancla de memoria) y el campo en sí
                            // se deja — el AssemblyLoadContext del reload
                            // trae estáticos frescos. (Los 4 ancla readonly
                            // históricos ya son mutables en v6.50.5; esto es
                            // la red para futuros.)
                            bool esInitOnly = campo.IsInitOnly && !campo.IsLiteral;

                            // v6.50.2 — FIX (b): ARRAYS de anclas — se
                            // anulan (y disponen si son GPU) los ELEMENTOS
                            // (recursivo: los jagged Texture2D[][] llevan
                            // arrays dentro) y el array entero se suelta.
                            if (t.IsArray)
                            {
                                System.Type elem = t.GetElementType();
                                if (elem != null && EsAnclaDeDescarga(elem))
                                {
                                    AnularAnclasArray(campo.GetValue(null) as System.Array);
                                    if (!esInitOnly) campo.SetValue(null, null);
                                }
                                continue;
                            }

                            // v6.50.2 — FIX (c): DICCIONARIOS con valor de
                            // ancla (Dictionary<string, Asset<Texture2D>>…)
                            // — Clear() suelta todas las entradas y el
                            // contenedor se anula como cualquier campo.
                            if (t.IsGenericType &&
                                typeof(System.Collections.IDictionary).IsAssignableFrom(t))
                            {
                                System.Type[] args = t.GetGenericArguments();
                                if (args.Length == 2 && EsAnclaDeDescarga(args[1]))
                                {
                                    try { (campo.GetValue(null) as System.Collections.IDictionary)?.Clear(); }
                                    catch { }
                                    if (!esInitOnly) campo.SetValue(null, null);
                                }
                                continue;
                            }

                            if (EsAnclaDeDescarga(t))
                            {
                                // v6.50.2 — FIX (a): si el valor es un
                                // GraphicsResource (RenderTarget2D, textura
                                // o blend propios) se DISPONE antes de
                                // anular — la GPU no se libera con el GC.
                                // (v6.50.5: el Dispose del VALOR sí corre
                                // para initonly — es una llamada al objeto,
                                // no una escritura del campo.)
                                SoltarGpu(campo.GetValue(null));
                                if (!esInitOnly) campo.SetValue(null, null);
                            }
                        }
                        catch { } // nunca dejar que la descarga reviente
                    }
                }
            }
            catch { }
        }

        /// <summary>
        /// ¿Este tipo de campo es un ancla que mantiene al mod vivo tras la
        /// descarga? Solo referencias a infraestructura del motor (assets,
        /// shaders, texturas, estados de blend) y listas de delegados de
        /// render — los estáticos de VALOR (contadores, configs, pools de
        /// structs) quedan como están.
        /// </summary>
        private static bool EsAnclaDeDescarga(System.Type t)
        {
            // v6.179 — LOS ÍTEMS TAMBIÉN SON ANCLAS (la letra: «hay un error
            // en el .log» — el warn «AethonModPrueba mod class still using
            // memory»): un `static Item` con un ítem del mod dentro
            // sostiene SU ModItem (y todo lo que este agarre) tras la
            // descarga — el pilar/altar con la ofrenda puesta era el
            // ancla viva. Se ANULA el campo: el mundo lo re-crea al
            // volver (LoadWorldData).
            if (typeof(Terraria.Item).IsAssignableFrom(t))
                return true;

            // Asset<Texture2D>, Asset<Effect>, ... (la referencia viva al
            // pipeline de assets de tML — vive en ReLogic.Content).
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(ReLogic.Content.Asset<>))
                return true;

            // Ref<Effect> (el Ref sostiene el shader). Resolución por
            // nombre de metadatos: la ubicación del tipo Ref`1 ha mudado
            // entre builds de tML y la referencia calificada no compila
            // contra esta — el mod lo usa SIEMPRE como Ref<Effect>.
            if (t.IsGenericType && t.Name == "Ref`1" &&
                t.GetGenericArguments()[0] == typeof(Microsoft.Xna.Framework.Graphics.Effect))
                return true;

            // v6.50.2 — FIX: TODO recurso de GPU cuenta. Antes solo los
            // tipos EXACTOS Effect/Texture2D/BlendState: un RenderTarget2D
            // declarado como RenderTarget2D (LibreriaDeResolucionMedia, la lente) NO era
            // ancla y sobrevivía a la descarga — igual que RasterizerState,
            // SamplerState o cualquier GraphicsResource futuro. (El Dispose
            // defensivo de estos valores corre en el barrido.)
            if (typeof(Microsoft.Xna.Framework.Graphics.GraphicsResource).IsAssignableFrom(t))
                return true;

            // v6.50.2 — FIX: ARRAYS de anclas — el ELEMENTO es el ancla
            // (Texture2D[], Asset<Texture2D>[], BlendState[]… y los
            // jagged Texture2D[][] por recursión): el barrido anula y
            // dispone los elementos y suelta el array entero.
            if (t.IsArray)
            {
                System.Type elem = t.GetElementType();
                return elem != null && EsAnclaDeDescarga(elem);
            }

            // Listas de delegados de render (los closures capturan las
            // instancias del pipeline — p.ej. las capas de VFXCore).
            if (t.IsGenericType &&
                t.GetGenericTypeDefinition() == typeof(System.Collections.Generic.List<>) &&
                t.GetGenericArguments()[0].IsSubclassOf(typeof(System.MulticastDelegate)))
                return true;

            return false;
        }

        /// <summary>
        /// v6.50.2 — FIX: suelta un VALOR de GPU si es un GraphicsResource
        /// (RenderTarget2D, textura o blend PROPIOS del mod): el barrendero
        /// solo anulaba referencias y los recursos nativos pedían Dispose
        /// (la GPU no se libera con el GC — vanilla usa el mismo cast en su
        /// limpieza: ((GraphicsResource)target).Dispose()). Idempotente
        /// (re-Dispose es no-op) y 100% defensivo: TODO en try/catch para
        /// que la descarga jamás reviente.
        ///
        /// LECCIÓN v5.87 DE LA CASA (SistemaLenteDeAgujeroNegro/LibreriaDeResolucionMedia, ya
        /// vivida): Mod.Unload corre en el hilo secundario de carga de tML
        /// y FNA3D exige el Dispose de recursos gráficos en el hilo
        /// principal — el Dispose se ENCOLA vía Main.QueueMainThreadAction
        /// (cola drenada en Main.Update cada frame, incluso durante la
        /// pantalla de carga del reload) y el closure captura solo la
        /// referencia al recurso.
        /// </summary>
        private static void SoltarGpu(object valor)
        {
            if (valor is Microsoft.Xna.Framework.Graphics.GraphicsResource recurso)
            {
                try
                {
                    Main.QueueMainThreadAction(() =>
                    {
                        try { recurso.Dispose(); }
                        catch { }
                    });
                }
                catch
                {
                    // Encolado imposible (apagado total del proceso): se
                    // abandona la referencia — el driver libera los recursos
                    // del proceso al terminar de todos modos.
                }
            }
        }

        /// <summary>
        /// v6.50.2 — FIX: anula (y dispone si son GPU) los elementos de un
        /// array de anclas — recursivo para los jagged (Texture2D[][]:
        /// cada elemento es otro array). Nada de reventar: cada paso en
        /// try/catch (el mismo contrato del barrendero por campo).
        /// </summary>
        private static void AnularAnclasArray(System.Array array)
        {
            if (array == null) return;
            for (int i = 0; i < array.Length; i++)
            {
                object v = null;
                try { v = array.GetValue(i); } catch { }
                if (v is System.Array interno)
                    AnularAnclasArray(interno);
                else
                    SoltarGpu(v);
                try { array.SetValue(null, i); } catch { }
            }
        }

        public override void HandlePacket(BinaryReader reader, int whoAmI)
        {
            SistemaDeSincronizacionDeFragmentos.HandlePacket(reader, whoAmI);
        }
    }
}
