using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Scene-local developer tools, attached automatically by UIManager.</summary>
[DefaultExecutionOrder(-1000)]
public class CreatorPanel : MonoBehaviour
{
    private const string Secret = "creator";
    private const float InputTimeout = 3f;
    public static bool IsOpen { get; private set; }
    public static int LastClosedFrame { get; private set; } = -1;

    private int matchedCharacters;
    private float lastCharacterTime;
    private UIManager ui;
    private PlayerHealthSystem health;
    private PlayerMovement movement;
    private WeaponManager weapons;
    private TimeManager clock;
    private GameObject panelRoot;
    private Font font;
    private Text status;
    private float previousTimeScale;
    private float previousAnimatorSpeed;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private bool ownsPause;
    private readonly List<Action> refreshRows = new List<Action>();

    private static readonly Color Surface = new Color(.075f, .09f, .12f, 1f);
    private static readonly Color Accent = new Color(.93f, .67f, .30f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsOpen = false;
        LastClosedFrame = -1;
    }

    private void Update()
    {
        if (IsOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Close();
            return;
        }

        if (IsTypingInField())
        {
            matchedCharacters = 0;
            return;
        }

        ProcessTextInput(Input.inputString);
    }

    private static bool IsTypingInField()
    {
        var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (selected == null) return false;
        var input = selected.GetComponent<InputField>();
        var tmpInput = selected.GetComponent<TMP_InputField>();
        return (input != null && input.isFocused) || (tmpInput != null && tmpInput.isFocused);
    }

    private void ProcessTextInput(string text)
    {
        foreach (char character in text)
        {
            if (Time.unscaledTime - lastCharacterTime > InputTimeout) matchedCharacters = 0;
            lastCharacterTime = Time.unscaledTime;
            char letter = char.ToLowerInvariant(character);
            if (letter == Secret[matchedCharacters]) matchedCharacters++;
            else matchedCharacters = letter == Secret[0] ? 1 : 0;

            if (matchedCharacters != Secret.Length) continue;
            matchedCharacters = 0;
            Open();
            break;
        }
    }

