using System.Collections;
using Gamekit3D;
using UnityEngine;

public sealed class GuardRuneCircuit : MonoBehaviour
{
    [SerializeField] private LightningPressureTile[] tiles;
    [SerializeField] private Transform[] statues;
    [SerializeField] private GrenadierBehaviour guard;
    [SerializeField] private GameObject lightningPrefab;
    [SerializeField, Min(0.1f)] private float beamSeconds = 2f;
    [SerializeField, Min(0.1f)] private float stunSeconds = 3f;
    private bool running;
    private Material beamMaterial;
    public bool CanActivate => !running && guard && guard.damageable &&
        guard.damageable.currentHitPoints > 0;

    public void TileActivated()
    {
        if (!CanActivate || tiles.Length != 4 || statues.Length != 2) return;
        foreach (var tile in tiles)
            if (!tile || !tile.CircuitLit) return;
        StartCoroutine(Discharge());
    }

    private IEnumerator Discharge()
    {
        running = true;
        var health = guard.GetComponentInChildren<Damageable>();
        if (!health || health.currentHitPoints <= 0) yield break;
        beamMaterial = new Material(Shader.Find("Unlit/Color"));
        beamMaterial.color = new Color(0.15f, 1.7f, 4f, 1f);
        var beams = new LineRenderer[statues.Length];
        for (int i = 0; i < statues.Length; i++)
        {
            Transform statue = statues[i];
            if (!statue) continue;
            Renderer renderer = statue.GetComponent<Renderer>();
            Vector3 start = StatueCrystalBeam.FindEmissiveCenter(statue, renderer,
                statue.GetComponent<MeshCollider>(), out Texture2D mask);
            if (mask) Destroy(mask);
            var obj = new GameObject("石像引雷光柱");
            obj.transform.SetParent(transform, false);
            var beam = obj.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.useWorldSpace = true;
            beam.startWidth = beam.endWidth = 0.22f;
            beam.numCapVertices = 5;
            beam.material = beamMaterial;
            beam.SetPosition(0, start);
            beams[i] = beam;
        }
        for (float elapsed = 0; elapsed < beamSeconds && guard && health.currentHitPoints > 0;
            elapsed += Time.deltaTime)
        {
            Vector3 center = guard.coreRenderer ? guard.coreRenderer.bounds.center : guard.transform.position + Vector3.up;
            foreach (var beam in beams)
                if (beam) beam.SetPosition(1, center);
            yield return null;
        }
        foreach (var beam in beams)
            if (beam) Destroy(beam.gameObject);
        Destroy(beamMaterial);
        foreach (var tile in tiles)
            if (tile) tile.ResetCircuitTile();
        running = false;
        if (!guard || health.currentHitPoints <= 0) yield break;
        if (lightningPrefab)
        {
            var effect = Instantiate(lightningPrefab, guard.transform.position, Quaternion.identity);
            effect.SetActive(true);
            Destroy(effect, 3f);
        }
        var stun = guard.GetComponent<LightningGuardStun>();
        if (!stun) stun = guard.gameObject.AddComponent<LightningGuardStun>();
        stun.Stun(stunSeconds);
    }
}
