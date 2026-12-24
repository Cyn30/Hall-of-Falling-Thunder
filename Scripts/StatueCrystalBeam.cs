using System.Collections;
using System.Collections.Generic;
using Gamekit3D;
using Gamekit3D.GameCommands;
using UnityEngine;

public sealed class StatueCrystalBeam : MonoBehaviour
{
    [SerializeField] private Transform crystal;
    [SerializeField] private Transform statue;
    [SerializeField] private GameplayCounter counter;
    [SerializeField] private float holdTime = 1.5f;
    [SerializeField] private Vector3 targetOffset;
    [SerializeField, Min(1f)] private float rotationSpeed = 45f;
    [SerializeField, Min(0.1f)] private float hitRadius = 0.9f;
    [SerializeField, Min(0.1f)] private float aimToleranceDegrees = 2f;

    private static readonly int EmissionColor = Shader.PropertyToID("_EmissiveColor");
    private static readonly int RuneRed = Shader.PropertyToID("_RuneRed");
    private Renderer statueRenderer;
    private MaterialPropertyBlock properties;
    private Color originalEmission;
    private bool activated;
    private LineRenderer beam;
    private Material beamMaterial;
    private static StatueCrystalBeam activePuzzle;
    private PlayerInput controllingPlayer;
    private bool aiming;
    private bool previousMovementBlock;
    private GUIStyle hintStyle;
    private Quaternion aimRotation;
    private bool poseCrystal;
    private MeshCollider statueCollider;
    private Texture2D emissionMask;
    private Vector3 runeCenter;
    private bool runeCenterReady;
    private bool statueLit;

    private void Awake()
    {
        if (!statue) return;
        statueRenderer = statue.GetComponent<Renderer>();
        statueCollider = statue.GetComponent<MeshCollider>();
        if (!statueRenderer || !statueRenderer.sharedMaterial) return;
        originalEmission = statueRenderer.sharedMaterial.GetColor(EmissionColor);
        properties = new MaterialPropertyBlock();
        SetEmission(new Color(6f, 0f, 0f, 1f), true);
    }

    public void Activate()
    {
        if (activated || activePuzzle || !crystal || !statueRenderer || !PlayerInput.Instance) return;
        activated = true;
        activePuzzle = this;
        controllingPlayer = PlayerInput.Instance;
        previousMovementBlock = controllingPlayer.puzzleMovementBlocked;
        controllingPlayer.puzzleMovementBlocked = true;
        aiming = true;
        StartCoroutine(Fire());
    }

