using System;
using System.Collections.Generic;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using UnityEngine;

namespace Litoral.Client.Heists
{
    /// <summary>Datos de diseño de los golpes chicos (asset editable en Assets/Litoral/Data/Golpes).</summary>
    [CreateAssetMenu(menuName = "Litoral/Golpes chicos", fileName = "GolpesChicos")]
    public sealed class HeistSettings : ScriptableObject
    {
        [Serializable]
        public sealed class ItemData
        {
            public string Name;
            [Tooltip("$")] public int Value;
            [Tooltip("celdas de ancho en la grilla")] public int Width = 1;
            [Tooltip("celdas de alto en la grilla")] public int Height = 1;
            [Tooltip("color en la grilla y en el mapa")] public ItemRarity Rarity;
            [Tooltip("cuántos entran en una pila (1 = no se apila; el lingote, de a 5)")] public int StackLimit = 1;

            public LootItem ToItem() => new LootItem(Name, Value, Width, Height, Rarity, StackLimit);
        }

        [Serializable]
        public sealed class DrawData
        {
            [Tooltip("peso en el sorteo (más = sale más seguido)")] public float Weight;
            [Tooltip("$ mínimos si la fila es plata (sin objeto)")] public int CashMin;
            [Tooltip("$ máximos si la fila es plata")] public int CashMax;
            [Tooltip("tilde: la fila da un objeto; sin objeto ni plata, la fila es 'nada'")] public bool HasItem;
            public ItemData Item = new ItemData();

            public LootDraw ToDraw() => new LootDraw
            {
                Weight = Weight,
                CashMin = CashMin,
                CashMax = CashMax,
                Item = HasItem && Item != null ? Item.ToItem() : (LootItem?)null,
            };
        }

        [Serializable]
        public sealed class FixtureLoot
        {
            [Tooltip("Id del mueble en la escena (caja, vitrina-1, gabinete, caja-fuerte...)")] public string FixtureId;
            [Tooltip("$ en efectivo (o el mínimo, si hay máximo)")] public int Cash;
            [Tooltip("$ máximos (0 = la plata es fija)")] public int CashMax;
            [Tooltip("veces que se sortea la tabla al abrirlo")] public int Draws;
            [Tooltip("tabla de sorteo (la caja fuerte)")] public List<DrawData> Table = new List<DrawData>();
            [Tooltip("celdas de ancho de la grilla del mueble")] public int GridWidth = 4;
            [Tooltip("celdas de alto de la grilla del mueble")] public int GridHeight = 3;
            public List<ItemData> Items = new List<ItemData>();
        }

        [Tooltip("Versión de los datos (el generador completa lo que falte de versiones viejas)")]
        public int DataVersion;

        [Header("Mochila")]
        [Tooltip("celdas")] public int BackpackWidth;
        [Tooltip("celdas")] public int BackpackHeight;

        [Header("Acciones")]
        [Tooltip("m")] public float InteractDistance;
        [Tooltip("m/s: más rápido que esto cancela la acción")] public float CancelSpeed;
        [Tooltip("s")] public float PanelTamperSeconds;
        [Tooltip("s")] public float PanelSmashSeconds;
        [Tooltip("s: romper la puerta de servicio")] public float DoorForceSeconds;
        [Tooltip("s: abrirla con ganzúa")] public float DoorPickSeconds;
        [Tooltip("s")] public float DoorOpenSeconds;
        [Tooltip("s: romper la caja registradora")] public float RegisterSeconds;
        [Tooltip("s: abrirla con ganzúa")] public float RegisterPickSeconds;
        [Tooltip("s")] public float CaseSmashSeconds;
        [Tooltip("s")] public float CabinetSeconds;
        [Tooltip("s por objeto al pasarlo de un mueble a la mochila")] public float TakeItemSeconds;
        [Tooltip("s por cosa al revelar lo que hay en un mueble recién abierto")] public float RevealItemSeconds;
        [Tooltip("s")] public float SafeKeySeconds;
        [Tooltip("s")] public float AskKeySeconds;

