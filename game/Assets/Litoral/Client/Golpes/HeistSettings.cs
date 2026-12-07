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
        }

        [Serializable]
        public sealed class FixtureLoot
        {
            [Tooltip("Id del mueble en la escena (caja, vitrina-1, gabinete, caja-fuerte...)")] public string FixtureId;
            [Tooltip("$ en efectivo")] public int Cash;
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
        [Tooltip("s")] public float DoorForceSeconds;
        [Tooltip("s")] public float DoorPickSeconds;
        [Tooltip("s")] public float DoorOpenSeconds;
        [Tooltip("s")] public float RegisterSeconds;
        [Tooltip("s")] public float CaseSmashSeconds;
        [Tooltip("s")] public float CasePickSeconds;
        [Tooltip("s")] public float CabinetSeconds;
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
        [Tooltip("s desde el aviso hasta que llega")] public float PoliceResponseSeconds;
        [Tooltip("m/s corriendo")] public float OfficerSprintSpeed;
        [Tooltip("m")] public float ArrestDistance;
        [Tooltip("s de contacto para esposar")] public float ArrestSeconds;
        [Tooltip("m desde la puerta para escaparse")] public float EscapeDistance;
        [Tooltip("m de ventaja sobre el policía para escaparse")] public float LoseDistance;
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
            PoliceResponseSeconds = PoliceResponseSeconds,
            ArrestDistance = ArrestDistance,
            ArrestSeconds = ArrestSeconds,
            EscapeDistance = EscapeDistance,
            LoseDistance = LoseDistance,
            ReopenSeconds = ReopenSeconds,
            PanelTamperSeconds = PanelTamperSeconds,
            PanelSmashSeconds = PanelSmashSeconds,
            DoorForceSeconds = DoorForceSeconds,
            DoorPickSeconds = DoorPickSeconds,
            DoorOpenSeconds = DoorOpenSeconds,
            RegisterSeconds = RegisterSeconds,
            CaseSmashSeconds = CaseSmashSeconds,
            CasePickSeconds = CasePickSeconds,
            CabinetSeconds = CabinetSeconds,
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
                foreach (ItemData item in entry.Items)
                {
                    contents.Items.Add(new LootItem(item.Name, item.Value, item.Width, item.Height));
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
