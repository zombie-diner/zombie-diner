using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Order tickets in the top-right corner, like Overcooked: dish name, what goes in it, and a timer bar.
// Builds its own canvas at runtime. GameManager adds it automatically if it isn't in the scene.
public class OrderTicketsUI : MonoBehaviour
{
    [SerializeField] private Vector2 ticketSize = new Vector2(280f, 130f);
    [SerializeField] private Color ticketColor = new Color(1f, 0.97f, 0.88f, 0.95f);
    [SerializeField] private Color textColor = new Color(0.15f, 0.12f, 0.1f);

    private class Ticket
    {
        public GameObject root;
        public RectTransform timerFill;
        public Image timerFillImage;
        public TextMeshProUGUI timeText;
    }

    private readonly Dictionary<Order, Ticket> tickets = new Dictionary<Order, Ticket>();
    private RectTransform row;
    private TextMeshProUGUI moreComingText;

    private void Awake()
    {
        BuildCanvas();
    }

    private void Update()
    {
        OrderManager orders = OrderManager.Instance;
        if (orders == null) return;

        // Remove tickets for orders that were served or ran out
        List<Order> gone = null;
        foreach (Order order in tickets.Keys)
        {
            if (!Contains(orders.OpenOrders, order)) (gone ??= new List<Order>()).Add(order);
        }
        if (gone != null)
        {
            foreach (Order order in gone)
            {
                Destroy(tickets[order].root);
                tickets.Remove(order);
            }
        }

        // Add tickets for new orders and update every timer
        foreach (Order order in orders.OpenOrders)
        {
            if (!tickets.TryGetValue(order, out Ticket ticket))
            {
                ticket = CreateTicket(order);
                tickets.Add(order, ticket);
            }
            UpdateTimer(ticket, order);
        }

        int coming = orders.IsRunning ? orders.OrdersStillToCome : 0;
        moreComingText.text = coming > 0 ? $"+{coming} more order{(coming == 1 ? "" : "s")} coming" : "";
    }

    private void UpdateTimer(Ticket ticket, Order order)
    {
        float left = order.FractionLeft;
        ticket.timerFill.anchorMax = new Vector2(left, 1f);

        // Green -> yellow -> red as time runs out
        ticket.timerFillImage.color = left > 0.5f
            ? Color.Lerp(Color.yellow, new Color(0.3f, 0.8f, 0.3f), (left - 0.5f) * 2f)
            : Color.Lerp(new Color(0.9f, 0.2f, 0.2f), Color.yellow, left * 2f);

        ticket.timeText.text = Mathf.CeilToInt(Mathf.Max(0f, order.TimeLeft)) + "s";
    }

    // ---- Building the UI ----

    private void BuildCanvas()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Row of tickets anchored to the top-right corner, newest on the left
        row = NewRect("Tickets", transform);
        row.anchorMin = row.anchorMax = row.pivot = new Vector2(1f, 1f);
        row.anchoredPosition = new Vector2(-30f, -30f);
        row.sizeDelta = new Vector2(1000f, ticketSize.y);

        HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperRight;
        layout.spacing = 15f;
        layout.reverseArrangement = true;
        layout.childControlWidth = layout.childControlHeight = false;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;

        moreComingText = NewText("MoreComing", transform, 24, TextAlignmentOptions.TopRight, Color.white);
        RectTransform moreRect = moreComingText.rectTransform;
        moreRect.anchorMin = moreRect.anchorMax = moreRect.pivot = new Vector2(1f, 1f);
        moreRect.anchoredPosition = new Vector2(-30f, -40f - ticketSize.y);
        moreRect.sizeDelta = new Vector2(600f, 40f);
    }

    private Ticket CreateTicket(Order order)
    {
        Ticket ticket = new Ticket();

        RectTransform card = NewRect("Ticket - " + order.Recipe.recipeName, row);
        card.sizeDelta = ticketSize;
        card.gameObject.AddComponent<Image>().color = ticketColor;
        ticket.root = card.gameObject;

        TextMeshProUGUI title = NewText("Dish", card, 30, TextAlignmentOptions.TopLeft, textColor);
        title.fontStyle = FontStyles.Bold;
        title.text = order.Recipe.recipeName;
        Place(title.rectTransform, 12f, 8f, -70f, 40f);

        TextMeshProUGUI steps = NewText("Ingredients", card, 18, TextAlignmentOptions.TopLeft, textColor);
        steps.text = DescribeLayers(order.Recipe);
        steps.textWrappingMode = TextWrappingModes.Normal;
        Place(steps.rectTransform, 12f, 50f, -12f, 44f);

        ticket.timeText = NewText("Time", card, 22, TextAlignmentOptions.TopRight, textColor);
        Place(ticket.timeText.rectTransform, -70f, 8f, -12f, 30f, rightSide: true);

        // Timer bar along the bottom
        RectTransform barBack = NewRect("TimerBack", card);
        barBack.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.25f);
        barBack.anchorMin = new Vector2(0f, 0f);
        barBack.anchorMax = new Vector2(1f, 0f);
        barBack.pivot = new Vector2(0.5f, 0f);
        barBack.offsetMin = new Vector2(12f, 10f);
        barBack.offsetMax = new Vector2(-12f, 26f);

        ticket.timerFill = NewRect("TimerFill", barBack);
        ticket.timerFillImage = ticket.timerFill.gameObject.AddComponent<Image>();
        ticket.timerFill.anchorMin = Vector2.zero;
        ticket.timerFill.anchorMax = Vector2.one;
        ticket.timerFill.offsetMin = ticket.timerFill.offsetMax = Vector2.zero;

        UpdateTimer(ticket, order);
        return ticket;
    }

    // "Bun + Patty + Lettuce + Bun"
    private static string DescribeLayers(Recipe recipe)
    {
        List<string> names = new List<string>();
        foreach (IngredientType layer in recipe.layers) names.Add(FriendlyName(layer));
        return string.Join(" + ", names);
    }

    private static string FriendlyName(IngredientType type)
    {
        switch (type)
        {
            case IngredientType.CookedPatty: return "Cooked Patty";
            case IngredientType.RawPatty: return "Raw Patty";
            case IngredientType.RawMeat: return "Meat";
            case IngredientType.LettuceHead: return "Lettuce Head";
            default: return type.ToString();
        }
    }

    // Stretch a text box across the card: left/top margins, right margin (negative), height
    private static void Place(RectTransform rect, float left, float top, float right, float height, bool rightSide = false)
    {
        rect.anchorMin = new Vector2(rightSide ? 1f : 0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(right, -top);
    }

    private static RectTransform NewRect(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static TextMeshProUGUI NewText(string objectName, Transform parent, float size,
        TextAlignmentOptions alignment, Color color)
    {
        TextMeshProUGUI text = NewRect(objectName, parent).gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        return text;
    }

    private static bool Contains(IReadOnlyList<Order> list, Order order)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == order) return true;
        }
        return false;
    }
}
