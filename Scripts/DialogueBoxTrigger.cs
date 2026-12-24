using System.Collections.Generic;
using Gamekit3D;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider))]
public class DialogueBoxTrigger : MonoBehaviour
{
    [Header("对话设置")]
    [TextArea(3, 10)] public string dialogue = "在这里输入对话内容。";
    [Tooltip("勾选后，每次进入范围都会显示；取消勾选后，本次运行只显示一次。")]
    public bool repeatable = true;
    [Min(0)] public float hideDelay = 0.3f;
    [Tooltip("游戏原有的 DialogueCanvas 预制体。")]
    public DialogueCanvasController dialoguePrefab;

    private static DialogueCanvasController canvas;
    private static DialogueBoxTrigger activeTrigger;
    private static TMP_FontAsset chineseFont;
    private readonly HashSet<Collider> playersInside = new HashSet<Collider>();
    private bool shown;

    private void Awake()
    {
        // Match the original InfoZone layer, which can interact with Player.
        if (gameObject.layer == 0)
        {
            int infoZoneLayer = LayerMask.NameToLayer("Environment");
            if (infoZoneLayer >= 0) gameObject.layer = infoZoneLayer;
        }

        if (!TryGetComponent<Rigidbody>(out _))
        {
            var body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
        }
    }

    private void Reset()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.GetComponentInParent<PlayerController>() || !playersInside.Add(other)) return;
        if (playersInside.Count > 1 || (!repeatable && shown)) return;
        if (!EnsureCanvas()) return;
        shown = true;
        activeTrigger = this;
        canvas.ActivateCanvasWithText(dialogue);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!playersInside.Remove(other) || playersInside.Count > 0) return;
        HideIfActive();
    }

    private void OnDisable()
    {
        playersInside.Clear();
        HideIfActive();
    }

    private bool EnsureCanvas()
    {
        if (canvas) return true;
        if (!dialoguePrefab)
        {
            Debug.LogError("对话触发器缺少 DialogueCanvas 预制体，请在检查器中指定。", this);
            return false;
        }
        canvas = Instantiate(dialoguePrefab);
        canvas.name = "对话界面（运行时）";
        Font font = Resources.Load<Font>("Localization/NotoSansSC");
        if (font && canvas.textMeshProUGUI)
        {
            if (!chineseFont) chineseFont = TMP_FontAsset.CreateFontAsset(font);
            if (chineseFont) canvas.textMeshProUGUI.font = chineseFont;
        }
        return true;
    }

    private void HideIfActive()
    {
        if (activeTrigger != this) return;
        activeTrigger = null;
        if (canvas && canvas.isActiveAndEnabled) canvas.DeactivateCanvasWithDelay(hideDelay);
    }
}
