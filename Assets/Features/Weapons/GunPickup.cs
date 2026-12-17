using UnityEngine;

[RequireComponent(typeof(Carryable))]
public sealed class GunPickup : MonoBehaviour
{
    [SerializeField] private GunData gun;
    [SerializeField] private Transform modelTransform;
    [SerializeField] private Transform rightGrip;
    [SerializeField] private Transform leftGrip;
    [SerializeField] private Transform muzzlePoint;

    public GunData Gun => gun;
    public int Rounds => rounds;
    public bool IsEmpty => rounds <= 0;
    public Transform RightGrip => rightGrip;
    public Transform LeftGrip => leftGrip;
    public Transform MuzzlePoint => muzzlePoint;

    private int rounds;
    private Carryable carryable;
    private bool? replicaHeld;
    internal void ApplyReplicaHeld(bool held) => replicaHeld = held;

    private void Awake()
    {
        carryable = GetComponent<Carryable>();
        rounds = gun.maxAmmo;
        ApplyPose();
    }

    public void SpendRound()
    {
        rounds--;
    }

    private void LateUpdate()
    {
        ApplyPose();
    }

    private void ApplyPose()
    {
        if (replicaHeld ?? carryable.IsHeld)
        {
            modelTransform.localPosition = gun.heldPosition;
            modelTransform.localRotation = Quaternion.Euler(gun.heldRotation);
        }
        else
        {
            modelTransform.localPosition = gun.tablePosition;
            modelTransform.localRotation = Quaternion.Euler(gun.tableRotation);
        }
    }
}
