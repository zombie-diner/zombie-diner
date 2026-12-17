using UnityEngine;

internal enum CoopPlayerRole
{
    Local,
    ClientLocal,
    HostRemote,
    Replica
}

public sealed class CoopPlayer : MonoBehaviour
{
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private PlayerAiming aiming;
    [SerializeField] private PlayerShooting shooting;
    [SerializeField] private PlayerCarry carry;
    [SerializeField] private PlayerInteractor interactor;
    [SerializeField] private Rigidbody body;
    [SerializeField] private Health health;
    [SerializeField] private Collider[] hitboxes;

    internal CoopPlayerRole Role { get; private set; } = CoopPlayerRole.Local;
    internal Health Health => health;
    internal PlayerMovement Movement => movement;
    internal PlayerShooting Shooting => shooting;
    internal PlayerAiming Aiming => aiming;
    internal Rigidbody Body => body;

    private PlayerAnimatorDriver animatorDriver;
    private ushort lastInteractSeq;
    private bool hasRemotePosition;

    private void Awake()
    {
        animatorDriver = GetComponent<PlayerAnimatorDriver>();
    }

    internal void Configure(CoopPlayerRole role)
    {
        if (animatorDriver == null) animatorDriver = GetComponent<PlayerAnimatorDriver>();
        Role = role;

        // Reset defaults before applying role-specific mode
        health.OnDied -= HandleRemoteDied;

        switch (role)
        {
            case CoopPlayerRole.Local:
                health.IsLocalPlayer = true;
                aiming.ExternalAim = false;
                shooting.ExternalInput = false;
                shooting.VisualOnly = false;
                shooting.LocalHud = true;
                shooting.SetMarkerVisible(true);
                interactor.ExternalInput = false;
                movement.enabled = true;
                aiming.enabled = true;
                shooting.enabled = true;
                interactor.enabled = true;
                if (animatorDriver != null)
                {
                    animatorDriver.SpeedOverride = null;
                    animatorDriver.enabled = true;
                }
                body.isKinematic = false;
                SetHitboxesEnabled(true);
                break;

            case CoopPlayerRole.ClientLocal:
                // Client owns its own movement, aiming, and local animation for zero-latency feel.
                health.IsLocalPlayer = true;
                aiming.ExternalAim = false;
                shooting.ExternalInput = false;
                shooting.VisualOnly = true;
                shooting.LocalHud = false;
                shooting.SetMarkerVisible(true);
                interactor.ExternalInput = false;
                movement.enabled = true;
                aiming.enabled = true;
                shooting.enabled = true;
                interactor.enabled = false;
                if (animatorDriver != null)
                {
                    animatorDriver.SpeedOverride = null;
                    animatorDriver.enabled = true;
                }
                body.isKinematic = false;
                SetHitboxesEnabled(true);
                break;

            case CoopPlayerRole.HostRemote:
                // Host receives client-authoritative position/aim, but runs authoritative shooting, interactions, and health.
                health.IsLocalPlayer = false;
                health.OnDied += HandleRemoteDied;
                aiming.ExternalAim = true;
                shooting.ExternalInput = true;
                shooting.VisualOnly = false;
                shooting.LocalHud = false;
                shooting.SetMarkerVisible(false);
                interactor.ExternalInput = true;
                movement.enabled = false;
                aiming.enabled = true;
                shooting.enabled = true;
                interactor.enabled = true;
                if (animatorDriver != null)
                {
                    animatorDriver.SpeedOverride = 0f;
                    animatorDriver.enabled = true;
                }
                body.isKinematic = true;
                SetHitboxesEnabled(true);
                hasRemotePosition = false;
                break;

            case CoopPlayerRole.Replica:
                health.IsLocalPlayer = false;
                aiming.ExternalAim = true;
                shooting.ExternalInput = false;
                shooting.VisualOnly = true;
                shooting.LocalHud = false;
                shooting.SetMarkerVisible(false);
                interactor.ExternalInput = false;
                movement.enabled = false;
                aiming.enabled = false;
                shooting.enabled = true;
                interactor.enabled = false;
                if (animatorDriver != null)
                {
                    animatorDriver.SpeedOverride = null;
                    animatorDriver.enabled = false;
                }
                body.isKinematic = true;
                SetHitboxesEnabled(false);
                break;
        }
    }

    internal void SetClientLocalInputActive(bool active)
    {
        if (Role != CoopPlayerRole.ClientLocal) return;
        bool canControl = active && !health.IsDead;
        if (movement.enabled != canControl) movement.enabled = canControl;
        if (aiming.enabled != canControl) aiming.enabled = canControl;
    }

    internal void ApplyRemoteState(in CoopClientState state)
    {
        if (Role != CoopPlayerRole.HostRemote) return;
        if (health.IsDead || GameManager.Instance.State == GameState.GameOver)
        {
            ClearRemoteInput();
            return;
        }

        Vector3 targetPos = state.position;
        if (hasRemotePosition)
        {
            Vector3 delta = targetPos - transform.position;
            if (delta.sqrMagnitude > 16f) // Clamp abnormal single-packet jumps (> 4m)
                targetPos = transform.position + delta.normalized * 4f;
        }
        hasRemotePosition = true;
        transform.SetPositionAndRotation(targetPos, state.rotation);

        aiming.SetExternalAim(state.aim, state.aimDistance);
        shooting.ExternalFire = state.fire;
        interactor.ExternalAction = state.action;
        if (animatorDriver != null) animatorDriver.SpeedOverride = state.moveSpeed;

        if (state.interactSeq != lastInteractSeq)
        {
            lastInteractSeq = state.interactSeq;
            interactor.Interact();
        }
    }

    internal void ClearRemoteInput()
    {
        shooting.ExternalFire = false;
        interactor.ExternalAction = false;
        if (animatorDriver != null && Role == CoopPlayerRole.HostRemote) animatorDriver.SpeedOverride = 0f;
    }

    internal void DropHeld()
    {
        if (carry != null && carry.Held != null) carry.Drop();
    }

    private void HandleRemoteDied()
    {
        ClearRemoteInput();
        DropHeld();
        GameManager.Instance.CheckTeamDefeat();
    }

    private void SetHitboxesEnabled(bool enabled)
    {
        if (hitboxes == null) return;
        for (int i = 0; i < hitboxes.Length; i++)
            if (hitboxes[i] != null) hitboxes[i].enabled = enabled;
    }

    private void OnDestroy()
    {
        if (health != null) health.OnDied -= HandleRemoteDied;
    }
}
