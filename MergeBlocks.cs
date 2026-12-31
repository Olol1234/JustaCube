using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Joins the blocks under the listed groups into big meshes on play, so there is far less to draw.
// Only renderers are turned off. Colliders and the saved scene stay as they are.
[DefaultExecutionOrder(-500)]
public class MergeBlocks : MonoBehaviour
{
    [SerializeField, Min(10f)] private float cellSize = 100f; // one mesh per material per area
    [SerializeField] private Transform[] groups; // merged together. Empty = this object's children

    private struct Key
    {
        public Material material;
        public int x, z, layer;
        public ShadowCastingMode shadows;
        public bool receive;
    }

    private class Source
    {
        public Vector3[] vertices, normals;
        public Vector4[] tangents;
        public Vector2[] uv0, uv1;
        public int[] triangles;
    }

    private class Chunk
    {
        public readonly List<Vector3> vertices = new List<Vector3>();
        public readonly List<Vector3> normals = new List<Vector3>();
        public readonly List<Vector4> tangents = new List<Vector4>();
        public readonly List<Vector2> uv0 = new List<Vector2>();
        public readonly List<Vector2> uv1 = new List<Vector2>();
        public readonly List<Vector2> below = new List<Vector2>(); // x = metres under the block's top, y = -1
        public readonly List<int> triangles = new List<int>();
    }

    private readonly List<MeshRenderer> hidden = new List<MeshRenderer>();
    private readonly List<Mesh> meshes = new List<Mesh>();
    private GameObject output;

    private void Awake() => Merge();
    private void OnDestroy() => Restore();

    public void Merge()
    {
        Restore();

        var chunks = new Dictionary<Key, Chunk>();
        var sources = new Dictionary<Mesh, Source>();

        foreach (MeshRenderer block in Blocks())
        {
            if (!CanMerge(block, out Mesh mesh)) continue;

            if (!sources.TryGetValue(mesh, out Source source))
                sources.Add(mesh, source = Read(mesh));

            Vector3 centre = block.bounds.center;
            var key = new Key
            {
                material = block.sharedMaterial,
                x = Mathf.FloorToInt(centre.x / cellSize),
                z = Mathf.FloorToInt(centre.z / cellSize),
                layer = block.gameObject.layer,
                shadows = block.shadowCastingMode,
                receive = block.receiveShadows
            };

            if (!chunks.TryGetValue(key, out Chunk chunk))
                chunks.Add(key, chunk = new Chunk());

            Append(chunk, source, block.transform.localToWorldMatrix);
            block.enabled = false;
            hidden.Add(block);
        }

        output = new GameObject("Merged " + name);
        foreach (KeyValuePair<Key, Chunk> pair in chunks)
            Create(pair.Key, pair.Value);
    }

    // turns the separate blocks back on and throws the merged meshes away
    public void Restore()
    {
        foreach (MeshRenderer block in hidden)
            if (block != null) block.enabled = true;
        hidden.Clear();

        foreach (Mesh mesh in meshes) Kill(mesh);
        meshes.Clear();

        if (output != null) Kill(output);
        output = null;
    }

    private List<MeshRenderer> Blocks()
    {
        var found = new List<MeshRenderer>();
        if (groups == null || groups.Length == 0)
            GetComponentsInChildren(found);
        else
            foreach (Transform group in groups)
                if (group != null) found.AddRange(group.GetComponentsInChildren<MeshRenderer>());
        return found;
    }

    private static bool CanMerge(MeshRenderer block, out Mesh mesh)
    {
        mesh = null;
        if (!block.enabled || block.HasPropertyBlock()) return false;
        if (block.sharedMaterials.Length != 1 || block.sharedMaterial == null) return false;
        if (block.sharedMaterial.renderQueue >= (int)RenderQueue.AlphaTest) return false; // see-through

        // anything that can move or be hidden during play keeps its own renderer
        if (block.GetComponentInParent<MergeSkip>() != null) return false;
        if (block.GetComponentInParent<Rigidbody>() != null) return false;
        if (block.GetComponentInParent<Animator>() != null) return false;
        if (block.GetComponentInParent<IInteractable>() != null) return false;

        var filter = block.GetComponent<MeshFilter>();
        if (filter == null) return false;
        mesh = filter.sharedMesh;
        return mesh != null && mesh.isReadable && mesh.subMeshCount == 1;
    }

    private static Source Read(Mesh mesh)
    {
        return new Source
        {
            vertices = mesh.vertices,
            normals = mesh.normals,
            tangents = mesh.tangents,
            uv0 = mesh.uv,
            uv1 = mesh.uv2,
            triangles = mesh.triangles
        };
    }

    private static void Append(Chunk chunk, Source source, Matrix4x4 matrix)
    {
        int start = chunk.vertices.Count;
        Matrix4x4 normalMatrix = matrix.inverse.transpose;
        float height = matrix.GetColumn(1).magnitude;
        bool mirrored = matrix.determinant < 0f;

        for (int i = 0; i < source.vertices.Length; i++)
        {
            Vector3 local = source.vertices[i];
            chunk.vertices.Add(matrix.MultiplyPoint3x4(local));
            chunk.normals.Add(i < source.normals.Length
                ? normalMatrix.MultiplyVector(source.normals[i]).normalized : Vector3.up);

            Vector4 t = i < source.tangents.Length ? source.tangents[i] : new Vector4(1f, 0f, 0f, 1f);
            Vector3 along = matrix.MultiplyVector(t).normalized;
            chunk.tangents.Add(new Vector4(along.x, along.y, along.z, mirrored ? -t.w : t.w));

            chunk.uv0.Add(i < source.uv0.Length ? source.uv0[i] : Vector2.zero);
            chunk.uv1.Add(i < source.uv1.Length ? source.uv1[i] : Vector2.zero);
            chunk.below.Add(new Vector2((0.5f - local.y) * height, -1f));
        }

        // a mirrored block has its triangles wound backwards
        for (int i = 0; i < source.triangles.Length; i += 3)
        {
            chunk.triangles.Add(start + source.triangles[i]);
            chunk.triangles.Add(start + source.triangles[i + (mirrored ? 2 : 1)]);
            chunk.triangles.Add(start + source.triangles[i + (mirrored ? 1 : 2)]);
        }
    }

    private void Create(Key key, Chunk chunk)
    {
        var mesh = new Mesh { name = "Merged blocks", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(chunk.vertices);
        mesh.SetNormals(chunk.normals);
        mesh.SetTangents(chunk.tangents);
        mesh.SetUVs(0, chunk.uv0);
        mesh.SetUVs(1, chunk.uv1);
        mesh.SetUVs(2, chunk.below);
        mesh.SetTriangles(chunk.triangles, 0);
        meshes.Add(mesh);

        var part = new GameObject(key.material.name + " " + key.x + " " + key.z);
        part.layer = key.layer;
        part.transform.SetParent(output.transform, false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;

        var renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = key.material;
        renderer.shadowCastingMode = key.shadows;
        renderer.receiveShadows = key.receive;
    }

    private static void Kill(Object thing)
    {
        if (Application.isPlaying) Destroy(thing);
        else DestroyImmediate(thing);
    }
}
