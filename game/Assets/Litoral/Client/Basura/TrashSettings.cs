using System;
using System.Collections.Generic;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Trash;
using UnityEngine;

namespace Litoral.Client.Trash
{
    /// <summary>Datos de diseño de los contenedores de basura (asset editable en Assets/Litoral/Data/Basura).</summary>
    [CreateAssetMenu(menuName = "Litoral/Basura", fileName = "Basura")]
    public sealed class TrashSettings : ScriptableObject
    {
        [Serializable]
        public sealed class LootData
        {
            public string Name;
            public TrashLootKind Kind;
            [Tooltip("más alto, más común")] public float Weight = 1f;
            [Tooltip("$ de cada uno (en efectivo, el mínimo)")] public int MinValue;
            [Tooltip("$ de cada uno (en efectivo, el máximo)")] public int MaxValue;
            [Tooltip("celdas")] public int Width = 1;
            [Tooltip("celdas")] public int Height = 1;
            public ItemRarity Rarity;
            [Tooltip("cuántos entran en una pila (1 = no se apila)")] public int StackLimit = 1;
            [Tooltip("cuántos salen juntos, mínimo")] public int MinCount = 1;
            [Tooltip("cuántos salen juntos, máximo")] public int MaxCount = 1;

            public TrashLoot ToLoot() => new TrashLoot
            {
                Name = Name, Kind = Kind, Weight = Weight, MinValue = MinValue, MaxValue = MaxValue, Width = Width,
                Height = Height, Rarity = Rarity, StackLimit = StackLimit, MinCount = MinCount, MaxCount = MaxCount,
            };
        }

        [Tooltip("versión de los datos (la completa el constructor de datos)")] public int DataVersion;

        [Header("Contenedor")]
        [Tooltip("m para tocar E")] public float InteractDistance = 2.2f;
        [Tooltip("m: más lejos se cierra solo")] public float CloseDistance = 3f;
        [Tooltip("s por cada cosa que se revela")] public float RevealSeconds = 1.1f;
        [Tooltip("s desde que se abre hasta que se vuelve a llenar")] public float RefillSeconds = 600f;
        [Tooltip("cosas por contenedor, mínimo")] public int MinItems = 1;
        [Tooltip("cosas por contenedor, máximo")] public int MaxItems = 3;
        [Tooltip("celdas")] public int GridWidth = 5;
        [Tooltip("celdas")] public int GridHeight = 3;

        [Header("Qué puede salir")]
        public List<LootData> Loot = new List<LootData>();

        [Header("Qué sale de un paquete")]
        public List<LootData> PackageContents = new List<LootData>();

        public TrashTuning ToTuning()
        {
            var tuning = new TrashTuning
            {
                InteractDistance = InteractDistance,
                CloseDistance = CloseDistance,
                RevealSeconds = RevealSeconds,
                RefillSeconds = RefillSeconds,
                MinItems = MinItems,
                MaxItems = MaxItems,
                GridWidth = GridWidth,
                GridHeight = GridHeight,
            };
            foreach (LootData loot in Loot) tuning.Loot.Add(loot.ToLoot());
            foreach (LootData loot in PackageContents) tuning.PackageContents.Add(loot.ToLoot());
            return tuning;
        }
    }
}
