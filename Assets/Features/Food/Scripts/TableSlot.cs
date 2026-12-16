using System.Collections.Generic;
using UnityEngine;

public class TableSlot : MonoBehaviour
{
    //every enabled slot in scene
    public static readonly List<TableSlot> All = new List<TableSlot>();

    [Tooltip("Where the item sits. Leave empty to use this object's own position.")]
    [SerializeField] private Transform snapPoint;

    [SerializeField] private Carryable item;

    public Carryable Item => item;

    public bool IsFree => item == null;

    public Transform SnapPoint
    {
        get { return snapPoint != null ? snapPoint : transform; }
    }

    // Height items should rest on: the snap point, or the top of the table if the snap point is inside it
    public float SurfaceHeight
    {
        get
        {
            float height = SnapPoint.position.y;
            Collider tableCollider = GetComponent<Collider>();
            if (tableCollider != null && tableCollider.enabled) height = Mathf.Max(height, tableCollider.bounds.max.y);
            return height;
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

    protected virtual void Start()
    {
        if (item != null && item.CurrentSlot != this)
        {
            item.PlaceOn(this);
        }
    }

    public virtual bool CanAccept(Carryable item)
    {
        return IsFree;
    }

    //called by Carryable.PlaceOn
    public void Place(Carryable item)
    {
        this.item = item;
        OnPlaced(item);
    }

    //called when item is picked up or destroyed
    public void Clear(Carryable item)
    {
        if (this.item == item)
        {
            this.item = null;
            OnCleared(item);
        }
    }

    // Hooks for special stations to react
    protected virtual void OnPlaced(Carryable item) { }
    protected virtual void OnCleared(Carryable item) { }
}
