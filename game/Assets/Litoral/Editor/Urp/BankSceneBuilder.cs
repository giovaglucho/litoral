using UnityEditor;
using UnityEngine;

namespace Litoral.Editor.Urp
{
    /// <summary>
    /// H3.1 (prueba chica, descartable): una ventanilla y un cajero provisorios, hechos con cajas, contra la fachada
    /// del Banco Ribereño (marca Banco del barrio). Sirven para probar el flujo de la cuenta antes de modelar el
    /// interior del banco en Blender. Ejes del armado: origen en la marca (vereda), +Z hacia la fachada.
    /// </summary>
    public static class BankSceneBuilder
    {
        public sealed class Parts
        {
            public Transform Counter;
            public Transform Atm;
            public Transform Entrance;
        }

        public static Parts Build(GameObject neighborhood, GameObject characterPrefab, SceneMaterials materials)
        {
            Transform mark = Mark(neighborhood, "Banco");
            var root = new GameObject("Banco (provisorio)").transform;
            root.SetPositionAndRotation(mark.position, Quaternion.Euler(0f, TowardsBlock(neighborhood, mark.position), 0f));

            Material desk = materials.Plain("Banco_Mostrador", new Color(0.32f, 0.22f, 0.15f), 0.45f);
            Material top = materials.Plain("Banco_Tapa", new Color(0.85f, 0.83f, 0.78f), 0.6f);
            Material steel = materials.Plain("Banco_Acero", new Color(0.55f, 0.58f, 0.6f), 0.7f);
            Material green = materials.Plain("Banco_Verde", new Color(0.12f, 0.36f, 0.26f), 0.5f);
            Material screen = materials.Emissive("Banco_Pantalla", new Color(0.45f, 0.8f, 1f), 1.6f);
            Material keys = materials.Plain("Banco_Teclado", new Color(0.12f, 0.12f, 0.14f), 0.3f);

            // Ventanilla: escritorio con tapa, separador de vidrio y una pantallita; el empleado detrás.
            var counter = new GameObject("Ventanilla").transform;
            counter.SetParent(root, false);
            counter.localPosition = new Vector3(-4f, 0f, 0f);
            Box(counter, "Escritorio", new Vector3(0f, 0.5f, 0.75f), new Vector3(1.8f, 1.0f, 0.6f), desk, true);
            Box(counter, "Tapa", new Vector3(0f, 1.02f, 0.72f), new Vector3(1.9f, 0.04f, 0.72f), top, false);
            Box(counter, "Separador", new Vector3(0f, 1.35f, 0.62f), new Vector3(1.6f, 0.62f, 0.02f),
                materials.Glass("Banco_Vidrio", new Color(0.8f, 0.9f, 0.95f, 0.25f)), false);
            Box(counter, "Franja", new Vector3(0f, 0.75f, 0.445f), new Vector3(1.8f, 0.12f, 0.01f), green, false);
            Box(counter, "Monitor", new Vector3(0.45f, 1.22f, 0.9f), new Vector3(0.4f, 0.28f, 0.03f), keys, false);
            var employee = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
            employee.name = "Empleado del banco";
            employee.transform.SetParent(counter, false);
            employee.transform.localPosition = new Vector3(0f, 0f, 1.35f);
            employee.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Material clothes = materials.Tinted("Ropa_Bancario", new Color(0.35f, 0.4f, 0.55f));
            foreach (SkinnedMeshRenderer skinned in employee.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skinned.name.StartsWith("Ropa")) skinned.sharedMaterial = clothes;
            }
            var counterStand = new GameObject("Ventanilla (donde se para el cliente)").transform;
            counterStand.SetParent(counter, false);
            counterStand.localPosition = new Vector3(0f, 0f, -0.15f);

            // Cajero automático: gabinete con pantalla y teclado, contra la fachada.
            var atm = new GameObject("Cajero automatico").transform;
            atm.SetParent(root, false);
            atm.localPosition = new Vector3(4f, 0f, 0f);
            Box(atm, "Gabinete", new Vector3(0f, 0.85f, 1.25f), new Vector3(0.85f, 1.7f, 0.6f), steel, true);
            Box(atm, "Frente", new Vector3(0f, 1.55f, 0.945f), new Vector3(0.85f, 0.3f, 0.01f), green, false);
            Box(atm, "Pantalla", new Vector3(0f, 1.2f, 0.94f), new Vector3(0.42f, 0.3f, 0.01f), screen, false);
            Box(atm, "Teclado", new Vector3(0f, 0.95f, 0.88f), new Vector3(0.36f, 0.05f, 0.16f), keys, false);
            Box(atm, "Ranura", new Vector3(0f, 0.8f, 0.945f), new Vector3(0.3f, 0.03f, 0.01f), keys, false);
            var atmStand = new GameObject("Cajero (donde se para el cliente)").transform;
            atmStand.SetParent(atm, false);
            atmStand.localPosition = new Vector3(0f, 0f, 0.35f);

            return new Parts { Counter = counterStand, Atm = atmStand, Entrance = root };
        }

        /// <summary>Hacia dónde queda la manzana del banco desde la marca (grados, redondeado a 90).</summary>
        private static float TowardsBlock(GameObject neighborhood, Vector3 from)
        {
            Vector3 center = from;
            foreach (Renderer renderer in neighborhood.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name.StartsWith("Manzana_1_2"))
                {
                    center = renderer.bounds.center;
                    break;
                }
            }
            Vector3 d = center - from;
            float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            float snapped = Mathf.Round(yaw / 90f) * 90f;
            Debug.Log($"[Litoral] Banco: la manzana queda a {yaw:0} grados de la marca; el armado mira a {snapped:0}");
            return snapped;
        }

        private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool solid)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            if (!solid) Object.DestroyImmediate(box.GetComponent<Collider>());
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