    private IEnumerator Fire()
    {
        // All three crystals are interchangeable: a rune can be charged only once.
        StatueCrystalBeam[] targets = FindObjectsOfType<StatueCrystalBeam>();
        float length = 20f;
        foreach (StatueCrystalBeam target in targets)
        {
            if (target.counter != counter || !target.statueRenderer) continue;
            target.PrepareRune();
            length = Mathf.Max(length, Vector3.Distance(crystal.position, target.runeCenter) + 5f);
        }
        Vector3 end = crystal.position;
        StatueCrystalBeam hitTarget = null;
        var crystalRenderer = crystal.GetComponent<Renderer>();
        Vector3 start = crystalRenderer ? crystalRenderer.bounds.center : crystal.position;
        var beamObject = new GameObject("蓝色引雷光柱");
        beamObject.transform.SetParent(transform, false);
        beam = beamObject.AddComponent<LineRenderer>();
        beam.useWorldSpace = true;
        beam.positionCount = 2;
        beam.startWidth = 0.18f;
        beam.endWidth = 0.18f;
        beam.numCapVertices = 5;
        Shader shader = Shader.Find("Unlit/Color");
        beamMaterial = new Material(shader);
        beamMaterial.SetColor("_Color", new Color(0.15f, 1.7f, 4f, 1f));
        beam.material = beamMaterial;
        float yaw = transform.eulerAngles.y;
        float pitch = 90f;
        poseCrystal = true;
        while (aiming)
        {
            start = crystalRenderer ? crystalRenderer.bounds.center : crystal.position;
            float horizontal = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float vertical = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            yaw += horizontal * rotationSpeed * Time.deltaTime;
            pitch = Mathf.Clamp(pitch + vertical * rotationSpeed * Time.deltaTime, -90f, 90f);
            Vector3 direction = Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;
            aimRotation = Quaternion.Euler(90f - pitch, yaw, 0f);
            beam.SetPosition(0, start);
            beam.SetPosition(1, start + direction * length);
            float closestAngle = float.PositiveInfinity;
            foreach (StatueCrystalBeam target in targets)
            {
                if (target.counter != counter || !target.runeCenterReady || target.statueLit) continue;
                Vector3 toTarget = target.runeCenter - start;
                float projection = Vector3.Dot(toTarget, direction);
                float angle = Vector3.Angle(direction, toTarget);
                float tolerance = Mathf.Max(hitRadius, toTarget.magnitude *
                    Mathf.Tan(aimToleranceDegrees * Mathf.Deg2Rad));
                bool directHit = target.HitsRune(start, direction, length, out Vector3 impact);
                bool nearRune = projection > 0f && projection <= length &&
                    (toTarget - projection * direction).sqrMagnitude <= tolerance * tolerance;
                if ((!directHit && !nearRune) || angle >= closestAngle) continue;
                closestAngle = angle;
                hitTarget = target;
                end = directHit ? impact : target.runeCenter;
            }
            if (hitTarget) break;
            yield return null;
        }
        beam.SetPosition(1, end);
        if ((end - start).sqrMagnitude > 0.001f)
            aimRotation = Quaternion.FromToRotation(Vector3.up, (end - start).normalized);
        if (!hitTarget) { ReleasePlayer(); yield break; }
        hitTarget.statueLit = true;
        hitTarget.SetEmission(hitTarget.originalEmission, false);
        ReleasePlayer();
        UpdateStatueProgress();
        yield return new WaitForSeconds(holdTime);
        poseCrystal = false;
        if (beam) Destroy(beam.gameObject);
        if (beamMaterial) Destroy(beamMaterial);
    }

    private void UpdateStatueProgress()
    {
        if (!counter) return;
        int litCount = CountLitStatues(counter);
        counter.currentCount = litCount;
        if (litCount != 3) return;

        // The original counter still runs its configured completion action,
        // but only after three distinct statues have actually been lit.
        counter.currentCount = litCount - 1;
        counter.PerformInteraction();
    }

    public static int CountLitStatues(GameplayCounter group)
    {
        if (!group) return 0;
        var litStatues = new HashSet<Transform>();
        foreach (StatueCrystalBeam puzzle in FindObjectsOfType<StatueCrystalBeam>(true))
        {
            if (puzzle.counter == group && puzzle.statue && puzzle.statueLit)
                litStatues.Add(puzzle.statue);
        }
        return litStatues.Count;
    }

    private void LateUpdate()
    {
        // Apply after the existing switch Animator updates the floating stone.
        if (poseCrystal && crystal) crystal.rotation = aimRotation;
        if (beam && crystal)
        {
            var stoneRenderer = crystal.GetComponent<Renderer>();
            Vector3 start = stoneRenderer ? stoneRenderer.bounds.center : crystal.position;
            beam.SetPosition(0, start);
        }
    }

    private bool HitsRune(Vector3 start, Vector3 direction, float range, out Vector3 impact)
    {
        impact = Vector3.zero;
        if (!statueCollider || !emissionMask) return false;
        if (!statueCollider.Raycast(new Ray(start, direction), out RaycastHit hit, range)) return false;
        Vector2 uv = hit.textureCoord;
        // The luminous triangle is painted onto the statue mesh; use the actual
        // emission texture rather than only comparing against a single point.
        for (int x = -2; x <= 2; x++)
        for (int y = -2; y <= 2; y++)
        {
            float u = Mathf.Repeat(uv.x + x / 256f, 1f);
            float v = Mathf.Repeat(uv.y + y / 256f, 1f);
            if (emissionMask.GetPixelBilinear(u, v).grayscale > 0.25f)
            {
                impact = hit.point;
                return true;
            }
        }
        return false;
    }

