using System;
using UnityEngine;
using UnityEngine.UI;

// Experience from defeated enemies. Each level gives points to spend on base attributes in the inventory window (Tab).
[RequireComponent(typeof(PlayerStats), typeof(PlayerInventory))]
public class PlayerLevel : MonoBehaviour
{
    public float Experience { get; private set; }
    public int Points { get; private set; }

    private PlayerStats stats;
    private PlayerInventory inventory;
    private Image fill;
    private Text levelLabel, prompt, title;
    private GameObject window;
    private Text[] labels;
    private Button[] buttons;
    private (int level, int points, float experience, bool open) shown;

    private void Start()
    {
        stats = GetComponent<PlayerStats>();
        inventory = GetComponent<PlayerInventory>();
        BuildHud();
        BuildWindow();
    }

    public void GainExperience(float amount)
    {
        amount *= stats.ExperienceMultiplier;
        if (!(amount > 0f)) return;
        Experience += amount;
        // One big reward can be worth several levels. Anything left over counts towards the next.
        while (Experience >= stats.ExperienceToLevel)
        {
            Experience -= stats.ExperienceToLevel;
            stats.level++;
            Points += stats.pointsPerLevel;
        }
    }

    // Returns false if there are no points left.
    public bool SpendPoint(PlayerAttribute attribute)
    {
        if (Points <= 0) return false;
        Points--;
        float before = stats.MaxHealth;
        stats.Base(attribute) += 1f;
        if (TryGetComponent(out PlayerHealth health)) health.Grow(stats.MaxHealth - before);
        return true;
    }

    private void Update()
    {
        // Only redrawn when something changed.
        var now = (stats.level, Points, Experience, inventory.IsOpen);
        if (now == shown) return;
        shown = now;

        Ui.Fill(fill, Experience / stats.ExperienceToLevel);
        levelLabel.text = "Level " + stats.level;
        prompt.text = Points > 0 && !inventory.IsOpen ? "Level up! Press Tab to spend " + PointCount : "";

        window.SetActive(inventory.IsOpen);
        if (!inventory.IsOpen) return;
        title.text = "Level " + stats.level + "\n" + Mathf.FloorToInt(Experience) + " / " + Mathf.CeilToInt(stats.ExperienceToLevel) + " experience\n" + PointCount + " to spend";
        for (int i = 0; i < labels.Length; i++)
        {
            labels[i].text = (PlayerAttribute)i + "  " + stats.Base((PlayerAttribute)i).ToString("0.#");
            buttons[i].gameObject.SetActive(Points > 0);
        }
    }

    private string PointCount => Points + (Points == 1 ? " point" : " points");

    // A thin bar under the stamina bar, with the level beside it.
    private void BuildHud()
    {
        Transform hud = Ui.MakeCanvas("LevelHud", -1);
        fill = Ui.MakeBar(hud, new Color(0.35f, 0.6f, 1f), 22f, 10f);
        levelLabel = Ui.MakeText(hud, 24, Vector2.zero, Vector2.zero);
        Ui.PinToBottom(levelLabel.rectTransform, new Vector2(-270f, 55f), new Vector2(130f, 40f));
        prompt = Ui.MakeText(hud, 26, Vector2.zero, Vector2.zero);
        prompt.color = Color.yellow;
        Ui.PinToBottom(prompt.rectTransform, new Vector2(0f, 112f), new Vector2(700f, 40f));
    }

    // Sits to the right of the inventory and opens with it.
    private void BuildWindow()
    {
        window = Ui.MakeCanvas("LevelWindow", 0).gameObject;
        window.AddComponent<GraphicRaycaster>();
        Image panel = Ui.MakeImage(window.transform, new Color(0.1f, 0.1f, 0.1f, 0.9f), new Vector2(560f, 0f), new Vector2(330f, 700f));
        title = Ui.MakeText(panel.transform, 24, new Vector2(0f, 265f), new Vector2(310f, 120f));

        int count = Enum.GetValues(typeof(PlayerAttribute)).Length;
        labels = new Text[count];
        buttons = new Button[count];
        for (int i = 0; i < count; i++)
        {
            var attribute = (PlayerAttribute)i;
            float y = 140f - i * 90f;
            labels[i] = Ui.MakeText(panel.transform, 26, new Vector2(-35f, y), new Vector2(230f, 50f));
            labels[i].alignment = TextAnchor.MiddleLeft;
            Image box = Ui.MakeImage(panel.transform, new Color(0.25f, 0.45f, 0.8f), new Vector2(120f, y), new Vector2(54f, 54f));
            Ui.MakeText(box.transform, 36, Vector2.zero, new Vector2(54f, 54f)).text = "+";
            buttons[i] = box.gameObject.AddComponent<Button>();
            buttons[i].onClick.AddListener(() => SpendPoint(attribute));
        }
        window.SetActive(false);
    }
}
