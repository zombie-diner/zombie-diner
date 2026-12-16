using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Order tickets in the top-right corner, like Overcooked: dish name, what goes in it, and a timer bar.
public class OrderTicketsUI : MonoBehaviour
{
    [SerializeField] private OrderTicketCard ticketPrefab;
    [SerializeField] private RectTransform ticketRow;
    [SerializeField] private TextMeshProUGUI moreComingText;

    private readonly Dictionary<Order, OrderTicketCard> tickets = new Dictionary<Order, OrderTicketCard>();

    private void Update()
    {
        OrderManager orders = OrderManager.Instance;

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
                Destroy(tickets[order].gameObject);
                tickets.Remove(order);
            }
        }

        // Add tickets for new orders and update every timer
        foreach (Order order in orders.OpenOrders)
        {
            if (!tickets.TryGetValue(order, out OrderTicketCard card))
            {
                card = Instantiate(ticketPrefab, ticketRow);
                card.name = "Ticket - " + order.Recipe.recipeName;
                card.Initialize(order.Recipe.recipeName, DescribeLayers(order.Recipe));
                tickets.Add(order, card);
            }
            card.UpdateTimer(order.FractionLeft, order.TimeLeft);
        }

        int coming = orders.IsRunning ? orders.OrdersStillToCome : 0;
        moreComingText.text = coming > 0 ? $"+{coming} more order{(coming == 1 ? "" : "s")} coming" : "";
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
            case IngredientType.TomatoSlice: return "Tomato";
            case IngredientType.OnionRings: return "Onion";
            case IngredientType.CheeseSlice: return "Cheese";
            default: return type.ToString();
        }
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
