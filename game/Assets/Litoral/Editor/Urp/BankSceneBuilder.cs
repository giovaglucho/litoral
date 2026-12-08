using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor.Urp
{
    /// <summary>
    /// H3.1: el interior del Banco Ribereño. Las paredes, el mostrador, los cajeros y la bóveda vienen modelados en
    /// Blender (tools/blender/barrio_modelo.py, banco_con_interior); acá se ponen los empleados, los vidrios de las
    /// ventanillas, las pantallas de los cajeros y las luces, a partir de las marcas Banco_* del barrio.
    /// Ejes del banco: X a lo largo del frente, Z hacia adentro (igual que el kiosco).
    /// </summary>
    public static class BankSceneBuilder
    {
        private const string MarkName = "Banco";
        private const float CeilingHeight = 5.2f;

        public sealed class Parts
        {
            public Transform Root;
            public Transform[] Counters;
            public Transform[] Atms;
            public Transform Entrance;
        }

        public static Parts Build(GameObject neighborhood, GameObject characterPrefab, SceneMaterials materials)
        {
            Vector3 origin = Mark(neighborhood, MarkName + "_O").position;
            Vector3 alongFront = (Mark(neighborhood, MarkName + "_X").position - origin).normalized;
            Vector3 inward = (Mark(neighborhood, MarkName + "_Y").position - origin).normalized;
            var root = new GameObject("Banco Ribereño (interior)").transform;
            root.SetPositionAndRotation(origin, Quaternion.LookRotation(inward, Vector3.up));
            if (Vector3.Dot(root.right, alongFront) < 0.99f)
            {
                throw new System.InvalidOperationException("[Litoral] Los ejes del banco no coinciden con los de Blender");
            }

            Material glass = materials.Glass("Banco_Vidrio", new Color(0.8f, 0.9f, 0.95f, 0.18f));
            Material screen = materials.Emissive("Banco_Pantalla", new Color(0.35f, 0.7f, 1f), 1.8f);
            Material tube = materials.Emissive("Banco_Tubo", new Color(1f, 0.98f, 0.92f), 3f);
            Material clothes = materials.Tinted("Ropa_Bancario", new Color(0.35f, 0.4f, 0.55f));

            // Ventanillas: dónde se para el cliente, el vidrio y el empleado detrás.
            var counters = new List<Transform>();
            float sumX = 0f;
            for (int i = 1; HasMark(neighborhood, $"{MarkName}_Ventanilla_{i}"); i++)
            {
                Transform stand = Point(root, $"Ventanilla {i} (donde se para el cliente)", Mark(neighborhood, $"{MarkName}_Ventanilla_{i}").position);
                counters.Add(stand);
                sumX += stand.localPosition.x;
                Box(root, $"Vidrio de la ventanilla {i}", Mark(neighborhood, $"{MarkName}_Vidrio_{i}").position,
                    new Vector3(2.34f, 1.44f, 0.012f), glass);
                var employee = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
                employee.name = $"Empleado de la ventanilla {i}";
                employee.transform.SetParent(root, false);
                employee.transform.position = Mark(neighborhood, $"{MarkName}_Empleado_{i}").position;
                employee.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                foreach (SkinnedMeshRenderer skinned in employee.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (skinned.name.StartsWith("Ropa")) skinned.sharedMaterial = clothes;
                }
            }
            if (counters.Count == 0) throw new System.InvalidOperationException("[Litoral] El banco no tiene ventanillas");

            // Cajeros automáticos del vestíbulo: dónde se para el cliente y la pantalla prendida.
            var atms = new List<Transform>();
            for (int i = 1; HasMark(neighborhood, $"{MarkName}_Cajero_{i}"); i++)
            {
                atms.Add(Point(root, $"Cajero {i} (donde se para el cliente)", Mark(neighborhood, $"{MarkName}_Cajero_{i}").position));
                Box(root, $"Pantalla del cajero {i}", Mark(neighborhood, $"{MarkName}_Pantalla_{i}").position - root.right * 0.004f,
                    new Vector3(0.012f, 0.3f, 0.4f), screen);
            }

            // Luces del salón: tubos en el cielorraso y luces puntuales (solo dos con sombra).
            float center = sumX / counters.Count;
            (float x, float z, bool shadow)[] lamps =
            {
                (center - 11f, 4f, false), (center, 3.5f, true), (center + 11f, 4f, false),
                (center - 6f, 10.5f, false), (center + 6f, 10.5f, true),
            };
            foreach ((float x, float z, bool shadow) in lamps)
            {
                Vector3 at = root.TransformPoint(new Vector3(x, CeilingHeight - 0.05f, z));
                Box(root, "Tubo", at, new Vector3(2.2f, 0.05f, 0.3f), tube);
                var lamp = new GameObject("Luz del salón").AddComponent<Light>();
                lamp.transform.SetParent(root, false);
                lamp.transform.localPosition = new Vector3(x, CeilingHeight - 0.5f, z);
                lamp.type = LightType.Point;
                lamp.range = 12f;
                lamp.intensity = 2.2f;
                lamp.color = new Color(1f, 0.97f, 0.9f);
                lamp.shadows = shadow ? LightShadows.Soft : LightShadows.None;
            }

            Debug.Log($"[Litoral] Banco: {counters.Count} ventanillas y {atms.Count} cajeros");
            return new Parts
            {
                Root = root,
                Counters = counters.ToArray(),
                Atms = atms.ToArray(),
                Entrance = Mark(neighborhood, MarkName),
            };
        }

        private static Transform Point(Transform root, string name, Vector3 position)
        {
            var point = new GameObject(name).transform;
            point.SetParent(root, false);
            point.position = position;
            return point;
        }

        private static void Box(Transform root, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.transform.SetParent(root, false);
            box.transform.position = position;
            box.transform.localRotation = Quaternion.identity;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static bool HasMark(GameObject root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Marca_" + name) return true;
            }
            return false;
        }

        private static Transform Mark(GameObject root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == "Marca_" + name) return child;
            }
            throw new System.InvalidOperationException("[Litoral] El barrio no tiene la marca " + name);
        }
    }
}
