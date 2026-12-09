using Litoral.Simulation.Inventory;

namespace Litoral.Editor
{
    /// <summary>
    /// Rareza, valor, tamaño y pila de cada objeto del botín según el género (A8–A9, sesión 21): cada objeto va en la
    /// rareza que le corresponde por lo que paga el reducidor a fama 1 (común $ 1–200, poco común $ 40–4.000,
    /// épico $ 2.200–7.100, legendario $ 17.000–104.000, exótico $ 192.000–2.000.000). Lo usan los constructores de
    /// datos para crear los assets y para corregir los que ya existen.
    /// </summary>
    public static class LootFidelity
    {
        public struct Entry
        {
            public ItemRarity Rarity;
            /// <summary>0 = el valor no cambia.</summary>
            public int Value;
            /// <summary>0 = el tamaño no cambia.</summary>
            public int Width, Height;
            /// <summary>0 = la pila no cambia.</summary>
            public int Stack;
        }

        /// <summary>Lo que corresponde a un objeto por su nombre; false si no es del botín conocido.</summary>
        public static bool TryGet(string name, out Entry entry)
        {
            entry = default;
            switch (name)
            {
                case "Basura":
                case "Efectivo":
                case "Auriculares inalámbricos":
                case "Encendedor de colección":
                    entry.Rarity = ItemRarity.Common;
                    return true;
                case "Anillo":
                case "Paquete":
                case "Historieta":
                case "Parlante portátil":
                case "Tarjetas de recarga":
                case "Perfume importado":
                case "Cadenita de oro":
                case "Celular usado":
                case "Reloj de pulsera":
                case "Notebook":
                case "Fajo de dólares":
                    entry.Rarity = ItemRarity.Uncommon;
                    return true;
                case "Figurita dorada":
                    entry.Rarity = ItemRarity.Epic;
                    return true;
                case "Tablet":
                    entry.Rarity = ItemRarity.Epic;
                    entry.Value = 2200;
                    return true;
                case "Reloj de oro":
                    entry.Rarity = ItemRarity.Legendary;
                    return true;
                case "Lingote de oro":
                    entry.Rarity = ItemRarity.Legendary;
                    entry.Value = 52000;
                    entry.Width = 2;
                    entry.Height = 1;
                    entry.Stack = 5;
                    return true;
                case "Álbum de figuritas completo":
                case "Whisky de reserva":
                    entry.Rarity = ItemRarity.Exotic;
                    return true;
                default:
                    return false;
            }
        }
    }
}
