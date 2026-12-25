using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

public class MapToolsWindow : EditorWindow
{
    [SerializeField] private int selected;
    [SerializeField] private bool outputExpanded;
    [SerializeField] private List<string> messages = new List<string>();
    [SerializeField] private string lastResult;
    [SerializeField] private string lastArchive;
    [SerializeField] private bool lastBuildFailed;

    private VisualElement library, form, editor, footer, output;
    private Label mapTitle, summary;
    private Foldout foldout;
    private const float PreviewMaxWidth = 224f;
    private const float PreviewMaxHeight = 104f;
    private Image preview;
    private Label previewHint;
    private Texture2D previewTexture;
    private ObjectField sceneField;
    private Button android, ios;
    private bool building;
    private int warnings;

    [MenuItem("Map Tools/Map Tools Window")]
    public static void ShowWindow()
    {
        bool alreadyOpen = HasOpenInstances<MapToolsWindow>();
        var window = GetWindow<MapToolsWindow>("Map Tools Window");
        if (!alreadyOpen && !window.docked)
        {
            var main = EditorGUIUtility.GetMainWindowPosition();
            var desktop = UnityEditorInternal.InternalEditorUtility.GetBoundsOfDesktopAtPoint(main.center);
            var size = Vector2.Min(new Vector2(781, 578), desktop.size);
            window.position = new Rect(desktop.center - size * 0.5f, size);
        }
        window.Show();
    }

    public void CreateGUI()
    {
        titleContent = new GUIContent("Map Tools Window");
        minSize = new Vector2(660, 460);
        MapToolsApi.LoadMaps();
        if (MapToolsApi.Maps.Count == 0)
            MapToolsApi.AddMap();
        selected = Mathf.Clamp(selected, 0, MapToolsApi.Maps.Count - 1);

        var root = rootVisualElement;
        root.Clear();
        root.AddToClassList("map-tools");
        root.EnableInClassList("dark", EditorGUIUtility.isProSkin);
        string script = AssetDatabase.GetAssetPath(MonoScript.FromScriptableObject(this));
        var style = AssetDatabase.LoadAssetAtPath<StyleSheet>(Path.ChangeExtension(script, ".uss"));
        if (style != null && !root.styleSheets.Contains(style))
            root.styleSheets.Add(style);

        var workspace = Panel(root, "workspace");
        workspace.RegisterCallback<GeometryChangedEvent>(evt =>
            workspace.EnableInClassList("compact", evt.newRect.width < 780f));
        var sidebar = Panel(workspace, "sidebar");
        var heading = Panel(sidebar, "library-header");
        heading.Add(new Label("Map Library") { name = "library-title" });
        heading.Add(new Button(AddMap) { text = "+ Add Map", name = "add-map" });
        var menu = new Button(ShowMapMenu) { name = "map-menu", tooltip = "Map actions" };
        for (int i = 0; i < 3; i++)
        {
            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.AddToClassList("menu-dot");
            menu.Add(dot);
        }
        heading.Add(menu);
        var listScroll = new ScrollView { name = "map-list" };
        sidebar.Add(listScroll);
        library = listScroll.contentContainer;
        sidebar.Add(new Label("MapTools v" + MapToolsApi.Version) { name = "library-version" });

        var scroll = new ScrollView { name = "form-scroll" };
        workspace.Add(scroll);
        editor = Panel(scroll, "editor");
        footer = Panel(root, "footer");
        var actions = Panel(footer, "build-actions");
        ios = BuildButton(actions, BuildTarget.iOS);
        android = BuildButton(actions, BuildTarget.Android);
        foldout = new Foldout { text = "Build Output", value = outputExpanded };
        foldout.RegisterValueChangedCallback(evt => outputExpanded = evt.newValue);
        footer.Add(foldout);
        summary = new Label();
        summary.AddToClassList("summary");
        foldout.Add(summary);
        var logScroll = new ScrollView { name = "build-log" };
        foldout.Add(logScroll);
        output = logScroll.contentContainer;
        SelectMap(selected);
        DrawOutput();
    }

    private static VisualElement Panel(VisualElement parent, string className)
    {
        var panel = new VisualElement();
        panel.AddToClassList(className);
        parent.Add(panel);
        return panel;
    }

    private void AddMap()
    {
        ApplyLibraryChange(MapToolsApi.AddMap);
    }

