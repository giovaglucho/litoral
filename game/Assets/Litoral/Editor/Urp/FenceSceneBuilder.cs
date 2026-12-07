using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Litoral.Editor.Urp
{
    /// <summary>
    /// H2.4: pone en el barrio el furgón del reducidor (modelado en Blender: tools/blender/furgon_utilitario.py)
    /// con la mesa, el reducidor, los fajos de plata y los lugares donde puede estacionar.
    /// Los lugares salen de las marcas Reducidor_1, _2 y _3 del barrio (el punto donde se para el cliente,
    /// frente a la mesa); el furgón queda estacionado detrás, contra el cordón.
    /// </summary>
    public static class FenceSceneBuilder
    {
        /// <summary>Dónde se para el cliente, en los ejes del furgón (adelante = +Z): frente a la mesa de atrás.</summary>
        public static readonly Vector3 CounterLocal = new Vector3(0f, 0f, -4.05f);

        public sealed class Parts
        {
            public Transform Van;
            public Transform Counter;
            public Transform[] Spots;
            public GameObject[] CashStacks;
        }

        // Por marca: hacia dónde mira el furgón (grados), cuánto se corre de costado hacia el cordón y cuánto
        // hacia adelante (m). Las marcas de las esquinas caen en el cruce: el furgón estaciona pasando la senda.
        private static readonly (string mark, float yaw, float side, float ahead)[] Places =
        {
            ("Reducidor_1", 0f, 0.6f, 13f),
            ("Reducidor_2", 0f, 0.6f, 13f),
            ("Reducidor_3", 0f, 0f, 0f),
        };

        public static Parts Build(GameObject neighborhood, GameObject characterPrefab, SceneMaterials materials)
        {
            GameObject vanPrefab = OwnArtImporter.ImportVan();
            var parts = new Parts();
            var root = new GameObject("Reducidor").transform;

            var spots = new List<Transform>();
            foreach ((string mark, float yaw, float side, float ahead) in Places)
            {
                Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
                Vector3 counter = Mark(neighborhood, mark).position + rotation * new Vector3(0f, 0f, ahead);
                var spot = new GameObject("Lugar " + mark).transform;
                spot.SetParent(root, false);
                spot.SetPositionAndRotation(counter - rotation * CounterLocal + rotation * new Vector3(side, 0f, 0f), rotation);
                spots.Add(spot);
            }
            parts.Spots = spots.ToArray();

            var van = (GameObject)PrefabUtility.InstantiatePrefab(vanPrefab);
            van.name = "Furgon del reducidor";
            van.transform.SetParent(root, false);
            parts.Van = van.transform;

            var counterPoint = new GameObject("Mostrador (donde se para el cliente)").transform;
            counterPoint.SetParent(van.transform, false);
            counterPoint.localPosition = CounterLocal;
            parts.Counter = counterPoint;

            // El reducidor, sentado en su banquito entre la mesa y el furgón, mirando al cliente
            var fence = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
            fence.name = "Reducidor (persona)";
            fence.transform.SetParent(van.transform, false);
            fence.transform.localPosition = new Vector3(-0.15f, 0f, -2.62f);
            fence.transform.localRotation = Quaternion.identity;
            Material clothes = materials.Tinted("Ropa_Reducidor", new Color(0.55f, 0.48f, 0.4f));
            foreach (SkinnedMeshRenderer skinned in fence.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skinned.name.StartsWith("Ropa")) skinned.sharedMaterial = clothes;
            }

            // Fajos de billetes sobre la mesa (se prenden según cuánto pagó)
            Material bills = materials.Plain("Billetes", new Color(0.42f, 0.55f, 0.38f), 0.2f);
            Material band = materials.Plain("Faja", new Color(0.85f, 0.8f, 0.65f), 0.3f);
            var stacks = new List<GameObject>();
            Vector3[] places =
            {
                new Vector3(-0.1f, 0f, -3.32f), new Vector3(0.12f, 0f, -3.36f), new Vector3(0.0f, 0.035f, -3.33f),
                new Vector3(-0.3f, 0f, -3.3f), new Vector3(0.32f, 0f, -3.34f), new Vector3(0.2f, 0.035f, -3.35f),
            };
            for (int i = 0; i < places.Length; i++)
            {
                var stack = new GameObject("Fajo " + (i + 1));
                stack.transform.SetParent(van.transform, false);
                stack.transform.localPosition = places[i] + new Vector3(0f, 0.775f, 0f);
                stack.transform.localRotation = Quaternion.Euler(0f, (i * 37) % 25 - 12f, 0f);
                Box(stack.transform, "Billetes", Vector3.zero, new Vector3(0.16f, 0.03f, 0.07f), bills);
                Box(stack.transform, "Faja", Vector3.zero, new Vector3(0.03f, 0.032f, 0.072f), band);
                stack.SetActive(false);
                stacks.Add(stack);
            }
            parts.CashStacks = stacks.ToArray();
            van.transform.SetPositionAndRotation(parts.Spots[0].position, parts.Spots[0].rotation);
            return parts;
        }

        private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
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