    public void Open()
    {
        if (IsOpen || !Application.isPlaying) return;
        ui = GetComponent<UIManager>();
        health = ui != null && ui.playerInventory != null
            ? ui.playerInventory.GetComponent<PlayerHealthSystem>() : FindObjectOfType<PlayerHealthSystem>();
        if (health == null || health.isDead || ui == null || ui.IsPause() || ui.isInDialogue || Time.timeScale <= 0f) return;
        movement = health.GetComponent<PlayerMovement>();
        if (movement != null && !movement.enabled) return;
        weapons = health.GetComponent<WeaponManager>();
        clock = FindObjectOfType<TimeManager>();

        if (panelRoot == null) BuildPanel();
        RefreshRows();
        status.text = "修改后点击应用；本面板不主动保存，世界时刻仍遵循游戏存档。";
        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        if (ui.playerAnimator != null)
        {
            previousAnimatorSpeed = ui.playerAnimator.speed;
            ui.playerAnimator.speed = 0f;
        }

        ownsPause = true;
        IsOpen = true;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        panelRoot.SetActive(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }

    public void Close()
    {
        if (!ownsPause) return;
        ownsPause = false;
        IsOpen = false;
        LastClosedFrame = Time.frameCount;
        matchedCharacters = 0;
        if (panelRoot != null) panelRoot.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        Time.timeScale = previousTimeScale;
        if (ui != null && ui.playerAnimator != null) ui.playerAnimator.speed = previousAnimatorSpeed;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }

    private void OnDisable() { Close(); }

    private void OnDestroy()
    {
        Close();
        if (font != null) Destroy(font);
    }

    private void BuildPanel()
    {
        font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Noto Sans CJK SC", "Arial" }, 18);
        panelRoot = new GameObject("Creator Developer Panel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        panelRoot.transform.SetParent(transform, false);
        var canvas = panelRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.overrideSorting = true;
        canvas.sortingOrder = 30000;
        var scaler = panelRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;

        var backdrop = MakeImage("Backdrop", panelRoot.transform, new Color(0f, 0f, 0f, .72f));
        Stretch(backdrop.rectTransform);
        var window = MakeImage("Window", backdrop.transform, Surface);
        window.rectTransform.anchorMin = window.rectTransform.anchorMax = new Vector2(.5f, .5f);
        window.rectTransform.sizeDelta = new Vector2(680, 640);
        var title = MakeText("Title", window.transform, "CREATOR  /  开发者面板", 26, Accent);
        Place(title.rectTransform, 24, 20, 500, 40);
        var close = MakeButton(window.transform, "关闭  Esc", Close);
        Place((RectTransform)close.transform, 554, 24, 100, 32);
        var hint = MakeText("Hint", window.transform, "打开时暂停游戏  ·  滚轮查看更多属性  ·  Esc 关闭", 15, Color.gray);
        Place(hint.rectTransform, 24, 66, 632, 28);

        var scrollImage = MakeImage("Scroll", window.transform, new Color(0f, 0f, 0f, .12f));
        Place(scrollImage.rectTransform, 20, 108, 640, 458);
        var scroll = scrollImage.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        var viewport = MakeImage("Viewport", scroll.transform, Color.clear);
        Stretch(viewport.rectTransform);
        viewport.rectTransform.offsetMax = new Vector2(-16f, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();
        scroll.viewport = viewport.rectTransform;
        var barImage = MakeImage("Scrollbar", scroll.transform, new Color(1f, 1f, 1f, .08f));
        var barRect = barImage.rectTransform;
        barRect.anchorMin = new Vector2(1f, 0f);
        barRect.anchorMax = Vector2.one;
        barRect.pivot = new Vector2(1f, .5f);
        barRect.sizeDelta = new Vector2(8f, -16f);
        barRect.anchoredPosition = new Vector2(-4f, 0f);
        var handle = MakeImage("Handle", barImage.transform, new Color(Accent.r, Accent.g, Accent.b, .65f));
        Stretch(handle.rectTransform);
        var scrollbar = barImage.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle.rectTransform;
        scrollbar.targetGraphic = handle;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = scrollbar;
        var content = new GameObject("Properties", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        content.transform.SetParent(viewport.transform, false);
        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = Vector2.one;
        contentRect.pivot = new Vector2(.5f, 1f);
        contentRect.sizeDelta = Vector2.zero;
        var layout = content.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 8, 8);
        layout.spacing = 8;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.content = contentRect;

        AddSection(content.transform, "玩家");
        AddNumberRow(content.transform, "最大血量", () => health.fullHealth, health.SetMaxHealth, 1f, 100000f);
        AddNumberRow(content.transform, "当前血量", () => health.CurrentHealth, v => health.SetCurrentHealth(Mathf.Min(v, health.fullHealth)), 1f, 100000f);
        AddActionRow(content.transform, "恢复生命", "回满血", () => health.SetCurrentHealth(health.fullHealth));
        if (movement != null)
            AddNumberRow(content.transform, "移动速度", () => movement.Speed, v => movement.Speed = v, .1f, 50f);

        AddSection(content.transform, "枪械伤害  /  每把枪独立生效");
        if (weapons != null)
        {
            foreach (var controller in weapons.preloadedWeapons)
            {
                if (controller == null || controller.weaponData == null) continue;
                var weapon = controller;
                string name = weapon.weaponData.weaponName;
                if (string.IsNullOrEmpty(name)) name = weapon.gameObject.name;
                AddNumberRow(content.transform, name, () => weapon.CurrentDamage, weapon.SetDamageOverride, 0f, 100000f);
            }
            AddActionRow(content.transform, "恢复武器原始配置", "重置伤害", () =>
            {
                foreach (var weapon in weapons.preloadedWeapons)
                    if (weapon != null) weapon.ResetDamageOverride();
            });
        }

        AddSection(content.transform, "世界时间");
        if (clock != null)
        {
            AddNumberRow(content.transform, "世界时刻（0–24 小时）", () => clock.timeOfDay, clock.SetTimeOfDay, 0f, 24f);
            AddNumberRow(content.transform, "昼夜流速（游戏小时/秒）", () => clock.timeMultipler, v => clock.timeMultipler = v, 0f, 100f);
            var presets = MakeRow(content.transform);
            foreach (var hour in new[] { 6, 12, 18, 0 })
            {
                int h = hour;
                var button = MakeButton(presets, h.ToString("00") + ":00", () => ApplyAction("世界时刻", () => clock.SetTimeOfDay(h)));
                button.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            }
        }
        else AddSection(content.transform, "当前场景没有昼夜时钟");

        status = MakeText("Status", window.transform, "", 14, new Color(.65f, .73f, .82f));
        Place(status.rectTransform, 24, 580, 632, 42);
        status.horizontalOverflow = HorizontalWrapMode.Wrap;
        panelRoot.SetActive(false);
    }

    private void AddNumberRow(Transform parent, string label, Func<float> getter, Action<float> setter, float min, float max)
    {
        var row = MakeRow(parent);
        var caption = MakeText("Label", row, label, 17, Color.white);
        caption.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var image = MakeImage("Value", row, new Color(.14f, .17f, .22f));
        image.gameObject.AddComponent<LayoutElement>().preferredWidth = 126f;
        var input = image.gameObject.AddComponent<InputField>();
        input.targetGraphic = image;
        input.contentType = InputField.ContentType.DecimalNumber;
        input.characterLimit = 12;
        var valueText = MakeText("Text", image.transform, "", 18, Color.white);
        Stretch(valueText.rectTransform);
        valueText.rectTransform.offsetMin = new Vector2(10f, 2f);
        valueText.rectTransform.offsetMax = new Vector2(-10f, -2f);
        valueText.supportRichText = false;
        input.textComponent = valueText;
        refreshRows.Add(() => input.SetTextWithoutNotify(getter().ToString("0.###", CultureInfo.InvariantCulture)));
        var apply = MakeButton(row, "应用", () =>
        {
            if (!float.TryParse(input.text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
                || float.IsNaN(value) || float.IsInfinity(value))
            {
                status.text = "请输入有效数字：" + label;
                return;
            }
            ApplyAction(label, () => setter(Mathf.Clamp(value, min, max)));
        });
        apply.gameObject.AddComponent<LayoutElement>().preferredWidth = 74f;
    }

    private void AddActionRow(Transform parent, string label, string buttonText, Action action)
    {
        var row = MakeRow(parent);
        var text = MakeText("Label", row, label, 17, Color.white);
        text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var button = MakeButton(row, buttonText, () => ApplyAction(label, action));
        button.gameObject.AddComponent<LayoutElement>().preferredWidth = 126f;
    }

    private void ApplyAction(string label, Action action)
    {
        action();
        RefreshRows();
        status.text = "已应用：" + label;
    }

    private void RefreshRows() { foreach (var refresh in refreshRows) refresh(); }

    private void AddSection(Transform parent, string title)
    {
        var text = MakeText("Section", parent, title, 18, Accent);
        text.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;
    }

    private Transform MakeRow(Transform parent)
    {
        var row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        row.transform.SetParent(parent, false);
        row.GetComponent<LayoutElement>().preferredHeight = 38f;
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = true;
        return row.transform;
    }

    private Image MakeImage(string name, Transform parent, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        var image = obj.GetComponent<Image>();
        image.color = color;
        return image;
    }

    private Text MakeText(string name, Transform parent, string value, int size, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        obj.transform.SetParent(parent, false);
        var text = obj.GetComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleLeft;
        text.raycastTarget = false;
        return text;
    }

    private Button MakeButton(Transform parent, string caption, Action action)
    {
        var image = MakeImage(caption, parent, new Color(.22f, .18f, .12f));
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => action());
        var text = MakeText("Text", image.transform, caption, 16, Accent);
        text.alignment = TextAnchor.MiddleCenter;
        Stretch(text.rectTransform);
        return button;
    }

    private static void Stretch(RectTransform rect, float padding = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }

    private static void Place(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }
}
