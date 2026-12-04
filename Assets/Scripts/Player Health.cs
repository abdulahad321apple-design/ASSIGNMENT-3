using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private int maxHealth = 100;
    [SerializeField] private float damageCooldown = 1f;

    [Header("Health UI")]
    [SerializeField] private int lives = 3;

    private int currentHealth;
    private float lastDamageTime = -999f;

    private RectTransform barFill;
    private Image barFillImage;
    private Text percentText;
    private Image[] lifeIcons;

    private void Awake()
    {
        // Set everything up in Awake so it is ready before any trigger can call TakeDamage
        currentHealth = maxHealth;

        BuildUI();
        UpdateUI();
    }

    public void TakeDamage(int amount)
    {
        // Ignore hits that happen too soon after the last one
        if (Time.time < lastDamageTime + damageCooldown) return;

        lastDamageTime = Time.time;
        currentHealth -= amount;
        currentHealth = Mathf.Max(currentHealth, 0);

        Debug.Log("Player health: " + currentHealth);
        UpdateUI();

        if (currentHealth == 0)
        {
            Debug.Log("Player is out of health!");
        }
    }

    // Refreshes the bar, the percentage and the life icons
    private void UpdateUI()
    {
        // Skip if the UI has not been built, so a missing piece can never crash the game
        if (barFill == null || barFillImage == null || percentText == null || lifeIcons == null) return;

        float fraction = Mathf.Clamp01((float)currentHealth / maxHealth);

        // Resize the bar fill from the left edge
        barFill.anchorMax = new Vector2(fraction, 1f);

        // Green when healthy, yellow when low, red when almost gone
        if (fraction > 0.5f) barFillImage.color = new Color(0.2f, 0.8f, 0.3f);
        else if (fraction > 0.25f) barFillImage.color = new Color(0.95f, 0.8f, 0.2f);
        else barFillImage.color = new Color(0.9f, 0.2f, 0.2f);

        percentText.text = Mathf.RoundToInt(fraction * 100f) + "%";

        // Each life icon represents an equal share of the health
        int livesLeft = Mathf.CeilToInt(fraction * lives);
        for (int i = 0; i < lifeIcons.Length; i++)
        {
            if (lifeIcons[i] == null) continue;

            lifeIcons[i].color = i < livesLeft
                ? new Color(0.9f, 0.15f, 0.2f)
                : new Color(0.25f, 0.25f, 0.25f);
        }
    }

    // Builds the whole health panel in code, so nothing needs to be set up by hand
    private void BuildUI()
    {
        // Canvas that sits on top of the game view
        GameObject canvasObject = new GameObject("HealthCanvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        // Dark panel in the top-left corner
        Image panel = CreateImage("Panel", canvasObject.transform, new Color(0f, 0f, 0f, 0.55f));
        SetTopLeft(panel.rectTransform, new Vector2(20f, -20f), new Vector2(360f, 110f));

        // Life icons in a row
        lifeIcons = new Image[lives];
        for (int i = 0; i < lives; i++)
        {
            Image icon = CreateImage("Life" + (i + 1), panel.transform, Color.red);
            SetTopLeft(icon.rectTransform, new Vector2(15f + i * 50f, -10f), new Vector2(40f, 40f));
            lifeIcons[i] = icon;
        }

        // Bar background
        Image barBackground = CreateImage("BarBackground", panel.transform, new Color(0.15f, 0.15f, 0.15f));
        SetTopLeft(barBackground.rectTransform, new Vector2(15f, -65f), new Vector2(330f, 30f));

        // Bar fill, resized whenever the health changes
        barFillImage = CreateImage("BarFill", barBackground.transform, Color.green);
        barFill = barFillImage.rectTransform;
        barFill.anchorMin = Vector2.zero;
        barFill.anchorMax = Vector2.one;
        barFill.offsetMin = Vector2.zero;
        barFill.offsetMax = Vector2.zero;

        // Percentage text on top of the bar
        GameObject textObject = new GameObject("PercentText");
        textObject.transform.SetParent(barBackground.transform, false);
        percentText = textObject.AddComponent<Text>();

        // Use the built-in font, with a fallback in case it is not found
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 22);
        percentText.font = font;

        percentText.fontSize = 22;
        percentText.fontStyle = FontStyle.Bold;
        percentText.alignment = TextAnchor.MiddleCenter;
        percentText.color = Color.white;

        RectTransform textRect = percentText.rectTransform;
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
    }

    private Image CreateImage(string objectName, Transform parent, Color color)
    {
        GameObject obj = new GameObject(objectName);
        obj.transform.SetParent(parent, false);
        Image image = obj.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private void SetTopLeft(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}