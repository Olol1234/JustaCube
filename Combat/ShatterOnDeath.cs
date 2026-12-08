using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// On death: holds the body frozen and blinking, bursts its meshes into physics pieces,
// then shrinks them away. Runs after the pose scripts, so it freezes a finished pose.
[DefaultExecutionOrder(250)]
[RequireComponent(typeof(Health))]
public class ShatterOnDeath : MonoBehaviour
{
    [Header("Hold")]
    [Tooltip("Posing scripts to stop, so the body stays still. Include the rig itself.")]
    [SerializeField] private Behaviour[] freezeOnDeath = new Behaviour[0];

    [Tooltip("Seconds frozen before it bursts. 0 = bursts at once.")]
    [SerializeField, Min(0f)] private float holdTime = 0.5f;

    [Tooltip("Optional: blinks during the hold.")]
    [SerializeField] private HitFlash flash;

    [Tooltip("Seconds between blinks.")]
    [SerializeField, Min(0.05f)] private float blinkInterval = 0.18f;

    [Header("Split a single cube")]
    [Tooltip("A one-cube body to break into small cubes. Empty = use the child meshes.")]
    [SerializeField] private MeshRenderer splitCube;

    [Tooltip("2 = 8 pieces, 3 = 27.")]
    [SerializeField, Range(2, 4)] private int piecesPerSide = 2;

    [Header("Burst")]
    [Tooltip("Speed pushed away from the middle of the body.")]
    [SerializeField, Min(0f)] private float outwardSpeed = 4f;

    [Tooltip("Extra upward speed.")]
    [SerializeField, Min(0f)] private float upwardSpeed = 3f;

    [Tooltip("Random spin (radians per second).")]
    [SerializeField, Min(0f)] private float spinSpeed = 6f;

    [Header("Clean up")]
    [Tooltip("Seconds the pieces lie around.")]
    [SerializeField, Min(0f)] private float lieTime = 2.5f;

    [Tooltip("Seconds they take to shrink to nothing.")]
    [SerializeField, Min(0.05f)] private float shrinkTime = 0.8f;

    [Tooltip("Remove this whole object afterwards. For mobs, never for the player.")]
    [SerializeField] private bool destroyAfter;

    private Health health;
    private bool pending;

    private void Awake()
    {
        health = GetComponent<Health>();
    }

    private void OnEnable()
    {
        health.Died += OnDied;
    }

    private void OnDisable()
    {
        health.Died -= OnDied;
    }

    // Only noted here: the pose may not be finished yet at the moment of the hit.
    private void OnDied() => pending = true;

    private void LateUpdate()
    {
        if (!pending) return;
        pending = false;

        foreach (Behaviour behaviour in freezeOnDeath)
        {
            if (behaviour != null) behaviour.enabled = false;
        }

        StartCoroutine(Shatter());
    }

    private IEnumerator Shatter()
    {
        for (float waited = 0f, nextBlink = 0f; waited < holdTime; waited += Time.deltaTime)
        {
            if (flash != null && waited >= nextBlink)
            {
                flash.Flash();
                nextBlink += blinkInterval;
            }
            yield return null;
        }

        // After a split, whatever else is still visible (e.g. eyes) bursts too.
        List<Rigidbody> pieces = splitCube != null ? Split() : new List<Rigidbody>();
        pieces.AddRange(Burst());

        yield return new WaitForSeconds(lieTime);
        yield return Shrink(pieces);
        if (destroyAfter) Destroy(gameObject);
    }

    private List<Rigidbody> Burst()
    {
        var meshes = new List<MeshRenderer>();
        Vector3 middle = Vector3.zero;

        // Only what can be seen. Hidden meshes stay on the body.
        foreach (MeshRenderer mesh in GetComponentsInChildren<MeshRenderer>())
        {
            if (!mesh.enabled) continue;
            meshes.Add(mesh);
            middle += mesh.bounds.center;
        }
        if (meshes.Count > 0) middle /= meshes.Count;

        var pieces = new List<Rigidbody>(meshes.Count);
        foreach (MeshRenderer mesh in meshes)
        {
            Vector3 away = (mesh.bounds.center - middle).normalized;
            pieces.Add(MakePiece(mesh.gameObject, away));
        }
        return pieces;
    }

    // Hides the one cube and fills its space with small ones wearing its material.
    private List<Rigidbody> Split()
    {
        Transform source = splitCube.transform;
        Bounds shape = splitCube.localBounds;
        Vector3 cell = shape.size / piecesPerSide;
        Vector3 middle = source.TransformPoint(shape.center);

        // Its collider goes first, or the pieces would start inside it and be shoved out.
        Collider whole = splitCube.GetComponent<Collider>();
        if (whole != null) whole.enabled = false;
        splitCube.enabled = false;

        var pieces = new List<Rigidbody>(piecesPerSide * piecesPerSide * piecesPerSide);
        for (int x = 0; x < piecesPerSide; x++)
        for (int y = 0; y < piecesPerSide; y++)
        for (int z = 0; z < piecesPerSide; z++)
        {
            Vector3 local = shape.min + Vector3.Scale(cell, new Vector3(x + 0.5f, y + 0.5f, z + 0.5f));

            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.transform.SetPositionAndRotation(source.TransformPoint(local), source.rotation);
            piece.transform.localScale = Vector3.Scale(source.lossyScale, cell);
            piece.GetComponent<MeshRenderer>().sharedMaterial = splitCube.sharedMaterial;

            pieces.Add(MakePiece(piece, (piece.transform.position - middle).normalized));
        }
        return pieces;
    }

    private Rigidbody MakePiece(GameObject piece, Vector3 away)
    {
        piece.transform.SetParent(null, true);
        piece.layer = 0; // Default: the player's ground and wall checks ignore it

        BoxCollider box = piece.GetComponent<BoxCollider>();
        if (box == null) box = piece.AddComponent<BoxCollider>();
        box.enabled = true;
        box.size *= 0.8f; // a little smaller, so touching pieces overlap less

        Rigidbody body = piece.AddComponent<Rigidbody>();
        body.maxDepenetrationVelocity = 2f; // overlapping pieces separate gently
        body.linearVelocity = away * outwardSpeed + Vector3.up * upwardSpeed;
        body.angularVelocity = Random.insideUnitSphere * spinSpeed;
        return body;
    }

    private IEnumerator Shrink(List<Rigidbody> pieces)
    {
        var startScales = new Vector3[pieces.Count];
        for (int i = 0; i < pieces.Count; i++)
        {
            if (pieces[i] == null) continue;
            startScales[i] = pieces[i].transform.localScale;

            // Physics off first: near-zero colliders jitter.
            pieces[i].isKinematic = true;
            pieces[i].GetComponent<BoxCollider>().enabled = false;
        }

        for (float time = 0f; time < shrinkTime; time += Time.deltaTime)
        {
            float left = 1f - time / shrinkTime;
            for (int i = 0; i < pieces.Count; i++)
            {
                if (pieces[i] != null) pieces[i].transform.localScale = startScales[i] * left;
            }
            yield return null;
        }

        foreach (Rigidbody piece in pieces)
        {
            if (piece != null) Destroy(piece.gameObject);
        }
    }
}
