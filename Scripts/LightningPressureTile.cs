using Gamekit3D;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class LightningPressureTile : MonoBehaviour
{
    [Header("落雷设置")]
    [SerializeField, Min(0)] private float chargeSeconds = 3f;
    [SerializeField, Min(0.1f)] private float strikeRadius = 3f;
    [SerializeField, Min(0.1f)] private float stunSeconds = 3f;
    [SerializeField] private GameObject lightningPrefab;
    [SerializeField] private Vector3 strikeOffset;
    [SerializeField] private bool repeatable = true;
    [SerializeField] private GuardRuneCircuit circuit;
    private BoxCollider area;
    private float strikeAt;
    private bool pending;
    private bool wasStanding;
    private bool everFired;
    private Renderer[] runeRenderers;
    private Color[][] originalEmission;
    private bool runeLit;
    public bool CircuitLit { get; private set; }
    private static readonly int EmissiveColor = Shader.PropertyToID("_EmissiveColor");

    private void Awake()
    {
        area = GetComponent<BoxCollider>();
        area.isTrigger = true;
        runeRenderers = GetComponentsInChildren<Renderer>();
        originalEmission = new Color[runeRenderers.Length][];
        for (int i = 0; i < runeRenderers.Length; i++)
        {
            Material[] materials = runeRenderers[i].sharedMaterials;
            originalEmission[i] = new Color[materials.Length];
            for (int slot = 0; slot < materials.Length; slot++)
                if (materials[slot] && materials[slot].HasProperty(EmissiveColor))
                    originalEmission[i][slot] = materials[slot].GetColor(EmissiveColor);
        }
        runeLit = true;
        SetRuneLit(false);
    }

    private void Update()
    {
        var player = PlayerController.instance;
        bool standing = false;
        if (player)
        {
            Vector3 local = transform.InverseTransformPoint(player.transform.position) - area.center;
            Vector3 half = area.size * 0.5f;
            standing = Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z
                && Mathf.Abs(local.y) <= half.y;
        }
        if (circuit)
        {
            if (standing && !wasStanding && !CircuitLit && circuit.CanActivate)
            {
                CircuitLit = true;
                SetRuneLit(true);
                circuit.TileActivated();
            }
            wasStanding = standing;
            return;
        }
        if (standing && !wasStanding && !pending && (repeatable || !everFired))
        {
            pending = true;
            strikeAt = Time.time + chargeSeconds;
        }
        wasStanding = standing;
        if (pending && Time.time >= strikeAt)
        {
            pending = false;
            everFired = true;
            Strike();
        }
        SetRuneLit(pending || standing);
    }

    public void ResetCircuitTile()
    {
        CircuitLit = false;
        SetRuneLit(false);
    }

    private void SetRuneLit(bool lit)
    {
        if (runeLit == lit) return;
        runeLit = lit;
        var properties = new MaterialPropertyBlock();
        for (int i = 0; i < runeRenderers.Length; i++)
        {
            var renderer = runeRenderers[i];
            if (!renderer) continue;
            for (int slot = 0; slot < originalEmission[i].Length; slot++)
            {
                renderer.GetPropertyBlock(properties, slot);
                properties.SetColor(EmissiveColor, lit ? originalEmission[i][slot] : Color.black);
                renderer.SetPropertyBlock(properties, slot);
            }
        }
    }

    private void Strike()
    {
        Vector3 point = transform.TransformPoint(strikeOffset);
        if (lightningPrefab)
        {
            var effect = Instantiate(lightningPrefab, point, Quaternion.identity);
            effect.SetActive(true);
            Destroy(effect, 3f);
        }
        foreach (GrenadierBehaviour guard in FindObjectsOfType<GrenadierBehaviour>())
        {
            Vector3 offset = guard.transform.position - point;
            if (Mathf.Abs(offset.y) > 4f || new Vector2(offset.x, offset.z).sqrMagnitude > strikeRadius * strikeRadius)
                continue;
            var stun = guard.GetComponent<LightningGuardStun>();
            if (!stun) stun = guard.gameObject.AddComponent<LightningGuardStun>();
            stun.Stun(stunSeconds);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.TransformPoint(strikeOffset), strikeRadius);
    }
}
