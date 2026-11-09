#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class CrowdMeshPreparerEditor
{
    [MenuItem("Tools/Soccer Runner/Prepare Selected Crowd Mesh")]
    public static void PrepareSelectedCrowdMesh()
    {
        GameObject go = Selection.activeGameObject;

        if (go == null)
        {
            EditorUtility.DisplayDialog(
                "Crowd Mesh",
                "Hierarchy'den Crowd GameObject'ini seç.",
                "Tamam"
            );
            return;
        }

        MeshFilter mf = go.GetComponent<MeshFilter>();

        if (mf == null || mf.sharedMesh == null)
        {
            EditorUtility.DisplayDialog(
                "Crowd Mesh",
                "Seçili objede MeshFilter / Mesh bulunamadı.",
                "Tamam"
            );
            return;
        }

        Mesh source = mf.sharedMesh;
        Mesh mesh = Object.Instantiate(source);
        mesh.name = source.name + "_CrowdPrepared";

        Vector3[] vertices = mesh.vertices;
        int[] triangles = mesh.triangles;

        if (vertices.Length == 0 || triangles.Length == 0)
        {
            Object.DestroyImmediate(mesh);

            EditorUtility.DisplayDialog(
                "Crowd Mesh",
                "Mesh boş görünüyor.",
                "Tamam"
            );
            return;
        }

        // Her vertex için bağlantı listesi.
        List<int>[] neighbours = new List<int>[vertices.Length];

        for (int i = 0; i < neighbours.Length; i++)
            neighbours[i] = new List<int>(4);

        void AddEdge(int a, int b)
        {
            if (!neighbours[a].Contains(b))
                neighbours[a].Add(b);

            if (!neighbours[b].Contains(a))
                neighbours[b].Add(a);
        }

        // Triangle bağlantılarından kopuk mesh adalarını bulacağız.
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i];
            int b = triangles[i + 1];
            int c = triangles[i + 2];

            AddEdge(a, b);
            AddEdge(b, c);
            AddEdge(c, a);
        }

        bool[] visited = new bool[vertices.Length];

        Vector2[] uv2 = new Vector2[vertices.Length];
        Vector2[] uv3 = new Vector2[vertices.Length];

        int islandCount = 0;

        Queue<int> queue = new Queue<int>();
        List<int> island = new List<int>();

        for (int start = 0; start < vertices.Length; start++)
        {
            if (visited[start])
                continue;

            // Kullanılmayan vertex varsa ayrı seyirci sayma.
            if (neighbours[start].Count == 0)
            {
                visited[start] = true;
                continue;
            }

            island.Clear();
            queue.Clear();

            queue.Enqueue(start);
            visited[start] = true;

            Vector3 min = vertices[start];
            Vector3 max = vertices[start];

            while (queue.Count > 0)
            {
                int v = queue.Dequeue();
                island.Add(v);

                min = Vector3.Min(min, vertices[v]);
                max = Vector3.Max(max, vertices[v]);

                foreach (int n in neighbours[v])
                {
                    if (visited[n])
                        continue;

                    visited[n] = true;
                    queue.Enqueue(n);
                }
            }

            Vector3 center = (min + max) * 0.5f;

            // Deterministik 0..1 seed.
            float seed = Hash01(islandCount + 1);

            foreach (int v in island)
            {
                // Unity UV2 -> shader TEXCOORD1
                uv2[v] = new Vector2(center.x, center.y);

                // Unity UV3 -> shader TEXCOORD2
                uv3[v] = new Vector2(center.z, seed);
            }

            islandCount++;
        }

        mesh.uv2 = uv2;
        mesh.uv3 = uv3;
        mesh.UploadMeshData(false);

        const string root = "Assets/Generated";
        const string folder = "Assets/Generated/Crowd";

        if (!AssetDatabase.IsValidFolder(root))
            AssetDatabase.CreateFolder("Assets", "Generated");

        if (!AssetDatabase.IsValidFolder(folder))
            AssetDatabase.CreateFolder(root, "Crowd");

        string path = AssetDatabase.GenerateUniqueAssetPath(
            $"{folder}/{mesh.name}.asset"
        );

        AssetDatabase.CreateAsset(mesh, path);
        AssetDatabase.SaveAssets();

        Undo.RecordObject(mf, "Prepare Crowd Mesh");
        mf.sharedMesh = mesh;

        EditorUtility.SetDirty(mf);
        EditorUtility.SetDirty(go);

        Debug.Log(
            $"[Crowd] Hazırlandı. Bulunan bağımsız seyirci/mesh adası: {islandCount}. " +
            $"Yeni mesh: {path}",
            go
        );

        EditorUtility.DisplayDialog(
            "Crowd hazır",
            $"Bulunan seyirci/mesh adası: {islandCount}\n\n" +
            $"Merkez verileri Unity'nin kendi mesh koordinatlarından yeniden üretildi.\n\n" +
            $"Yeni mesh:\n{path}",
            "Tamam"
        );
    }

    private static float Hash01(int value)
    {
        unchecked
        {
            uint x = (uint)value;
            x ^= x >> 16;
            x *= 0x7feb352d;
            x ^= x >> 15;
            x *= 0x846ca68b;
            x ^= x >> 16;

            return (x & 0x00FFFFFF) / 16777215.0f;
        }
    }
}
#endif
