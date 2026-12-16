using UnityEngine;

[RequireComponent(typeof(Carryable))]
public sealed class GunPickup : MonoBehaviour
{
    [SerializeField] private GunData gun;
    [SerializeField] private Transform modelTransform;
    [SerializeField] private Transform rightGrip;
    [SerializeField] private Transform leftGrip;

    public GunData Gun => gun;
    public int Rounds => rounds == 0 && Time.time >= reloadEndsAt ? gun.maxAmmo : rounds;
    public Transform RightGrip => rightGrip;
    public Transform LeftGrip => leftGrip;

    private int rounds;
    private float reloadEndsAt;
    private Carryable carryable;

    private void Awake()
    {
        carryable = GetComponent<Carryable>();
        rounds = gun.maxAmmo;
        ApplyPose();
    }

    public void SpendRound()
    {
        rounds = Rounds - 1;
        if (rounds == 0) reloadEndsAt = Time.time + gun.reloadTime;
    }

    private void LateUpdate()
    {
        ApplyPose();
    }

    private void ApplyPose()
    {
        if (carryable.IsHeld)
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
