using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// A one-time reward lying in the world: a glowing cube that spins and bobs, tinted by rarity.
// The player takes it with the Interact key, the cube bursts into small cubes and the reward is given.
// Hidden on load if the save says it was already collected.
public class RewardPickup : MonoBehaviour, IInteractable
{
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    [Header("Reward")]
    [SerializeField] private RewardData reward;

    [Tooltip("One colour and glow per rarity.")]
    [SerializeField] private RarityPalette palette;

    [Header("Parts")]
    [Tooltip("The spinning, bobbing part (no collider on it). Holds the core, the shell and the particles.")]
    [SerializeField] private Transform visualRoot;

    [Tooltip("The bright inner cube. Its material needs Emission switched on.")]
    [SerializeField] private Renderer core;

    [Tooltip("Optional: the larger see-through cube around the core (transparent material).")]
    [SerializeField] private Renderer shell;

    [SerializeField, Range(0f, 1f)] private float shellAlpha = 0.25f;

    [Tooltip("Optional: particles tinted with the rarity colour.")]
    [SerializeField] private ParticleSystem[] particles = new ParticleSystem[0];

    [Tooltip("Optional: a point light tinted with the rarity colour.")]
    [SerializeField] private Light glowLight;

    [SerializeField, Min(0f)] private float lightIntensity = 2f;

    [Header("Motion")]
    [Tooltip("Degrees per second around the up axis.")]
    [SerializeField] private float spinSpeed = 45f;

    [SerializeField, Min(0f)] private float bobHeight = 0.15f;
    [SerializeField, Min(0f)] private float bobSpeed = 2f;

    [Header("Prompt")]
    [Tooltip("How far above the pickup's position the prompt floats.")]
    [SerializeField, Min(0f)] private float promptHeight = 1.5f;

    [Header("Burst")]
    [Tooltip("3 = 27 small cubes.")]
    [SerializeField, Range(2, 4)] private int piecesPerSide = 3;

    [SerializeField, Min(0f)] private float outwardSpeed = 3f;
    [SerializeField, Min(0f)] private float upwardSpeed = 4f;

    [Tooltip("Random spin (radians per second).")]
    [SerializeField, Min(0f)] private float pieceSpin = 6f;

    [Tooltip("Seconds the pieces lie around before shrinking.")]
    [SerializeField, Min(0f)] private float lieTime = 1.5f;

    [SerializeField, Min(0.05f)] private float shrinkTime = 0.6f;

    private bool taken;
    private float bobTimer;
    private float baseY;
    private MaterialPropertyBlock coreBlock;

    public string PromptText => taken || reward == null ? "" : "Take";
    public Vector3 PromptPosition => transform.position + Vector3.up * promptHeight;
    public bool HoldsFocus => false;

    private void Awake()
    {
        if (reward == null)
        {
            Debug.LogWarning("RewardPickup '" + name + "': no reward assigned.", this);
        }
        else if (RunState.IsRewardCollected(reward.Id))
        {
            gameObject.SetActive(false);
            return;
        }

        if (visualRoot == null && core != null) visualRoot = core.transform;
        if (visualRoot != null) baseY = visualRoot.localPosition.y;
        bobTimer = Random.value * Mathf.PI * 2f; // so neighbours do not bob together

        ApplyTint();
    }

    private void Update()
    {
        if (taken || visualRoot == null) return;

        visualRoot.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);

        bobTimer += bobSpeed * Time.deltaTime;
        Vector3 local = visualRoot.localPosition;
        local.y = baseY + Mathf.Sin(bobTimer) * bobHeight;
        visualRoot.localPosition = local;
    }

    public bool CanInteract(out string blockedReason)
    {
        blockedReason = null;
        return !taken && reward != null;
    }

    public void Interact(GameObject user)
    {
        if (taken || reward == null) return;
        taken = true;

        reward.Give(user);
        StartCoroutine(Burst());
    }

    // Colours everything from the palette. Also runs from the context menu to preview in the editor.
    [ContextMenu("Apply Tint")]
    private void ApplyTint()
    {
        if (reward == null || palette == null) return;

        Color colour = palette.GetColor(reward.rarity);
        Color glow = palette.GetGlowColor(reward.rarity);

        if (core != null)
        {
            coreBlock = new MaterialPropertyBlock();
            core.GetPropertyBlock(coreBlock);
            coreBlock.SetColor(BaseColorId, colour);
            coreBlock.SetColor(EmissionColorId, glow);
            core.SetPropertyBlock(coreBlock);
        }

        if (shell != null)
        {
            var block = new MaterialPropertyBlock();
            shell.GetPropertyBlock(block);
            Color see = colour;
            see.a = shellAlpha;
            block.SetColor(BaseColorId, see);
            block.SetColor(EmissionColorId, glow * 0.5f);
            shell.SetPropertyBlock(block);
        }

        foreach (ParticleSystem system in particles)
        {
            if (system == null) continue;
            ParticleSystem.MainModule main = system.main;
            main.startColor = colour;
        }

        if (glowLight != null)
        {
            glowLight.color = colour;
            glowLight.intensity = lightIntensity;
        }
    }

    private IEnumerator Burst()
    {
        // The pieces are made from the core's pose, so before anything is hidden.
        List<Rigidbody> pieces = core != null ? SpawnPieces() : new List<Rigidbody>();

        foreach (Collider hit in GetComponentsInChildren<Collider>()) hit.enabled = false;
        foreach (ParticleSystem system in particles)
        {
            if (system != null) system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        if (glowLight != null) glowLight.enabled = false;
        if (visualRoot != null) visualRoot.gameObject.SetActive(false);

        yield return new WaitForSeconds(lieTime);
        yield return Shrink(pieces);

        Destroy(gameObject);
    }

    // Fills the core's space with small cubes wearing its material and glow.
    private List<Rigidbody> SpawnPieces()
    {
        Transform source = core.transform;
        Vector3 cell = source.lossyScale / piecesPerSide;
        Vector3 start = -source.lossyScale * 0.5f;

        var block = new MaterialPropertyBlock();
        core.GetPropertyBlock(block);

        var pieces = new List<Rigidbody>(piecesPerSide * piecesPerSide * piecesPerSide);
        for (int x = 0; x < piecesPerSide; x++)
        for (int y = 0; y < piecesPerSide; y++)
        for (int z = 0; z < piecesPerSide; z++)
        {
            Vector3 offset = start + Vector3.Scale(cell, new Vector3(x + 0.5f, y + 0.5f, z + 0.5f));
            Vector3 position = source.position + source.rotation * offset;

            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.transform.SetPositionAndRotation(position, source.rotation);
            piece.transform.localScale = cell;
            piece.layer = 0; // Default: the player's ground and wall checks ignore it

            var pieceRenderer = piece.GetComponent<MeshRenderer>();
            pieceRenderer.sharedMaterial = core.sharedMaterial;
            pieceRenderer.SetPropertyBlock(block);
            piece.GetComponent<BoxCollider>().size *= 0.8f;

            Rigidbody body = piece.AddComponent<Rigidbody>();
            body.maxDepenetrationVelocity = 2f;
            body.linearVelocity = (position - source.position).normalized * outwardSpeed + Vector3.up * upwardSpeed;
            body.angularVelocity = Random.insideUnitSphere * pieceSpin;
            pieces.Add(body);
        }
        return pieces;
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
