using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BuildArcaneMainMenu
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string BackgroundPath = "Assets/Art/UI/Menu/Backgrounds/Splash screen.png";

    [MenuItem("Tools/Arcane Towers/Create Main Menu Scene")]
    public static void Build()
    {
        Sprite backgroundSprite = LoadSprite(BackgroundPath, "Splash screen_0");
        if (backgroundSprite == null)
        {
            Debug.LogError("Main menu background sprite was not found.");
            return;
        }

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Image background = CreateImage("Background", canvasObject.transform, backgroundSprite);
        Stretch(background.rectTransform);
        background.raycastTarget = false;

        GameObject controllerObject = new GameObject("MainMenuController");
        MainMenuController controller = controllerObject.AddComponent<MainMenuController>();

        GameObject mainButtons = new GameObject("MainButtons", typeof(RectTransform));
        mainButtons.transform.SetParent(canvasObject.transform, false);
        SetRect(mainButtons.GetComponent<RectTransform>(), Vector2.zero, new Vector2(1920, 1080));

        string buttonsPath = "Assets/Art/UI/Menu/Buttons/";
        string[] buttonFiles = { "play.png", "How to play.png", "Settings.png", "Exit.png" };
        string[] spriteNames = { "play_0", "How to play_0", "Settings_0", "Exit_0" };
        float[] yPositions = { 315, 105, -105, -315 };
        UnityAction[] actions = { controller.PlayGame, controller.ShowHowToPlay, controller.ShowSettings, controller.ExitGame };

        for (int i = 0; i < buttonFiles.Length; i++)
        {
            Sprite buttonSprite = LoadSprite(buttonsPath + buttonFiles[i], spriteNames[i]);
            if (buttonSprite == null)
            {
                Debug.LogError("Menu button sprite not found: " + buttonFiles[i]);
                return;
            }

            GameObject row = new GameObject(buttonFiles[i].Replace(".png", ""), typeof(RectTransform));
            row.transform.SetParent(mainButtons.transform, false);
            SetRect(row.GetComponent<RectTransform>(), new Vector2(500, yPositions[i]), new Vector2(1500, 850));

            Image artwork = CreateImage("Artwork", row.transform, buttonSprite);
            artwork.rectTransform.anchorMin = Vector2.zero;
            artwork.rectTransform.anchorMax = Vector2.one;
            artwork.rectTransform.offsetMin = Vector2.zero;
            artwork.rectTransform.offsetMax = Vector2.zero;
            artwork.preserveAspect = true;
            artwork.useSpriteMesh = true;
            artwork.raycastTarget = false;

            GameObject clickTarget = new GameObject("ClickTarget", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            clickTarget.transform.SetParent(row.transform, false);
            SetRect(clickTarget.GetComponent<RectTransform>(), Vector2.zero, new Vector2(1050, 230));
            Image clickImage = clickTarget.GetComponent<Image>();
            clickImage.color = new Color(1, 1, 1, 0);
            Button button = clickTarget.GetComponent<Button>();
            button.targetGraphic = clickImage;
            button.transition = Selectable.Transition.None;
            UnityEventTools.AddPersistentListener(button.onClick, actions[i]);
        }

        GameObject howToPanel = CreatePanel(canvasObject.transform, "HowToPlayPanel");
        CreatePanelText(howToPanel.transform, "How to Play", "Choose a card at the bottom of the screen, then click your side of the arena to deploy it.\n\nEnergy regenerates over time. Use Fireball to damage enemy troops and buildings, or Healing to restore your troops.", 42, new Vector2(0, 80), new Vector2(1250, 440));
        Button howToBack = CreateTextButton(howToPanel.transform, "BackButton", "Back", new Vector2(0, -330), new Vector2(260, 90));
        UnityEventTools.AddPersistentListener(howToBack.onClick, controller.ClosePanels);

        GameObject settingsPanel = CreatePanel(canvasObject.transform, "SettingsPanel");
        CreatePanelText(settingsPanel.transform, "SettingsTitle", "Settings", 48, new Vector2(0, 250), new Vector2(700, 100));
        CreatePanelText(settingsPanel.transform, "VolumeLabel", "Master volume", 30, new Vector2(0, 100), new Vector2(700, 70));
        GameObject sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources());
        sliderObject.name = "VolumeSlider";
        sliderObject.transform.SetParent(settingsPanel.transform, false);
        SetRect(sliderObject.GetComponent<RectTransform>(), new Vector2(0, 20), new Vector2(650, 55));
        Slider slider = sliderObject.GetComponent<Slider>();
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.value = AudioListener.volume;
        UnityEventTools.AddPersistentListener(slider.onValueChanged, controller.SetVolume);
        Button settingsBack = CreateTextButton(settingsPanel.transform, "BackButton", "Back", new Vector2(0, -220), new Vector2(260, 90));
        UnityEventTools.AddPersistentListener(settingsBack.onClick, controller.ClosePanels);

        controller.mainButtons = mainButtons;
        controller.howToPlayPanel = howToPanel;
        controller.settingsPanel = settingsPanel;
        controller.volumeSlider = slider;
        howToPanel.SetActive(false);
        settingsPanel.SetActive(false);

        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        InputSystemUIInputModule inputModule = eventSystemObject.GetComponent<InputSystemUIInputModule>();
        inputModule.AssignDefaultActions();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettingsFirst(ScenePath);
        Debug.Log("Created Arcane Towers main menu at " + ScenePath);
    }

    [MenuItem("Tools/Arcane Towers/Add Camera to Current Main Menu")]
    public static void AddCameraToCurrentMainMenu()
    {
        if (SceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        if (Camera.main == null)
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0, 0, -10);
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.cullingMask = 0;
        }

        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Added a camera to the MainMenu scene.");
    }

    [MenuItem("Tools/Arcane Towers/Fix Main Menu Button Clicks")]
    public static void FixMainMenuButtonClicks()
    {
        if (SceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        string[] buttonPaths =
        {
            "Assets/Art/UI/Menu/Buttons/play.png",
            "Assets/Art/UI/Menu/Buttons/How to play.png",
            "Assets/Art/UI/Menu/Buttons/Settings.png",
            "Assets/Art/UI/Menu/Buttons/Exit.png"
        };

        foreach (string path in buttonPaths)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }

        GameObject mainButtons = GameObject.Find("MainButtons");
        GameObject controllerObject = GameObject.Find("MainMenuController");
        if (mainButtons == null || controllerObject == null)
        {
            Debug.LogError("Could not find MainButtons or MainMenuController in MainMenu.");
            return;
        }

        MainMenuController controller = controllerObject.GetComponent<MainMenuController>();
        string[] names = { "play", "How to play", "Settings", "Exit" };
        UnityAction[] actions = { controller.PlayGame, controller.ShowHowToPlay, controller.ShowSettings, controller.ExitGame };

        for (int i = 0; i < names.Length; i++)
        {
            Transform row = mainButtons.transform.Find(names[i]);
            if (row == null)
            {
                Debug.LogError("Menu button row was not found: " + names[i]);
                return;
            }

            Transform oldClickTarget = row.Find("ClickTarget");
            if (oldClickTarget != null)
                Object.DestroyImmediate(oldClickTarget.gameObject);

            Image artwork = row.Find("Artwork").GetComponent<Image>();
            artwork.raycastTarget = true;
            artwork.alphaHitTestMinimumThreshold = 0.1f;

            Button button = row.GetComponent<Button>();
            if (button == null)
                button = row.gameObject.AddComponent<Button>();

            button.targetGraphic = artwork;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            UnityEventTools.AddPersistentListener(button.onClick, actions[i]);
        }

        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Fixed MainMenu button click areas and actions.");
    }

    static Sprite LoadSprite(string path, string spriteName)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault(s => s.name == spriteName);
    }

    static Image CreateImage(string name, Transform parent, Sprite sprite)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.color = Color.white;
        image.type = Image.Type.Simple;
        return image;
    }

    static GameObject CreatePanel(Transform parent, string name)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);
        Stretch(panel.GetComponent<RectTransform>());
        Image image = panel.GetComponent<Image>();
        image.color = new Color(0.04f, 0.05f, 0.08f, 0.88f);
        return panel;
    }

    static void CreatePanelText(Transform parent, string name, string value, int size, Vector2 position, Vector2 dimensions)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), position, dimensions);
        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = value;
        text.fontSize = size;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
    }

    static Button CreateTextButton(Transform parent, string name, string label, Vector2 position, Vector2 dimensions)
    {
        GameObject go = DefaultControls.CreateButton(new DefaultControls.Resources());
        go.name = name;
        go.transform.SetParent(parent, false);
        SetRect(go.GetComponent<RectTransform>(), position, dimensions);
        Image image = go.GetComponent<Image>();
        image.color = new Color(0.42f, 0.24f, 0.12f, 1);
        Text text = go.GetComponentInChildren<Text>();
        text.text = label;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 34;
        text.color = Color.white;
        return go.GetComponent<Button>();
    }

    static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }

    static void AddSceneToBuildSettingsFirst(string menuPath)
    {
        EditorBuildSettingsScene[] oldScenes = EditorBuildSettings.scenes;
        var scenes = oldScenes.Where(s => s.path != menuPath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(menuPath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
