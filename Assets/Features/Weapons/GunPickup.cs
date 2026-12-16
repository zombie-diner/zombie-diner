using UnityEngine;

public sealed class GunPickup : MonoBehaviour
{
    public GunData Gun { get; private set; }
    public int Rounds => rounds == 0 && Time.time >= reloadEndsAt ? Gun.maxAmmo : rounds;
    public Transform RightGrip { get; private set; }
    public Transform LeftGrip { get; private set; }

    private int rounds;
    private float reloadEndsAt;
    private Transform modelTransform;
    private Carryable carryable;

    public void SpendRound()
    {
        rounds = Rounds - 1;
        if (rounds == 0) reloadEndsAt = Time.time + Gun.reloadTime;
    }

    private void LateUpdate()
    {
        if (modelTransform == null || carryable == null || Gun == null) return;
        ApplyPose();
    }

    private void ApplyPose()
    {
        if (carryable.IsHeld)
        {
            modelTransform.localPosition = Gun.heldPosition;
            modelTransform.localRotation = Quaternion.Euler(Gun.heldRotation);
        }
        else
        {
            modelTransform.localPosition = Gun.tablePosition;
            modelTransform.localRotation = Quaternion.Euler(Gun.tableRotation);
        }
    }

    public static Carryable Spawn(GunData gun)
    {
        GameObject item = new GameObject(gun.gunName);
        GameObject model = gun.CreateModel(item.transform);
        Bounds bounds = new Bounds();
        bool hasBounds = false;
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
        {
            if (hasBounds) bounds.Encapsulate(renderer.bounds);
            else bounds = renderer.bounds;
            hasBounds = true;
        }

        BoxCollider collider = item.AddComponent<BoxCollider>();
        collider.center = hasBounds ? bounds.center : Vector3.zero;
        collider.size = hasBounds ? bounds.size : gun.boxSize;

        item.AddComponent<Rigidbody>().isKinematic = true;
        Carryable carryable = item.AddComponent<Carryable>();
        GunPickup pickup = item.AddComponent<GunPickup>();
        pickup.Gun = gun;
        pickup.rounds = gun.maxAmmo;
        pickup.modelTransform = model.transform;
        pickup.RightGrip = model.transform.Find("RightGrip");
        pickup.LeftGrip = model.transform.Find("LeftGrip");
        pickup.carryable = carryable;
        pickup.ApplyPose();
        return carryable;
    }
}
