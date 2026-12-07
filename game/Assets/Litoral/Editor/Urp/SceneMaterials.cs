using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Litoral.Editor.Urp
{
    /// <summary>
    /// Materiales para piezas armadas con cubos en Unity: los de la ciudad repetidos a escala (las texturas son
    /// de N metros y un cubo estira la textura entera en cada cara, así que se hace una copia por tamaño),
    /// colores lisos, luces y vidrio transparente. Se guardan en &lt;carpeta&gt;/Materiales.
    /// </summary>
    public sealed class SceneMaterials
    {
        private readonly string folder;
        private readonly string[] cityFolders;
        private readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public SceneMaterials(string folder, params string[] cityFolders)
        {
            this.folder = folder + "/Materiales";
            this.cityFolders = cityFolders;
            EditorFolders.Ensure(this.folder);
        }

        public Material City(string name)
        {
            foreach (string cityFolder in cityFolders)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>($"{cityFolder}/{name}.mat");
                if (material != null) return material;
            }
            throw new FileNotFoundException("[Litoral] Falta el material " + name);
        }

        /// <summary>Material de la ciudad con la textura repetida para una cara de ancho x alto metros.</summary>
        public Material Tiled(string name, float meters, float width, float height)
        {
            Vector2 tiling = new Vector2(Mathf.Max(1f, Mathf.Round(width / meters * 2f) / 2f),
                Mathf.Max(1f, Mathf.Round(height / meters * 2f) / 2f));
            string key = $"{name}_{tiling.x:0.#}x{tiling.y:0.#}";
            if (cache.TryGetValue(key, out Material cached)) return cached;
            var material = new Material(City(name));
            material.SetTextureScale("_BaseMap", tiling);
            return Save(key, material);
        }

        public Material Plain(string name, Color color, float smoothness = 0.35f)
        {
            if (cache.TryGetValue(name, out Material cached)) return cached;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            return Save(name, material);
        }

        public Material Emissive(string name, Color color, float intensity)
        {
            if (cache.TryGetValue(name, out Material cached)) return cached;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", color * intensity);
            return Save(name, material);
        }

        /// <summary>Vidrio transparente (vitrinas).</summary>
        public Material Glass(string name, Color color)
        {
            if (cache.TryGetValue(name, out Material cached)) return cached;
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.95f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            return Save(name, material);
        }

        /// <summary>La ropa del personaje teñida de otro color.</summary>
        public Material Tinted(string name, Color tint)
        {
            if (cache.TryGetValue(name, out Material cached)) return cached;
            var source = AssetDatabase.LoadAssetAtPath<Material>(OwnArtImporter.CharacterFolder + "/Materiales/Personaje_Ropa.mat");
            var material = new Material(source);
            material.SetColor("_BaseColor", tint);
            return Save(name, material);
        }

        private Material Save(string key, Material material)
        {
            string path = $"{folder}/{key}.mat";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(material, path);
            cache[key] = material;
            return material;
        }
    }
}
