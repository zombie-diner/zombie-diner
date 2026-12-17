using System;
using UnityEngine;

// Manages what the player is currently holding and which hand/mount it sits on.
public class PlayerCarry : MonoBehaviour
{
    //empty child for area where carried guns sit in front of player
    [SerializeField] private Transform holdPoint;
    //empty child on the left side where food/plates/pans sit so the right hand can shoot the pistol
    [SerializeField] private Transform foodHoldPoint;

    [Header("Audio")]
    [SerializeField] private AudioClip pickupSound;
    [SerializeField, Range(0f, 1f)] private float pickupVolume = 0.6f;

    public Transform HoldPoint => holdPoint;
    public Transform FoodHoldPoint => foodHoldPoint != null ? foodHoldPoint : holdPoint;
    public Carryable Held { get; private set; }
    public PlayerShooting Shooting { get; private set; }
    public event Action OnInteractAction;

    private void Awake()
    {
        Shooting = GetComponent<PlayerShooting>();
    }

    public void Grab(Carryable item)
    {
        Transform mount = FoodHoldPoint;
        GunPickup gun = item.GetComponent<GunPickup>();
        if (gun != null)
        {
            bool isGrenade = gun.Gun != null && gun.Gun.grenadeProjectile != null;
            mount = (isGrenade && Shooting != null && Shooting.PistolMount != null)
                ? Shooting.PistolMount
                : holdPoint;
        }

        item.PickUp(mount);
        Held = item;
        SoundManager.Instance.Play(pickupSound, SoundChannel.Sfx, pickupVolume);
        OnInteractAction?.Invoke();
    }

    public Carryable Release()
    {
        Carryable item = Held;
        Held = null;
        return item;
    }

    public void Drop()
    {
        Held.DropOnFloor();
        Held = null;
    }

    public void DestroyHeld()
    {
        Destroy(Held.gameObject);
        Held = null;
    }
}
