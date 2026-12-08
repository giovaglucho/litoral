using System;
using System.Collections.Generic;
using System.IO;
using Litoral.Client.Fame;
using Litoral.Client.Fencing;
using Litoral.Client.Heists;
using Litoral.Client.Trash;
using Litoral.Simulation.Economy;
using Litoral.Simulation.Fame;
using Litoral.Simulation.Fencing;
using Litoral.Simulation.Heists;
using Litoral.Simulation.Inventory;
using Litoral.Simulation.Trash;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor
{
    /// <summary>
    /// Planilla de economía: juega miles de golpes al kiosco y de contenedores con los datos actuales y anota
    /// cuánto deja cada uno, por nivel de fama, en builds/economia/&lt;etiqueta&gt;.json
    /// (tools/economia.ps1 -Etiqueta antes|despues; la hoja con gráficos la arma tools/economia_hoja.py).
    /// </summary>
    public static class EconomyReport
    {
        private const int Heists = 20000;
        private const int Bins = 20000;
        /// <summary>Supuesto: caminar adentro, escaparse y vender, por golpe (s). Se muestra en la hoja.</summary>
        private const float OverheadSeconds = 90f;

        private static readonly string[] Fixtures = { "caja", "vitrina-1", "vitrina-2", "gabinete", "caja-fuerte" };

        [Serializable]
        private sealed class Level
        {
            public int level;
            public float mean;
            public int p10;
            public int median;
            public int p90;
            public int max;
            public float perMinute;
        }

        [Serializable]
        private sealed class Purchase
        {
            public string name;
            public int cost;
            public float heistsFame1;
            public float heistsFame4;
        }

        [Serializable]
        private sealed class Report
        {
            public string label;
            public string date;
            public float actionSeconds;
            public float overheadSeconds;
            public float reopenSeconds;
            public float cycleSeconds;
            public float fenceRate;
            public List<Level> heist = new List<Level>();
            public float binMean;
            public int binMedian;
            public int binP90;
            public int binMax;
            public List<Purchase> purchases = new List<Purchase>();
            public List<int> samplesFame1 = new List<int>();
            public List<int> samplesFame4 = new List<int>();
        }

        public static void Run()
        {
            string label = Arg("-etiqueta") ?? "actual";
            var heist = AssetDatabase.LoadAssetAtPath<HeistSettings>(HeistDataBuilder.AssetPath);
            var fame = AssetDatabase.LoadAssetAtPath<FameSettings>(FameDataBuilder.AssetPath);
            var fenceSettings = AssetDatabase.LoadAssetAtPath<FenceSettings>(FenceDataBuilder.AssetPath);
            var trashSettings = AssetDatabase.LoadAssetAtPath<TrashSettings>(TrashDataBuilder.AssetPath);
            if (heist == null || fame == null || fenceSettings == null || trashSettings == null)
                throw new InvalidOperationException("[Litoral] Faltan assets de datos para la planilla de economía");

            HeistTuning tuning = heist.ToTuning();
            FameTuning fameTuning = fame.ToTuning();
            FenceTuning fence = fenceSettings.ToTuning();
            TrashTuning trash = trashSettings.ToTuning();

            var fixtures = new List<LootContents>();
            foreach (string id in Fixtures) fixtures.Add(heist.LootFor(id));
            var bonus = new List<LootItem>();
            foreach (HeistSettings.ItemData item in heist.BonusItems) bonus.Add(item.ToItem());

            // Tiempo de las acciones de un golpe completo al kiosco (panel, puerta, caja, dos vitrinas, gabinete,
            // pedir la llave y abrir la caja fuerte).
            float action = tuning.PanelTamperSeconds + tuning.DoorForceSeconds + tuning.RegisterSeconds
                + 2f * tuning.CaseSmashSeconds + tuning.CabinetSeconds + tuning.AskKeySeconds + tuning.SafeKeySeconds;
            // Con un solo local, el próximo golpe espera a que reabra (el reloj corre desde que se fue).
            float cycle = action + Mathf.Max(OverheadSeconds, tuning.ReopenSeconds);

            var report = new Report
            {
                label = label,
                date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                actionSeconds = action,
                overheadSeconds = OverheadSeconds,
                reopenSeconds = tuning.ReopenSeconds,
                cycleSeconds = cycle,
                fenceRate = fence.PriceRate,
            };

            for (int level = 1; level <= FameTuning.MaxLevel; level++)
            {
                var random = new System.Random(1000 + level);
                var samples = new List<int>(Heists);
                for (int i = 0; i < Heists; i++)
                {
                    samples.Add(EconomyModel.HeistValue(fixtures, bonus, fameTuning.ExtraLootChance[level - 1], fence,
                        fameTuning.PriceFactor[level - 1], random));
                }
                EconomySummary s = EconomyModel.Summarize(samples);
                report.heist.Add(new Level
                {
                    level = level, mean = s.Mean, p10 = s.P10, median = s.Median, p90 = s.P90, max = s.Max,
                    perMinute = s.Mean * 60f / cycle,
                });
                if (level == 1) report.samplesFame1 = samples.GetRange(0, 2000);
                if (level == 4) report.samplesFame4 = samples.GetRange(0, 2000);
            }

            var bins = new List<int>(Bins);
            for (int i = 0; i < Bins; i++) bins.Add(EconomyModel.BinValue(trash, fence, 1f, 5000 + i));
            EconomySummary b = EconomyModel.Summarize(bins);
            report.binMean = b.Mean;
            report.binMedian = b.Median;
            report.binP90 = b.P90;
            report.binMax = b.Max;

            // Compras de referencia (precios del género, adaptados; las que Litoral todavía no vende, como guía).
            AddPurchase(report, "Cuenta del banco", 5000);
            AddPurchase(report, "Bolso (desbloqueo + compra)", 7500);
            AddPurchase(report, "Ganzúa (desbloqueo + compra)", 5050);
            AddPurchase(report, "Auto básico", 200000);

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "builds", "economia"));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, label + ".json");
            File.WriteAllText(path, JsonUtility.ToJson(report, true));
            Debug.Log($"[Litoral] Planilla de economía ({label}): {path}");
        }

        private static void AddPurchase(Report report, string name, int cost)
        {
            report.purchases.Add(new Purchase
            {
                name = name,
                cost = cost,
                heistsFame1 = cost / Mathf.Max(1f, report.heist[0].mean),
                heistsFame4 = cost / Mathf.Max(1f, report.heist[3].mean),
            });
        }

        private static string Arg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name) return args[i + 1];
            }
            return null;
        }
    }
}
