using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace Litoral.Editor.Urp
{
    /// <summary>Las escenas que van en la build: la primera es la que abre (el barrio); las otras dos son solo para medir.</summary>
    public static class GameScenes
    {
        public static void SetBuildScenes()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string path in new[] { NeighborhoodSceneBuilder.ScenePath, ArtTestSceneBuilder.ScenePath, MovementTestSceneBuilder.ScenePath })
            {
                if (File.Exists(path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
