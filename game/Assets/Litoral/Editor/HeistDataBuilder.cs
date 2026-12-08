using System.Collections.Generic;
using Litoral.Client.Heists;
using Litoral.Simulation.Inventory;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>
    /// Crea el asset con los números de los golpes chicos si todavía no existe.
    /// Una vez creado, el asset manda: regenerar no lo pisa; solo completa lo que agregó una versión nueva
    /// (<see cref="HeistSettings.DataVersion"/>).
    /// </summary>
    public static class HeistDataBuilder
    {
        public const string AssetPath = "Assets/Litoral/Data/Golpes/GolpesChicos.asset";

        public const int CurrentVersion = 4;

        public static HeistSettings GetOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<HeistSettings>(AssetPath);
            if (settings != null)
            {
                Upgrade(settings);
                return settings;
            }

            EditorFolders.Ensure("Assets/Litoral/Data/Golpes");
            settings = ScriptableObject.CreateInstance<HeistSettings>();
            // Valores iniciales propios de Litoral, pensados para un golpe chico de uno o dos minutos (GDD §3).
            settings.InteractDistance = 1.3f;
            settings.CancelSpeed = 0.6f;
            settings.PanelTamperSeconds = 7f;
            settings.PanelSmashSeconds = 1.5f;
            settings.DoorForceSeconds = 2.5f;
            settings.DoorPickSeconds = 8f;
            settings.DoorOpenSeconds = 0.8f;
            settings.RegisterSeconds = 5f;
            settings.CaseSmashSeconds = 1.2f;
            settings.CasePickSeconds = 6f;
            settings.CabinetSeconds = 4f;
            settings.SafeKeySeconds = 6f;
            settings.AskKeySeconds = 2f;
            settings.AimControlDistance = 8f;
            settings.AimControlConeDegrees = 22f;
            settings.EmployeeReactionSeconds = 4f;
            settings.KeyAskDistance = 2.6f;
            settings.CustomerFleeSpeed = 3.4f;
            settings.CustomerFreezeSeconds = 1.6f;
            settings.AlarmCountdownSeconds = 15f;
            settings.NeighborCallSeconds = 20f;
            settings.EscapeDistance = 60f;
            settings.ReopenSeconds = 45f;
            settings.Loot = new List<HeistSettings.FixtureLoot>
            {
                Loot("caja", 21800),
                Loot("vitrina-1", 0, ("Celular usado", 26000), ("Celular usado", 26000), ("Auriculares inalámbricos", 9500)),
                Loot("vitrina-2", 0, ("Reloj de pulsera", 34000), ("Encendedor de colección", 7500), ("Encendedor de colección", 7500)),
                Loot("gabinete", 6400, ("Tarjetas de recarga", 18000)),
                Loot("caja-fuerte", 112000),
            };
            settings.DataVersion = 1;
            Upgrade(settings, save: false);
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de los golpes chicos creados: " + AssetPath);
            return AssetDatabase.LoadAssetAtPath<HeistSettings>(AssetPath);
        }

        /// <summary>
        /// Versión 2 (H2.4, mochila en grilla): tamaño de la mochila, de la grilla de cada mueble y de cada objeto,
        /// y una notebook en el gabinete (para que no entre todo y haya que elegir).
        /// </summary>
        private static void Upgrade(HeistSettings settings, bool save = true)
        {
            if (settings.DataVersion >= CurrentVersion) return;
            if (settings.DataVersion < 2)
            {
                settings.BackpackWidth = 5;
                settings.BackpackHeight = 3;
                foreach (HeistSettings.FixtureLoot loot in settings.Loot)
                {
                    (int w, int h) = loot.FixtureId == "caja-fuerte" ? (3, 3) : loot.FixtureId == "gabinete" ? (4, 3) : (3, 2);
                    loot.GridWidth = w;
                    loot.GridHeight = h;
                    foreach (HeistSettings.ItemData item in loot.Items) (item.Width, item.Height) = SizeOf(item.Name);
                    if (loot.FixtureId == "gabinete" && loot.Items.TrueForAll(i => i.Name != "Notebook"))
                    {
                        loot.Items.Insert(0, new HeistSettings.ItemData { Name = "Notebook", Value = 64000, Width = 3, Height = 2 });
                    }
                }
            }
            if (settings.DataVersion < 3)
            {
                // Versión 3 (H2.5, fama): objetos extra que pueden aparecer al abrir un mueble.
                settings.BonusItems = new List<HeistSettings.ItemData>
                {
                    new HeistSettings.ItemData { Name = "Cadenita de oro", Value = 22000, Width = 1, Height = 1 },
                    new HeistSettings.ItemData { Name = "Perfume importado", Value = 15000, Width = 1, Height = 1 },
                    new HeistSettings.ItemData { Name = "Parlante portátil", Value = 12000, Width = 1, Height = 1 },
                    new HeistSettings.ItemData { Name = "Tablet", Value = 41000, Width = 2, Height = 1 },
                };
            }
            if (settings.DataVersion < 4)
            {
                // Versión 4 (GDD 3.0, contenedores de basura): rareza de cada objeto (color en la grilla y en el mapa).
                foreach (HeistSettings.FixtureLoot loot in settings.Loot)
                {
                    foreach (HeistSettings.ItemData item in loot.Items) item.Rarity = RarityOf(item.Name);
                }
                foreach (HeistSettings.ItemData item in settings.BonusItems) item.Rarity = RarityOf(item.Name);
            }
            settings.DataVersion = CurrentVersion;
            if (!save) return;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de los golpes chicos actualizados a la versión " + CurrentVersion);
        }

        /// <summary>Celdas que ocupa cada objeto conocido (los nuevos se ajustan en el asset).</summary>
        private static (int width, int height) SizeOf(string name)
        {
            switch (name)
            {
                case "Celular usado": return (1, 2);
                case "Tarjetas de recarga": return (2, 1);
                case "Notebook": return (3, 2);
                default: return (1, 1);
            }
        }

        /// <summary>Rareza de cada objeto conocido: común gris, poco común verde, raro violeta, legendario amarillo.</summary>
        public static ItemRarity RarityOf(string name)
        {
            switch (name)
            {
                case "Celular usado":
                case "Cadenita de oro":
                case "Perfume importado":
                    return ItemRarity.Uncommon;
                case "Reloj de pulsera":
                case "Notebook":
                case "Tablet":
                    return ItemRarity.Rare;
                default:
                    return ItemRarity.Common;
            }
        }

        private static HeistSettings.FixtureLoot Loot(string id, int cash, params (string name, int value)[] items)
        {
            var loot = new HeistSettings.FixtureLoot { FixtureId = id, Cash = cash };
            foreach ((string name, int value) in items) loot.Items.Add(new HeistSettings.ItemData { Name = name, Value = value });
            return loot;
        }
    }
}
