using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Base for anything the player can buy with E (guns, healing...).
// Floats a spinning model and a price label above itself. PlayerCarry calls Buy.
// To add a new shop item, make a script that extends this and fill in the abstract parts.
public abstract class ShopStation : MonoBehaviour
{
    public static readonly List<ShopStation> All = new List<ShopStation>();

    [Tooltip("How high above this object the model floats")]
    [SerializeField] private float displayHeight = 1.15f;
    [SerializeField] private Color canBuyColor = Color.white;
    [SerializeField] private Color tooExpensiveColor = new Color(1f, 0.4f, 0.35f);

    [SerializeField] private AudioClip purchaseSound;

    private Transform display;
    private TextMeshPro label;
    private Camera cam;

    protected abstract int Price { get; }
    protected abstract string Label { get; }

    // Is it set up in the Inspector?
    protected virtual bool IsReady => true;

    // Would buying it do anything right now? (not already full)
    protected abstract bool IsNeeded(PlayerShooting player);

    // Hand over the item. The money is already paid.
    protected abstract void Give(PlayerShooting player);

    protected abstract GameObject CreateDisplay();

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    private void Start()
    {
        if (!IsReady)
        {
            Debug.LogWarning(name + ": nothing assigned to sell.");
            return;
        }

        cam = Camera.main;
        display = CreateDisplay().transform;
        display.localPosition = new Vector3(0f, displayHeight, 0f);

        label = new GameObject("Price").AddComponent<TextMeshPro>();
        label.transform.SetParent(transform, false);
        label.transform.localPosition = new Vector3(0f, displayHeight + 0.8f, 0f);
        label.rectTransform.sizeDelta = new Vector2(4f, 1.5f);
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 4f;
        label.text = $"{Label}\n${Price}";
    }

    private void LateUpdate()
    {
        if (label == null) return;

        display.Rotate(0f, 60f * Time.deltaTime, 0f);
        if (cam != null) label.transform.rotation = cam.transform.rotation;

        bool canAfford = GameManager.Instance == null || GameManager.Instance.Money >= Price;
        label.color = canAfford ? canBuyColor : tooExpensiveColor;
    }

    public void Buy(PlayerShooting player)
    {
        if (!IsReady || player == null || !IsNeeded(player)) return;

        // Free in test scenes that have no GameManager
        if (GameManager.Instance != null && !GameManager.Instance.TrySpend(Price)) return;

        Give(player);
        if (purchaseSound != null) AudioSource.PlayClipAtPoint(purchaseSound, transform.position, 0.65f);
    }
}