    private void PrepareRune()
    {
        if (runeCenterReady) return;
        runeCenter = FindEmissiveCenter(statue, statueRenderer, statueCollider, out emissionMask)
            + statue.TransformVector(targetOffset);
        runeCenterReady = true;
    }

    private void ReleasePlayer()
    {
        if (activePuzzle != this) return;
        if (controllingPlayer) controllingPlayer.puzzleMovementBlocked = previousMovementBlock;
        controllingPlayer = null;
        activePuzzle = null;
        aiming = false;
    }

    private void OnDisable()
    {
        if (aiming) activated = false;
        StopAllCoroutines();
        ReleasePlayer();
        poseCrystal = false;
        if (beam) Destroy(beam.gameObject);
        if (beamMaterial) Destroy(beamMaterial);
        if (emissionMask) Destroy(emissionMask);
        emissionMask = null;
        runeCenterReady = false;
    }

    private void OnGUI()
    {
        if (!aiming) return;
        if (hintStyle == null)
        {
            hintStyle = new GUIStyle(GUI.skin.box);
            hintStyle.font = Resources.Load<Font>("Localization/NotoSansSC");
            hintStyle.fontSize = 18;
            hintStyle.alignment = TextAnchor.MiddleCenter;
            hintStyle.normal.textColor = Color.white;
        }
        GUI.Box(new Rect((Screen.width - 440) / 2f, Screen.height - 75, 440, 48),
            "A / D 左右旋转    W / S 上下旋转", hintStyle);
    }

    private void SetEmission(Color color, bool red)
    {
        statueRenderer.GetPropertyBlock(properties);
        properties.SetColor(EmissionColor, color);
        properties.SetFloat(RuneRed, red ? 1f : 0f);
        statueRenderer.SetPropertyBlock(properties);
    }

    public static Vector3 FindEmissiveCenter(Transform statue, Renderer statueRenderer,
        MeshCollider statueCollider, out Texture2D emissionMask)
    {
        emissionMask = null;
        var filter = statue.GetComponent<MeshFilter>();
        var mask = statueRenderer.sharedMaterial.GetTexture("_Emission");
        if (!filter || !filter.sharedMesh || !mask) return statueRenderer.bounds.center;
        // Static batching may replace the MeshFilter with a world-space combined
        // mesh. The original collider mesh retains the statue's local UVs.
        Mesh mesh = statueCollider && statueCollider.sharedMesh
            ? statueCollider.sharedMesh : filter.sharedMesh;
        if (!mesh.isReadable) return statueRenderer.bounds.center;
        var oldTarget = RenderTexture.active;
        var buffer = RenderTexture.GetTemporary(256, 256, 0);
        var image = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        Graphics.Blit(mask, buffer);
        RenderTexture.active = buffer;
        image.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
        image.Apply();
        RenderTexture.active = oldTarget;
        RenderTexture.ReleaseTemporary(buffer);
        var vertices = mesh.vertices;
        var uv = mesh.uv;
        var triangles = mesh.triangles;
        Vector3 sum = Vector3.zero;
        float total = 0f;
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            float area = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).magnitude;
            for (int u = 0; u <= 6; u++)
            for (int v = 0; v <= 6 - u; v++)
            {
                float x = u / 6f, y = v / 6f, z = 1f - x - y;
                Vector2 tex = uv[a] * x + uv[b] * y + uv[c] * z;
                float glow = image.GetPixelBilinear(Mathf.Repeat(tex.x, 1f), Mathf.Repeat(tex.y, 1f)).grayscale;
                if (glow < 0.35f) continue;
                float weight = glow * area;
                sum += (vertices[a] * x + vertices[b] * y + vertices[c] * z) * weight;
                total += weight;
            }
        }
        emissionMask = image;
        return total > 0f ? statue.TransformPoint(sum / total) : statueRenderer.bounds.center;
    }
}
