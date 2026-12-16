using System.Collections.Generic;
using UnityEngine;

// A frying pan you can carry around, like Overcooked.
//   - Put a raw patty in it (press E holding the patty next to the pan, or holding the pan next to the patty).
//   - It only cooks while the pan sits on a stove. Take the pan off to stop cooking.
//   - Once cooked, a flashing red bar warns you: leave it on the stove too long and it burns.
//   - Hold the pan next to a plate (or hold the plate next to the pan) to move the cooked food onto the plate.
//   - Burnt food only goes in the trash.
// Stoves make one of these at the start, so there's nothing to set up.
[RequireComponent(typeof(Carryable))]
public class Pan : MonoBehaviour
{
    public static readonly List<Pan> All = new List<Pan>();

    [Tooltip("Where the food sits in the pan. Made automatically if empty.")]
    [SerializeField] private Transform contentPoint;
    [Tooltip("Uses (or adds) a StationProgressBar on this object if empty.")]
    [SerializeField] private StationProgressBar progressBar;

    [Header("Bar colors")]
    [SerializeField] private Color cookingColor = new Color(0.3f, 0.85f, 0.3f);
    [SerializeField] private Color warningColor = new Color(1f, 0.6f, 0.1f);
    [SerializeField] private Color dangerColor = new Color(0.95f, 0.15f, 0.1f);

    private Carryable carryable;

    public Ingredient Contents { get; private set; }
    public bool IsEmpty => Contents == null;
    public bool IsBeingCarried => carryable.IsHeld;
    public bool IsOnStove => carryable.CurrentSlot is CookingPan;

    private void Awake()
    {
        carryable = GetComponent<Carryable>();

        if (contentPoint == null)
        {
            contentPoint = new GameObject("ContentPoint").transform;
            contentPoint.SetParent(transform, false);
            contentPoint.localPosition = new Vector3(0f, 0.08f, 0f);
        }

        if (progressBar == null) progressBar = GetComponent<StationProgressBar>();
        if (progressBar == null)
        {
            progressBar = gameObject.AddComponent<StationProgressBar>();
            progressBar.Offset = new Vector3(0f, 1f, 0f);
        }
    }

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    // Only raw food that needs cooking, and only one thing at a time
    public bool CanAdd(Ingredient ingredient)
    {
        return IsEmpty && ingredient != null && ingredient.NeedsCooking;
    }

    public void Add(Ingredient ingredient)
    {
        if (!CanAdd(ingredient)) return;

        Contents = ingredient;
        ingredient.GetComponent<Carryable>().AttachTo(contentPoint, new Vector3(0f, ingredient.stackHeight * 0.5f, 0f));
    }

    // Hand the food over (e.g. to a plate). The caller attaches it somewhere else.
    public Ingredient TakeOut()
    {
        Ingredient food = Contents;
        Contents = null;
        progressBar.SetProgress(0f);
        return food;
    }

    // Throw away whatever is in the pan (trash bin)
    public void Empty()
    {
        if (Contents != null) Destroy(Contents.gameObject);
        Contents = null;
        progressBar.SetProgress(0f);
    }

    private void Update()
    {
        // Food was destroyed or moved somewhere else
        if (Contents != null && Contents.transform.parent != contentPoint) Contents = null;

        if (Contents == null)
        {
            progressBar.SetProgress(0f);
            return;
        }

        if (carryable.CurrentSlot is CookingPan stove)
        {
            bool wasCooked = Contents.IsCooked;
            Contents.Cook(Time.deltaTime);
            if (!wasCooked && Contents.IsCooked && stove.ReadySound != null)
                AudioSource.PlayClipAtPoint(stove.ReadySound, transform.position, 0.65f);
        }
        UpdateBar();
    }

    private void UpdateBar()
    {
        if (Contents.IsBurnt)
        {
            progressBar.SetProgress(0f);
            return;
        }

        if (!Contents.IsCooked)
        {
            // Raw: green bar fills up while it cooks
            progressBar.SetColor(cookingColor);
            progressBar.SetProgress(Contents.CookProgress < 1f ? Contents.CookProgress : 0f);
            return;
        }

        // Cooked: show how close it is to burning, flashing faster as it gets closer
        float danger = Contents.BurnProgress;
        if (!Contents.CanBurn || danger <= 0f)
        {
            progressBar.SetProgress(0f);
            return;
        }

        progressBar.SetColor(Color.Lerp(warningColor, dangerColor, danger));
        float flashSpeed = Mathf.Lerp(2f, 10f, danger);
        bool visible = Mathf.Repeat(Time.time * flashSpeed, 1f) < 0.6f;
        progressBar.SetProgress(visible ? Mathf.Max(danger, 0.05f) : 0f);
    }

    // Builds a simple pan (flat dark disc with a handle) at a position. Used by stoves.
    public static Pan Create(Vector3 position)
    {
        GameObject root = new GameObject("Pan");
        root.transform.position = position;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Model";
        Destroy(body.GetComponent<Collider>());
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0f, 0.04f, 0f);
        body.transform.localScale = new Vector3(0.8f, 0.04f, 0.8f);
        body.GetComponent<Renderer>().material.color = new Color(0.2f, 0.2f, 0.22f);

        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cube);
        handle.name = "Handle";
        Destroy(handle.GetComponent<Collider>());
        handle.transform.SetParent(root.transform, false);
        handle.transform.localPosition = new Vector3(0.6f, 0.06f, 0f);
        handle.transform.localScale = new Vector3(0.45f, 0.06f, 0.12f);
        handle.GetComponent<Renderer>().material.color = new Color(0.3f, 0.18f, 0.1f);

        // Collider first, so Carryable finds it when it starts up
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0f, 0.05f, 0f);
        box.size = new Vector3(0.8f, 0.1f, 0.8f);

        root.AddComponent<Carryable>(); // also adds the Rigidbody
        return root.AddComponent<Pan>();
    }
}
