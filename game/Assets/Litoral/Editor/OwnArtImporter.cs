using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Litoral.Editor
{
    /// <summary>
    /// Importa el arte propio que exportan los scripts de Blender (tools/blender):
    /// un FBX, sus texturas horneadas y un JSON con los materiales. Arma los materiales URP Lit,
    /// los asigna al FBX y guarda un prefab mirando hacia +Z.
    /// </summary>
    public static class OwnArtImporter
    {
        public const string CarFolder = "Assets/Litoral/Art/Propio/Vehiculos/AutoGamaBaja";
        public const string CarPrefabPath = CarFolder + "/AutoGamaBaja.prefab";

        // Posición del eje delantero izquierdo en el diseño (Blender: X adelante, Y izquierda).
        private static readonly Vector3 FrontLeftWheel = new Vector3(-0.655f, 0.281f, 1.12f);

        [Serializable]
        private sealed class MaterialList
        {
            public MaterialSpec[] materiales;
        }

        [Serializable]
        private sealed class MaterialSpec
        {
            public string nombre;
            public float[] color;
            public float lisura;
            public float metal;
            public float alfa = 1f;
            public string tex_color;
            public string tex_normal;
            public string tex_oclusion;
            public string tex_mascara;
            public bool recorte;
            public bool doble_cara;
        }

        public const string VanFolder = "Assets/Litoral/Art/Propio/Vehiculos/Furgon";
        public const string VanPrefabPath = VanFolder + "/Furgon.prefab";

        // Eje delantero izquierdo del furgón en Unity (X derecha, Y arriba, Z adelante).
        private static readonly Vector3 VanFrontLeftWheel = new Vector3(-0.77f, 0.30f, 1.42f);

        public const string CharacterFolder = "Assets/Litoral/Art/Propio/Personajes/Personaje";
        public const string CharacterModelPath = CharacterFolder + "/Personaje.fbx";

        public const string CornerFolder = "Assets/Litoral/Art/Propio/Ciudad/Esquina";
        public const string CornerPrefabPath = CornerFolder + "/Esquina.prefab";

        public const string NeighborhoodFolder = "Assets/Litoral/Art/Propio/Ciudad/Barrio";
        public const string NeighborhoodPrefabPath = NeighborhoodFolder + "/Barrio.prefab";

        [MenuItem("Litoral/Importar auto de gama baja")]
        public static GameObject ImportCar()
        {
            return Import(CarFolder, "AutoGamaBaja", CarPrefabPath, "Rueda_del_izq", FrontLeftWheel, null);
        }

        /// <summary>El furgón del reducidor (H2.4), con la mesa atrás. Adelante es +Z.</summary>
        [MenuItem("Litoral/Importar furgón del reducidor")]
        public static GameObject ImportVan()
        {
            return Import(VanFolder, "Furgon", VanPrefabPath, "Rueda_del_izq", VanFrontLeftWheel, AddVanColliders);
        }

        /// <summary>Colisiones simples: la caja del furgón y la mesa (el jugador no los atraviesa).</summary>
        private static void AddVanColliders(GameObject root)
        {
            var body = new GameObject("Colision_Carroceria").AddComponent<BoxCollider>();
            body.transform.SetParent(root.transform, false);
            body.center = new Vector3(0f, 1.1f, 0.02f);
            body.size = new Vector3(1.8f, 1.6f, 4.3f);
            var table = new GameObject("Colision_Mesa").AddComponent<BoxCollider>();
            table.transform.SetParent(root.transform, false);
            table.center = new Vector3(0f, 0.38f, -3.2f);
            table.size = new Vector3(1.2f, 0.76f, 0.62f);
            // Las puertas de atrás (abiertas) y los detalles que sobresalen (paragolpes, espejos): una caja cada uno
            // (la auditoría del mapa los encontró atravesables).
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.name.StartsWith("Puerta_tras") || filter.name == "Detalles") filter.gameObject.AddComponent<BoxCollider>();
            }
        }

        public const string DumpsterFolder = "Assets/Litoral/Art/Propio/Ciudad/Contenedor";
        public const string DumpsterPrefabPath = DumpsterFolder + "/Contenedor.prefab";

        /// <summary>El contenedor de basura verde (GDD 3.0): el frente mira a -Z; una caja de colisión.</summary>
        [MenuItem("Litoral/Importar contenedor de basura")]
        public static GameObject ImportDumpster()
        {
            return Import(DumpsterFolder, "Contenedor", DumpsterPrefabPath, "Referencia", new Vector3(1f, 0f, 0f), root =>
            {
                var box = new GameObject("Colision").AddComponent<BoxCollider>();
                box.transform.SetParent(root.transform, false);
                box.center = new Vector3(0f, 0.68f, 0f);
                box.size = new Vector3(1.7f, 1.36f, 1.12f);
            });
        }

        /// <summary>La esquina: en Unity, X = este y Z = norte (Blender X, Y). Todo estático y con colisiones.</summary>
        [MenuItem("Litoral/Importar esquina de la Ciudad")]
        public static GameObject ImportCorner()
        {
            return Import(CornerFolder, "Esquina", CornerPrefabPath, "Referencia", new Vector3(10f, 0f, 0f), root =>
            {
                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    filter.gameObject.isStatic = true;
                    if (filter.name != "Arboles") filter.gameObject.AddComponent<MeshCollider>();
                }
            });
        }

        /// <summary>
        /// El barrio de prueba (H2.1): estático y con colisiones, salvo árboles y volúmenes de fondo.
        /// Las piezas "Invisible_" quedan solo como paredes; las "Marca_" son puntos que lee la escena.
        /// </summary>
        [MenuItem("Litoral/Importar barrio de prueba")]
        public static GameObject ImportNeighborhood()
        {
            return Import(NeighborhoodFolder, "Barrio", NeighborhoodPrefabPath, "Referencia", new Vector3(10f, 0f, 0f), root =>
            {
                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    GameObject part = filter.gameObject;
                    part.isStatic = true;
                    if (part.name.StartsWith("Invisible_"))
                    {
                        UnityEngine.Object.DestroyImmediate(part.GetComponent<MeshRenderer>());
                        part.AddComponent<MeshCollider>();
                    }
                    else if (!part.name.StartsWith("Arboles") && part.name != "Relleno")
                    {
                        part.AddComponent<MeshCollider>();
                    }
                }
            });
        }

        public const string ParadorFolder = "Assets/Litoral/Art/Propio/Cordon/Parador";
        public const string ParadorPrefabPath = ParadorFolder + "/Parador.prefab";

        /// <summary>
        /// El Parador (H3.2, tools/blender/parador.py): como el barrio, estático y con colisiones salvo árboles y fondo.
        /// Los materiales "Neon_" brillan con su propia textura (el cartel rojo del bar).
        /// </summary>
        [MenuItem("Litoral/Importar el Parador")]
        public static GameObject ImportParador()
        {
            return Import(ParadorFolder, "Parador", ParadorPrefabPath, "Referencia", new Vector3(10f, 0f, 0f), root =>
            {
                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
                {
                    GameObject part = filter.gameObject;
                    part.isStatic = true;
                    if (part.name.StartsWith("Invisible_"))
                    {
                        UnityEngine.Object.DestroyImmediate(part.GetComponent<MeshRenderer>());
                        part.AddComponent<MeshCollider>();
                    }
                    else if (!part.name.StartsWith("Arboles") && part.name != "Relleno")
                    {
                        part.AddComponent<MeshCollider>();
                    }
                }
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>())
                {
                    foreach (Material material in renderer.sharedMaterials)
                    {
                        if (material == null || !material.name.StartsWith("Neon_")) continue;
                        material.EnableKeyword("_EMISSION");
                        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                        material.SetColor("_EmissionColor", Color.white * 2.4f);
                        material.SetTexture("_EmissionMap", material.GetTexture("_BaseMap"));
                        EditorUtility.SetDirty(material);
                    }
                }
            });
        }

        /// <summary>
        /// El personaje propio (cuerpo MPFB + ropa propia, tools/blender/personaje.py) como humanoide,
        /// para que use las mismas animaciones que el provisorio. Devuelve la ruta del modelo.
        /// </summary>
        public static string PrepareCharacter()
        {
            PrepareModel(CharacterFolder, "Personaje", importer =>
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            });
            return CharacterModelPath;
        }

        private static GameObject Import(string folder, string name, string prefabPath, string referenceChild,
            Vector3 referencePosition, Action<GameObject> configure)
        {
            (string modelPath, int materialCount) = PrepareModel(folder, name, null);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var root = new GameObject(name);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.transform.SetParent(root.transform, false);
            AlignToForward(instance, referenceChild, referencePosition);
            configure?.Invoke(root);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            Debug.Log($"[Litoral] Arte importado: {prefabPath} ({materialCount} materiales)");
            return prefab;
        }

        /// <summary>Arma los materiales URP desde el JSON y configura el FBX para usarlos.</summary>
        private static (string modelPath, int materialCount) PrepareModel(string folder, string name,
            Action<ModelImporter> setup)
        {
            string modelPath = $"{folder}/{name}.fbx";
            string jsonPath = $"{folder}/{name}_Materiales.json";
            if (!File.Exists(modelPath)) throw new FileNotFoundException("[Litoral] Falta " + modelPath + " (correr tools/modelar.ps1)");

            AssetDatabase.Refresh();
            MaterialList list = JsonUtility.FromJson<MaterialList>(File.ReadAllText(jsonPath));
            string materialsFolder = folder + "/Materiales";
            EditorFolders.Ensure(materialsFolder);

            // Primero los materiales (configurar texturas reimporta assets y descartaría cambios del FBX a medio hacer)
            var materials = new System.Collections.Generic.List<(string name, Material material)>();
            foreach (MaterialSpec spec in list.materiales)
            {
                materials.Add((spec.nombre, BuildMaterial(folder, materialsFolder, spec)));
            }
            AssetDatabase.SaveAssets();

            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            foreach ((string materialName, Material material) in materials)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), materialName), material);
            }
            setup?.Invoke(importer);
            importer.SaveAndReimport();
            return (modelPath, list.materiales.Length);
        }

        /// <summary>Gira el modelo sobre Y para que la pieza de referencia quede donde dice el diseño.</summary>
        private static void AlignToForward(GameObject instance, string referenceChild, Vector3 expected)
        {
            Transform reference = FindDeep(instance.transform, referenceChild);
            if (reference == null)
            {
                Debug.LogWarning("[Litoral] No encontré " + referenceChild + "; no se corrige la orientación.");
                return;
            }
            Vector3 actual = instance.transform.InverseTransformPoint(reference.position);
            float yaw = Vector3.SignedAngle(new Vector3(actual.x, 0f, actual.z), new Vector3(expected.x, 0f, expected.z), Vector3.up);
            instance.transform.localRotation = Quaternion.Euler(0f, Mathf.Round(yaw / 90f) * 90f, 0f) * instance.transform.localRotation;
            Vector3 check = instance.transform.parent.InverseTransformPoint(reference.position);
            Debug.Log($"[Litoral] Orientación: giro {yaw:0} grados; rueda de referencia en {check} (esperado {expected})");
        }

        private static Transform FindDeep(Transform parent, string childName)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == childName) return child;
            }
            return null;
        }

        private static Material BuildMaterial(string folder, string materialsFolder, MaterialSpec spec)
        {
            string path = $"{materialsFolder}/{spec.nombre}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            Color color = spec.color != null && spec.color.Length >= 3
                ? new Color(spec.color[0], spec.color[1], spec.color[2]).gamma
                : Color.white;
            color.a = spec.alfa;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", spec.lisura);
            material.SetFloat("_Metallic", spec.metal);

            Texture2D baseMap = Texture(folder, spec.tex_color, TextureImporterType.Default, true);
            Texture2D normalMap = Texture(folder, spec.tex_normal, TextureImporterType.NormalMap, false);
            Texture2D occlusion = Texture(folder, spec.tex_oclusion, TextureImporterType.Default, false);
            Texture2D mask = Texture(folder, spec.tex_mascara, TextureImporterType.Default, false);

            material.SetTexture("_BaseMap", baseMap);
            SetKeyword(material, "_NORMALMAP", normalMap != null);
            material.SetTexture("_BumpMap", normalMap);
            SetKeyword(material, "_OCCLUSIONMAP", occlusion != null);
            material.SetTexture("_OcclusionMap", occlusion);
            SetKeyword(material, "_METALLICSPECGLOSSMAP", mask != null);
            material.SetTexture("_MetallicGlossMap", mask);
            if (mask != null) material.SetFloat("_Smoothness", 1f);

            bool transparent = spec.alfa < 0.999f;
            material.SetFloat("_Surface", transparent ? 1f : 0f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", transparent ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
            material.SetFloat("_DstBlend", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            material.SetFloat("_SrcBlendAlpha", transparent ? (float)BlendMode.One : (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", transparent ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            material.SetFloat("_ZWrite", transparent ? 0f : 1f);
            SetKeyword(material, "_SURFACE_TYPE_TRANSPARENT", transparent);
            material.SetOverrideTag("RenderType", transparent ? "Transparent" : "Opaque");
            material.renderQueue = transparent ? (int)RenderQueue.Transparent : -1;
            material.SetShaderPassEnabled("DepthOnly", !transparent);
            material.SetShaderPassEnabled("ShadowCaster", !transparent);

            // Pelo, cejas y pestañas: recorte por alfa y sin descartar la cara de atrás
            material.SetFloat("_AlphaClip", spec.recorte ? 1f : 0f);
            material.SetFloat("_Cutoff", 0.5f);
            SetKeyword(material, "_ALPHATEST_ON", spec.recorte);
            if (spec.recorte && !transparent)
            {
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            material.SetFloat("_Cull", spec.doble_cara ? (float)CullMode.Off : (float)CullMode.Back);
            material.doubleSidedGI = spec.doble_cara;

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D Texture(string folder, string file, TextureImporterType type, bool sRgb)
        {
            if (string.IsNullOrEmpty(file)) return null;
            // Las texturas compartidas (por ejemplo las de la esquina que usa el barrio) vienen con su ruta completa.
            string path = file.StartsWith("Assets/") ? file : $"{folder}/{file}";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new FileNotFoundException("[Litoral] Falta la textura " + path);
            if (importer.textureType != type || importer.sRGBTexture != sRgb || importer.maxTextureSize != 2048)
            {
                importer.textureType = type;
                importer.sRGBTexture = sRgb;
                importer.maxTextureSize = 2048;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void SetKeyword(Material material, string keyword, bool enabled)
        {
            if (enabled) material.EnableKeyword(keyword);
            else material.DisableKeyword(keyword);
        }
    }
}
