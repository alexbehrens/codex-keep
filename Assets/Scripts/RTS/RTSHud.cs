using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LowPolyRTS
{
    public sealed class RTSHud : MonoBehaviour
    {
        public static RTSHud Instance { get; private set; }

        private Text resourcesText;
        private Text selectionText;
        private Text messageText;
        private RectTransform commandPanel;
        private RectTransform selectionBox;
        private GameObject pausePanel;

        private void Awake()
        {
            Instance = this;
            CreateHud();
        }

        private void Update()
        {
            FactionState player = RTSGameManager.Instance.GetFaction(Team.Player);
            resourcesText.text = $"Wood {player.resources.wood}   Gold {player.resources.gold}   Pop {player.population}/{player.populationCap}";

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (RTSGameManager.Instance.HasPendingBuilding())
                {
                    RTSGameManager.Instance.CancelPlacement();
                }
                else
                {
                    TogglePause();
                }
            }
        }

        public void RefreshCommands()
        {
            if (commandPanel == null)
            {
                return;
            }

            foreach (Transform child in commandPanel)
            {
                Destroy(child.gameObject);
            }

            if (RTSGameManager.Instance.Selected.Count == 0)
            {
                selectionText.text = "No selection";
                return;
            }

            Selectable first = RTSGameManager.Instance.Selected[0];
            selectionText.text = RTSGameManager.Instance.Selected.Count == 1 ? first.displayName : $"{RTSGameManager.Instance.Selected.Count} units";

            bool hasWorker = RTSGameManager.Instance.CanPlayerBuildSelected();
            bool selectedTownHall = first.building != null && first.building.definition.kind == BuildingKind.TownHall;
            bool selectedBarracks = first.building != null && first.building.definition.kind == BuildingKind.Barracks;

            if (selectedTownHall)
            {
                AddCommand("Train Worker", () => RTSGameManager.Instance.TrainSelected(UnitKind.Worker));
            }

            if (selectedBarracks)
            {
                AddCommand("Train Sword", () => RTSGameManager.Instance.TrainSelected(UnitKind.Swordsman));
                AddCommand("Train Archer", () => RTSGameManager.Instance.TrainSelected(UnitKind.Archer));
            }

            if (hasWorker)
            {
                AddCommand("House", () => RTSGameManager.Instance.BeginBuildingPlacement(BuildingKind.House));
                AddCommand("Barracks", () => RTSGameManager.Instance.BeginBuildingPlacement(BuildingKind.Barracks));
                AddCommand("Tower", () => RTSGameManager.Instance.BeginBuildingPlacement(BuildingKind.Tower));
            }
        }

        public void ShowSelectionBox(Vector2 start, Vector2 end)
        {
            selectionBox.gameObject.SetActive(true);
            Rect rect = ScreenRect(start, end);
            selectionBox.anchoredPosition = new Vector2(rect.x, rect.y);
            selectionBox.sizeDelta = new Vector2(rect.width, rect.height);
        }

        public void HideSelectionBox()
        {
            selectionBox.gameObject.SetActive(false);
        }

        public void ShowGameOver(string text)
        {
            messageText.text = text;
            messageText.gameObject.SetActive(true);
        }

        private void CreateHud()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem");
                events.AddComponent<EventSystem>();
                events.AddComponent<StandaloneInputModule>();
            }

            var canvasObject = new GameObject("RTS HUD");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObject.AddComponent<GraphicRaycaster>();

            resourcesText = CreateText(canvasObject.transform, "Resources", 18, TextAnchor.MiddleLeft);
            resourcesText.rectTransform.anchorMin = new Vector2(0f, 1f);
            resourcesText.rectTransform.anchorMax = new Vector2(1f, 1f);
            resourcesText.rectTransform.pivot = new Vector2(0.5f, 1f);
            resourcesText.rectTransform.anchoredPosition = new Vector2(0f, 0f);
            resourcesText.rectTransform.sizeDelta = new Vector2(0f, 38f);
            resourcesText.color = Color.white;
            resourcesText.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.1f, 0.82f);

            selectionText = CreateText(canvasObject.transform, "Selection", 16, TextAnchor.MiddleLeft);
            selectionText.rectTransform.anchorMin = new Vector2(0f, 0f);
            selectionText.rectTransform.anchorMax = new Vector2(0f, 0f);
            selectionText.rectTransform.pivot = new Vector2(0f, 0f);
            selectionText.rectTransform.anchoredPosition = new Vector2(12f, 78f);
            selectionText.rectTransform.sizeDelta = new Vector2(280f, 40f);
            selectionText.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.1f, 0.82f);

            commandPanel = CreatePanel(canvasObject.transform, "Command Panel", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f));
            commandPanel.gameObject.AddComponent<HorizontalLayoutGroup>().spacing = 8f;
            commandPanel.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(12, 12, 10, 10);

            selectionBox = CreatePanel(canvasObject.transform, "Selection Box", Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            selectionBox.gameObject.GetComponent<Image>().color = new Color(0.25f, 0.75f, 1f, 0.18f);
            selectionBox.gameObject.SetActive(false);

            messageText = CreateText(canvasObject.transform, "Game Over", 34, TextAnchor.MiddleCenter);
            messageText.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            messageText.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            messageText.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            messageText.rectTransform.anchoredPosition = Vector2.zero;
            messageText.rectTransform.sizeDelta = new Vector2(780f, 110f);
            messageText.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.06f, 0.9f);
            messageText.gameObject.SetActive(false);

            pausePanel = CreatePausePanel(canvasObject.transform);
            pausePanel.SetActive(false);
            RefreshCommands();
        }

        private void AddCommand(string label, UnityEngine.Events.UnityAction action)
        {
            GameObject buttonObject = new GameObject(label);
            buttonObject.transform.SetParent(commandPanel, false);
            Image image = buttonObject.AddComponent<Image>();
            image.color = new Color(0.18f, 0.2f, 0.22f, 0.94f);
            Button button = buttonObject.AddComponent<Button>();
            button.onClick.AddListener(action);

            var layout = buttonObject.AddComponent<LayoutElement>();
            layout.preferredWidth = 132f;
            layout.preferredHeight = 48f;

            Text text = CreateText(buttonObject.transform, "Label", 14, TextAnchor.MiddleCenter);
            text.text = label;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = Vector2.zero;
            text.GetComponent<Image>().enabled = false;
        }

        private Text CreateText(Transform parent, string name, int size, TextAnchor anchor)
        {
            GameObject textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);
            Image image = textObject.AddComponent<Image>();
            image.color = Color.clear;
            Text text = textObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = size;
            text.alignment = anchor;
            text.color = Color.white;
            text.text = name;
            return text;
        }

        private RectTransform CreatePanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size)
        {
            GameObject panel = new GameObject(name);
            panel.transform.SetParent(parent, false);
            Image image = panel.AddComponent<Image>();
            image.color = new Color(0.08f, 0.09f, 0.1f, 0.86f);
            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            return rect;
        }

        private GameObject CreatePausePanel(Transform parent)
        {
            RectTransform panel = CreatePanel(parent, "Pause Menu", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(320f, 240f));
            panel.anchoredPosition = Vector2.zero;

            Text title = CreateText(panel, "Paused", 28, TextAnchor.MiddleCenter);
            title.text = "Paused";
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            title.rectTransform.sizeDelta = new Vector2(0f, 54f);
            title.GetComponent<Image>().enabled = false;

            AddPauseButton(panel, "Resume", new Vector2(0f, 58f), TogglePause);
            AddPauseButton(panel, "Restart", new Vector2(0f, 2f), RestartMatch);
            AddPauseButton(panel, "Quit", new Vector2(0f, -54f), () => Application.Quit());
            AddVolumeSlider(panel, new Vector2(0f, -104f));
            return panel.gameObject;
        }

        private void AddPauseButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            GameObject buttonObject = new GameObject(label);
            buttonObject.transform.SetParent(parent, false);
            Image image = buttonObject.AddComponent<Image>();
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(210f, 44f);
            rect.anchoredPosition = position;
            image.color = new Color(0.2f, 0.23f, 0.25f, 1f);
            Button button = buttonObject.AddComponent<Button>();
            button.onClick.AddListener(action);

            Text text = CreateText(buttonObject.transform, "Label", 16, TextAnchor.MiddleCenter);
            text.text = label;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.sizeDelta = Vector2.zero;
            text.GetComponent<Image>().enabled = false;
        }

        private void TogglePause()
        {
            bool paused = !pausePanel.activeSelf;
            pausePanel.SetActive(paused);
            Time.timeScale = paused ? 0f : 1f;
        }

        private void RestartMatch()
        {
            Time.timeScale = 1f;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        }

        private void AddVolumeSlider(Transform parent, Vector2 position)
        {
            Text label = CreateText(parent, "Volume", 13, TextAnchor.MiddleCenter);
            label.text = "Volume";
            label.rectTransform.sizeDelta = new Vector2(80f, 24f);
            label.rectTransform.anchoredPosition = position + new Vector2(-92f, 0f);
            label.GetComponent<Image>().enabled = false;

            GameObject sliderObject = new GameObject("Volume Slider");
            sliderObject.transform.SetParent(parent, false);
            Image sliderImage = sliderObject.AddComponent<Image>();
            sliderImage.color = Color.clear;
            RectTransform rect = sliderObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(160f, 20f);
            rect.anchoredPosition = position + new Vector2(30f, 0f);

            Slider slider = sliderObject.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = AudioListener.volume;
            slider.onValueChanged.AddListener(value => AudioListener.volume = value);

            GameObject background = new GameObject("Background");
            background.transform.SetParent(sliderObject.transform, false);
            Image backgroundImage = background.AddComponent<Image>();
            backgroundImage.color = new Color(0.12f, 0.13f, 0.14f, 1f);
            RectTransform backgroundRect = background.GetComponent<RectTransform>();
            backgroundRect.anchorMin = new Vector2(0f, 0.35f);
            backgroundRect.anchorMax = new Vector2(1f, 0.65f);
            backgroundRect.sizeDelta = Vector2.zero;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(background.transform, false);
            Image fillImage = fill.AddComponent<Image>();
            fillImage.color = new Color(0.25f, 0.55f, 0.95f, 1f);
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(sliderObject.transform, false);
            Image handleImage = handle.AddComponent<Image>();
            handleImage.color = Color.white;
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(16f, 16f);

            slider.fillRect = fillRect;
            slider.targetGraphic = handleImage;
            slider.handleRect = handleRect;
        }

        private static Rect ScreenRect(Vector2 a, Vector2 b)
        {
            float x = Mathf.Min(a.x, b.x);
            float y = Mathf.Min(a.y, b.y);
            float width = Mathf.Abs(a.x - b.x);
            float height = Mathf.Abs(a.y - b.y);
            return new Rect(x, y, width, height);
        }
    }
}