        [Header("Gente")]
        [Tooltip("m")] public float AimControlDistance;
        [Tooltip("grados a cada lado")] public float AimControlConeDegrees;
        [Tooltip("s para apuntarle a un empleado antes de que apriete el botón de pánico")] public float EmployeeReactionSeconds;
        [Tooltip("m para pedirle la llave al encargado")] public float KeyAskDistance;
        [Tooltip("m/s del cliente que sale corriendo")] public float CustomerFleeSpeed;
        [Tooltip("s que el cliente se queda duro antes de salir corriendo")] public float CustomerFreezeSeconds;

        [Header("Alarma y policía")]
        [Tooltip("s de cuenta regresiva")] public float AlarmCountdownSeconds;
        [Tooltip("s entre romper el panel y que un vecino avise")] public float NeighborCallSeconds;
        [Tooltip("m desde la puerta para escaparse (sin policía encima)")] public float EscapeDistance;
        [Tooltip("s hasta que el local vuelve a abrir")] public float ReopenSeconds;

        [Header("Botín de cada mueble")]
        public List<FixtureLoot> Loot = new List<FixtureLoot>();

        [Header("Objetos extra (según la fama)")]
        public List<ItemData> BonusItems = new List<ItemData>();

        public HeistTuning ToTuning() => new HeistTuning
        {
            InteractDistance = InteractDistance,
            CancelSpeed = CancelSpeed,
            AimControlDistance = AimControlDistance,
            AimControlConeDegrees = AimControlConeDegrees,
            EmployeeReactionSeconds = EmployeeReactionSeconds,
            KeyAskDistance = KeyAskDistance,
            CustomerFleeSpeed = CustomerFleeSpeed,
            CustomerFreezeSeconds = CustomerFreezeSeconds,
            AlarmCountdownSeconds = AlarmCountdownSeconds,
            NeighborCallSeconds = NeighborCallSeconds,
            EscapeDistance = EscapeDistance,
            ReopenSeconds = ReopenSeconds,
            PanelTamperSeconds = PanelTamperSeconds,
            PanelSmashSeconds = PanelSmashSeconds,
            DoorForceSeconds = DoorForceSeconds,
            DoorPickSeconds = DoorPickSeconds,
            DoorOpenSeconds = DoorOpenSeconds,
            RegisterSeconds = RegisterSeconds,
            RegisterPickSeconds = RegisterPickSeconds,
            CaseSmashSeconds = CaseSmashSeconds,
            CabinetSeconds = CabinetSeconds,
            TakeItemSeconds = TakeItemSeconds,
            RevealItemSeconds = RevealItemSeconds,
            SafeKeySeconds = SafeKeySeconds,
            AskKeySeconds = AskKeySeconds,
        };

        /// <summary>Lo que hay en el mueble con ese id (vacío si los datos no lo nombran).</summary>
        public LootContents LootFor(string fixtureId)
        {
            var contents = new LootContents();
            foreach (FixtureLoot entry in Loot)
            {
                if (entry.FixtureId != fixtureId) continue;
                contents.Cash += entry.Cash;
                contents.CashMax += Mathf.Max(entry.Cash, entry.CashMax);
                contents.Draws += entry.Draws;
                foreach (DrawData draw in entry.Table) contents.Table.Add(draw.ToDraw());
                foreach (ItemData item in entry.Items)
                {
                    contents.Items.Add(item.ToItem());
                }
            }
            return contents;
        }

        /// <summary>Tamaño de la grilla del mueble con ese id (4×3 si los datos no lo nombran).</summary>
        public Vector2Int GridSizeFor(string fixtureId)
        {
            foreach (FixtureLoot entry in Loot)
            {
                if (entry.FixtureId == fixtureId) return new Vector2Int(Mathf.Max(1, entry.GridWidth), Mathf.Max(1, entry.GridHeight));
            }
            return new Vector2Int(4, 3);
        }
    }
}
