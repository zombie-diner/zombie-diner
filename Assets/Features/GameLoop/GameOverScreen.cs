using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Game Over panel with the run's stats and a Restart button (or press R / gamepad A).
// Builds its own canvas at runtime. GameManager adds it automatically if it isn't in the scene.
public class GameOverScreen : MonoBehaviour
{
    private GameObject panel;
    private TextMeshProUGUI reasonText;
    private TextMeshProUGUI statsText;
    private Button restartButton;
    private GameManager game;

    private void Awake()
    {
        Build();
        panel.SetActive(false);
    }

    private void Start()
    {
        game = GameManager.Instance;
        if (game != null) game.OnGameOver += Show;
    }

    private void OnDestroy()
    {
        if (game != null) game.OnGameOver -= Show;
    }

    private void Update()
    {
        // Keyboard shortcut, works while the game is paused
        if (panel.activeSelf && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Restart();
        }
    }

    private void Show()
    {
        reasonText.text = game.GameOverReason;
        statsText.text =
            $"Reached wave {game.CurrentWave}\n" +
            $"Orders served: {game.OrdersServed}\n" +
            $"Money: ${game.Money}";
        panel.SetActive(true);

        // So a controller can press the button right away
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(restartButton.gameObject);
    }

    private void Restart()
    {
        if (game != null) game.Restart();
    }

    // ---- Building the UI ----

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // above everything else
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        // Dark full-screen backdrop
        RectTransform panelRect = NewRect("Panel", transform);
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = panelRect.offsetMax = Vector2.zero;
        panelRect.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.8f);
        panel = panelRect.gameObject;

        TextMeshProUGUI title = NewText("Title", panelRect, 110, new Color(0.9f, 0.25f, 0.2f), 200f);
        title.fontStyle = FontStyles.Bold;
        title.text = "GAME OVER";

        reasonText = NewText("Reason", panelRect, 40, Color.white, 70f);
        statsText = NewText("Stats", panelRect, 36, new Color(0.9f, 0.9f, 0.9f), -60f);
        statsText.rectTransform.sizeDelta = new Vector2(1000f, 180f);

        // Restart button
        RectTransform buttonRect = NewRect("RestartButton", panelRect);
        buttonRect.sizeDelta = new Vector2(360f, 100f);
        buttonRect.anchoredPosition = new Vector2(0f, -250f);
        Image buttonImage = buttonRect.gameObject.AddComponent<Image>();
        buttonImage.color = Color.white;
        restartButton = buttonRect.gameObject.AddComponent<Button>();
        ColorBlock colors = restartButton.colors;
        colors.normalColor = new Color(0.95f, 0.75f, 0.2f);
        colors.highlightedColor = colors.selectedColor = new Color(1f, 0.88f, 0.4f);
        colors.pressedColor = new Color(0.8f, 0.6f, 0.1f);
        restartButton.colors = colors;
        restartButton.onClick.AddListener(Restart);

        TextMeshProUGUI label = NewText("Label", buttonRect, 40, new Color(0.15f, 0.1f, 0.05f), 0f);
        label.fontStyle = FontStyles.Bold;
        label.text = "RESTART (R)";
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
    }

    private static RectTransform NewRect(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // Centered text, y = offset from the middle of the screen
    private static TextMeshProUGUI NewText(string objectName, Transform parent, float size, Color color, float y)
    {
        RectTransform rect = NewRect(objectName, parent);
        rect.sizeDelta = new Vector2(1400f, size * 1.4f);
        rect.anchoredPosition = new Vector2(0f, y);

        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        return text;
    }
}
