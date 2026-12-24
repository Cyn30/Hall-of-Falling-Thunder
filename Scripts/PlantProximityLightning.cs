using System.Collections;
using Gamekit3D;
using UnityEngine;

public sealed class PlantProximityLightning : MonoBehaviour
{
    [Header("植物雷电设置")]
    [Min(0f)] public float triggerDistance = 5f;
    [Tooltip("墙上的植物也可在玩家从下方经过时触发")]
    public bool horizontalDistance = true;
    public GameObject lightningPrefab;
    [Min(0.01f)] public float lightningScale = 1f;
    public Vector3 lightningOffset;
    [SerializeField] private GameObject[] plantParts;

    private bool triggered;
    private GameObject effect;

    private void Update()
    {
        if (triggered || !lightningPrefab || !PlayerController.instance) return;
        Vector3 point = transform.position;
        if (TryGetComponent<Renderer>(out var plantRenderer)) point = plantRenderer.bounds.center;
        Vector3 delta = PlayerController.instance.transform.position - point;
        if (horizontalDistance) delta.y = 0f;
        if (delta.sqrMagnitude > triggerDistance * triggerDistance) return;

        triggered = true;
        effect = Instantiate(lightningPrefab, point + lightningOffset, Quaternion.identity);
        effect.transform.localScale *= lightningScale;
        StartCoroutine(DisappearAfterLightning());
    }

    private IEnumerator DisappearAfterLightning()
    {
        var particles = effect.GetComponentsInChildren<ParticleSystem>(true);
        yield return null;
        while (effect)
        {
            bool playing = false;
            foreach (var particle in particles)
                if (particle && particle.IsAlive(false)) { playing = true; break; }
            if (!playing) break;
            yield return null;
        }
        if (effect) Destroy(effect);
        effect = null;
        foreach (var part in plantParts)
            if (part && part != gameObject) part.SetActive(false);
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (effect) Destroy(effect);
    }
}
