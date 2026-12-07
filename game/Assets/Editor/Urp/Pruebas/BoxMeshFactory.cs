using System.Collections.Generic;
using UnityEngine;

namespace Litoral.Editor.Urp.Pruebas
{
    /// <summary>
    /// Cajas con UV en metros (la textura no se estira con el tamaño) y el pivote abajo al centro.
    /// La cara de arriba puede ir en una segunda submalla (techo con otro material).
    /// </summary>
    internal static class BoxMeshFactory
    {
        public static Mesh Create(string name, Vector3 size, Vector2 metersPerTile, Vector2 uvOffset, bool topAsSecondSubmesh)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var sides = new List<int>();
            var top = new List<int>();

            Vector3 half = size * 0.5f;
            AddFace(Vector3.right, Vector3.up, new Vector3(half.x, half.y, 0f), size.z, size.y);
            AddFace(Vector3.left, Vector3.up, new Vector3(-half.x, half.y, 0f), size.z, size.y);
            AddFace(Vector3.forward, Vector3.up, new Vector3(0f, half.y, half.z), size.x, size.y);
            AddFace(Vector3.back, Vector3.up, new Vector3(0f, half.y, -half.z), size.x, size.y);
            AddFace(Vector3.up, Vector3.forward, new Vector3(0f, size.y, 0f), size.x, size.z, topAsSecondSubmesh ? top : sides);

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = topAsSecondSubmesh ? 2 : 1;
            mesh.SetTriangles(sides, 0);
            if (topAsSecondSubmesh) mesh.SetTriangles(top, 1);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;

            void AddFace(Vector3 normal, Vector3 faceUp, Vector3 center, float width, float height, List<int> target = null)
            {
                target ??= sides;
                Vector3 right = Vector3.Cross(normal, faceUp);
                int start = vertices.Count;
                Vector3 r = right * (width * 0.5f);
                Vector3 u = faceUp * (height * 0.5f);
                vertices.Add(center - r - u);
                vertices.Add(center - r + u);
                vertices.Add(center + r + u);
                vertices.Add(center + r - u);
                float uMax = width / metersPerTile.x;
                float vMax = height / metersPerTile.y;
                uvs.Add(uvOffset + new Vector2(0f, 0f));
                uvs.Add(uvOffset + new Vector2(0f, vMax));
                uvs.Add(uvOffset + new Vector2(uMax, vMax));
                uvs.Add(uvOffset + new Vector2(uMax, 0f));
                for (int i = 0; i < 4; i++) normals.Add(normal);
                target.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }
        }
    }
}
