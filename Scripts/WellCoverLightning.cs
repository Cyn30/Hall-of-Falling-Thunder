using System.Collections;
using Gamekit3D.GameCommands;
using UnityEngine;
using UnityEngine.Rendering;
using Gamekit3D;
using TMPro;

public sealed class WellCoverLightning : GameCommandHandler
{
    [SerializeField] private GameObject wellCover;
    [SerializeField] private GameObject blueLightning;
    [SerializeField, Min(0.1f)] private float strikeDuration = 4f;
    [SerializeField, Min(0)] private float pauseBetweenStrikes = 0f;
    [SerializeField, Min(0.01f)] private float lightningScale = 3f;
    [SerializeField, Min(0.01f)] private float playbackSpeed = 0.5f;
    [SerializeField, Min(0.01f)] private float lightRecoveryDuration = 2f;
    [Header("首次落雷对话")]
    [SerializeField, TextArea(3, 8)] private string firstStrikeDialogue;
    [SerializeField] private DialogueCanvasController dialoguePrefab;

    private bool started;
    private GameObject currentStrike;
    private Light[] lights;
    private float[] lightIntensities;
    private Material skybox;
    private AmbientMode ambientMode;
    private Color ambientLight;
    private float reflectionIntensity;
    private bool dark;
    private DialogueCanvasController strikeDialogue;
    private TMP_FontAsset dialogueFont;
    private const float DarkLightMultiplier = 0.02f;

    // The counter calls this action directly.
    protected override void Awake() { }

    public override void PerformInteraction()
    {
        if (started || !wellCover || !blueLightning) return;
        var counter = GetComponent<GameplayCounter>();
        if (!counter || StatueCrystalBeam.CountLitStatues(counter) != 3) return;
        started = true;
        StartCoroutine(StrikeSequence());
    }

    private IEnumerator StrikeSequence()
    {
        Vector3 point = wellCover.transform.position;
        foreach (Renderer surface in wellCover.GetComponentsInChildren<Renderer>())
            if (surface.enabled) point.y = Mathf.Max(point.y, surface.bounds.max.y);

        CaptureLighting();
        for (int strike = 0; strike < 3; strike++)
        {
            ApplyLighting(0f);
            if (strike == 0) ShowFirstStrikeDialogue();
            currentStrike = Instantiate(blueLightning, point, Quaternion.identity);
            currentStrike.transform.localScale *= lightningScale;
            foreach (ParticleSystem particles in currentStrike.GetComponentsInChildren<ParticleSystem>(true))
            {
                var settings = particles.main;
                settings.scalingMode = ParticleSystemScalingMode.Hierarchy;
                settings.simulationSpeed *= playbackSpeed;
            }
            currentStrike.SetActive(true);
            var rootParticles = currentStrike.GetComponent<ParticleSystem>();
            if (rootParticles)
            {
                rootParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                rootParticles.Play(true);
            }
            if (strike == 2)
            {
                float coverDelay = Mathf.Min(0.5f, strikeDuration);
                yield return new WaitForSeconds(coverDelay);
                if (wellCover) wellCover.SetActive(false);
                if (strikeDuration > coverDelay)
                    yield return new WaitForSeconds(strikeDuration - coverDelay);
            }
            else
                yield return new WaitForSeconds(strikeDuration);
            ClearStrike();
            float recovery = strike < 2 ? pauseBetweenStrikes : lightRecoveryDuration;
            for (float elapsed = 0f; elapsed < recovery; elapsed += Time.deltaTime)
            {
                ApplyLighting(Mathf.SmoothStep(0f, 1f, elapsed / lightRecoveryDuration));
                yield return null;
            }
        }
        RestoreLighting();
    }

    private void ShowFirstStrikeDialogue()
    {
        if (!dialoguePrefab || string.IsNullOrWhiteSpace(firstStrikeDialogue)) return;
        strikeDialogue = Instantiate(dialoguePrefab, transform);
        Font font = Resources.Load<Font>("Localization/NotoSansSC");
        if (font && strikeDialogue.textMeshProUGUI)
        {
            dialogueFont = TMP_FontAsset.CreateFontAsset(font);
            if (dialogueFont) strikeDialogue.textMeshProUGUI.font = dialogueFont;
        }
        strikeDialogue.ActivateCanvasWithText(firstStrikeDialogue);
        strikeDialogue.DeactivateCanvasWithDelay(strikeDuration);
    }

    private void CaptureLighting()
    {
        lights = FindObjectsOfType<Light>();
        lightIntensities = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
            lightIntensities[i] = lights[i].intensity;

        skybox = RenderSettings.skybox;
        ambientMode = RenderSettings.ambientMode;
        ambientLight = RenderSettings.ambientLight;
        reflectionIntensity = RenderSettings.reflectionIntensity;
        dark = true;
    }

    private void ApplyLighting(float brightness)
    {
        float multiplier = Mathf.Lerp(DarkLightMultiplier, 1f, brightness);
        for (int i = 0; i < lights.Length; i++)
            if (lights[i]) lights[i].intensity = lightIntensities[i] * multiplier;
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = Color.Lerp(Color.black, ambientLight, brightness);
        RenderSettings.reflectionIntensity = reflectionIntensity * brightness;
    }

    private void ClearStrike()
    {
        if (currentStrike)
        {
            currentStrike.SetActive(false);
            Destroy(currentStrike);
        }
        currentStrike = null;
    }

    private void RestoreLighting()
    {
        if (!dark) return;
        for (int i = 0; i < lights.Length; i++)
            if (lights[i]) lights[i].intensity = lightIntensities[i];

        RenderSettings.skybox = skybox;
        RenderSettings.ambientMode = ambientMode;
        RenderSettings.ambientLight = ambientLight;
        RenderSettings.reflectionIntensity = reflectionIntensity;
        dark = false;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        ClearStrike();
        RestoreLighting();
        if (strikeDialogue) Destroy(strikeDialogue.gameObject);
        if (dialogueFont) Destroy(dialogueFont);
    }
}
