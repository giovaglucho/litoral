using System.Collections.Generic;
using Litoral.Client.Trash;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Trash;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>Crea el asset con los números de los contenedores de basura si todavía no existe. Después, el asset manda.</summary>
    public static class TrashDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Basura/Basura.asset";

        public static TrashSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<TrashSettings>(AssetPath);
            if (settings != null) return settings;

            EditorFolders.Ensure("Assets/Litoral/Data/Basura");
            settings = ScriptableObject.CreateInstance<TrashSettings>();
            // Como en el género (GDD 3.0): 1 a 3 cosas, cada una se revela en 1,1 s, se vuelve a llenar a los 10 minutos.
            // Lo más común es basura (de a $ 10, se apila de a 50); efectivo suelto; anillos, historietas y paquetes
            // menos; la figurita dorada casi nunca.
            settings.Loot = new List<TrashSettings.LootData>
            {
                Item("Basura", TrashLootKind.Item, 60f, 10, 10, 2, 1, ItemRarity.Common, 50, 3, 15),
                Item("Efectivo", TrashLootKind.Cash, 18f, 300, 1500, 1, 1, ItemRarity.Common),
                Item("Anillo", TrashLootKind.Item, 8f, 4000, 4000, 1, 1, ItemRarity.Uncommon),
                Item("Paquete", TrashLootKind.Package, 8f, 0, 0, 1, 1, ItemRarity.Uncommon, 5),
                Item("Historieta", TrashLootKind.Item, 5f, 6000, 6000, 1, 2, ItemRarity.Rare),
                Item("Figurita dorada", TrashLootKind.Item, 0.4f, 80000, 80000, 1, 1, ItemRarity.Legendary),
            };
            // Un paquete se convierte en algo que ya existe en el barrio (los decodificadores llegan más adelante).
            settings.PackageContents = new List<TrashSettings.LootData>
            {
                Item("Auriculares inalámbricos", TrashLootKind.Item, 30f, 9500, 9500, 1, 1, ItemRarity.Common),
                Item("Parlante portátil", TrashLootKind.Item, 25f, 12000, 12000, 1, 1, ItemRarity.Common),
                Item("Perfume importado", TrashLootKind.Item, 20f, 15000, 15000, 1, 1, ItemRarity.Uncommon),
                Item("Cadenita de oro", TrashLootKind.Item, 12f, 22000, 22000, 1, 1, ItemRarity.Uncommon),
                Item("Celular usado", TrashLootKind.Item, 8f, 26000, 26000, 1, 2, ItemRarity.Uncommon),
                Item("Reloj de pulsera", TrashLootKind.Item, 5f, 34000, 34000, 1, 1, ItemRarity.Rare),
            };
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de la basura creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<TrashSettings>(AssetPath);
        }

        private static TrashSettings.LootData Item(string name, TrashLootKind kind, float weight, int min, int max,
            int width, int height, ItemRarity rarity, int stack = 1, int minCount = 1, int maxCount = 1) =>
            new TrashSettings.LootData
            {
                Name = name, Kind = kind, Weight = weight, MinValue = min, MaxValue = max, Width = width, Height = height,
                Rarity = rarity, StackLimit = stack, MinCount = minCount, MaxCount = maxCount,
            };
    }
}
