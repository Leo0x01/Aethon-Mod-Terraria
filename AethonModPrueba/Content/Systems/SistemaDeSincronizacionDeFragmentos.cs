using System.IO;
using Terraria;
using Terraria.ModLoader;

namespace AethonModPrueba.Content.Systems
{
    /// <summary>
    /// Sistema de sync multi-jugador.
    ///
    /// NOTA: El nivel/XP del arma ahora vive por-item (FragmentoDeNivel) y se persiste
    /// via TagCompound del item. El estado del jugador (rama, kills, resonancia)
    /// sigue siendo per-jugador y se sincroniza aqui.
    /// </summary>
    public class SistemaDeSincronizacionDeFragmentos : ModSystem
    {
        // v6.56.1 — SyncResonance (const 2) ERA UN PROTOCOLO MUERTO: cero
        // emisores y un case vacío con TODO. Retirado (era el único
        // TODO-tarea real de todo el mod).

        public override void NetSend(BinaryWriter writer)
        {
            // No necesario por ahora.
        }

        public override void NetReceive(BinaryReader reader)
        {
            // No necesario por ahora.
        }

        /// <summary>
        /// Procesa un paquete recibido.
        /// v6.49 — EcoRed (voces/hambre/latido al portador) se enruta a su
        /// propio receptor: la doble puerta vive allá.
        /// v6.50 — los LIBROS y la CRÓNICA caminan por el mismo cauce (y el
        /// PEDIDO de entrada llega del CLIENTE: el whoAmI del remitente
        /// decide a quién contesta el servidor).
        /// v6.50.2 — MsgPrepararOleadas (10) se suma al mismo cauce: la
        /// selección de la Carnada viaja al server por aquí.
        /// </summary>
        public static void HandlePacket(BinaryReader reader, int whoAmI = -1)
        {
            try
            {
                byte msgType = reader.ReadByte();
                switch (msgType)
                {
                    case EcoRed.MsgVoz:
                    case EcoRed.MsgHambre:
                    case EcoRed.MsgLatidoXp:
                    case EcoRed.MsgLibro:
                    case EcoRed.MsgCronica:
                    case EcoRed.MsgPedirLibros:
                    case EcoRed.MsgPrepararOleadas:
                    case EcoRed.MsgAmbienteOleada:
                    case EcoRed.MsgTomarCaida:
                    // v6.50.129 — LA CURA DEL ROUTER COJO (cazada al
                    // auditar la sync de zonas): MsgCambiarHorario (13),
                    // MsgForzarCaida (15) y MsgDevoracion (16) NUNCA
                    // estuvieron en este switch — el server los enviaba
                    // y el router del cliente los TIRABA en silencio (el
                    // poder devorado, el giro del reloj del Escriba y la
                    // Tinta del Cometa jamás llegaban en MP).
                    case EcoRed.MsgCambiarHorario:
                    case EcoRed.MsgForzarCaida:
                    case EcoRed.MsgDevoracion:
                    case EcoRed.MsgTiro:   // v6.218 — el plato que el portador arrojó (lo marca el servidor)
                    case EcoRed.MsgAltarActivo:        // v6.243 — el altar activo camina a los clientes (D4)
                    case EcoRed.MsgMarcarPresentacion: // v6.243 — la presentación del dormido llega a la autoridad (D11)
                    case EcoRed.MsgRelojesDeCaza:      // v6.244 — los relojes del cazador llegan a su dueño
                    case EcoRed.MsgCorrerTiempo:       // v6.249 — la hora que corre hacia el día nuevo (la puerta del dios)
                    case EcoRed.MsgLlegadaDelDios:     // v6.249 — la fase de la llegada del dios en multijugador
                        // v6.50.1 — Rewind 1 byte: EcoRed lee el TIPO de
                        // nuevo (su propio switch lo necesita para el filtro).
                        // v6.50.2 — MsgPrepararOleadas (10) en el mismo grupo
                        // (el router de EcoRed lo cubre).
                        // v6.50.117 — LA PURGA DEL GÉNESIS: el case de
                        // MsgPedirFragmento (9) murió con el Altar — el
                        // paquete huérfano ya no tiene router ni receptor.
                        reader.BaseStream.Position -= 1L;
                        EcoRed.Recibir(reader, whoAmI);
                        break;

                    // v6.241 — EL TOMO DE ENTRADA (18): la consulta del
                    // cliente y la respuesta del servidor. El tipo ya está
                    // leído; el byte de acto y lo que sigue los lee el
                    // receptor propio del mensaje.
                    case RegaloDeEntradaSistema.MsgTomoDeEntrada:
                        RegaloDeEntradaSistema.RecibirTomo(reader, whoAmI);
                        break;

                    // v6.249 — EL BOLSILLO POR JUGADOR: la entrada y la salida pedidas por el
                    // cliente (25 y 22), el estado que devuelve el servidor (23) y la
                    // invocación del dios desde el bolsillo propio (24).
                    case BolsillosInterior.MsgEntrar:
                    case BolsillosInterior.MsgSalir:
                    case BolsillosInterior.MsgInvocar:
                    case BolsillosInterior.MsgEstado:
                        BolsillosInterior.Recibir(msgType, reader, whoAmI);
                        break;
                }
            }
            catch (System.Exception exRegistro) { global::AethonModPrueba.Content.Systems.RegistroSistema.Fallo("SistemaDeSincronizacionDeFragmentos", exRegistro); }
        }
    }
}
