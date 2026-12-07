using UnityEditor;

namespace Litoral.Editor
{
    /// <summary>
    /// Ajustes de importación automáticos para el arte de terceros:
    /// mapas de normales y modelos humanoides (para compartir animaciones entre personajes).
    /// </summary>
    public sealed class ArtImportPostprocessor : AssetPostprocessor
    {
        public const string ThirdPartyFolder = "Assets/Litoral/Art/Terceros/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ThirdPartyFolder)) return;
            var importer = (TextureImporter)assetImporter;
            if (assetPath.Contains("_Normal")) importer.textureType = TextureImporterType.NormalMap;
            importer.maxTextureSize = 2048;
        }

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ThirdPartyFolder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = assetPath.Contains("/Animaciones/");
        }
    }
}
