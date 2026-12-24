using System.Collections;
using Gamekit3D;
using UnityEngine;

public class BoxProximityLightning : MonoBehaviour
{
    public enum LightningColor { Blue, Red, Gold }

    [Header("落雷设置")]
    [Tooltip("选择这个箱子使用的落雷颜色")]
    public LightningColor lightningColor = LightningColor.Blue;
    [Min(0f)] public float triggerDistance = 5f;
    [Min(0f)] public float breakDelay = 0.5f;
    [SerializeField] private GameObject blueLightning;
    [SerializeField] private GameObject redLightning;
    [SerializeField] private GameObject goldLightning;
    [SerializeField] private Damageable boxDamageable;

    private bool triggered;

    private void Update()
    {
        if (triggered || !boxDamageable || !boxDamageable.gameObject.activeInHierarchy ||
            boxDamageable.currentHitPoints <= 0 || !PlayerController.instance)
            return;

        if ((PlayerController.instance.transform.position - transform.position).sqrMagnitude > triggerDistance * triggerDistance)
            return;

        triggered = true;
        GameObject effect = lightningColor == LightningColor.Red ? redLightning :
            lightningColor == LightningColor.Gold ? goldLightning : blueLightning;
        if (effect)
        {
            GameObject instance = Instantiate(effect, transform.position, Quaternion.identity);
            Destroy(instance, 10f);
        }
        else
            Debug.LogWarning("箱子的落雷预制体未设置。", this);
        StartCoroutine(BreakAfterDelay());
    }

    private IEnumerator BreakAfterDelay()
    {
        yield return new WaitForSeconds(breakDelay);
        if (boxDamageable && boxDamageable.gameObject.activeInHierarchy && boxDamageable.currentHitPoints > 0)
        {
            boxDamageable.isInvulnerable = false;
            boxDamageable.ApplyDamage(new Damageable.DamageMessage
            {
                amount = boxDamageable.currentHitPoints,
                damageSource = boxDamageable.transform.position,
                direction = Vector3.down
            });
        }
    }
}
