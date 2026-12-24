using System.Collections.Generic;
using Gamekit3D.GameCommands;
using UnityEngine;

public sealed class WallCylinderPuzzle : MonoBehaviour
{
    [Header("旋转盘（从 AP 原始谜题迁移）")]
    public Transform[] discs;
    public int[] initialPositions;
    public int[] solution;
    public int positionsPerDisc = 5;
    public Transform focusPoint;
    public float interactionDistance = 6f;
    public AudioSource turnAudio;
    public AudioClip turnClip;
    [Header("解谜成功后启动的三个台阶")]
    public SimpleTranslator[] platforms;

    private int[] positions;
    private PlayerInput player;
    private Camera puzzleCamera;
    private bool previousBlock;
    private bool previousCursorVisible;
    private CursorLockMode previousCursorLock;
    private bool interacting;
    private bool solved;
    private float successUntil;
    private GUIStyle style;

    private void Awake()
    {
        foreach (var platform in platforms)
        {
            if (!platform) continue;
            platform.activate = false;
            platform.enabled = false;
        }
        positions = (int[])initialPositions.Clone();
        ApplyPositions();
    }

    private bool NearPlayer()
    {
        return player && Vector3.Distance(player.transform.position + Vector3.up, transform.position) <= interactionDistance;
    }

    private void Update()
    {
        player = PlayerInput.Instance;
        if (solved) return;
        if (!interacting)
        {
            if (NearPlayer() && !player.puzzleMovementBlocked && Input.GetKeyDown(KeyCode.E)) Enter();
            return;
        }
        if (!player || Input.GetKeyDown(KeyCode.E)) { Exit(); return; }
        for (int i = 0; i < discs.Length; i++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)) || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad1 + i))) Rotate(i);
        if (interacting && Input.GetMouseButtonDown(0) && puzzleCamera)
        {
            Ray ray = puzzleCamera.ScreenPointToRay(Input.mousePosition);
            foreach (var hit in Physics.RaycastAll(ray, 100f))
                for (int i = 0; i < discs.Length; i++)
                    if (hit.transform == discs[i] || hit.transform.IsChildOf(discs[i])) { Rotate(i); return; }
        }
    }

    private void Enter()
    {
        if (!focusPoint || !Camera.main) return;
        previousBlock = player.puzzleMovementBlocked;
        player.puzzleMovementBlocked = true;
        previousCursorVisible = Cursor.visible;
        previousCursorLock = Cursor.lockState;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        var cameraObject = new GameObject("旋转盘观察相机");
        puzzleCamera = cameraObject.AddComponent<Camera>();
        puzzleCamera.CopyFrom(Camera.main);
        puzzleCamera.transform.SetPositionAndRotation(focusPoint.position, focusPoint.rotation);
        puzzleCamera.depth = Camera.main.depth + 10;
        puzzleCamera.clearFlags = CameraClearFlags.Skybox;
        puzzleCamera.cullingMask = ~0;
        puzzleCamera.nearClipPlane = .01f;
        puzzleCamera.fieldOfView = 50;
        interacting = true;
    }

    private void Rotate(int index)
    {
        if (solved || !interacting) return;
        positions[index] = (positions[index] + 1) % positionsPerDisc;
        ApplyPositions();
        if (turnAudio && turnClip) turnAudio.PlayOneShot(turnClip);
        for (int i = 0; i < positions.Length; i++)
            if (positions[i] != solution[i]) return;
        solved = true;
        successUntil = Time.time + 3f;
        foreach (var platform in platforms)
        {
            if (!platform) continue;
            platform.enabled = true;
            platform.PerformInteraction();
        }
        Exit();
    }

    private void ApplyPositions()
    {
        for (int i = 0; i < discs.Length; i++)
            discs[i].localEulerAngles = new Vector3(90, 0, 360f / positionsPerDisc * positions[i]);
    }

    private void Exit()
    {
        if (!interacting) return;
        interacting = false;
        if (player) player.puzzleMovementBlocked = previousBlock;
        if (puzzleCamera) { puzzleCamera.enabled = false; Destroy(puzzleCamera.gameObject); }
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    private void OnDisable() => Exit();

    private void OnGUI()
    {
        if (!interacting && !(solved ? Time.time < successUntil : NearPlayer())) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { font = Resources.Load<Font>("Localization/NotoSansSC"), fontSize = 19, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        }
        string message = solved ? "符文已就位，三座石阶开始移动" : interacting ? "点击旋转盘或按 1–5 转动各层，使纹样连贯 · E 退出" : "按 E 解开旋转密码盘";
        Rect area = new Rect(Screen.width * .5f - 300, Screen.height - 104, 600, 58);
        GUI.Box(area, GUIContent.none);
        GUI.Label(area, message, style);
    }
}
