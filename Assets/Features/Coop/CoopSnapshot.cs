using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

internal sealed class CoopEntity
{
    public readonly GameObject Object;
    public readonly CoopPlayer Player;
    public readonly int Id;
    public readonly short Prefab;
    public readonly sbyte Slot;

    private readonly Animator animator;
    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private readonly Cookable cookable;
    private readonly GunPickup gun;
    private readonly Carryable carryable;
    private readonly bool hasSpeed;
    private readonly StationProgressBar[] bars;

    private Vector3 goal;
    private Quaternion rotation;
    private Quaternion aim;
    private bool positioned;
    private bool isLocalControlled;

    public CoopEntity(GameObject instance, int id, short prefab, sbyte slot = -1)
    {
        Object = instance;
        Id = id;
        Prefab = prefab;
        Slot = slot;
        Player = instance.GetComponent<CoopPlayer>();
        animator = instance.GetComponentInChildren<Animator>(true);
        cookable = instance.GetComponent<Cookable>();
        gun = instance.GetComponent<GunPickup>();
        carryable = instance.GetComponent<Carryable>();

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (AnimatorControllerParameter parameter in animator.parameters)
                if (parameter.nameHash == SpeedHash && parameter.type == AnimatorControllerParameterType.Float)
                    hasSpeed = true;
        }

        var ownBars = new List<StationProgressBar>();
        foreach (StationProgressBar bar in instance.GetComponentsInChildren<StationProgressBar>(true))
        {
            // Contents can be reparented under carryables and players during the match.
            if (bar.GetComponentInParent<Carryable>() == carryable) ownBars.Add(bar);
        }
        bars = ownBars.ToArray();
    }

    public void MakeReplica()
    {
        if (Object.TryGetComponent(out ZombieAI zombie)) zombie.enabled = false;
        if (Object.TryGetComponent(out NavMeshAgent agent)) agent.enabled = false;
        if (Object.TryGetComponent(out GrenadeProjectile grenade)) grenade.enabled = false;
        if (Object.TryGetComponent(out Pan pan)) pan.enabled = false;
        foreach (PanProgressBar bar in Object.GetComponentsInChildren<PanProgressBar>(true)) bar.enabled = false;
        foreach (Collider collider in Object.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
        foreach (Rigidbody body in Object.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
        if (animator != null) animator.speed = 0f;
    }

    public void MakeClientLocalPlayer()
    {
        isLocalControlled = true;
        if (Player != null) Player.Configure(CoopPlayerRole.ClientLocal);
        if (animator != null) animator.speed = 1f;
    }

    public CoopEntityState Capture()
    {
        var state = new CoopEntityState
        {
            id = Id,
            prefab = Prefab,
            slot = Slot,
            held = carryable != null && carryable.IsHeld,
            position = Object.transform.position,
            rotation = Object.transform.rotation
        };

        if (Player != null)
        {
            state.aim = Player.Aiming.AimPivot.rotation;
            state.pistol = Player.Shooting.PistolVisible;
            state.health = Player.Health.CurrentHealth;
        }

        if (cookable != null)
        {
            state.cooking = cookable.CookProgress;
            state.burning = cookable.BurnProgress;
            state.cooked = cookable.IsCooked || cookable.IsBurnt;
            state.burnt = cookable.IsBurnt;
        }

        if (animator != null && animator.isInitialized)
        {
            if (hasSpeed) state.speed = animator.GetFloat(SpeedHash);
            state.animation = new CoopAnimation[animator.layerCount];
            for (int i = 0; i < state.animation.Length; i++)
            {
                AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(i);
                state.animation[i] = new CoopAnimation
                {
                    state = current.fullPathHash,
                    time = current.normalizedTime,
                    weight = animator.GetLayerWeight(i)
                };
            }
        }

        state.bars = new CoopProgress[bars.Length];
        for (byte i = 0; i < bars.Length; i++)
            state.bars[i] = CoopProgress.Capture(i, bars[i]);

        return state;
    }

    public void Apply(CoopEntityState state, bool local)
    {
        if (local && !isLocalControlled && Player != null)
            MakeClientLocalPlayer();

        goal = state.position;
        rotation = state.rotation;
        aim = state.aim;

        if (!positioned)
        {
            positioned = true;
            Object.transform.SetPositionAndRotation(goal, rotation);
            if (!isLocalControlled && Player != null) Player.Aiming.AimPivot.rotation = aim;
        }
        else if (isLocalControlled)
        {
            // Client owns its own movement; only snap if host and client diverged severely (e.g. spawn/respawn).
            if ((Object.transform.position - goal).sqrMagnitude > 25f)
                Object.transform.position = goal;
        }

        if (Player != null)
        {
            Player.Health.SetHealth(state.health);
            Player.Shooting.SetPistolVisible(state.pistol);
            Player.Shooting.SetMarkerVisible(local);
        }

        if (gun != null) gun.ApplyReplicaHeld(state.held);
        if (cookable != null) cookable.ApplyCoopCooking(state.cooking, state.burning, state.cooked, state.burnt);

        if (!isLocalControlled && animator != null && state.animation != null)
        {
            if (hasSpeed) animator.SetFloat(SpeedHash, state.speed);
            for (int i = 0; i < state.animation.Length; i++)
            {
                if (i > 0) animator.SetLayerWeight(i, state.animation[i].weight);
                CoopAnimation pose = state.animation[i];
                if (pose.state != 0 && animator.HasState(i, pose.state))
                    animator.Play(pose.state, i, pose.time);
            }
            animator.Update(0f);
        }

        if (state.bars != null)
        {
            for (int i = 0; i < state.bars.Length && i < bars.Length; i++)
                state.bars[i].Apply(bars[i]);
        }
    }

    public void Interpolate(float blend)
    {
        if (!positioned || isLocalControlled) return;
        Transform root = Object.transform;
        root.SetPositionAndRotation(
            Vector3.Lerp(root.position, goal, blend),
            Quaternion.Slerp(root.rotation, rotation, blend));
        if (Player != null)
        {
            Transform pivot = Player.Aiming.AimPivot;
            pivot.rotation = Quaternion.Slerp(pivot.rotation, aim, blend);
        }
    }
}
