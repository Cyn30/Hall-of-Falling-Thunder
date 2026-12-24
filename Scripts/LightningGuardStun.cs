using Gamekit3D;
using UnityEngine;
using UnityEngine.AI;

public sealed class LightningGuardStun : MonoBehaviour
{
    private GrenadierBehaviour guard;
    private EnemyController controller;
    private NavMeshAgent agent;
    private Animator animator;
    private Damageable health;
    private float expires;
    private bool active;
    private bool controllerWasEnabled;
    private bool agentWasStopped;
    private float animatorSpeed;
    private readonly MaterialPropertyBlock coreProperties = new MaterialPropertyBlock();
    private readonly MaterialPropertyBlock originalCore = new MaterialPropertyBlock();
    public bool IsStunned => active && Time.time < expires;

    public void Stun(float duration)
    {
        guard = GetComponent<GrenadierBehaviour>();
        health = GetComponentInChildren<Damageable>();
        if (!guard || !health || health.currentHitPoints <= 0) return;
        expires = Mathf.Max(expires, Time.time + duration);
        if (active) return;
        active = true;
        controller = GetComponent<EnemyController>();
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponent<Animator>();
        controllerWasEnabled = controller && controller.enabled;
        animatorSpeed = animator ? animator.speed : 1f;
        if (controller) controller.enabled = false;
        if (agent && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agentWasStopped = agent.isStopped;
            agent.isStopped = true;
        }
        if (animator) animator.speed = 0;
        guard.EndAttack();
        guard.DeactivateShield();
        health.isInvulnerable = false;
        if (guard.coreRenderer && guard.coreRenderer.sharedMaterials.Length > 1)
        {
            guard.coreRenderer.GetPropertyBlock(originalCore, 1);
            guard.coreRenderer.GetPropertyBlock(coreProperties, 1);
            coreProperties.SetColor("_Color2", new Color(4f, 0.1f, 0.05f, 1f));
            guard.coreRenderer.SetPropertyBlock(coreProperties, 1);
        }
    }

    private void Update()
    {
        if (active && (Time.time >= expires || !health || health.currentHitPoints <= 0))
            EndStun();
    }

    private void EndStun()
    {
        if (!active) return;
        active = false;
        if (guard && guard.coreRenderer && guard.coreRenderer.sharedMaterials.Length > 1)
            guard.coreRenderer.SetPropertyBlock(originalCore, 1);
        if (animator) animator.speed = animatorSpeed;
        bool alive = health && health.currentHitPoints > 0;
        if (controller && controllerWasEnabled) controller.enabled = true;
        if (alive && agent && agent.isActiveAndEnabled && agent.isOnNavMesh)
            agent.isStopped = agentWasStopped;
    }

    private void OnDisable() => EndStun();
}
