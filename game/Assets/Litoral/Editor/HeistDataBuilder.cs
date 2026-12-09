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

        public const int CurrentVersion = 9;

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
            if (settings.DataVersion < 5) ApplyEconomy(settings);
            if (settings.DataVersion < 6)
            {
                // Versión 6 (MB.3, tiempos medidos en partidas del género y adaptados): acciones más cortas,
                // cuenta de la alarma de 10 s y 0,75 s por objeto al sacarlo de un mueble.
                settings.PanelTamperSeconds = 5f;
                settings.DoorForceSeconds = 3f;
                settings.RegisterSeconds = 3f;
                settings.CabinetSeconds = 1.6f;
                settings.CaseSmashSeconds = 0.25f;
                settings.AlarmCountdownSeconds = 10f;
                settings.TakeItemSeconds = 0.75f;
            }
            if (settings.DataVersion < 7)
            {
                // Versión 7 (MB.3): lo que hay en un mueble se revela de a uno, como en la basura (1,1 s cada cosa).
                settings.RevealItemSeconds = 1.1f;
            }
            if (settings.DataVersion < 8)
            {
                // Versión 8 (sesión 19, tarea 2): la ganzúa es de un solo uso y tarda exactamente lo que en el género, igual
                // que romper: puerta y caja registradora 3,1 s las dos formas (medido: BREACHING 3,1 s con Break o Lockpick).
                settings.DoorForceSeconds = 3.1f;
                settings.DoorPickSeconds = 3.1f;
                settings.RegisterSeconds = 3.1f;
                settings.RegisterPickSeconds = 3.1f;
            }
            if (settings.DataVersion < 9)
            {
                // Versión 9 (sesión 21, A8–A9): cinco rarezas como en el género y cada objeto en la que le toca por su valor
                // (reloj de oro y lingote legendarios; álbum y whisky exóticos; tablet épica a $ 2.200; parlante y tarjetas
                // poco comunes); el lingote pasa a 2×1, $ 52.000 y pila de 5.
                foreach (HeistSettings.FixtureLoot loot in settings.Loot)
                {
                    foreach (HeistSettings.ItemData item in loot.Items) ApplyFidelity(item);
                    foreach (HeistSettings.DrawData draw in loot.Table)
                    {
                        if (draw.HasItem) ApplyFidelity(draw.Item);
                    }
                }
                foreach (HeistSettings.ItemData item in settings.BonusItems) ApplyFidelity(item);
            }
            settings.DataVersion = CurrentVersion;
            if (!save) return;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("[Litoral] Datos de los golpes chicos actualizados a la versión " + CurrentVersion);
        }

        /// <summary>
        /// Versión 5 (sesión 15, equilibrio de la economía con valores del género adaptados): el kiosco deja
        /// $ 1.800–5.000 fijos como un comercio chico, la caja fuerte sortea (casi siempre poco, a veces algo raro),
        /// el reducidor paga la etiqueta y el local reabre a los 3 minutos.
        /// </summary>
        private static void ApplyEconomy(HeistSettings settings)
        {
            settings.ReopenSeconds = 180f;
            settings.Loot = new List<HeistSettings.FixtureLoot>
            {
                Fixture("caja", 400, 1200, 3, 2),
                Fixture("vitrina-1", 0, 0, 3, 2, Item("Celular usado", 450, 1, 2, ItemRarity.Uncommon),
                    Item("Celular usado", 450, 1, 2, ItemRarity.Uncommon), Item("Auriculares inalámbricos", 150)),
                Fixture("vitrina-2", 0, 0, 3, 2, Item("Reloj de pulsera", 600, 1, 1, ItemRarity.Uncommon),
                    Item("Encendedor de colección", 80), Item("Encendedor de colección", 80)),
                Fixture("gabinete", 100, 400, 4, 3, Item("Notebook", 900, 3, 2, ItemRarity.Uncommon),
                    Item("Tarjetas de recarga", 250, 2, 1)),
                Fixture("caja-fuerte", 200, 800, 3, 3),
            };
            HeistSettings.FixtureLoot safe = settings.Loot[4];
            safe.Draws = 2;
            safe.Table = new List<HeistSettings.DrawData>
            {
                Draw(40f),
                Draw(30f, 500, 1500),
                Draw(15f, item: Item("Cadenita de oro", 900, 1, 1, ItemRarity.Uncommon)),
                Draw(6f, item: Item("Fajo de dólares", 4000, 1, 1, ItemRarity.Uncommon)),
                Draw(0.75f, item: Item("Reloj de oro", 27000, 1, 1, ItemRarity.Epic)),
                Draw(0.3f, item: Item("Lingote de oro", 60000, 1, 1, ItemRarity.Epic)),
                Draw(0.08f, item: Item("Álbum de figuritas completo", 150000, 1, 2, ItemRarity.Legendary)),
                Draw(0.05f, item: Item("Whisky de reserva", 200000, 1, 2, ItemRarity.Legendary)),
            };
            settings.BonusItems = new List<HeistSettings.ItemData>
            {
                Item("Cadenita de oro", 900, 1, 1, ItemRarity.Uncommon),
                Item("Perfume importado", 600, 1, 1, ItemRarity.Uncommon),
                Item("Parlante portátil", 500),
                Item("Tablet", 1600, 2, 1, ItemRarity.Epic),
            };
        }

        private static void ApplyFidelity(HeistSettings.ItemData item)
        {
            if (item == null || !LootFidelity.TryGet(item.Name, out LootFidelity.Entry e)) return;
            item.Rarity = e.Rarity;
            if (e.Value > 0) item.Value = e.Value;
            if (e.Width > 0) (item.Width, item.Height) = (e.Width, e.Height);
            if (e.Stack > 0) item.StackLimit = e.Stack;
        }

        private static HeistSettings.FixtureLoot Fixture(string id, int cash, int cashMax, int width, int height,
            params HeistSettings.ItemData[] items) => new HeistSettings.FixtureLoot
        {
            FixtureId = id, Cash = cash, CashMax = cashMax, GridWidth = width, GridHeight = height,
            Items = new List<HeistSettings.ItemData>(items),
        };

        private static HeistSettings.ItemData Item(string name, int value, int width = 1, int height = 1,
            ItemRarity rarity = ItemRarity.Common) => new HeistSettings.ItemData
        {
            Name = name, Value = value, Width = width, Height = height, Rarity = rarity,
        };

        private static HeistSettings.DrawData Draw(float weight, int cashMin = 0, int cashMax = 0,
            HeistSettings.ItemData item = null) => new HeistSettings.DrawData
        {
            Weight = weight, CashMin = cashMin, CashMax = cashMax, HasItem = item != null,
            Item = item ?? new HeistSettings.ItemData(),
        };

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

        /// <summary>Rareza de cada objeto conocido (las cinco del género, A8).</summary>
        public static ItemRarity RarityOf(string name) =>
            LootFidelity.TryGet(name, out LootFidelity.Entry e) ? e.Rarity : ItemRarity.Common;

        private static HeistSettings.FixtureLoot Loot(string id, int cash, params (string name, int value)[] items)
        {
            var loot = new HeistSettings.FixtureLoot { FixtureId = id, Cash = cash };
            foreach ((string name, int value) in items) loot.Items.Add(new HeistSettings.ItemData { Name = name, Value = value });
            return loot;
        }
    }
}
