#!/usr/bin/env python3
# patch_auditoria_v6218.py — v6.218 — LAS CINCO CORRECCIONES DE LA AUDITORÍA.
#   Cada cambio se aplica solo si su ancla casa EXACTAMENTE una vez; si alguna
#   no casa, no se escribe nada (todo o nada).
import pathlib
import sys

M = pathlib.Path('/home/z/my-project/mod/Aethon-Mod-Terraria/AethonMod')
CAMBIOS = []


def cambio(ruta, viejo, nuevo, veces=1):
    p = M / ruta
    t = p.read_text(encoding='utf-8')
    n = t.count(viejo)
    if n != veces:
        print('FALLA: %s · el ancla casa %d veces (se esperaba %d):\n%s' % (ruta, n, veces, viejo[:120]))
        sys.exit(1)
    CAMBIOS.append((p, t, viejo, nuevo))


def escribir():
    for p, t, viejo, nuevo in CAMBIOS:
        p.write_text(t.replace(viejo, nuevo), encoding='utf-8')
    print('OK · %d cambios escritos en:' % len(CAMBIOS))
    for p in sorted({c[0] for c in CAMBIOS}):
        print('   ', p.relative_to(M.parent))


E = 'Content/Systems/EcoRed.cs'
# 1) LA DEVORACIÓN: el lector siempre lee el destinatario antes del tipo; el
#    servidor no lo escribía (un byte desplazado en el cliente del amigo).
cambio(E, """                    p.Write(MsgDevoracion);
                    p.Write(alma.DevoracionPoder);
""", """                    p.Write(MsgDevoracion);
                    p.Write((byte)portador.whoAmI);   // v6.218 — el destinatario (el lector lo lee siempre)
                    p.Write(alma.DevoracionPoder);
""")
# 2) LA DÁDIVA DE LA CAÍDA: el servidor escribe tipo + destinatario y el
#    cliente leía UN byte de más.
cambio(E, """                        byte _ = reader.ReadByte(); // el destinatario (la doble puerta ya filtró)
                        LaCaidaSistema.RecibirDadiva();
""", """                        // v6.218 — el destinatario ya lo leyó la doble puerta: el
                        // paquete trae tipo + destinatario y nada más.
                        LaCaidaSistema.RecibirDadiva();
""")
# 3) EL TIRO DEL PORTADOR: el cliente lo anuncia y el repartidor no lo
#    encaminaba (el servidor jamás marcaba el plato arrojado).
cambio('Content/Systems/ShardSyncSystem.cs', """                    case EcoRed.MsgDevoracion:
""", """                    case EcoRed.MsgDevoracion:
                    case EcoRed.MsgTiro:   // v6.218 — el plato que el portador arrojó (lo marca el servidor)
""")
# 4) LA POCIÓN CONSAGRADA: al cargar (o al recibirse por red) el ítem nace
#    con sus valores originales y el doble se perdía.
C = 'Content/Globals/CorruptoGlobalItem.cs'
cambio(C, """        public override void LoadData(Item item, TagCompound tag)
        {
            Corrompido = tag.GetBool("corrompido");
""", """        /// <summary>v6.218 — el doble de la poción consagrada no viaja ni en el
        /// guardado ni por red (el juego no guarda esos campos): se vuelve a
        /// aplicar sobre el ítem recién nacido.</summary>
        private static void VolverADoblarLaPocion(Item item)
        {
            if (item == null) return;
            try
            {
                if (item.healLife > 0) item.healLife *= 2;
                if (item.healMana > 0) item.healMana *= 2;
                if (item.buffType > 0 && item.buffTime > 0) item.buffTime *= 2;
            }
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("CorruptoGlobalItem", exRegistro); }
        }

        public override void LoadData(Item item, TagCompound tag)
        {
            Corrompido = tag.GetBool("corrompido");
""")
cambio(C, """            if (Corrompido) VestirLaRareza(item);
        }
""", """            if (Corrompido) { VestirLaRareza(item); VolverADoblarLaPocion(item); }
        }
""", 2)   # las dos puertas: al cargar el guardado y al recibirlo por red
# 5) EL AVISO DE LOS ANILLOS DE LA FORMA ETERNA: se leía una marca que nunca
#    se guardaba (el aviso se repetía en cada partida).
A = 'Content/Globals/AlmaEternoGlobalItem.cs'
cambio(A, """            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AlmaEternoGlobalItem", exRegistro); }
        }

        public override void LoadData(Item item, TagCompound tag)
""", """            if (AnillosAvisoVivido) tag["almaAnillosAviso"] = true;   // v6.218 — se leía pero nunca se guardaba
            catch (System.Exception exRegistro) { global::AethonMod.Content.Systems.RegistroSistema.Fallo("AlmaEternoGlobalItem", exRegistro); }
        }

        public override void LoadData(Item item, TagCompound tag)
""")
cambio('build.txt', "version = 6.217\n", "version = 6.218\n")

escribir()
