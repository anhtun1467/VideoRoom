using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Video;

public static class VideoRoomUIBuilder
{
    private static Font font;
    private static readonly Color panelColor = new Color(0.055f, 0.08f, 0.12f, 0.97f);
    private static readonly Color buttonColor = new Color(0.18f, 0.27f, 0.38f, 1f);
    private static readonly Color accent = new Color(0.13f, 0.62f, 0.97f, 1f);
    private static readonly Color track = new Color(0.28f, 0.34f, 0.42f, 1f);

    // Upgrade the existing scene once in the Editor. No UI is spawned at runtime.
    [InitializeOnLoadMethod]
    private static void RegisterUpgrade()
    {
        EditorApplication.delayCall += TryUpgrade;
        EditorSceneManager.sceneOpened += (scene, mode) => EditorApplication.delayCall += TryUpgrade;
    }

    private static void TryUpgrade()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/VideoRoom.unity" || scene.isDirty)
            return;
        var current = Object.FindFirstObjectByType<VideoControls>();
        if (current != null && new SerializedObject(current).FindProperty("layoutVersion").intValue >= 4)
            return;
        Rebuild();
    }

    [MenuItem("Tools/VideoRoom/Rebuild Video Controls")]
    public static void Rebuild()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop Play Mode before rebuilding controls.");
            return;
        }
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/VideoRoom.unity")
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            scene = EditorSceneManager.OpenScene("Assets/VideoRoom.unity");
        }
        var video = Object.FindFirstObjectByType<VideoPlayer>();
        if (video == null) throw new System.Exception("VideoPlayer not found");
        var old = GameObject.Find("VideoControlsCanvas");
        if (old != null) Object.DestroyImmediate(old);
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Inter-Regular.ttf");
        if (font == null) throw new System.Exception("Inter UI font asset not found");

        var canvasGo = new GameObject("VideoControlsCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.layer = 5;
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        var panel = CreateRect("ControlPanel", canvasGo.transform, new Vector2(.02f, 0),
            new Vector2(.98f, 0), new Vector2(0, 12), new Vector2(0, 176), new Vector2(.5f, 0));
        Image panelImage = panel.gameObject.AddComponent<Image>();
        panelImage.color = panelColor;
        var controls = panel.gameObject.AddComponent<VideoControls>();

        var hint = TextAt("CursorHint", panel, .02f, .98f, 146, 24, "ESC / TAB: mở chuột",
            15, TextAnchor.MiddleLeft);
        var current = TextAt("CurrentTime", panel, .02f, .095f, 113, 24, "00:00", 17, TextAnchor.MiddleLeft);
        var total = TextAt("TotalTime", panel, .905f, .98f, 113, 24, "00:00", 17, TextAnchor.MiddleRight);
        Slider timeline = MakeSlider("TimelineSlider", panel, .10f, .90f, 111, 28, 0);
        var replay = MakeButton("ReplayButton", panel, .02f, .165f, 61, 43, "R  Phát lại");
        var back = MakeButton("SeekBackwardButton", panel, .17f, .29f, 61, 43, "J  -10s");
        var play = MakeButton("PlayPauseButton", panel, .295f, .47f, 61, 43, "K  Tạm dừng");
        var forward = MakeButton("SeekForwardButton", panel, .475f, .595f, 61, 43, "L  +10s");
        var mute = MakeButton("MuteButton", panel, .60f, .77f, 61, 43, "M  Tắt tiếng");

        TextAt("VolumeLabel", panel, .02f, .15f, 16, 35, "Âm lượng", 17, TextAnchor.MiddleLeft);
        var loop = MakeButton("LoopButton", panel, .775f, .98f, 61, 43, video.isLooping ? "O  Lặp: Bật" : "O  Lặp: Tắt");
        var minus = MakeButton("VolumeDownButton", panel, .15f, .23f, 16, 35, "-");
        Slider volume = MakeSlider("VolumeSlider", panel, .245f, .82f, 16, 35, 1);
        var plus = MakeButton("VolumeUpButton", panel, .835f, .915f, 16, 35, "+");
        var volumeText = TextAt("VolumeValue", panel, .925f, .98f, 16, 35, "100%", 17, TextAnchor.MiddleRight);

        UnityEventTools.AddPersistentListener(replay.onClick, controls.Replay);
        UnityEventTools.AddPersistentListener(back.onClick, controls.SeekBackward);
        UnityEventTools.AddPersistentListener(play.onClick, controls.TogglePlayback);
        UnityEventTools.AddPersistentListener(forward.onClick, controls.SeekForward);
        UnityEventTools.AddPersistentListener(mute.onClick, controls.ToggleMute);
        UnityEventTools.AddPersistentListener(loop.onClick, controls.ToggleLoop);
        UnityEventTools.AddPersistentListener(minus.onClick, controls.VolumeDown);
        UnityEventTools.AddPersistentListener(plus.onClick, controls.VolumeUp);
        UnityEventTools.AddPersistentListener<float>(timeline.onValueChanged, controls.OnTimelineChanged);
        UnityEventTools.AddPersistentListener<float>(volume.onValueChanged, controls.OnVolumeChanged);

        var so = new SerializedObject(controls);
        Set(so, "videoPlayer", video);
        Set(so, "audioSource", video.GetComponent<AudioSource>());
        Set(so, "timeline", timeline);
        Set(so, "volumeSlider", volume);
        Set(so, "currentTime", current);
        Set(so, "totalTime", total);
        Set(so, "volumeText", volumeText);
        Set(so, "playLabel", play.GetComponentInChildren<Text>());
        Set(so, "muteLabel", mute.GetComponentInChildren<Text>());
        Set(so, "loopLabel", loop.GetComponentInChildren<Text>());
        Set(so, "cursorHint", hint);
        so.FindProperty("layoutVersion").intValue = 4;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (Object.FindFirstObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new System.Exception("Scene save failed");
        Selection.activeGameObject = canvasGo;
        Debug.Log("VideoRoom UI: rebuilt and saved all controls.");
    }

    private static void Set(SerializedObject so, string name, Object value)
    {
        so.FindProperty(name).objectReferenceValue = value;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 min, Vector2 max,
        Vector2 pos, Vector2 size, Vector2 pivot)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.layer = 5;
        var rt = obj.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    private static RectTransform RowRect(string name, Transform parent, float a, float b, float y, float height)
    {
        return CreateRect(name, parent, new Vector2(a, 0), new Vector2(b, 0),
            new Vector2(0, y), new Vector2(0, height), new Vector2(.5f, 0));
    }

    private static Text ConfigureText(RectTransform rt, string text, int size, TextAnchor align)
    {
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.text = text;
        t.color = Color.white;
        t.alignment = align;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    private static Text TextAt(string name, Transform parent, float a, float b, float y,
        float height, string text, int size, TextAnchor align)
    {
        return ConfigureText(RowRect(name, parent, a, b, y, height), text, size, align);
    }

    private static void DisableNavigation(Selectable control)
    {
        var nav = control.navigation;
        nav.mode = Navigation.Mode.None;
        control.navigation = nav;
    }

    private static Button MakeButton(string name, Transform parent, float a, float b, float y, float h, string text)
    {
        var rt = RowRect(name, parent, a, b, y, h);
        var im = rt.gameObject.AddComponent<Image>();
        im.color = buttonColor;
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = im;
        DisableNavigation(button);
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(.75f, .9f, 1f);
        colors.pressedColor = new Color(.55f, .75f, 1f);
        button.colors = colors;
        var label = CreateRect("Label", rt, Vector2.zero, Vector2.one,
            Vector2.zero, new Vector2(-8, -4), new Vector2(.5f, .5f));
        ConfigureText(label, text, 20, TextAnchor.MiddleCenter);
        return button;
    }

    private static Slider MakeSlider(string name, Transform parent, float a, float b, float y, float h, float value)
    {
        var rt = RowRect(name, parent, a, b, y, h);
        var slider = rt.gameObject.AddComponent<Slider>();
        var back = CreateRect("Background", rt, new Vector2(0, .32f), new Vector2(1, .68f),
            Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
        back.gameObject.AddComponent<Image>().color = track;
        var fillArea = CreateRect("Fill Area", rt, new Vector2(0, .32f), new Vector2(1, .68f),
            Vector2.zero, new Vector2(-20, 0), new Vector2(.5f, .5f));
        var fill = CreateRect("Fill", fillArea, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, new Vector2(.5f, .5f));
        var fillImage = fill.gameObject.AddComponent<Image>();
        fillImage.color = accent;
        fillImage.raycastTarget = false;
        var handleArea = CreateRect("Handle Slide Area", rt, Vector2.zero, Vector2.one,
            Vector2.zero, new Vector2(-20, 0), new Vector2(.5f, .5f));
        var handle = CreateRect("Handle", handleArea, new Vector2(value, .5f), new Vector2(value, .5f),
            Vector2.zero, new Vector2(20, h - 4), new Vector2(.5f, .5f));
        var handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.color = Color.white;
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.value = value;
        DisableNavigation(slider);
        return slider;
    }
}
