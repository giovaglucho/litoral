using UnityEditor;
using UnityEngine;

namespace Litoral.Editor.Urp
{
    /// <summary>
    /// F3 parte B: el hall de la comisaría. Paredes, mesa de entradas, banco de espera y casilleros vienen modelados en
    /// Blender (tools/blender/barrio_modelo.py, comisaria_con_interior); acá se pone el agente de guardia detrás de la
    /// mesa, los tubos y las luces, a partir de las marcas Comisaria_*. Ejes: X a lo largo del frente, Z hacia adentro.
    /// </summary>
    public static class PoliceStationSceneBuilder
    {
        private const string MarkName = "Comisaria";
        private const float CeilingHeight = 4.2f;
        public const float HallWidth = 12f;
        public const float HallDepth = 8.5f;

        public sealed class Parts
        {
            public Transform Root;
            /// <summary>Dónde se para el que se anota.</summary>
            public Transform Desk;
            public Transform Agent;
            /// <summary>Centro del hall a lo largo del frente (eje X de la raíz).</summary>
            public float HallCenterX;
        }

        public static Parts Build(GameObject neighborhood, GameObject characterPrefab, SceneMaterials materials)
        {
            Vector3 origin = Mark(neighborhood, MarkName + "_O").position;
            Vector3 alongFront = (Mark(neighborhood, MarkName + "_X").position - origin).normalized;
            Vector3 inward = (Mark(neighborhood, MarkName + "_Y").position - origin).normalized;
            var root = new GameObject("Comisaría 4.ª (hall)").transform;
            root.SetPositionAndRotation(origin, Quaternion.LookRotation(inward, Vector3.up));
            if (Vector3.Dot(root.right, alongFront) < 0.99f)
            {
                throw new System.InvalidOperationException("[Litoral] Los ejes de la comisaría no coinciden con los de Blender");
            }

            var desk = new GameObject("Mesa de entradas (donde se para el que se anota)").transform;
            desk.SetParent(root, false);
            desk.position = Mark(neighborhood, MarkName + "_Mesa").position;
            float center = desk.localPosition.x;

            Material uniform = materials.Tinted("Ropa_Policia", new Color(0.42f, 0.62f, 1.5f));
            var agent = (GameObject)PrefabUtility.InstantiatePrefab(characterPrefab);
            agent.name = "Agente de guardia";
            agent.transform.SetParent(root, false);
            agent.transform.position = Mark(neighborhood, MarkName + "_Agente").position;
            agent.transform.localRotation = Quaternion.identity; // el modelo ya viene girado: así mira hacia la puerta
            foreach (SkinnedMeshRenderer skinned in agent.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (skinned.name.StartsWith("Ropa")) skinned.sharedMaterial = uniform;
            }

            Material tube = materials.Emissive("Comisaria_Tubo", new Color(0.95f, 0.98f, 1f), 3f);
            (float x, float z, bool shadow)[] lamps = { (center - 3.5f, 2.6f, false), (center + 3.5f, 2.6f, true), (center, 6.6f, false) };
            foreach ((float x, float z, bool shadow) in lamps)
            {
                Box(root, "Tubo", root.TransformPoint(new Vector3(x, CeilingHeight - 0.05f, z)), new Vector3(1.8f, 0.05f, 0.25f), tube);
                var lamp = new GameObject("Luz del hall").AddComponent<Light>();
                lamp.transform.SetParent(root, false);
                lamp.transform.localPosition = new Vector3(x, CeilingHeight - 0.45f, z);
                lamp.type = LightType.Point;
                lamp.range = 9f;
                lamp.intensity = 1.8f;
                lamp.color = new Color(0.95f, 0.97f, 1f);
                lamp.shadows = shadow ? LightShadows.Soft : LightShadows.None;
            }

            Debug.Log("[Litoral] Comisaría: hall con mesa de entradas y agente de guardia");
            return new Parts { Root = root, Desk = desk, Agent = agent.transform, HallCenterX = center };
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