    private void ApplyLibraryChange(Action change)
    {
        try
        {
            change();
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
        {
            EditorUtility.DisplayDialog("Map library could not be saved",
                ex.Message + "\nCheck write access or close the application holding the file, then retry.", "OK");
            return;
        }
        SelectMap(MapToolsApi.SelectedMapIndex);
    }

    private void ShowMapMenu()
    {
        var menu = new GenericMenu();
        menu.AddItem(new GUIContent("Delete selected map…"), false, () =>
        {
            var map = MapToolsApi.GetCurrentMap();
            if (map == null || !EditorUtility.DisplayDialog("Delete map from library?",
                $"Remove “{map.MapTitleEn}” from the map library?", "Remove", "Cancel"))
                return;
            ApplyLibraryChange(MapToolsApi.RemoveSelectedMap);
        });
        menu.ShowAsContext();
    }

    private void DrawLibrary()
    {
        library.Clear();
        for (int i = 0; i < MapToolsApi.Maps.Count; i++)
        {
            int index = i;
            var row = new Button(() => SelectMap(index)) { name = "map-" + i };
            row.AddToClassList("map-row");
            row.EnableInClassList("selected", index == selected);
            var icon = new Image { image = EditorGUIUtility.IconContent("SceneAsset Icon").image };
            icon.AddToClassList("map-icon");
            row.Add(icon);
            row.Add(new Label(MapToolsApi.Maps[i].MapTitleEn));
            library.Add(row);
        }
    }

    private void SelectMap(int index)
    {
        selected = MapToolsApi.SelectedMapIndex = index;
        var map = MapToolsApi.GetCurrentMap();
        DrawLibrary();
        editor.Clear();
        mapTitle = new Label(map.MapTitleEn);
        mapTitle.AddToClassList("map-title");
        editor.Add(mapTitle);
        sceneField = new ObjectField("Scene") { objectType = typeof(SceneAsset), allowSceneObjects = false };
        sceneField.SetValueWithoutNotify(string.IsNullOrEmpty(map.ScenePath) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(map.ScenePath));
        sceneField.RegisterValueChangedCallback(evt =>
        {
            map.ScenePath = evt.newValue ? AssetDatabase.GetAssetPath(evt.newValue) : "";
            MapToolsApi.SaveMaps();
            UpdateButtons();
        });
        editor.Add(sceneField);
        Panel(editor, "form-divider");
        form = Panel(editor, "form");
        AddText("Map title in Russian", map.MapTitleRu, v => map.MapTitleRu = v);
        var englishTitle = new TextField("Map title in English") { isDelayed = true, value = map.MapTitleEn };
        englishTitle.RegisterValueChangedCallback(evt =>
        {
            map.MapTitleEn = MapToolsApi.UniqueTitle(evt.newValue, map);
            englishTitle.SetValueWithoutNotify(map.MapTitleEn);
            MapToolsApi.SaveMaps();
            mapTitle.text = map.MapTitleEn;
            DrawLibrary();
        });
        form.Add(englishTitle);
        AddText("Description in Russian", map.DescriptionRu, v => map.DescriptionRu = v, multiline: true);
        AddText("Description in English", map.DescriptionEn, v => map.DescriptionEn = v, multiline: true);
        AddText("Map author", map.Author, v => map.Author = v);
        AddPreview(map);
        var powerful = new Toggle("For high-end phones") { value = map.IsForPowerfulPhone };
        powerful.RegisterValueChangedCallback(evt => { map.IsForPowerfulPhone = evt.newValue; MapToolsApi.SaveMaps(); });
        form.Add(powerful);
        AddText("Minimum game version", map.MinimalGameVersion, v => map.MinimalGameVersion = v);
        AddText("Map version", map.MapVersion, v => map.MapVersion = v);
        UpdateButtons();
    }

    private void AddText(string label, string value, Action<string> set, bool multiline = false)
    {
        var field = new TextField(label) { isDelayed = true, multiline = multiline, value = value };
        field.RegisterValueChangedCallback(evt =>
        {
            set(evt.newValue);
            MapToolsApi.SaveMaps();
        });
        form.Add(field);
    }

    private void AddPreview(MapConfiguration map)
    {
        var line = Panel(form, "screenshot-row");
        var path = new TextField("Screenshot path") { isDelayed = true, value = map.ScreenshotPath };
        line.Add(path);
        line.Add(new Button(() =>
        {
            string file = EditorUtility.OpenFilePanelWithFilters("Select map preview", "", new[] { "Images", "png,jpg,jpeg" });
            if (!string.IsNullOrEmpty(file))
                path.value = file;
        }) { text = "Browse…" });
        var frame = Panel(form, "preview-frame");
        preview = new Image { scaleMode = ScaleMode.ScaleToFit };
        previewHint = new Label();
        frame.Add(preview);
        frame.Add(previewHint);
        path.RegisterValueChangedCallback(evt =>
        {
            map.ScreenshotPath = evt.newValue;
            MapToolsApi.SaveMaps();
            UpdatePreview(evt.newValue);
        });
        UpdatePreview(map.ScreenshotPath);
    }

    private void UpdatePreview(string path)
    {
        ReleasePreview();
        preview.image = null;
        preview.style.display = DisplayStyle.None;
        previewHint.text = string.IsNullOrWhiteSpace(path) ? "Select a preview image" : "Preview file not found";
        previewHint.style.display = DisplayStyle.Flex;
        if (!File.Exists(path))
            return;
        try
        {
            previewTexture = new Texture2D(2, 2) { hideFlags = HideFlags.HideAndDontSave };
            if (!previewTexture.LoadImage(File.ReadAllBytes(path), true))
                throw new InvalidDataException("Unsupported image");
            float scale = Mathf.Min(1f, Mathf.Min(PreviewMaxWidth / previewTexture.width, PreviewMaxHeight / previewTexture.height));
            preview.style.width = previewTexture.width * scale;
            preview.style.height = previewTexture.height * scale;
            preview.image = previewTexture;
            preview.style.display = DisplayStyle.Flex;
            previewHint.style.display = DisplayStyle.None;
        }
        catch (Exception)
        {
            ReleasePreview();
            previewHint.text = "Preview image could not be opened";
        }
    }

    private void ReleasePreview()
    {
        if (previewTexture)
            DestroyImmediate(previewTexture);
        previewTexture = null;
    }

    private Button BuildButton(VisualElement parent, BuildTarget target)
    {
        var button = new Button(() => StartBuild(target, "MapsBuilds")) { text = "Build for " + target, name = "build-" + target };
        parent.Add(button);
        return button;
    }

    private void UpdateButtons()
    {
        bool enabled = !building && sceneField.value;
        ios.SetEnabled(enabled);
        android.SetEnabled(enabled);
    }

    private void StartBuild(BuildTarget target, string outputFolder)
    {
        if (building)
            return;
        var map = MapToolsApi.GetCurrentMap();
        building = true;
        UpdateButtons();
        warnings = 0;
        messages.Clear();
        lastArchive = null;
        lastBuildFailed = false;
        lastResult = $"Building {map.MapTitleEn} for {target}…";
        foldout.value = true;
        DrawOutput();
        EditorApplication.delayCall += () =>
        {
            var timer = System.Diagnostics.Stopwatch.StartNew();
            Application.logMessageReceived += OnBuildLog;
            try
            {
                lastArchive = MapBundleBuilder.Build(map, target, outputFolder);
                lastResult = $"{target} · {map.MapTitleEn} · Completed in {timer.Elapsed.TotalSeconds:F1}s · {warnings} warning(s)";
            }
            catch (Exception ex)
            {
                lastBuildFailed = true;
                lastResult = $"{target} · {map.MapTitleEn} · Build failed";
                Debug.LogException(ex);
            }
            finally
            {
                Application.logMessageReceived -= OnBuildLog;
                building = false;
                if (this && rootVisualElement.panel != null)
                {
                    UpdateButtons();
                    DrawOutput();
                }
            }
        };
    }

    private void OnBuildLog(string message, string trace, LogType type)
    {
        if (type == LogType.Log) return;
        if (type == LogType.Warning) warnings++;
        messages.Add($"[{type}] {message}");
    }

    private void DrawOutput()
    {
        summary.text = string.IsNullOrEmpty(lastResult) ? "No builds yet" : lastResult;
        summary.EnableInClassList("failed", lastBuildFailed);
        output.Clear();
        if (!string.IsNullOrEmpty(lastArchive))
        {
            string path = lastArchive;
            var file = new FileInfo(path);
            if (file.Exists)
                output.Add(new Button(() => EditorUtility.RevealInFinder(path))
                    { text = $"{file.Name}   ·   {file.Length / 1048576d:F1} MiB   ↗", tooltip = path });
        }
        foreach (string message in messages)
            output.Add(new Label(message));
    }

    private void OnDisable() => ReleasePreview();
}
