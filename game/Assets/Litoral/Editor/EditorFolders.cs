using UnityEditor;

namespace Litoral.Editor
{
    /// <summary>Crea carpetas de Assets (con sus padres) si no existen.</summary>
    public static class EditorFolders
    {
        public static void Ensure(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            Ensure(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
