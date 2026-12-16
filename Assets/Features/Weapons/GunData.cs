using UnityEngine;

// The stats for one gun. Make new ones with right-click > Create > Weapons > Gun Data.
// The default values are the pistol.
[CreateAssetMenu(fileName = "NewGun", menuName = "Weapons/Gun Data")]
public class GunData : ScriptableObject
{
    public string gunName = "Pistol";

    [Header("Shop (not used by the pistol)")]
    [Min(0)] public int price = 0;
    [Tooltip("Shots per magazine before the gun reloads automatically.")]
    [Min(1)] public int maxAmmo = 1;
    [Min(0.1f)] public float reloadTime = 1.5f;

    [Header("Shooting")]
    [Tooltip("Seconds between shots")]
    public float fireRate = 0.25f;
    [Tooltip("Damage of each bullet")]
    public float damage = 25f;
    public float range = 15f;
    [Tooltip("More than 1 for shotguns")]
    [Min(1)] public int bulletsPerShot = 1;
    [Tooltip("How far bullets can stray to each side, in degrees")]
    [Range(0f, 45f)] public float spreadAngle = 0f;

    [Header("Audio and optional grenade")]
    public AudioClip fireSound;
    public GrenadeProjectile grenadeProjectile;
    [Min(0.1f)] public float blastRadius = 2.5f;
    [Min(1f)] public float projectileSpeed = 22f;
    public AudioClip blastSound;

    [Header("Look")]
    [Tooltip("Optional model pointing along +Z. A simple box gun is made if empty.")]
    public GameObject modelPrefab;
    public Color color = new Color(0.2f, 0.2f, 0.22f);
    [Tooltip("Thickness, height and length of the simple box gun")]
    public Vector3 boxSize = new Vector3(0.1f, 0.14f, 0.4f);

    [Header("Pose (editable live in Play mode)")]
    public Vector3 heldPosition = new Vector3(0.25f, 0.1f, -0.35f);
    public Vector3 heldRotation = Vector3.zero;
    public Vector3 tablePosition = new Vector3(0f, 0.06f, 0f);
    public Vector3 tableRotation = new Vector3(0f, 35f, 90f);

    // Makes the model as a child of parent, with no colliders so it can't block shots or movement
    public GameObject CreateModel(Transform parent)
    {
        GameObject model;
        if (modelPrefab != null)
        {
            model = Instantiate(modelPrefab, parent, false);
        }
        else
        {
            model = new GameObject(gunName + " Model");
            model.transform.SetParent(parent, false);
            AddBox(model.transform, Vector3.zero, boxSize);
            AddBox(model.transform, new Vector3(0f, -boxSize.y, -boxSize.z * 0.3f),
                new Vector3(boxSize.x * 0.9f, boxSize.y * 1.4f, boxSize.x * 1.2f)); // grip
        }

        foreach (Collider col in model.GetComponentsInChildren<Collider>())
        {
            col.enabled = false; // Destroy only happens at the end of the frame
            Destroy(col);
        }
        return model;
    }

    private void AddBox(Transform parent, Vector3 position, Vector3 size)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().material.color = color;
    }
}
