using System.Collections;
using System.Collections.Generic;
using Gamekit3D;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public sealed class PlanetPickupTeleport : MonoBehaviour
{
    [Header("获取与传送")]
    public GameObject planet;
    public Transform teleportTarget;
    public string prompt = "E 获取";
    [Header("雷暴设置")]
    public GameObject[] lightningPrefabs;
    [Min(0.1f)] public float stormDuration = 3f;
    [Min(0.05f)] public float strikeInterval = 0.15f;
    [Min(0.1f)] public float stormRadius = 7f;
    [Min(1)] public int strikesPerWave = 2;
    [Min(0.1f)] public float fadeToBlackSeconds = 3f;
    [Min(0f)] public float blackScreenSeconds = 2f;

    private BoxCollider area;
    private bool acquired;
    private bool near;
    private GUIStyle promptStyle;
    private PlayerInput blockedInput;
    private bool previousBlocked;
    private bool fading;
    private PlayerController lockedPlayer;
    private readonly List<GameObject> effects = new List<GameObject>();

    private void Awake()
    {
        area = GetComponent<BoxCollider>();
        area.isTrigger = true;
    }

    private void Update()
    {
        if (acquired) return;
        var player = PlayerController.instance;
        near = player && !player.respawning && IsInside(player.transform.position + Vector3.up);
        if (near && teleportTarget && PlayerInput.Instance && !PlayerInput.Instance.puzzleMovementBlocked && Input.GetKeyDown(KeyCode.E))
        {
            acquired = true;
            StartCoroutine(Acquire(player));
        }
    }

    private bool IsInside(Vector3 worldPoint)
    {
        Vector3 point = area.transform.InverseTransformPoint(worldPoint) - area.center;
        Vector3 half = area.size * 0.5f;
        return Mathf.Abs(point.x) <= half.x && Mathf.Abs(point.y) <= half.y && Mathf.Abs(point.z) <= half.z;
    }

    private IEnumerator Acquire(PlayerController player)
    {
        blockedInput = PlayerInput.Instance;
        previousBlocked = blockedInput.puzzleMovementBlocked;
        blockedInput.puzzleMovementBlocked = true;
        lockedPlayer = player;
        lockedPlayer.SetCinematicMovementLocked(true);
        Vector3 center = planet ? planet.transform.position : transform.position;
        if (planet) planet.SetActive(false);
        fading = true;
        var blackCanvas = ScreenFader.Instance.faderCanvasGroup;
        blackCanvas.alpha = 0f;
        blackCanvas.gameObject.SetActive(true);
        float elapsed = 0f;
        float nextStrike = 0f;
        float duration = Mathf.Max(stormDuration, fadeToBlackSeconds);
        while (elapsed < duration)
        {
            if (elapsed < stormDuration && elapsed >= nextStrike)
            {
                for (int i = 0; i < strikesPerWave; i++) SpawnStrike(center, player);
                nextStrike = elapsed + strikeInterval;
            }
            blackCanvas.alpha = Mathf.Clamp01(elapsed / fadeToBlackSeconds);
            yield return null;
            elapsed += Time.unscaledDeltaTime;
        }
        blackCanvas.alpha = 1f;
        ClearEffects();
        yield return new WaitForSecondsRealtime(blackScreenSeconds);
        if (player && teleportTarget)
        {
            var controller = player.GetComponent<CharacterController>();
            bool wasEnabled = controller && controller.enabled;
            if (wasEnabled) controller.enabled = false;
            player.transform.SetPositionAndRotation(teleportTarget.position, teleportTarget.rotation);
            Physics.SyncTransforms();
            if (wasEnabled) controller.enabled = true;
        }
        yield return null;
        yield return ScreenFader.FadeSceneIn();
        fading = false;
        RestoreInput();
    }

    private void SpawnStrike(Vector3 center, PlayerController player)
    {
        if (lightningPrefabs == null || lightningPrefabs.Length == 0) return;
        var prefab = lightningPrefabs[Random.Range(0, lightningPrefabs.Length)];
        if (!prefab) return;
        Vector2 offset = Random.insideUnitCircle * stormRadius;
        Vector3 point = center + new Vector3(offset.x, 0f, offset.y);
        if (Physics.Raycast(point + Vector3.up * 12f, Vector3.down, out var hit, 28f, ~0, QueryTriggerInteraction.Ignore) &&
            (!player || !hit.transform.IsChildOf(player.transform))) point = hit.point;
        var effect = Instantiate(prefab, point, Quaternion.identity);
        effects.Add(effect);
    }

    private void OnGUI()
    {
        if (!near || acquired) return;
        if (promptStyle == null)
            promptStyle = new GUIStyle(GUI.skin.label) { font = Resources.Load<Font>("Localization/NotoSansSC"), fontSize = 24, alignment = TextAnchor.MiddleCenter };
        Rect area = new Rect(Screen.width * 0.5f - 105f, Screen.height - 120f, 210f, 50f);
        GUI.Box(area, GUIContent.none);
        GUI.Label(area, prompt, promptStyle);
    }

    private void ClearEffects()
    {
        foreach (var effect in effects) if (effect) Destroy(effect);
        effects.Clear();
    }

    private void RestoreInput()
    {
        if (blockedInput) blockedInput.puzzleMovementBlocked = previousBlocked;
        blockedInput = null;
        if (lockedPlayer) lockedPlayer.SetCinematicMovementLocked(false);
        lockedPlayer = null;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        ClearEffects();
        RestoreInput();
        if (fading)
        {
            ScreenFader.SetAlpha(0f);
            ScreenFader.Instance.faderCanvasGroup.gameObject.SetActive(false);
        }
        fading = false;
    }
}
