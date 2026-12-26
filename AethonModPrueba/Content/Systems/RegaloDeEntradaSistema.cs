using System.Collections.Generic;
using System.IO; // v6.241 — BinaryReader: el receptor del mensaje 18
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using AethonModPrueba.Content.Weapons.Definitivas;

namespace AethonModPrueba.Content.Systems
{
    // ======================================================================
    //  RegaloDeEntradaSistema — v6.187 — LO QUE EL JUGADOR LLEVA AL ENTRAR
    //  (la letra: «dale al jugador un tomo de hechizo al entrar al mundo» +
    //  «el bastón de la gigante roja debes dárselo al jugador desde el
    //  inicio»). La marca de «ya recibió SU tomo en ESTE mundo» viaja en el
    //  guardado del mundo (una vez por mundo por jugador — como La Llegada);
    //  el bastón se entrega si NO lo lleva encima (al entrar o al crear un
    //  personaje nuevo: nunca se queda sin su arma de pruebas).
    // ======================================================================
    public class RegaloDeEntradaSistema : ModSystem
    {
        /// <summary>LOS NOMBRES que ya recibieron su Tomo en ESTE mundo.</summary>
        private static readonly HashSet<string> _tomoEntregado = new();

        // v6.241 — EL TOMO DE ENTRADA CAMINA (mensaje 18; continúa la serie
        // de EcoRed — el 18 estaba libre). La lista de nombres solo la
        // guarda el servidor con el archivo del mundo: un cliente remoto
        // siempre la tiene vacía y antes decidía por su cuenta (recibía
        // otro Tomo en cada conexión). Ahora la decide LA AUTORIDAD, que es
        // la máquina con la lista (partida individual, anfitrión o
        // servidor), y el mensaje solo lleva la decisión al cliente:
        //   · TomoConsulta (cliente → servidor): «¿me toca el Tomo?».
        //   · TomoRespuesta (servidor → cliente): destinatario + «sí» o «no».
        // Tras el tipo viaja SIEMPRE un byte de acto; el receptor lee
        // después exactamente lo que escribió el emisor de ese acto.
        public const byte MsgTomoDeEntrada = 18;
        private const byte TomoConsulta = 0;
        private const byte TomoRespuesta = 1;

        public override void ClearWorld()
        {
            _tomoEntregado.Clear();
        }

        public override void SaveWorldData(TagCompound tag)
        {
            try { tag["tomoDeEntrada"] = new List<string>(_tomoEntregado); }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("RegaloDeEntrada", exRegistro); }
        }

        public override void LoadWorldData(TagCompound tag)
        {
            try
            {
                _tomoEntregado.Clear();
                foreach (string nombre in tag.GetList<string>("tomoDeEntrada"))
                    if (!string.IsNullOrEmpty(nombre)) _tomoEntregado.Add(nombre);
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("RegaloDeEntrada", exRegistro); }
        }

