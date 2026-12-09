using System.Collections.Generic;
using Litoral.Client.Trash;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Trash;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>
    /// Crea el asset con los números de los contenedores de basura si todavía no existe. Después, el asset manda: solo se
    /// completa lo que agregó una versión nueva (<see cref="TrashSettings.DataVersion"/>).
    /// </summary>
    public static class TrashDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Basura/Basura.asset";

        /// <summary>1: sesión 21 (A8–A9), cinco rarezas y cada objeto en la suya.</summary>
        public const int CurrentVersion = 1;

        public static TrashSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<TrashSettings>(AssetPath);
            if (settings != null)
            {
                Upgrade(settings);
                return settings;
            }

            EditorFolders.Ensure("Assets/Litoral/Data/Basura");
            settings = ScriptableObject.CreateInstance<TrashSettings>();
            // Como en el género (GDD 3.0): 1 a 3 cosas, cada una se revela en 1,1 s, se vuelve a llenar a los 10 minutos.
            // Lo más común es basura (de a $ 10, se apila de a 50); efectivo suelto; anillos, historietas y paquetes
            // menos; la figurita dorada casi nunca.
            settings.Loot = new List<TrashSettings.LootData>
            {
                Item("Basura", TrashLootKind.Item, 60f, 10, 10, 2, 1, ItemRarity.Common, 50, 3, 15),
                Item("Efectivo", TrashLootKind.Cash, 18f, 50, 400, 1, 1, ItemRarity.Common),
                Item("Anillo", TrashLootKind.Item, 8f, 300, 300, 1, 1, ItemRarity.Uncommon),
                Item("Paquete", TrashLootKind.Package, 8f, 0, 0, 1, 1, ItemRarity.Uncommon, 5),
                Item("Historieta", TrashLootKind.Item, 5f, 600, 600, 1, 2, ItemRarity.Uncommon),
                Item("Figurita dorada", TrashLootKind.Item, 0.4f, 5000, 5000, 1, 1, ItemRarity.Epic),
            };
            // Un paquete se convierte en algo que ya existe en el barrio (los decodificadores llegan más adelante).
            settings.PackageContents = new List<TrashSettings.LootData>
            {
                Item("Auriculares inalámbricos", TrashLootKind.Item, 30f, 150, 150, 1, 1, ItemRarity.Common),
                Item("Parlante portátil", TrashLootKind.Item, 25f, 500, 500, 1, 1, ItemRarity.Uncommon),
                Item("Perfume importado", TrashLootKind.Item, 20f, 600, 600, 1, 1, ItemRarity.Uncommon),
                Item("Cadenita de oro", TrashLootKind.Item, 12f, 900, 900, 1, 1, ItemRarity.Uncommon),
                Item("Celular usado", TrashLootKind.Item, 8f, 450, 450, 1, 2, ItemRarity.Uncommon),
                Item("Reloj de pulsera", TrashLootKind.Item, 5f, 600, 600, 1, 1, ItemRarity.Uncommon),
            };
            settings.DataVersion = CurrentVersion;
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de la basura creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<TrashSettings>(AssetPath);
        }

        private static void Upgrade(TrashSettings settings)
        {
            if (settings.DataVersion >= CurrentVersion) return;
            // Versión 1 (sesión 21, A8–A9): historieta, parlante y reloj de pulsera poco comunes; figurita dorada épica.
            foreach (TrashSettings.LootData loot in settings.Loot) ApplyFidelity(loot);
            foreach (TrashSettings.LootData loot in settings.PackageContents) ApplyFidelity(loot);
            settings.DataVersion = CurrentVersion;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de la basura actualizados a la versión " + CurrentVersion);
        }

        private static void ApplyFidelity(TrashSettings.LootData loot)
        {
            if (loot.Kind == TrashLootKind.Cash || !LootFidelity.TryGet(loot.Name, out LootFidelity.Entry e)) return;
            loot.Rarity = e.Rarity;
            if (e.Value > 0) loot.MinValue = loot.MaxValue = e.Value;
            if (e.Width > 0) (loot.Width, loot.Height) = (e.Width, e.Height);
            if (e.Stack > 0) loot.StackLimit = e.Stack;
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
