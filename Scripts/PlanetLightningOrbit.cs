using System;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways, DisallowMultipleComponent]
public sealed class PlanetLightningOrbit : MonoBehaviour
{
    [Serializable]
    public class Orbit
    {
        public GameObject prefab;
        public Vector3 tilt;
        [Min(0.1f)] public float radiusMultiplier = 1.8f;
        public float rotationSpeed = 1f;
        [NonSerialized] public GameObject instance;
        [NonSerialized] public Animation[] animations;
        [NonSerialized] public ParticleSystem[] particles;
    }

    [Header("三色雷球环绕")]
    public Orbit blue;
    public Orbit red;
    public Orbit gold;
    [SerializeField] private Vector3 centerOffset;
    [SerializeField] private bool previewInScene = true;

    private Renderer planetRenderer;
    private Orbit[] orbits;
#if UNITY_EDITOR
    private double lastPreviewTime;
    private float previewTime;
#endif

    private void OnEnable()
    {
        planetRenderer = GetComponent<Renderer>();
        orbits = new[] { blue, red, gold };
        if (Application.IsPlaying(gameObject))
            CreateOrbits(false);
#if UNITY_EDITOR
        else if (!EditorUtility.IsPersistent(this))
        {
            lastPreviewTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += UpdatePreview;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }
#endif
    }

    private void CreateOrbits(bool preview)
    {
        foreach (var orbit in orbits)
        {
            if (orbit == null || !orbit.prefab || orbit.instance) continue;
            orbit.instance = Instantiate(orbit.prefab, Center(), Quaternion.Euler(orbit.tilt));
            orbit.instance.name = orbit.prefab.name + " (Orbit)";
            if (preview) orbit.instance.hideFlags = HideFlags.HideAndDontSave;
            orbit.particles = orbit.instance.GetComponentsInChildren<ParticleSystem>(true);
            foreach (var particles in orbit.particles)
            {
                var main = particles.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            }
            ApplyOrbit(orbit);
            orbit.animations = orbit.instance.GetComponentsInChildren<Animation>(true);
            foreach (var animation in orbit.animations)
            {
                if (!animation.clip) continue;
                animation.wrapMode = WrapMode.Loop;
                var state = animation[animation.clip.name];
                state.wrapMode = WrapMode.Loop;
                state.speed = orbit.rotationSpeed;
                animation.Play();
                state.normalizedTime = orbit.rotationSpeed < 0f ? 1f : 0f;
            }
        }
    }

    private Vector3 Center()
    {
        return (planetRenderer ? planetRenderer.bounds.center : transform.position) + centerOffset;
    }

    private void LateUpdate()
    {
        if (!Application.IsPlaying(gameObject) || orbits == null) return;
        foreach (var orbit in orbits)
            if (orbit != null && orbit.instance) ApplyOrbit(orbit);
    }

    private void ApplyOrbit(Orbit orbit)
    {
        Vector3 extents = planetRenderer ? planetRenderer.bounds.extents : Vector3.one;
        float radius = Mathf.Max(extents.x, extents.y, extents.z);
        orbit.instance.transform.SetPositionAndRotation(Center(), Quaternion.Euler(orbit.tilt));
        // The original effect places its three balls 1.3 units from the center.
        orbit.instance.transform.localScale = Vector3.one * (radius * orbit.radiusMultiplier / 1.3f);
    }

#if UNITY_EDITOR
    private void UpdatePreview()
    {
        if (!this || !isActiveAndEnabled || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!previewInScene)
        {
            ClearOrbits(true);
            return;
        }
        double now = EditorApplication.timeSinceStartup;
        float delta = (float)(now - lastPreviewTime);
        if (delta < 1f / 30f) return;
        lastPreviewTime = now;
        delta = Mathf.Min(delta, 0.1f);
        previewTime += delta;
        CreateOrbits(true);
        foreach (var orbit in orbits)
        {
            if (orbit == null || !orbit.instance) continue;
            ApplyOrbit(orbit);
            foreach (var animation in orbit.animations)
            {
                if (!animation || !animation.clip) continue;
                float time = Mathf.Repeat(previewTime * orbit.rotationSpeed, animation.clip.length);
                animation.clip.SampleAnimation(animation.gameObject, time);
            }
            foreach (var particle in orbit.particles)
                if (particle) particle.Simulate(delta, false, false, false);
        }
        SceneView.RepaintAll();
    }

    private void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode) ClearOrbits(true);
    }
#endif

    private void ClearOrbits(bool immediate)
    {
        if (orbits == null) return;
        foreach (var orbit in orbits)
        {
            if (orbit == null || !orbit.instance) continue;
            if (immediate) DestroyImmediate(orbit.instance);
            else Destroy(orbit.instance);
            orbit.instance = null;
        }
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        EditorApplication.update -= UpdatePreview;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
#endif
        ClearOrbits(!Application.IsPlaying(gameObject));
    }
}