        /// <summary>LA ENTREGA (al entrar al mundo): el Tomo de Hechizos
        ///  (una vez por mundo por jugador), el Bastón de la Gigante Roja y
        ///  la Tinta de la Llegada (si no los lleva). Van al primer hueco
        ///  libre; si no hay, al suelo a los pies.
        ///  v6.241 — QUIÉN DECIDE EL TOMO: la autoridad de la lista
        ///  (partida individual, anfitrión y servidor) lo entrega y anota
        ///  el nombre en el acto, sin esperar a ningún cliente — en el
        ///  servidor dedicado la entrega se completa sola. El cliente
        ///  remoto entrega lo que es suyo (su inventario: el bastón y la
        ///  tinta si no los lleva) y SOLO PREGUNTA por el Tomo; lo pone en
        ///  su inventario cuando llega la respuesta del servidor.</summary>
        public static void Entregar(Player p)
        {
            try
            {
                if (p == null || !p.active) return;
                if (string.IsNullOrEmpty(p.name)) return;

                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    // v6.241 — EL CLIENTE REMOTO NO DECIDE SOBRE EL TOMO:
                    // la lista vive en el servidor. Solo pregunta.
                    if (p.whoAmI != Main.myPlayer) return;
                    PreguntarTomo();
                }
                else
                {
                    // v6.241 — SP, ANFITRIÓN Y SERVIDOR: esta máquina es la
                    // autoridad de la lista — entrega y anota aquí mismo.
                    EntregarTomoUnaVez(p);
                }

                int tipoBaston = ModContent.ItemType<BastonDeLaGiganteRoja>();
                bool llevaBaston = false;
                for (int k = 0; k < 58; k++)
                {
                    Item it = p.inventory[k];
                    if (it != null && !it.IsAir && it.type == tipoBaston) { llevaBaston = true; break; }
                }
                if (!llevaBaston) Dar(p, tipoBaston, 1);

                // v6.240 — LA TINTA DE LA LLEGADA a la mano del que entra
                // sin ella: el activador manual del evento (la Bolsa de la
                // Cría la traía, pero solo llega con el kit de pruebas de
                // la partida individual). La misma regla del bastón: una
                // por jugador si no la lleva encima.
                int tipoTinta = ModContent.ItemType<Items.Llamados.TintaDelCometa>();
                bool llevaTinta = false;
                for (int k = 0; k < 58; k++)
                {
                    Item it = p.inventory[k];
                    if (it != null && !it.IsAir && it.type == tipoTinta) { llevaTinta = true; break; }
                }
                if (!llevaTinta) Dar(p, tipoTinta, 1);
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("RegaloDeEntrada", exRegistro); }
        }

        /// <summary>
        /// v6.241 — EL TOMO, UNA VEZ POR MUNDO POR JUGADOR, POR DECISIÓN DE
        /// LA AUTORIDAD (partida individual, anfitrión o servidor: la
        /// máquina que guarda la lista con el mundo). Si el nombre no está
        /// anotado, lo anota AHORA, entrega el Tomo en el inventario de ese
        /// jugador y lo avisa. No espera ninguna respuesta de un cliente:
        /// la marca queda escrita en el instante de la decisión y viaja al
        /// archivo del mundo en el siguiente guardado. En el servidor el
        /// Tomo va a SU copia del inventario (la que el servidor lee); el
        /// cliente remoto pone el suyo cuando le llega la respuesta.
        /// </summary>
        private static void EntregarTomoUnaVez(Player p)
        {
            if (_tomoEntregado.Contains(p.name)) return;
            _tomoEntregado.Add(p.name);
            Dar(p, ItemID.SpellTome, 1);
            EcoRed.AnunciarAlPortador(p, "Mods.AethonModPrueba.Entrada.Tomo",
                new Microsoft.Xna.Framework.Color(196, 138, 255));
        }

        /// <summary>
        /// v6.241 — EL RECEPTOR DEL MENSAJE 18 (lo llama el repartidor de
        /// paquetes del mod con el tipo ya leído). Lee el byte de acto y
        /// después EXACTAMENTE lo que escribió el emisor de ese acto.
        /// <paramref name="quienEnvia"/> es la ranura REAL del remitente:
        /// el servidor toma de ahí al jugador y su nombre, nunca del
        /// paquete.
        /// </summary>
        public static void RecibirTomo(BinaryReader reader, int quienEnvia)
        {
            try
            {
                byte acto = reader.ReadByte();

                // LA CONSULTA DEL CLIENTE: solo el servidor la atiende, y
                // decide él solo con SU lista (anota el nombre si falta).
                if (acto == TomoConsulta)
                {
                    if (Main.netMode != NetmodeID.Server) return;
                    Player p = quienEnvia >= 0 && quienEnvia < Main.player.Length
                        ? Main.player[quienEnvia] : null;
                    if (p == null || !p.active || string.IsNullOrEmpty(p.name)) return;
                    bool leTocaServidor = !_tomoEntregado.Contains(p.name);
                    if (leTocaServidor) EntregarTomoUnaVez(p);
                    ResponderTomo(p, leTocaServidor);
                    return;
                }

                if (acto != TomoRespuesta) return;

                // LA RESPUESTA DEL SERVIDOR: se lee entera (destinatario y
                // sí/no) y solo vale en el cliente destinatario.
                byte destinatario = reader.ReadByte();
                byte leToca = reader.ReadByte();
                if (Main.netMode != NetmodeID.MultiplayerClient) return;
                if (destinatario != Main.myPlayer || leToca == 0) return;
                Player yo = Main.LocalPlayer;
                if (yo == null || !yo.active || string.IsNullOrEmpty(yo.name)) return;
                // En el cliente esta lista es solo su memoria de la sesión
                // (nunca se guarda): anota que YA puso el Tomo en su
                // inventario, para no repetirlo si la respuesta llegara
                // otra vez.
                if (_tomoEntregado.Contains(yo.name)) return;
                _tomoEntregado.Add(yo.name);
                Dar(yo, ItemID.SpellTome, 1);
            }
            catch (System.Exception exRegistro) { RegistroSistema.Fallo("RegaloDeEntrada", exRegistro); }
        }

        /// <summary>v6.241 — LA CONSULTA (cliente → servidor): tipo + acto,
        /// nada más.</summary>
        private static void PreguntarTomo()
        {
            ModPacket paquete = AethonModPrueba.Instance.GetPacket();
            paquete.Write(MsgTomoDeEntrada);
            paquete.Write(TomoConsulta);
            paquete.Send();
        }

        /// <summary>v6.241 — LA RESPUESTA (servidor → SU destinatario): tipo
        /// + acto + ranura del destinatario + sí/no, en ese orden.</summary>
        private static void ResponderTomo(Player portador, bool leToca)
        {
            // v6.249 — SIN CABLE NO HAY PAQUETE: un jugador activo sin conexión de
            // verdad no tiene socket y Send(whoAmI) revienta dentro de tML.
            if (Main.netMode == NetmodeID.Server && !EcoRed.ClienteConectado(portador.whoAmI)) return;
            ModPacket paquete = AethonModPrueba.Instance.GetPacket();
            paquete.Write(MsgTomoDeEntrada);
            paquete.Write(TomoRespuesta);
            paquete.Write((byte)portador.whoAmI);
            paquete.Write(leToca ? (byte)1 : (byte)0);
            paquete.Send(portador.whoAmI);
        }

        private static void Dar(Player p, int tipo, int pila)
        {
            for (int k = 0; k < 50; k++)
            {
                Item slot = p.inventory[k];
                if (slot != null && !slot.IsAir) continue;
                p.inventory[k].SetDefaults(tipo);
                p.inventory[k].stack = pila;
                return;
            }
            p.QuickSpawnItem(p.GetSource_GiftOrReward(), tipo, pila);
        }
    }
}
