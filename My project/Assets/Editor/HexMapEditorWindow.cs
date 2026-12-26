using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Pseudo;
using UnityEngine.UI;

public partial class HexMapEditorWindow : EditorWindow
{
    public enum EditorMode
    {
        RandomGeneration,
        FixedMap
    }

    public enum NodeType
    {
        Normal,
        Elite,
        Shop,
        Event,
        Trap,
        Boss
    }

    private enum ShapePreset
    {
        None,
        Horizontal,
        Vertical,
        Diagonal,
        Circle,
        Rectangle,
        Triangle,
        Diamond,
        Mieum,
        Ieung,
        Siot,
        Nieun,
        Giyeok,
        Digeut
    }

    private enum DrawingMode
    {
        Paint,
        Erase
    }

    [Serializable]
    private class CellData
    {
        public int x;
        public int y;

        public bool candidate;

        public bool manualCandidate;
        public bool horizontalCandidate;
        public bool verticalCandidate;
        public bool diagonalCandidate;
        public bool shapeCandidate;

        public bool blockedCandidate;

        public bool hasNode;
        public bool startCandidate;
        public bool isStart;

        public NodeType type;
        public HexNode.ZoneType zone;

        public int distance;
        public Vector2 offset;
    }

    [Serializable]
    private class EdgeData
    {
        public Vector2Int a;
        public Vector2Int b;
    }

    [Serializable]
    private class MapFile
    {
        public int width;
        public int height;

        public bool randomMapGenerated;
        public Vector2Int startCoord;

        public List<CellData> cells = new List<CellData>();
        public List<EdgeData> edges = new List<EdgeData>();
    }

    private struct Edge : IEquatable<Edge>
    {
        public Vector2Int a;
        public Vector2Int b;

        public Edge(Vector2Int a, Vector2Int b)
        {
            if (a.x < b.x || (a.x == b.x && a.y <= b.y))
            {
                this.a = a;
                this.b = b;
            }
            else
            {
                this.a = b;
                this.b = a;
            }
        }

        public bool Equals(Edge other)
        {
            return a == other.a && b == other.b;
        }

        public override bool Equals(object obj)
        {
            return obj is Edge other && Equals(other);
        }

        public override int GetHashCode()
        {
            return a.GetHashCode() * 397 ^ b.GetHashCode();
        }
    }

    // =========================================================
    // Editor
    // =========================================================

    private EditorMode mode = EditorMode.RandomGeneration;

    private int gridWidth = 8;
    private int gridHeight = 8;
    private float cellSize = 150f;

    private CellData[,] cells;

    private Vector2 gridScroll;
    private Vector2 settingsScroll;

    private Vector2Int? selectedCell;

    private bool randomMapGenerated;
    private string lastFilePath = "";

    private bool IsRandomCandidateMode =>
        mode == EditorMode.RandomGeneration && !randomMapGenerated;

    // =========================================================
    // Shape Preset
    // =========================================================

    [SerializeField]
    private int presetThickness = 1;

    [SerializeField]
    private bool mirrorHorizontal;

    [SerializeField]
    private bool mirrorVertical;

    private ShapePreset selectedShapePreset = ShapePreset.None;

    // =========================================================
    // Drawing
    // =========================================================

    private bool drawingEnabled;
    private DrawingMode drawingMode = DrawingMode.Paint;

    private readonly HashSet<Vector2Int> paintedCells =
        new HashSet<Vector2Int>();

    private Vector2Int? lastPaintedCell;

    // =========================================================
    // Node Config
    // =========================================================

    [SerializeField]
    private MapNodeConfig mapNodeConfig;

    [SerializeField]
    private ZoneNodeConfig zoneNodeConfig;

    [SerializeField]
    private GameObject nodeButtonPrefab;

    // =========================================================
    // Prefab Preview
    // =========================================================

    private GameObject previewRoot;
    private Canvas previewCanvas;
    private Camera previewCamera;
    private NodeButton previewNodeButton;

    private readonly Dictionary<string, RenderTexture> previewTextures =
        new Dictionary<string, RenderTexture>();

    private const int PreviewTextureSize = 256;
    private const int PreviewLayer = 31;
    private const float PreviewNodeSize = 96f;

    // =========================================================
    // HexMapGenerator Settings
    // =========================================================

    private float hexSize = 80f;

    private bool useRandomOffset = true;
    public bool isMaxCount = true;
    private float randomOffsetPower = 40f;

    private int targetNodeCount = 15;
    private int extraEdgeCount = 3;

    private int lessLenFromBoss = 0;
    private int lessLenEliteBattle = 0;
    private int lessLenShop = 0;
    private int minShopDistance = 0;

    private int normalBattleCount = 0;
    private int eliteBattleCount = 0;
    private int bossCount = 1;
    private int shopCount = 0;
    private int obstacleCount = 0;

    // =========================================================
    // Generated Data
    // =========================================================

    private HashSet<Vector2Int> activeCoords =
        new HashSet<Vector2Int>();

    private Dictionary<Vector2Int, CellData> generatedNodes =
        new Dictionary<Vector2Int, CellData>();

    private HashSet<Edge> generatedEdges =
        new HashSet<Edge>();

    private Vector2Int startCoord;

    private int lastGeneratedNodeCount;

    // =========================================================
    // Colors
    // =========================================================

    private static readonly Color WindowBackground =
        new Color(0.105f, 0.115f, 0.15f);

    private static readonly Color EmptyColor =
        new Color(0.22f, 0.23f, 0.28f);

    private static readonly Color CandidateColor =
        new Color(0.28f, 0.38f, 0.48f);

    private static readonly Color StartCandidateColor =
        new Color(0.18f, 0.48f, 0.32f);

    private static readonly Color StartColor =
        new Color(0.12f, 0.72f, 0.32f);

    private static readonly Color DrawingColor =
        new Color(1f, 0.55f, 0.12f);

    // =========================================================
    // Open
    // =========================================================

    [MenuItem("Tools/Hex Map Editor")]
    public static void Open()
    {
        HexMapEditorWindow window =
            GetWindow<HexMapEditorWindow>();

        window.titleContent = new GUIContent("Hex Map Editor");
        window.minSize = new Vector2(1200, 700);
        window.Show();
    }

    private void OnEnable()
    {
        if (cells == null)
            CreateGrid(gridWidth, gridHeight);

        FindNodeConfigs();
        FindNodeButtonPrefab();

        LoadMapPresets();
    }

    private void OnFocus()
    {
        FindNodeConfigs();
        FindNodeButtonPrefab();
    }

    private void OnDisable()
    {
        ReleasePreview();
    }

    // =========================================================
    // Node Config Auto Find
    // =========================================================

    private void FindNodeConfigs()
    {
        if (mapNodeConfig == null)
            mapNodeConfig = FindConfigAsset<MapNodeConfig>();

        if (zoneNodeConfig == null)
            zoneNodeConfig = FindConfigAsset<ZoneNodeConfig>();
    }

    private T FindConfigAsset<T>() where T : ScriptableObject
    {
        string[] guids = AssetDatabase.FindAssets(
            $"t:{typeof(T).Name}"
        );

        if (guids == null || guids.Length == 0)
        {
            Debug.LogWarning(
                $"{typeof(T).Name} 에셋을 찾을 수 없습니다."
            );

            return null;
        }

        List<string> paths = guids
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path)
            .ToList();

        string preferredPath = paths.FirstOrDefault(
            path =>
                Path.GetFileNameWithoutExtension(path) ==
                typeof(T).Name
        );

        string targetPath = preferredPath ?? paths[0];

        T asset = AssetDatabase.LoadAssetAtPath<T>(targetPath);

        if (asset == null)
        {
            Debug.LogWarning(
                $"{typeof(T).Name} 에셋 로드 실패: {targetPath}"
            );
        }

        return asset;
    }

    // =========================================================
    // NodeButton Prefab Auto Find
    // =========================================================

    private void FindNodeButtonPrefab()
    {
        if (nodeButtonPrefab != null)
            return;

        HexMapGenerator[] generators =
            Resources.FindObjectsOfTypeAll<HexMapGenerator>();

        foreach (HexMapGenerator generator in generators)
        {
            if (generator == null)
                continue;

            if (!generator.gameObject.scene.IsValid())
                continue;

            if (EditorUtility.IsPersistent(generator))
                continue;

            if (generator.nodePrefab == null)
                continue;

            nodeButtonPrefab = generator.nodePrefab.gameObject;

            if (nodeButtonPrefab.GetComponentInChildren<NodeButton>(true) != null)
                return;

            nodeButtonPrefab = null;
        }

        string[] guids = AssetDatabase.FindAssets("t:Prefab");

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (prefab == null)
                continue;

            HexMapGenerator generator =
                prefab.GetComponentInChildren<HexMapGenerator>(true);

            if (generator == null || generator.nodePrefab == null)
                continue;

            GameObject targetPrefab = generator.nodePrefab.gameObject;

            if (targetPrefab.GetComponentInChildren<NodeButton>(true) == null)
                continue;

            nodeButtonPrefab = targetPrefab;
            return;
        }

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);

            GameObject prefab =
                AssetDatabase.LoadAssetAtPath<GameObject>(path);

            if (prefab == null)
                continue;

            if (prefab.GetComponentInChildren<NodeButton>(true) == null)
                continue;

            nodeButtonPrefab = prefab;
            return;
        }

        Debug.LogWarning(
            "HexMapGenerator의 NodeButton 프리팹을 찾지 못했습니다."
        );
    }

    // =========================================================
    // Preview Initialization
    // =========================================================

    private bool InitializePreview()
    {
        if (previewRoot != null &&
            previewCamera != null &&
            previewNodeButton != null)
            return true;

        if (nodeButtonPrefab == null)
            FindNodeButtonPrefab();

        if (nodeButtonPrefab == null)
            return false;

        if (mapNodeConfig == null || zoneNodeConfig == null)
            FindNodeConfigs();

        ReleasePreview();

        previewRoot = new GameObject("HexMapEditorPreview");
        previewRoot.hideFlags = HideFlags.HideAndDontSave;
        previewRoot.layer = PreviewLayer;

        previewCanvas = previewRoot.AddComponent<Canvas>();
        previewCanvas.renderMode = RenderMode.WorldSpace;
        previewCanvas.sortingOrder = 1000;

        RectTransform canvasRect =
            previewCanvas.GetComponent<RectTransform>();

        canvasRect.sizeDelta = new Vector2(
            PreviewTextureSize,
            PreviewTextureSize
        );

        canvasRect.localScale = Vector3.one * 0.01f;

        GameObject cameraObject =
            new GameObject("HexMapEditorPreviewCamera");

        cameraObject.hideFlags = HideFlags.HideAndDontSave;
        cameraObject.layer = PreviewLayer;

        previewCamera = cameraObject.AddComponent<Camera>();

        previewCamera.transform.position =
            new Vector3(0, 0, -10);

        previewCamera.transform.rotation = Quaternion.identity;
        previewCamera.orthographic = true;
        previewCamera.orthographicSize = 0.55f;

        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = new Color(0, 0, 0, 0);

        previewCamera.cullingMask = 1 << PreviewLayer;
        previewCamera.nearClipPlane = 0.1f;
        previewCamera.farClipPlane = 100f;
        previewCamera.enabled = false;

        previewCanvas.worldCamera = previewCamera;

        GameObject instance = Instantiate(nodeButtonPrefab);

        instance.name = "NodeButtonPreview";
        instance.hideFlags = HideFlags.HideAndDontSave;

        instance.transform.SetParent(
            previewCanvas.transform,
            false
        );

        SetLayerRecursively(instance, PreviewLayer);

        RectTransform nodeRect =
            instance.GetComponent<RectTransform>();

        if (nodeRect == null)
        {
            Debug.LogError(
                "NodeButton 프리팹의 루트에 RectTransform이 없습니다."
            );

            DestroyImmediate(cameraObject);
            ReleasePreview();

            return false;
        }

        Vector2 originalSize = nodeRect.sizeDelta;

        if (originalSize.x <= 0 || originalSize.y <= 0)
            originalSize = nodeRect.rect.size;

        if (originalSize.x <= 0 || originalSize.y <= 0)
            originalSize = new Vector2(100, 100);

        nodeRect.anchorMin = new Vector2(0.5f, 0.5f);
        nodeRect.anchorMax = new Vector2(0.5f, 0.5f);
        nodeRect.pivot = new Vector2(0.5f, 0.5f);

        nodeRect.anchoredPosition = Vector2.zero;
        nodeRect.localPosition = Vector3.zero;
        nodeRect.sizeDelta = originalSize;

        float maxOriginalSize = Mathf.Max(
            originalSize.x,
            originalSize.y
        );

        float previewScale = PreviewNodeSize / maxOriginalSize;

        nodeRect.localScale = Vector3.one * previewScale;

        previewNodeButton =
            instance.GetComponentInChildren<NodeButton>(true);

        if (previewNodeButton == null)
        {
            Debug.LogError(
                "프리팹에서 NodeButton 컴포넌트를 찾지 못했습니다."
            );

            DestroyImmediate(cameraObject);
            ReleasePreview();

            return false;
        }

        SerializedObject serializedNode =
            new SerializedObject(previewNodeButton);

        SerializedProperty mapConfigProperty =
            serializedNode.FindProperty("mapNodeConfig");

        SerializedProperty zoneConfigProperty =
            serializedNode.FindProperty("zoneNodeConfig");

        if (mapConfigProperty != null)
            mapConfigProperty.objectReferenceValue = mapNodeConfig;

        if (zoneConfigProperty != null)
            zoneConfigProperty.objectReferenceValue = zoneNodeConfig;

        serializedNode.ApplyModifiedPropertiesWithoutUndo();

        ConfigurePreviewNode();

        Canvas.ForceUpdateCanvases();

        return true;
    }

    private void ConfigurePreviewNode()
    {
        if (previewNodeButton == null)
            return;

        SerializedObject serializedNode =
            new SerializedObject(previewNodeButton);

        SerializedProperty hideInfoProperty =
            serializedNode.FindProperty("hideInfoGroup");

        if (hideInfoProperty != null)
        {
            CanvasGroup hideInfoGroup =
                hideInfoProperty.objectReferenceValue as CanvasGroup;

            if (hideInfoGroup != null)
            {
                hideInfoGroup.alpha = 0f;
                hideInfoGroup.interactable = false;
                hideInfoGroup.blocksRaycasts = false;
                hideInfoGroup.gameObject.SetActive(false);
            }
        }

        SerializedProperty keyBoxProperty =
            serializedNode.FindProperty("key_box");

        if (keyBoxProperty != null)
        {
            GameObject keyBox =
                keyBoxProperty.objectReferenceValue as GameObject;

            if (keyBox != null)
                keyBox.SetActive(false);
        }

        SerializedProperty keyTextProperty =
            serializedNode.FindProperty("key_text");

        if (keyTextProperty != null)
        {
            TextMeshProUGUI keyText =
                keyTextProperty.objectReferenceValue as TextMeshProUGUI;

            if (keyText != null)
                keyText.text = "";
        }

        serializedNode.ApplyModifiedPropertiesWithoutUndo();
    }

    private void SetLayerRecursively(GameObject target, int layer)
    {
        target.layer = layer;

        foreach (Transform child in target.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    private void ApplyPreviewAppearance(CellData cell)
    {
        if (previewNodeButton == null)
            return;

        HexNode.NodeType nodeType = GetHexNodeType(cell);

        SerializedObject serializedNode =
            new SerializedObject(previewNodeButton);

        SerializedProperty colorProperty =
            serializedNode.FindProperty("button_color");

        SerializedProperty imageProperty =
            serializedNode.FindProperty("button_image");

        Image backgroundImage =
            colorProperty != null
                ? colorProperty.objectReferenceValue as Image
                : null;

        Image iconImage =
            imageProperty != null
                ? imageProperty.objectReferenceValue as Image
                : null;

        if (backgroundImage != null)
        {
            MapNodeData data =
                mapNodeConfig != null
                    ? mapNodeConfig.GetMapNodeData(nodeType)
                    : null;

            Color targetColor = data != null
                ? data.zone_color
                : Color.white;

            backgroundImage.color = targetColor;
            backgroundImage.enabled = true;
        }

        if (iconImage != null)
        {
            Sprite icon = GetZoneIcon(cell.zone);

            iconImage.sprite = icon;
            iconImage.color = Color.white;
            iconImage.enabled = icon != null;
        }

        Button button = previewNodeButton.GetComponent<Button>();

        if (button == null)
            button = previewNodeButton.GetComponentInChildren<Button>(true);

        if (button != null)
            button.interactable = true;

        ConfigurePreviewNode();

        Canvas.ForceUpdateCanvases();
    }

    private string GetPreviewKey(CellData cell)
    {
        return $"{GetHexNodeType(cell)}_{cell.zone}";
    }

    private Texture GetNodePreviewTexture(CellData cell)
    {
        if (!InitializePreview())
            return null;

        string key = GetPreviewKey(cell);

        if (previewTextures.TryGetValue(key, out RenderTexture cached))
        {
            if (cached != null)
                return cached;
        }

        ApplyPreviewAppearance(cell);

        RenderTexture texture = new RenderTexture(
            PreviewTextureSize,
            PreviewTextureSize,
            24,
            RenderTextureFormat.ARGB32
        );

        texture.name = "NodePreview_" + key;
        texture.hideFlags = HideFlags.HideAndDontSave;

        texture.Create();

        previewCamera.targetTexture = texture;
        previewCamera.Render();
        previewCamera.targetTexture = null;

        previewTextures[key] = texture;

        return texture;
    }

    private void ReleasePreview()
    {
        foreach (RenderTexture texture in previewTextures.Values)
        {
            if (texture == null)
                continue;

            texture.Release();
            DestroyImmediate(texture);
        }

        previewTextures.Clear();

        if (previewRoot != null)
            DestroyImmediate(previewRoot);

        if (previewCamera != null)
            DestroyImmediate(previewCamera.gameObject);

        previewRoot = null;
        previewCanvas = null;
        previewCamera = null;
        previewNodeButton = null;
    }

    private void RefreshPreview()
    {
        ReleasePreview();
        Repaint();
    }

    // =========================================================
    // GUI
    // =========================================================

    private void OnGUI()
    {
        EditorGUI.DrawRect(
            new Rect(0, 0, position.width, position.height),
            WindowBackground
        );

        DrawToolbar();

        EditorGUILayout.BeginHorizontal();

        DrawSettingsPanel();
        DrawGridPanel();
        DrawInspectorPanel();

        EditorGUILayout.EndHorizontal();

        DrawStatusBar();
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(
            EditorStyles.toolbar,
            GUILayout.Height(36)
        );

        GUILayout.Label(
            "HEX MAP EDITOR",
            EditorStyles.boldLabel,
            GUILayout.Width(150)
        );

        EditorMode nextMode = (EditorMode)GUILayout.Toolbar(
            (int)mode,
            new[] { "Random Generation", "Fixed Map" },
            EditorStyles.toolbarButton,
            GUILayout.Width(270)
        );

        if (nextMode != mode)
        {
            mode = nextMode;
            selectedCell = null;

            if (mode == EditorMode.RandomGeneration)
                randomMapGenerated = false;
        }

        GUILayout.FlexibleSpace();

        if (GUILayout.Button("New", EditorStyles.toolbarButton, GUILayout.Width(55)))
        {
            if (EditorUtility.DisplayDialog(
                "New Map",
                "현재 맵을 초기화할까요?",
                "Create",
                "Cancel"))
            {
                CreateGrid(gridWidth, gridHeight);
            }
        }

        if (GUILayout.Button("Load", EditorStyles.toolbarButton, GUILayout.Width(55)))
            LoadMap();

        if (GUILayout.Button("Export", EditorStyles.toolbarButton, GUILayout.Width(65)))
            ExportMap();

        EditorGUILayout.EndHorizontal();
    }

    // =========================================================
    // Left Settings Panel
    // =========================================================

    private void DrawSettingsPanel()
    {
        EditorGUILayout.BeginVertical(
            EditorStyles.helpBox,
            GUILayout.Width(270),
            GUILayout.ExpandHeight(true)
        );

        settingsScroll = EditorGUILayout.BeginScrollView(settingsScroll);

        // 맵 프리셋 UI를 가장 위에 배치
        DrawMapPresetPanel();

        if (mode == EditorMode.RandomGeneration)
            DrawGenerationSettings();
        else
            DrawFixedMapSettings();



        EditorGUILayout.Space(12);

        DrawSectionTitle("Node Visual Settings");

        FindNodeConfigs();
        FindNodeButtonPrefab();

        EditorGUI.BeginChangeCheck();

        mapNodeConfig = (MapNodeConfig)EditorGUILayout.ObjectField(
            "Map Node Config",
            mapNodeConfig,
            typeof(MapNodeConfig),
            false
        );

        zoneNodeConfig = (ZoneNodeConfig)EditorGUILayout.ObjectField(
            "Zone Node Config",
            zoneNodeConfig,
            typeof(ZoneNodeConfig),
            false
        );

        nodeButtonPrefab = (GameObject)EditorGUILayout.ObjectField(
            "Node Button Prefab",
            nodeButtonPrefab,
            typeof(GameObject),
            false
        );

        if (EditorGUI.EndChangeCheck())
            RefreshPreview();

        if (mapNodeConfig == null || zoneNodeConfig == null)
        {
            EditorGUILayout.HelpBox(
                "MapNodeConfig 또는 ZoneNodeConfig를 연결해주세요.",
                MessageType.Warning
            );
        }

        if (nodeButtonPrefab == null)
        {
            EditorGUILayout.HelpBox(
                "NodeButton 프리팹을 찾지 못했습니다.",
                MessageType.Error
            );
        }
        else if (nodeButtonPrefab.GetComponentInChildren<NodeButton>(true) == null)
        {
            EditorGUILayout.HelpBox(
                "선택한 프리팹에 NodeButton 컴포넌트가 없습니다.",
                MessageType.Error
            );
        }
        else
        {
            EditorGUILayout.HelpBox(
                "실제 NodeButton 프리팹을 미리보기에 사용합니다.",
                MessageType.Info
            );
        }

        if (GUILayout.Button("Refresh Node Preview"))
            RefreshPreview();

        EditorGUILayout.Space(12);

        DrawSectionTitle("File");

        EditorGUILayout.LabelField(
            string.IsNullOrEmpty(lastFilePath)
                ? "No file selected"
                : Path.GetFileName(lastFilePath),
            EditorStyles.miniLabel
        );

        if (GUILayout.Button("Export JSON"))
            ExportMap();

        if (GUILayout.Button("Import JSON"))
            LoadMap();

        EditorGUILayout.Space(5);

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();


    }

    // =========================================================
    // Generation Settings
    // =========================================================

    private void DrawGenerationSettings()
    {
        DrawSectionTitle("Grid Settings");

        int newWidth = EditorGUILayout.IntField("Columns", gridWidth);
        int newHeight = EditorGUILayout.IntField("Rows", gridHeight);

        newWidth = Mathf.Clamp(newWidth, 1, 40);
        newHeight = Mathf.Clamp(newHeight, 1, 40);

        if (newWidth != gridWidth || newHeight != gridHeight)
            CreateGrid(newWidth, newHeight);

        cellSize = EditorGUILayout.Slider(
            "Cell Size",
            cellSize,
            36f,
            90f
        );

        EditorGUILayout.Space(12);

        DrawSectionTitle("Grid Position");

        hexSize = EditorGUILayout.FloatField("Hex Size", hexSize);

        EditorGUILayout.Space(12);

        DrawSectionTitle("Random Offset");

        useRandomOffset = EditorGUILayout.Toggle(
            "Use Random Offset",
            useRandomOffset
        );

        using (new EditorGUI.DisabledScope(!useRandomOffset))
        {
            randomOffsetPower = EditorGUILayout.FloatField(
                "Offset Power",
                randomOffsetPower
            );
        }

        EditorGUILayout.Space(12);

        DrawSectionTitle("Map Structure");

        isMaxCount = EditorGUILayout.Toggle("노드 개수 최대 설정", isMaxCount);

        targetNodeCount = EditorGUILayout.IntField(
            "Target Node Count",
            targetNodeCount
        );

        extraEdgeCount = EditorGUILayout.IntField(
            "Extra Edge Count",
            extraEdgeCount
        );

        targetNodeCount = Mathf.Clamp(targetNodeCount, 1, 1600);
        extraEdgeCount = Mathf.Max(0, extraEdgeCount);

        EditorGUILayout.Space(12);

        DrawSectionTitle("Distance Rules");

        lessLenFromBoss = EditorGUILayout.IntField("Boss Distance", lessLenFromBoss);
        lessLenEliteBattle = EditorGUILayout.IntField("Elite Min Distance", lessLenEliteBattle);
        lessLenShop = EditorGUILayout.IntField("Shop Min Distance", lessLenShop);
        minShopDistance = EditorGUILayout.IntField("Shop Separation", minShopDistance);

        lessLenFromBoss = Mathf.Max(0, lessLenFromBoss);
        lessLenEliteBattle = Mathf.Max(0, lessLenEliteBattle);
        lessLenShop = Mathf.Max(0, lessLenShop);
        minShopDistance = Mathf.Max(0, minShopDistance);

        EditorGUILayout.Space(12);

        DrawSectionTitle("Node Counts");

        normalBattleCount = EditorGUILayout.IntField("Normal Battle", normalBattleCount);
        eliteBattleCount = EditorGUILayout.IntField("Elite Battle", eliteBattleCount);
        bossCount = EditorGUILayout.IntField("Boss", bossCount);
        shopCount = EditorGUILayout.IntField("Shop", shopCount);
        obstacleCount = EditorGUILayout.IntField("Obstacle", obstacleCount);

        normalBattleCount = Mathf.Max(0, normalBattleCount);
        eliteBattleCount = Mathf.Max(0, eliteBattleCount);
        bossCount = Mathf.Max(0, bossCount);
        shopCount = Mathf.Max(0, shopCount);
        obstacleCount = Mathf.Max(0, obstacleCount);

        EditorGUILayout.Space(12);

        DrawMapShapePreset();

        EditorGUILayout.Space(12);

        DrawSectionTitle("Candidate Settings");

        EditorGUILayout.HelpBox(
            $"현재 후보 노드: {CountCandidates()}개\n" +
            $"생성 목표: {targetNodeCount}개\n" +
            $"시작 후보: {CountStartCandidates()}개",
            MessageType.Info
        );

        if (IsRandomCandidateMode)
        {
            if (GUILayout.Button("Select All Candidates", GUILayout.Height(28)))
                SelectAllCandidates();

            if (GUILayout.Button("Clear All Candidates"))
                ClearAllCandidates();

            EditorGUILayout.Space(8);

            if (GUILayout.Button("Generate Map", GUILayout.Height(36)))
                GenerateRandomMap();
        }
        else
        {
            if (GUILayout.Button("Back to Candidate Setup"))
            {
                randomMapGenerated = false;
                selectedCell = null;
                Repaint();
            }

            if (GUILayout.Button("Generate Again", GUILayout.Height(32)))
                GenerateRandomMap();

            if (GUILayout.Button("Clear Generated Map"))
                ClearGeneratedMap();
        }
    }

    // =========================================================
    // Shape Preset UI
    // =========================================================

    private void DrawMapShapePreset()
    {
        DrawSectionTitle("맵 모양 프리셋");

        EditorGUILayout.LabelField("기본 모양", EditorStyles.miniBoldLabel);

        DrawPresetButtonRow(
            new ShapePreset[]
            {
                ShapePreset.Horizontal,
                ShapePreset.Vertical,
                ShapePreset.Diagonal
            },
            new string[] { "ㅡ", "ㅣ", "／" },
            new string[] { "가로", "세로", "대각선" }
        );

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("도형", EditorStyles.miniBoldLabel);

        DrawPresetButtonRow(
            new ShapePreset[]
            {
                ShapePreset.Circle,
                ShapePreset.Rectangle,
                ShapePreset.Triangle,
                ShapePreset.Diamond
            },
            new string[] { "○", "□", "△", "◇" },
            new string[] { "원", "사각형", "삼각형", "마름모" }
        );

        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("한글 모양", EditorStyles.miniBoldLabel);

        DrawPresetButtonRow(
            new ShapePreset[]
            {
                ShapePreset.Mieum,
                ShapePreset.Ieung,
                ShapePreset.Siot,
                ShapePreset.Nieun,
                ShapePreset.Giyeok,
                ShapePreset.Digeut
            },
            new string[] { "ㅁ", "ㅇ", "ㅅ", "ㄴ", "ㄱ", "ㄷ" },
            new string[] { "ㅁ", "ㅇ", "ㅅ", "ㄴ", "ㄱ", "ㄷ" }
        );

        EditorGUILayout.Space(6);

        EditorGUILayout.BeginHorizontal();

        GUILayout.Label("두께", GUILayout.Width(40));

        int maxThickness = Mathf.Max(1, Mathf.Min(gridWidth, gridHeight));

        presetThickness = EditorGUILayout.IntSlider(
            presetThickness,
            1,
            Mathf.Max(1, Mathf.Max(gridWidth, gridHeight))
        );

        presetThickness = Mathf.Clamp(
            presetThickness,
            1,
            Mathf.Max(1, Mathf.Max(gridWidth, gridHeight))
        );

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();

        mirrorHorizontal = GUILayout.Toggle(
            mirrorHorizontal,
            "좌우 반전",
            "Button"
        );

        mirrorVertical = GUILayout.Toggle(
            mirrorVertical,
            "상하 반전",
            "Button"
        );

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.HelpBox(
            "같은 모양 버튼을 다시 누르면 해당 모양 후보만 제거됩니다.\n" +
            "반전은 새로 적용할 모양에 반영됩니다.",
            MessageType.None
        );

        EditorGUILayout.Space(8);

        // DrawDrawingControls();
    }

    private void DrawPresetButtonRow(
        ShapePreset[] presets,
        string[] labels,
        string[] tooltips)
    {
        EditorGUILayout.BeginHorizontal();

        for (int i = 0; i < presets.Length; i++)
        {
            ShapePreset preset = presets[i];

            bool active = IsPresetComplete(preset);

            Color previous = GUI.backgroundColor;

            GUI.backgroundColor = active
                ? new Color(0.35f, 0.65f, 0.45f)
                : new Color(0.85f, 0.85f, 0.85f);

            GUIStyle style = new GUIStyle(GUI.skin.button)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                fixedHeight = 30,
                padding = new RectOffset(2, 2, 2, 2)
            };

            if (GUILayout.Button(
                new GUIContent(labels[i], tooltips[i]),
                style,
                GUILayout.ExpandWidth(true)))
            {
                ApplyShapePreset(preset);
            }

            GUI.backgroundColor = previous;
        }

        EditorGUILayout.EndHorizontal();
    }

    private bool IsPresetComplete(ShapePreset preset)
    {
        if (cells == null || preset == ShapePreset.None)
            return false;

        bool found = false;

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                CellData cell = cells[x, y];

                bool expected = IsShapePresetCell(
                    preset,
                    x,
                    y,
                    presetThickness,
                    mirrorHorizontal,
                    mirrorVertical
                );

                if (expected)
                {
                    if (!cell.blockedCandidate &&
                        IsPresetSourceEnabled(cell, preset))
                    {
                        found = true;
                    }
                    else
                    {
                        return false;
                    }
                }
            }
        }

        return found;
    }

    private bool IsPresetSourceEnabled(CellData cell, ShapePreset preset)
    {
        switch (preset)
        {
            case ShapePreset.Horizontal:
                return cell.horizontalCandidate;

            case ShapePreset.Vertical:
                return cell.verticalCandidate;

            case ShapePreset.Diagonal:
                return cell.diagonalCandidate;

            default:
                return cell.shapeCandidate;
        }
    }

    // =========================================================
    // Apply Shape Preset
    // =========================================================

    private void ApplyShapePreset(ShapePreset preset)
    {
        if (cells == null || preset == ShapePreset.None)
            return;

        bool remove = IsPresetComplete(preset);

        if (preset == ShapePreset.Horizontal ||
            preset == ShapePreset.Vertical ||
            preset == ShapePreset.Diagonal)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    CellData cell = cells[x, y];

                    bool inside = IsShapePresetCell(
                        preset,
                        x,
                        y,
                        presetThickness,
                        mirrorHorizontal,
                        mirrorVertical
                    );

                    if (!inside)
                        continue;

                    if (remove)
                    {
                        SetPresetSource(cell, preset, false);
                    }
                    else
                    {
                        cell.blockedCandidate = false;
                        SetPresetSource(cell, preset, true);
                    }

                    RefreshCandidateState(cell);
                }
            }
        }
        else
        {
            // 도형 프리셋은 공용 shapeCandidate를 사용한다.
            // 다른 도형을 적용할 때 기존 도형 후보를 교체한다.
            if (remove)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    for (int x = 0; x < gridWidth; x++)
                    {
                        cells[x, y].shapeCandidate = false;
                        RefreshCandidateState(cells[x, y]);
                    }
                }

                selectedShapePreset = ShapePreset.None;
            }
            else
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    for (int x = 0; x < gridWidth; x++)
                    {
                        CellData cell = cells[x, y];

                        cell.shapeCandidate = false;

                        if (IsShapePresetCell(
                            preset,
                            x,
                            y,
                            presetThickness,
                            mirrorHorizontal,
                            mirrorVertical))
                        {
                            cell.blockedCandidate = false;
                            cell.shapeCandidate = true;
                        }

                        RefreshCandidateState(cell);
                    }
                }

                selectedShapePreset = preset;
            }
        }

        SyncTargetNodeCount();

        ClearGeneratedData();
        Repaint();
    }

    private void SetPresetSource(
        CellData cell,
        ShapePreset preset,
        bool value)
    {
        switch (preset)
        {
            case ShapePreset.Horizontal:
                cell.horizontalCandidate = value;
                break;

            case ShapePreset.Vertical:
                cell.verticalCandidate = value;
                break;

            case ShapePreset.Diagonal:
                cell.diagonalCandidate = value;
                break;
        }
    }

    // =========================================================
    // Shape Calculation
    // =========================================================

    private bool IsShapePresetCell(
        ShapePreset preset,
        int x,
        int y,
        int thickness,
        bool mirrorX,
        bool mirrorY)
    {
        if (gridWidth <= 0 || gridHeight <= 0)
            return false;

        thickness = Mathf.Clamp(
            thickness,
            1,
            Mathf.Max(gridWidth, gridHeight)
        );

        // 가로
        if (preset == ShapePreset.Horizontal)
        {
            int start = (gridHeight - thickness) / 2;
            return y >= start && y < start + thickness;
        }

        // 세로
        if (preset == ShapePreset.Vertical)
        {
            int start = (gridWidth - thickness) / 2;
            return x >= start && x < start + thickness;
        }

        // 육각형 격자의 실제 화면상 셀 중심 좌표를 사용한다.
        // 홀수 행은 오른쪽으로 반 칸 이동하므로 이를 반영한다.
        float cellX = x + 0.5f + (y % 2 == 1 ? 0.5f : 0f);
        float cellY = (y + 0.5f) * 0.8660254f;

        float shapeWidth = Mathf.Max(1f, gridWidth + 0.5f);
        float shapeHeight = Mathf.Max(
            1f,
            gridHeight * 0.8660254f
        );

        float px = cellX / shapeWidth;
        float py = cellY / shapeHeight;

        // 반전은 도형 좌표에 적용한다.
        if (mirrorX)
            px = 1f - px;

        if (mirrorY)
            py = 1f - py;

        // 두께는 실제 화면상 셀 간격 기준으로 계산한다.
        float pointX = px * shapeWidth;
        float pointY = py * shapeHeight;

        float centerX = shapeWidth * 0.5f;
        float centerY = shapeHeight * 0.5f;

        float halfThickness = Mathf.Max(
            0.5f,
            thickness * 0.5f
        );


        switch (preset)
        {
            // -------------------------------------------------
            // 대각선
            // -------------------------------------------------
            case ShapePreset.Diagonal:
                {
                    Vector2 a = ToPhysical(
                        TransformShapePoint(new Vector2(0.05f, 0.05f)),
                        shapeWidth,
                        shapeHeight
                    );

                    Vector2 b = ToPhysical(
                        TransformShapePoint(new Vector2(0.95f, 0.95f)),
                        shapeWidth,
                        shapeHeight
                    );

                    return IsNearSegmentPhysical(
                        pointX, pointY,
                        a, b,
                        halfThickness
                    );
                }

            // -------------------------------------------------
            // 원 : 내부 전체 채우기
            // -------------------------------------------------
            case ShapePreset.Circle:
                {
                    float radius = Mathf.Min(
                        shapeWidth,
                        shapeHeight
                    ) * 0.46f;

                    float dx = pointX - centerX;
                    float dy = pointY - centerY;

                    return dx * dx + dy * dy <= radius * radius;
                }

            // -------------------------------------------------
            // ㅇ : 외곽선만 채우기
            // -------------------------------------------------
            case ShapePreset.Ieung:
                {
                    float radius = Mathf.Min(
                        shapeWidth,
                        shapeHeight
                    ) * 0.46f;

                    float dx = pointX - centerX;
                    float dy = pointY - centerY;

                    float distance = Mathf.Sqrt(
                        dx * dx + dy * dy
                    );

                    return Mathf.Abs(distance - radius)
                        <= halfThickness;
                }

            // -------------------------------------------------
            // 사각형 : 내부 전체 채우기
            // -------------------------------------------------
            case ShapePreset.Rectangle:
                {
                    return px >= 0.02f &&
                           px <= 0.98f &&
                           py >= 0.02f &&
                           py <= 0.98f;
                }

            // -------------------------------------------------
            // ㅁ : 외곽선만 채우기
            // -------------------------------------------------
            case ShapePreset.Mieum:
                {
                    Vector2 topLeft = ToPhysical(
                        TransformShapePoint(new Vector2(0.02f, 0.02f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 topRight = ToPhysical(
                        TransformShapePoint(new Vector2(0.98f, 0.02f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 bottomRight = ToPhysical(
                        TransformShapePoint(new Vector2(0.98f, 0.98f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 bottomLeft = ToPhysical(
                        TransformShapePoint(new Vector2(0.02f, 0.98f)),
                        shapeWidth, shapeHeight
                    );

                    return
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            topLeft, topRight,
                            halfThickness
                        ) ||
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            topRight, bottomRight,
                            halfThickness
                        ) ||
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            bottomRight, bottomLeft,
                            halfThickness
                        ) ||
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            bottomLeft, topLeft,
                            halfThickness
                        );
                }

            // -------------------------------------------------
            // 삼각형 : 내부 전체 채우기
            // -------------------------------------------------
            case ShapePreset.Triangle:
                {
                    Vector2 a = TransformShapePoint(
                        new Vector2(0.5f, 0.02f)
                    );

                    Vector2 b = TransformShapePoint(
                        new Vector2(0.02f, 0.98f)
                    );

                    Vector2 c = TransformShapePoint(
                        new Vector2(0.98f, 0.98f)
                    );

                    return IsPointInsideTriangle(
                        px, py,
                        a, b, c
                    );
                }

            // -------------------------------------------------
            // 마름모 : 외곽선만 채우기
            // -------------------------------------------------
            case ShapePreset.Diamond:
                {
                    Vector2 top = ToPhysical(
                        TransformShapePoint(new Vector2(0.5f, 0.02f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 right = ToPhysical(
                        TransformShapePoint(new Vector2(0.98f, 0.5f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 bottom = ToPhysical(
                        TransformShapePoint(new Vector2(0.5f, 0.98f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 left = ToPhysical(
                        TransformShapePoint(new Vector2(0.02f, 0.5f)),
                        shapeWidth, shapeHeight
                    );

                    return
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            top, right,
                            halfThickness
                        ) ||
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            right, bottom,
                            halfThickness
                        ) ||
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            bottom, left,
                            halfThickness
                        ) ||
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            left, top,
                            halfThickness
                        );
                }

            // -------------------------------------------------
            // ㅅ : 아래쪽 양 끝에서 위쪽 중앙으로 모이는 형태
            // -------------------------------------------------
            case ShapePreset.Siot:
                {
                    Vector2 bottomLeft = ToPhysical(
                        TransformShapePoint(new Vector2(0.02f, 0.95f)),
                        shapeWidth,
                        shapeHeight
                    );

                    Vector2 bottomRight = ToPhysical(
                        TransformShapePoint(new Vector2(0.98f, 0.95f)),
                        shapeWidth,
                        shapeHeight
                    );

                    Vector2 top = ToPhysical(
                        TransformShapePoint(new Vector2(0.5f, 0.05f)),
                        shapeWidth,
                        shapeHeight
                    );

                    return
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            bottomLeft, top,
                            halfThickness
                        ) ||
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            bottomRight, top,
                            halfThickness
                        );
                }

            // -------------------------------------------------
            // ㄴ
            // -------------------------------------------------
            case ShapePreset.Nieun:
                {
                    Vector2 topLeft = ToPhysical(
                        TransformShapePoint(new Vector2(0.03f, 0.03f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 bottomLeft = ToPhysical(
                        TransformShapePoint(new Vector2(0.03f, 0.97f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 bottomRight = ToPhysical(
                        TransformShapePoint(new Vector2(0.97f, 0.97f)),
                        shapeWidth, shapeHeight
                    );

                    return
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            topLeft, bottomLeft,
                            halfThickness
                        ) ||
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            bottomLeft, bottomRight,
                            halfThickness
                        );
                }

            // -------------------------------------------------
            // ㄱ
            // -------------------------------------------------
            case ShapePreset.Giyeok:
                {
                    Vector2 topLeft = ToPhysical(
                        TransformShapePoint(new Vector2(0.03f, 0.03f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 topRight = ToPhysical(
                        TransformShapePoint(new Vector2(0.97f, 0.03f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 bottomRight = ToPhysical(
                        TransformShapePoint(new Vector2(0.97f, 0.97f)),
                        shapeWidth, shapeHeight
                    );

                    return
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            topLeft, topRight,
                            halfThickness
                        ) ||
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            topRight, bottomRight,
                            halfThickness
                        );
                }

            // -------------------------------------------------
            // ㄷ
            // -------------------------------------------------
            case ShapePreset.Digeut:
                {
                    Vector2 topLeft = ToPhysical(
                        TransformShapePoint(new Vector2(0.03f, 0.03f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 topRight = ToPhysical(
                        TransformShapePoint(new Vector2(0.97f, 0.03f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 bottomLeft = ToPhysical(
                        TransformShapePoint(new Vector2(0.03f, 0.97f)),
                        shapeWidth, shapeHeight
                    );

                    Vector2 bottomRight = ToPhysical(
                        TransformShapePoint(new Vector2(0.97f, 0.97f)),
                        shapeWidth, shapeHeight
                    );

                    return
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            topLeft, topRight,
                            halfThickness
                        ) ||
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            bottomLeft, bottomRight,
                            halfThickness
                        ) ||
                        IsNearSegmentPhysical(
                            pointX, pointY,
                            mirrorX ? topRight : topLeft,
                            mirrorX ? bottomRight : bottomLeft,
                            halfThickness
                        );
                }
        }


        return false;
    }



    // =========================================================
    // Point Inside Triangle
    // =========================================================

    private bool IsPointInsideTriangle(
        float px,
        float py,
        Vector2 a,
        Vector2 b,
        Vector2 c)
    {
        float denominator =
            (b.y - c.y) * (a.x - c.x) +
            (c.x - b.x) * (a.y - c.y);

        if (Mathf.Abs(denominator) < 0.000001f)
            return false;

        float alpha =
            ((b.y - c.y) * (px - c.x) +
             (c.x - b.x) * (py - c.y)) /
            denominator;

        float beta =
            ((c.y - a.y) * (px - c.x) +
             (a.x - c.x) * (py - c.y)) /
            denominator;

        float gamma = 1f - alpha - beta;

        return alpha >= -0.0001f &&
               beta >= -0.0001f &&
               gamma >= -0.0001f;
    }

    // =========================================================
    // Physical Segment Distance
    // =========================================================

    private bool IsNearSegmentPhysical(
        float px,
        float py,
        Vector2 a,
        Vector2 b,
        float halfThickness)
    {
        Vector2 point = new Vector2(px, py);

        Vector2 segment = b - a;

        float lengthSquared = segment.sqrMagnitude;

        float t = lengthSquared <= 0.0001f
            ? 0f
            : Mathf.Clamp01(
                Vector2.Dot(point - a, segment) /
                lengthSquared
            );

        Vector2 closest = a + segment * t;

        float distance = Vector2.Distance(
            point,
            closest
        );

        return distance <= halfThickness;
    }

    // =========================================================
    // Normalized Segment Distance
    // =========================================================

    private bool IsNearSegmentNormalized(
        float px,
        float py,
        Vector2 a,
        Vector2 b,
        float halfThickness,
        float shapeWidth,
        float shapeHeight)
    {
        Vector2 physicalA = new Vector2(
            a.x * shapeWidth,
            a.y * shapeHeight
        );

        Vector2 physicalB = new Vector2(
            b.x * shapeWidth,
            b.y * shapeHeight
        );

        return IsNearSegmentPhysical(
            px,
            py,
            physicalA,
            physicalB,
            halfThickness
        );
    }


    private bool IsNearSegment(
        float px,
        float py,
        Vector2 a,
        Vector2 b,
        int thickness)
    {
        // 셀 좌표 단위로 거리를 계산하여 가로/세로 비율 차이를 보정한다.
        Vector2 point = new Vector2(
            px * gridWidth,
            py * gridHeight
        );

        Vector2 start = new Vector2(
            a.x * gridWidth,
            a.y * gridHeight
        );

        Vector2 end = new Vector2(
            b.x * gridWidth,
            b.y * gridHeight
        );

        Vector2 segment = end - start;

        float lengthSquared = segment.sqrMagnitude;

        float t = lengthSquared <= 0.0001f
            ? 0f
            : Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSquared);

        Vector2 closest = start + segment * t;

        float distance = Vector2.Distance(point, closest);

        return distance <= Mathf.Max(0.5f, thickness * 0.5f);
    }

    // =========================================================
    // Drawing UI
    // =========================================================

    private void DrawDrawingControls()
    {
        DrawSectionTitle("그림판");

        drawingEnabled = EditorGUILayout.Toggle(
            "그림판 사용",
            drawingEnabled
        );

        using (new EditorGUI.DisabledScope(!drawingEnabled))
        {
            EditorGUILayout.BeginHorizontal();

            bool paintSelected = drawingMode == DrawingMode.Paint;

            if (GUILayout.Toggle(
                paintSelected,
                "칠하기",
                "Button"))
            {
                drawingMode = DrawingMode.Paint;
            }

            bool eraseSelected = drawingMode == DrawingMode.Erase;

            if (GUILayout.Toggle(
                eraseSelected,
                "지우기",
                "Button"))
            {
                drawingMode = DrawingMode.Erase;
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.LabelField(
                $"임시로 칠한 칸: {paintedCells.Count}개"
            );

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("적용"))
                ApplyDrawing();

            if (GUILayout.Button("초기화"))
                ClearDrawing();

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.HelpBox(
            "그림판을 켠 상태에서 맵 칸을 드래그하세요.\n" +
            "적용 버튼을 눌러야 실제 후보 영역에 반영됩니다.",
            MessageType.None
        );
    }

    private void ApplyDrawing()
    {
        if (paintedCells.Count == 0)
            return;

        foreach (Vector2Int coord in paintedCells)
        {
            if (!IsInsideGrid(coord))
                continue;

            CellData cell = cells[coord.x, coord.y];

            cell.blockedCandidate = false;
            cell.manualCandidate = true;

            RefreshCandidateState(cell);
        }

        paintedCells.Clear();
        lastPaintedCell = null;

        ClearGeneratedData();
        Repaint();
    }

    private void ClearDrawing()
    {
        paintedCells.Clear();
        lastPaintedCell = null;
        Repaint();
    }

    private void PaintCell(Vector2Int coord)
    {
        if (!IsInsideGrid(coord))
            return;

        if (lastPaintedCell.HasValue &&
            lastPaintedCell.Value == coord)
            return;

        lastPaintedCell = coord;

        if (drawingMode == DrawingMode.Paint)
            paintedCells.Add(coord);
        else
            paintedCells.Remove(coord);

        Repaint();
    }

    // =========================================================
    // Candidate State
    // =========================================================

    private void RefreshAllCandidateStates()
    {
        if (cells == null)
            return;

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
                RefreshCandidateState(cells[x, y]);
        }
    }

    private void RefreshCandidateState(CellData cell)
    {
        if (cell == null)
            return;

        cell.candidate =
            !cell.blockedCandidate &&
            (
                cell.manualCandidate ||
                cell.horizontalCandidate ||
                cell.verticalCandidate ||
                cell.diagonalCandidate ||
                cell.shapeCandidate
            );

        if (!cell.candidate)
            cell.startCandidate = false;
    }

    private void ClearGeneratedData()
    {
        generatedNodes.Clear();
        generatedEdges.Clear();
        activeCoords.Clear();

        randomMapGenerated = false;
        lastGeneratedNodeCount = 0;

        startCoord = Vector2Int.zero;

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                CellData cell = cells[x, y];

                cell.hasNode = false;
                cell.isStart = false;
                cell.distance = 0;
                cell.offset = Vector2.zero;
            }
        }

        selectedCell = null;
    }

    private void DrawFixedMapSettings()
    {
        DrawSectionTitle("Fixed Map Settings");

        EditorGUILayout.HelpBox(
            "노드를 직접 추가하거나 제거하고, 위치와 종류를 관리합니다.",
            MessageType.Info
        );

        if (GUILayout.Button("Clear All Nodes"))
            ClearAllNodes();
    }

    // =========================================================
    // Grid Panel
    // =========================================================

    private void DrawGridPanel()
    {
        EditorGUILayout.BeginVertical(
            GUILayout.ExpandWidth(true),
            GUILayout.ExpandHeight(true)
        );

        EditorGUILayout.BeginHorizontal();

        GUILayout.Label(
            IsRandomCandidateMode
                ? "Candidate Hex Grid"
                : mode == EditorMode.RandomGeneration
                    ? "Generated Map Preview"
                    : "Fixed Hex Map",
            EditorStyles.boldLabel
        );

        GUILayout.FlexibleSpace();

        GUILayout.Label(
            IsRandomCandidateMode
                ? "Blue: Candidate | Green: Start Candidate | Orange: Drawing"
                : "Generated Nodes and Connections",
            EditorStyles.miniLabel
        );

        EditorGUILayout.EndHorizontal();

        Rect viewport = GUILayoutUtility.GetRect(
            300,
            300,
            GUILayout.ExpandWidth(true),
            GUILayout.ExpandHeight(true)
        );

        EditorGUI.DrawRect(
            viewport,
            new Color(0.09f, 0.10f, 0.14f)
        );

        float spacingX = cellSize + 18f;
        float spacingY = spacingX * 0.8660254f;

        float radius = cellSize * 0.38f;
        float padding = radius + 24f;

        float contentWidth =
            padding * 2f +
            (gridWidth - 1) * spacingX +
            spacingX * 0.5f;

        float contentHeight =
            padding * 2f +
            (gridHeight - 1) * spacingY;

        Rect contentRect = new Rect(
            0,
            0,
            Mathf.Max(viewport.width, contentWidth + 100f),
            Mathf.Max(viewport.height, contentHeight + 100f)
        );

        gridScroll = GUI.BeginScrollView(
            viewport,
            gridScroll,
            contentRect
        );

        Handles.BeginGUI();

        if (IsRandomCandidateMode)
            DrawCandidateEdges(spacingX, spacingY, padding);
        else
            DrawGeneratedEdges(spacingX, spacingY, padding);

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                Vector2 center = GetCellCenter(
                    x,
                    y,
                    spacingX,
                    spacingY,
                    padding
                );

                if (!IsRandomCandidateMode &&
                    mode == EditorMode.RandomGeneration)
                {
                    DrawGeneratedCell(center, radius, x, y);
                }
                else
                {
                    DrawCandidateCell(center, radius, x, y);
                }
            }
        }

        Handles.EndGUI();

        GUI.EndScrollView();

        EditorGUILayout.EndVertical();
    }

    // =========================================================
    // Candidate Edges
    // =========================================================

    private void DrawCandidateEdges(
        float spacingX,
        float spacingY,
        float padding)
    {
        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                Vector2Int current = new Vector2Int(x, y);

                Vector2 center = GetCellCenter(
                    x, y, spacingX, spacingY, padding
                );

                Vector2Int[] directions =
                    y % 2 == 0
                        ? HexMath.EvenRowDirs
                        : HexMath.OddRowDirs;

                foreach (Vector2Int dir in directions)
                {
                    Vector2Int next = current + dir;

                    if (!IsInsideGrid(next))
                        continue;

                    if (next.y < current.y ||
                        (next.y == current.y && next.x <= current.x))
                        continue;

                    Vector2 nextPosition = GetCellCenter(
                        next.x,
                        next.y,
                        spacingX,
                        spacingY,
                        padding
                    );

                    bool bothCandidates =
                        cells[x, y].candidate &&
                        cells[next.x, next.y].candidate;

                    bool selectedConnection =
                        bothCandidates &&
                        (IsSelectedCell(current) || IsSelectedCell(next));

                    if (selectedConnection)
                    {
                        Handles.color =
                            new Color(1f, 0.82f, 0.28f, 1f);

                        Handles.DrawAAPolyLine(4f, center, nextPosition);
                    }
                    else if (bothCandidates)
                    {
                        Handles.color =
                            new Color(0.35f, 0.85f, 0.65f, 0.9f);

                        Handles.DrawAAPolyLine(3f, center, nextPosition);
                    }
                    else
                    {
                        Handles.color =
                            new Color(0.40f, 0.44f, 0.53f, 0.25f);

                        Handles.DrawAAPolyLine(1.5f, center, nextPosition);
                    }
                }
            }
        }
    }

    // =========================================================
    // Generated Edges
    // =========================================================

    private void DrawGeneratedEdges(
        float spacingX,
        float spacingY,
        float padding)
    {
        foreach (Edge edge in generatedEdges)
        {
            if (!generatedNodes.ContainsKey(edge.a) ||
                !generatedNodes.ContainsKey(edge.b))
                continue;

            Vector2 a = GetGeneratedPosition(
                edge.a, spacingX, spacingY, padding
            );

            Vector2 b = GetGeneratedPosition(
                edge.b, spacingX, spacingY, padding
            );

            bool selected =
                IsSelectedCell(edge.a) ||
                IsSelectedCell(edge.b);

            Handles.color = selected
                ? new Color(1f, 0.82f, 0.28f, 1f)
                : new Color(0.72f, 0.75f, 0.82f, 0.9f);

            Handles.DrawAAPolyLine(selected ? 4f : 2f, a, b);
        }
    }

    // =========================================================
    // Candidate Cell
    // =========================================================

    private void DrawCandidateCell(
        Vector2 center,
        float radius,
        int x,
        int y)
    {
        CellData cell = cells[x, y];

        Handles.color = GetCellColor(cell);

        Handles.DrawSolidDisc(
            center,
            Vector3.forward,
            radius
        );

        Vector2Int coord = new Vector2Int(x, y);

        if (paintedCells.Contains(coord))
        {
            Handles.color = DrawingColor;

            Handles.DrawSolidDisc(
                center,
                Vector3.forward,
                radius * 0.78f
            );
        }

        bool selected = IsSelectedCell(coord);

        Handles.color = selected
            ? Color.white
            : new Color(0.58f, 0.62f, 0.70f);

        Handles.DrawWireDisc(
            center,
            Vector3.forward,
            radius
        );

        if (selected)
        {
            Handles.DrawWireDisc(
                center,
                Vector3.forward,
                radius + 3f
            );
        }

        string label = cell.startCandidate
            ? "START"
            : paintedCells.Contains(coord)
                ? "DRAW"
                : cell.candidate
                    ? "NODE"
                    : $"{x},{y}";

        DrawCellLabel(center, radius, label);

        HandleCellMouse(center, radius, x, y);
    }

    // =========================================================
    // Generated Cell
    // =========================================================

    private void DrawGeneratedCell(
        Vector2 center,
        float radius,
        int x,
        int y)
    {
        Vector2Int coord = new Vector2Int(x, y);

        if (!generatedNodes.TryGetValue(coord, out CellData cell))
            return;

        center += cell.offset;

        float nodeSize = radius * 1.1f;

        DrawNodeVisual(center, nodeSize, cell);

        bool selected = IsSelectedCell(coord);

        Rect nodeRect = new Rect(
            center.x - nodeSize,
            center.y - nodeSize,
            nodeSize * 2f,
            nodeSize * 2f
        );

        if (selected)
        {
            Handles.color = Color.white;

            Handles.DrawSolidRectangleWithOutline(
                nodeRect,
                new Color(0, 0, 0, 0),
                Color.white
            );

            Rect outerRect = new Rect(
                nodeRect.x - 3f,
                nodeRect.y - 3f,
                nodeRect.width + 6f,
                nodeRect.height + 6f
            );

            Handles.DrawSolidRectangleWithOutline(
                outerRect,
                new Color(0, 0, 0, 0),
                new Color(1f, 0.82f, 0.28f)
            );
        }

        HandleCellMouse(center, nodeSize, x, y);
    }

    // =========================================================
    // Node Visual
    // =========================================================

    private void DrawNodeVisual(
        Vector2 center,
        float size,
        CellData cell)
    {
        Texture preview = GetNodePreviewTexture(cell);

        Rect rect = new Rect(
            center.x - size,
            center.y - size,
            size * 2f,
            size * 2f
        );

        if (preview != null)
        {
            GUI.color = Color.white;

            GUI.DrawTexture(
                rect,
                preview,
                ScaleMode.ScaleToFit,
                true
            );
        }
        else
        {
            Handles.color = GetConfiguredNodeColor(
                GetHexNodeType(cell)
            );

            Handles.DrawSolidRectangleWithOutline(
                rect,
                Handles.color,
                Color.white
            );

            DrawCellLabel(
                center,
                size,
                cell.isStart ? "S" : GetNodeShortLabel(cell.type)
            );
        }
    }

    private Color GetConfiguredNodeColor(HexNode.NodeType type)
    {
        if (type == HexNode.NodeType.Start)
        {
            MapNodeData startData =
                mapNodeConfig != null
                    ? mapNodeConfig.GetMapNodeData(type)
                    : null;

            return startData != null
                ? startData.zone_color
                : StartColor;
        }

        if (mapNodeConfig == null ||
            mapNodeConfig.mapNodeDataList == null)
        {
            return GetNodeColor(
                type == HexNode.NodeType.Elite ? NodeType.Elite :
                type == HexNode.NodeType.Shop ? NodeType.Shop :
                type == HexNode.NodeType.Event ? NodeType.Event :
                type == HexNode.NodeType.Trap ? NodeType.Trap :
                type == HexNode.NodeType.Boss ? NodeType.Boss :
                NodeType.Normal
            );
        }

        MapNodeData data = mapNodeConfig.GetMapNodeData(type);

        return data != null
            ? data.zone_color
            : Color.white;
    }

    private Sprite GetZoneIcon(HexNode.ZoneType zone)
    {
        if (zoneNodeConfig == null ||
            zoneNodeConfig.zoneNodeDataList == null)
            return null;

        ZoneNodeData data =
            zoneNodeConfig.GetZoneNodeData(zone);

        return data != null
            ? data.zone_icon_sprite
            : null;
    }

    private void DrawSprite(Sprite sprite, Rect rect)
    {
        if (sprite == null || sprite.texture == null)
            return;

        Rect textureRect = sprite.textureRect;

        Rect uv = new Rect(
            textureRect.x / sprite.texture.width,
            textureRect.y / sprite.texture.height,
            textureRect.width / sprite.texture.width,
            textureRect.height / sprite.texture.height
        );

        GUI.color = Color.white;

        GUI.DrawTextureWithTexCoords(
            rect,
            sprite.texture,
            uv,
            true
        );
    }

    private HexNode.NodeType GetHexNodeType(CellData cell)
    {
        if (cell.isStart)
            return HexNode.NodeType.Start;

        switch (cell.type)
        {
            case NodeType.Normal: return HexNode.NodeType.Normal;
            case NodeType.Elite: return HexNode.NodeType.Elite;
            case NodeType.Shop: return HexNode.NodeType.Shop;
            case NodeType.Event: return HexNode.NodeType.Event;
            case NodeType.Trap: return HexNode.NodeType.Trap;
            case NodeType.Boss: return HexNode.NodeType.Boss;
            default: return HexNode.NodeType.Empty;
        }
    }

    private void DrawCellLabel(
        Vector2 center,
        float radius,
        string label)
    {
        Rect rect = new Rect(
            center.x - radius,
            center.y - radius,
            radius * 2f,
            radius * 2f
        );

        GUIStyle style = new GUIStyle(EditorStyles.boldLabel)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 9,
            normal = { textColor = Color.white }
        };

        GUI.Label(rect, label, style);
    }

    // =========================================================
    // Cell Mouse
    // =========================================================

    private void HandleCellMouse(
        Vector2 center,
        float radius,
        int x,
        int y)
    {
        Event e = Event.current;

        if (e.type != EventType.MouseDown &&
            e.type != EventType.MouseDrag)
            return;

        if (e.button != 0)
            return;

        Vector2 delta = e.mousePosition - center;

        if (delta.sqrMagnitude > radius * radius)
            return;

        if (IsRandomCandidateMode && drawingEnabled)
        {
            PaintCell(new Vector2Int(x, y));

            e.Use();
            return;
        }

        if (e.type == EventType.MouseDown)
        {
            HandleCellClick(x, y);

            e.Use();
            Repaint();
        }
    }

    // =========================================================
    // Inspector
    // =========================================================

    private void DrawInspectorPanel()
    {
        EditorGUILayout.BeginVertical(
            EditorStyles.helpBox,
            GUILayout.Width(245),
            GUILayout.ExpandHeight(true)
        );

        GUILayout.Label("Cell Inspector", EditorStyles.boldLabel);
        GUILayout.Space(8);

        if (!selectedCell.HasValue)
        {
            EditorGUILayout.HelpBox(
                "격자에서 노드를 선택하세요.",
                MessageType.Info
            );

            EditorGUILayout.EndVertical();
            return;
        }

        Vector2Int coord = selectedCell.Value;

        EditorGUILayout.LabelField(
            "Coordinate",
            $"{coord.x}, {coord.y}"
        );

        if (IsRandomCandidateMode)
        {
            CellData cell = cells[coord.x, coord.y];

            bool newCandidate = EditorGUILayout.Toggle(
                "Candidate Node",
                cell.candidate
            );

            if (newCandidate != cell.candidate)
            {
                if (newCandidate)
                {
                    cell.blockedCandidate = false;
                    cell.manualCandidate = true;
                }
                else
                {
                    cell.blockedCandidate = true;
                }

                RefreshCandidateState(cell);
            }

            if (cell.candidate)
            {
                bool newStart = EditorGUILayout.Toggle(
                    "Start Candidate",
                    cell.startCandidate
                );

                if (newStart)
                    SetStartCandidate(coord);

                cell.startCandidate = newStart;
            }
            else
            {
                cell.startCandidate = false;
            }

            EditorGUILayout.LabelField(
                "Horizontal",
                cell.horizontalCandidate ? "Enabled" : "Disabled"
            );

            EditorGUILayout.LabelField(
                "Vertical",
                cell.verticalCandidate ? "Enabled" : "Disabled"
            );

            EditorGUILayout.LabelField(
                "Diagonal",
                cell.diagonalCandidate ? "Enabled" : "Disabled"
            );

            EditorGUILayout.LabelField(
                "Shape",
                cell.shapeCandidate ? "Enabled" : "Disabled"
            );

            EditorGUILayout.LabelField(
                "Blocked",
                cell.blockedCandidate ? "Yes" : "No"
            );
        }
        else if (mode == EditorMode.RandomGeneration)
        {
            if (generatedNodes.TryGetValue(coord, out CellData cell))
            {
                EditorGUILayout.LabelField(
                    "Node Type",
                    cell.isStart ? "Start" : cell.type.ToString()
                );

                EditorGUILayout.LabelField("Distance", cell.distance.ToString());
                EditorGUILayout.LabelField("Zone", cell.zone.ToString());

                EditorGUILayout.LabelField(
                    "Position",
                    (cell.offset + HexMath.HexToUI(
                        coord.x,
                        coord.y,
                        hexSize
                    )).ToString()
                );

                Sprite zoneIcon = GetZoneIcon(cell.zone);

                if (zoneIcon != null)
                {
                    GUILayout.Space(8);
                    GUILayout.Label("Zone Icon");

                    Rect rect = GUILayoutUtility.GetRect(
                        64,
                        64,
                        GUILayout.Width(64),
                        GUILayout.Height(64)
                    );

                    DrawSprite(zoneIcon, rect);
                }
            }
        }
        else if (mode == EditorMode.FixedMap)
        {
            CellData fixedCell = cells[coord.x, coord.y];

            if (fixedCell.hasNode)
            {
                fixedCell.type = (NodeType)EditorGUILayout.EnumPopup(
                    "Node Type",
                    fixedCell.type
                );

                if (GUILayout.Button("Set as Start"))
                    SetFixedStart(coord);

                if (GUILayout.Button("Remove Node"))
                {
                    fixedCell.hasNode = false;
                    fixedCell.isStart = false;
                }
            }
            else
            {
                if (GUILayout.Button("Create Node"))
                {
                    fixedCell.hasNode = true;
                    fixedCell.type = NodeType.Normal;
                }
            }
        }

        EditorGUILayout.EndVertical();
    }

    // =========================================================
    // Click
    // =========================================================

    private void HandleCellClick(int x, int y)
    {
        Vector2Int coord = new Vector2Int(x, y);

        if (IsRandomCandidateMode)
        {
            CellData cell = cells[x, y];

            if (cell.candidate)
                cell.blockedCandidate = true;
            else
            {
                cell.blockedCandidate = false;
                cell.manualCandidate = true;
            }

            RefreshCandidateState(cell);

            SyncTargetNodeCount();
        }
        else if (mode == EditorMode.FixedMap)
        {
            CellData cell = cells[x, y];

            if (!cell.hasNode)
            {
                cell.hasNode = true;
                cell.type = NodeType.Normal;
            }
        }

        selectedCell = coord;

        Repaint();
    }

    private void SetStartCandidate(Vector2Int coord)
    {
        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
                cells[x, y].startCandidate = false;
        }

        CellData target = cells[coord.x, coord.y];

        target.blockedCandidate = false;
        target.manualCandidate = true;

        RefreshCandidateState(target);

        target.startCandidate = true;
    }

    private void SetFixedStart(Vector2Int coord)
    {
        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
                cells[x, y].isStart = false;
        }

        cells[coord.x, coord.y].isStart = true;
    }

    // =========================================================
    // Generate Map
    // =========================================================

    private void GenerateRandomMap()
    {
        activeCoords.Clear();
        generatedNodes.Clear();
        generatedEdges.Clear();

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                CellData cell = cells[x, y];

                RefreshCandidateState(cell);

                if (cell.candidate)
                    activeCoords.Add(new Vector2Int(x, y));

                cell.hasNode = false;
                cell.isStart = false;
            }
        }

        if (activeCoords.Count < targetNodeCount)
        {
            EditorUtility.DisplayDialog(
                "Generate Failed",
                $"후보 노드가 부족합니다.\n" +
                $"후보: {activeCoords.Count}\n" +
                $"목표: {targetNodeCount}",
                "OK"
            );

            return;
        }

        if (bossCount > targetNodeCount - 1 ||
            shopCount + normalBattleCount +
            eliteBattleCount + obstacleCount > targetNodeCount - 1)
        {
            EditorUtility.DisplayDialog(
                "Generate Failed",
                "노드 종류별 개수의 합이 생성 가능한 노드 수를 초과합니다.",
                "OK"
            );

            return;
        }

        GameObject temporaryObject = null;

        HexMapGenerator previousInstance =
            HexMapGenerator.Instance;

        try
        {
            temporaryObject = new GameObject(
                "TemporaryHexMapGenerator"
            );

            temporaryObject.hideFlags = HideFlags.HideAndDontSave;

            HexMapGenerator generator =
                temporaryObject.AddComponent<HexMapGenerator>();

            generator.hexSize = hexSize;

            generator.useRandomOffset = useRandomOffset;
            generator.randomOffsetPower = randomOffsetPower;

            generator.targetNodeCount = targetNodeCount;
            generator.extraEdgeCount = extraEdgeCount;

            generator.lessLenFromBoss = lessLenFromBoss;
            generator.lessLenEliteBattle = lessLenEliteBattle;
            generator.lessLenShop = lessLenShop;
            generator.minShopDistance = minShopDistance;

            generator.normalBattleCount = normalBattleCount;
            generator.eliteBattleCount = eliteBattleCount;
            generator.bossCount = bossCount;
            generator.shopCount = shopCount;
            generator.obstacleCount = obstacleCount;

            StringBuilder maskBuilder = new StringBuilder();

            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                    maskBuilder.Append(cells[x, y].candidate ? '1' : '0');

                if (y < gridHeight - 1)
                    maskBuilder.Append('\n');
            }

            generator.mask = maskBuilder.ToString();

            generator.startCandidates = new List<Vector2Int>();

            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    if (cells[x, y].startCandidate)
                        generator.startCandidates.Add(new Vector2Int(x, y));
                }
            }

            bool success = generator.GenerateMapForEditor();

            if (!success)
            {
                EditorUtility.DisplayDialog(
                    "Generate Failed",
                    "실제 HexMapGenerator에서 맵 생성에 실패했습니다.\n\n" +
                    "후보 노드 수, 시작 후보, 노드 개수 및 거리 조건을 확인해주세요.",
                    "OK"
                );

                return;
            }

            Dictionary<Vector2Int, HexNode> sourceNodes =
                generator.nodes;

            if (sourceNodes == null || sourceNodes.Count == 0)
                throw new Exception("HexMapGenerator의 생성 결과가 비어 있습니다.");

            startCoord = generator.EditorStartCoord;

            foreach (KeyValuePair<Vector2Int, HexNode> pair in sourceNodes)
            {
                Vector2Int coord = pair.Key;
                HexNode source = pair.Value;

                if (!IsInsideGrid(coord))
                    continue;

                bool isStart =
                    coord == startCoord ||
                    source.type == HexNode.NodeType.Start;

                NodeType convertedType =
                    ConvertNodeType(source.type);

                CellData node = new CellData
                {
                    x = coord.x,
                    y = coord.y,

                    candidate = true,

                    manualCandidate = cells[coord.x, coord.y].manualCandidate,
                    horizontalCandidate = cells[coord.x, coord.y].horizontalCandidate,
                    verticalCandidate = cells[coord.x, coord.y].verticalCandidate,
                    diagonalCandidate = cells[coord.x, coord.y].diagonalCandidate,
                    shapeCandidate = cells[coord.x, coord.y].shapeCandidate,

                    blockedCandidate = cells[coord.x, coord.y].blockedCandidate,

                    hasNode = true,
                    startCandidate = cells[coord.x, coord.y].startCandidate,
                    isStart = isStart,

                    type = convertedType,
                    zone = source.zone,

                    distance = source.distance,
                    offset = source.uiPos - source.originalPos
                };

                generatedNodes[coord] = node;

                CellData targetCell = cells[coord.x, coord.y];

                targetCell.hasNode = true;
                targetCell.isStart = isStart;
                targetCell.type = convertedType;
                targetCell.zone = source.zone;
                targetCell.distance = source.distance;
                targetCell.offset = node.offset;
            }

            foreach (KeyValuePair<Vector2Int, HexNode> pair in sourceNodes)
            {
                HexNode source = pair.Value;

                if (source.links == null)
                    continue;

                foreach (HexNode linkedNode in source.links)
                {
                    if (linkedNode == null)
                        continue;

                    Vector2Int a = source.coord;
                    Vector2Int b = linkedNode.coord;

                    if (!generatedNodes.ContainsKey(a) ||
                        !generatedNodes.ContainsKey(b))
                        continue;

                    generatedEdges.Add(new Edge(a, b));
                }
            }

            if (generatedNodes.Count == 0)
                throw new Exception("생성된 노드를 에디터 데이터로 변환하지 못했습니다.");

            randomMapGenerated = true;
            lastGeneratedNodeCount = generatedNodes.Count;
            selectedCell = startCoord;

            Repaint();
        }
        catch (Exception e)
        {
            generatedNodes.Clear();
            generatedEdges.Clear();

            randomMapGenerated = false;
            lastGeneratedNodeCount = 0;

            Debug.LogException(e);

            EditorUtility.DisplayDialog(
                "Generate Failed",
                "맵 생성 또는 결과 변환 중 오류가 발생했습니다.\n\n" +
                e.Message,
                "OK"
            );
        }
        finally
        {
            HexMapGenerator.Instance = previousInstance;

            if (temporaryObject != null)
                DestroyImmediate(temporaryObject);
        }
    }

    // =========================================================
    // Clear
    // =========================================================

    private void ClearGeneratedMap()
    {
        generatedNodes.Clear();
        generatedEdges.Clear();

        randomMapGenerated = false;
        lastGeneratedNodeCount = 0;

        selectedCell = null;

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                cells[x, y].hasNode = false;
                cells[x, y].isStart = false;
                cells[x, y].distance = 0;
                cells[x, y].offset = Vector2.zero;
            }
        }

        Repaint();
    }

    private void ClearAllCandidates()
    {
        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                CellData cell = cells[x, y];

                cell.manualCandidate = false;
                cell.horizontalCandidate = false;
                cell.verticalCandidate = false;
                cell.diagonalCandidate = false;
                cell.shapeCandidate = false;
                cell.blockedCandidate = false;

                cell.candidate = false;
                cell.startCandidate = false;

                cell.hasNode = false;
                cell.isStart = false;
            }
        }

        generatedNodes.Clear();
        generatedEdges.Clear();
        activeCoords.Clear();

        paintedCells.Clear();
        lastPaintedCell = null;
        selectedShapePreset = ShapePreset.None;

        randomMapGenerated = false;
        lastGeneratedNodeCount = 0;

        selectedCell = null;

        Repaint();

        SyncTargetNodeCount();
    }

    private void ClearAllNodes()
    {
        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                cells[x, y].hasNode = false;
                cells[x, y].isStart = false;
            }
        }

        selectedCell = null;
        Repaint();
    }

    private void SelectAllCandidates()
    {
        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                CellData cell = cells[x, y];

                cell.blockedCandidate = false;
                cell.manualCandidate = true;

                RefreshCandidateState(cell);
            }
        }

        Repaint();
        SyncTargetNodeCount();
    }

    // =========================================================
    // Grid
    // =========================================================

    private void CreateGrid(int width, int height)
    {
        gridWidth = Mathf.Clamp(width, 1, 40);
        gridHeight = Mathf.Clamp(height, 1, 40);

        cells = new CellData[gridWidth, gridHeight];

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                cells[x, y] = new CellData
                {
                    x = x,
                    y = y,

                    candidate = false,

                    manualCandidate = false,
                    horizontalCandidate = false,
                    verticalCandidate = false,
                    diagonalCandidate = false,
                    shapeCandidate = false,

                    blockedCandidate = false,

                    hasNode = false,
                    startCandidate = false,
                    isStart = false,

                    type = NodeType.Normal,
                    zone = HexNode.ZoneType.Street
                };
            }
        }

        generatedNodes.Clear();
        generatedEdges.Clear();
        activeCoords.Clear();

        paintedCells.Clear();
        lastPaintedCell = null;

        randomMapGenerated = false;
        lastGeneratedNodeCount = 0;

        selectedCell = null;
        selectedShapePreset = ShapePreset.None;

        gridScroll = Vector2.zero;

        Repaint();
    }

    private bool IsInsideGrid(Vector2Int coord)
    {
        return coord.x >= 0 &&
               coord.x < gridWidth &&
               coord.y >= 0 &&
               coord.y < gridHeight;
    }

    private bool IsSelectedCell(Vector2Int coord)
    {
        return selectedCell.HasValue &&
               selectedCell.Value == coord;
    }

    private Vector2 GetCellCenter(
        int x,
        int y,
        float spacingX,
        float spacingY,
        float padding)
    {
        float offsetX = y % 2 == 0
            ? 0f
            : spacingX * 0.5f;

        return new Vector2(
            padding + x * spacingX + offsetX,
            padding + y * spacingY
        );
    }

    private Vector2 GetGeneratedPosition(
        Vector2Int coord,
        float spacingX,
        float spacingY,
        float padding)
    {
        Vector2 basePosition = GetCellCenter(
            coord.x,
            coord.y,
            spacingX,
            spacingY,
            padding
        );

        if (generatedNodes.TryGetValue(coord, out CellData node))
            return basePosition + node.offset;

        return basePosition;
    }

    // =========================================================
    // Count
    // =========================================================

    private int CountCandidates()
    {
        int count = 0;

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                if (cells[x, y].candidate)
                    count++;
            }
        }

        return count;
    }

    private int CountStartCandidates()
    {
        int count = 0;

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                if (cells[x, y].startCandidate)
                    count++;
            }
        }

        return count;
    }

    // =========================================================
    // Color
    // =========================================================

    private Color GetCellColor(CellData cell)
    {
        if (cell.startCandidate)
            return StartCandidateColor;

        if (cell.candidate)
            return CandidateColor;

        return EmptyColor;
    }

    private static Color GetNodeColor(NodeType type)
    {
        switch (type)
        {
            case NodeType.Normal:
                return new Color(0.78f, 0.25f, 0.29f);

            case NodeType.Elite:
                return new Color(0.55f, 0.32f, 0.88f);

            case NodeType.Shop:
                return new Color(0.25f, 0.5f, 0.9f);

            case NodeType.Event:
                return new Color(0.9f, 0.55f, 0.2f);

            case NodeType.Trap:
                return new Color(0.65f, 0.35f, 0.18f);

            case NodeType.Boss:
                return new Color(0.9f, 0.12f, 0.16f);

            default:
                return EmptyColor;
        }
    }

    private static string GetNodeShortLabel(NodeType type)
    {
        switch (type)
        {
            case NodeType.Normal: return "N";
            case NodeType.Elite: return "E";
            case NodeType.Shop: return "$";
            case NodeType.Event: return "?";
            case NodeType.Trap: return "!";
            case NodeType.Boss: return "B";
            default: return "?";
        }
    }

    // =========================================================
    // Status
    // =========================================================

    private void DrawStatusBar()
    {
        EditorGUILayout.BeginHorizontal(
            EditorStyles.toolbar,
            GUILayout.Height(25)
        );

        GUILayout.Label($"Grid: {gridWidth} × {gridHeight}");

        GUILayout.Space(15);

        GUILayout.Label(
            IsRandomCandidateMode
                ? $"Candidates: {CountCandidates()} / Target: {targetNodeCount}"
                : $"Nodes: {generatedNodes.Count} / Target: {targetNodeCount}"
        );

        GUILayout.FlexibleSpace();

        GUILayout.Label(
            IsRandomCandidateMode
                ? "Candidate Setup"
                : "Generated Map Preview"
        );

        EditorGUILayout.EndHorizontal();
    }

    private static void DrawSectionTitle(string title)
    {
        GUILayout.Space(8);
        GUILayout.Label(title, EditorStyles.boldLabel);
    }

    private NodeType ConvertNodeType(HexNode.NodeType type)
    {
        switch (type)
        {
            case HexNode.NodeType.Normal: return NodeType.Normal;
            case HexNode.NodeType.Elite: return NodeType.Elite;
            case HexNode.NodeType.Shop: return NodeType.Shop;
            case HexNode.NodeType.Event: return NodeType.Event;
            case HexNode.NodeType.Trap: return NodeType.Trap;
            case HexNode.NodeType.Boss: return NodeType.Boss;
            case HexNode.NodeType.Start: return NodeType.Normal;
            default: return NodeType.Normal;
        }
    }

    // =========================================================
    // JSON Export
    // =========================================================

    private void ExportMap()
    {
        MapFile file = new MapFile
        {
            width = gridWidth,
            height = gridHeight,

            randomMapGenerated = randomMapGenerated,
            startCoord = startCoord,

            cells = new List<CellData>(),
            edges = new List<EdgeData>()
        };

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                CellData c = cells[x, y];

                file.cells.Add(new CellData
                {
                    x = c.x,
                    y = c.y,

                    candidate = c.candidate,

                    manualCandidate = c.manualCandidate,
                    horizontalCandidate = c.horizontalCandidate,
                    verticalCandidate = c.verticalCandidate,
                    diagonalCandidate = c.diagonalCandidate,
                    shapeCandidate = c.shapeCandidate,

                    blockedCandidate = c.blockedCandidate,

                    hasNode = c.hasNode,

                    startCandidate = c.startCandidate,
                    isStart = c.isStart,

                    type = c.type,
                    zone = c.zone,

                    distance = c.distance,
                    offset = c.offset
                });
            }
        }

        foreach (Edge edge in generatedEdges)
        {
            file.edges.Add(new EdgeData
            {
                a = edge.a,
                b = edge.b
            });
        }

        string path = EditorUtility.SaveFilePanel(
            "Export Hex Map",
            Application.dataPath,
            "HexMap.json",
            "json"
        );

        if (string.IsNullOrEmpty(path))
            return;

        File.WriteAllText(
            path,
            JsonUtility.ToJson(file, true)
        );

        lastFilePath = path;

        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "Export Complete",
            "맵 데이터를 저장했습니다.",
            "OK"
        );
    }

    // =========================================================
    // JSON Import
    // =========================================================

    private void LoadMap()
    {
        string path = EditorUtility.OpenFilePanel(
            "Import Hex Map",
            Application.dataPath,
            "json"
        );

        if (string.IsNullOrEmpty(path))
            return;

        try
        {
            MapFile file = JsonUtility.FromJson<MapFile>(
                File.ReadAllText(path)
            );

            if (file == null ||
                file.width < 1 ||
                file.height < 1 ||
                file.width > 40 ||
                file.height > 40)
            {
                throw new Exception("잘못된 맵 파일입니다.");
            }

            CreateGrid(file.width, file.height);

            if (file.cells != null)
            {
                foreach (CellData saved in file.cells)
                {
                    Vector2Int coord =
                        new Vector2Int(saved.x, saved.y);

                    if (!IsInsideGrid(coord))
                        continue;

                    // 이전 JSON 호환:
                    // 출처 데이터가 없는 기존 후보는 수동 후보로 처리한다.
                    if (saved.candidate &&
                        !saved.manualCandidate &&
                        !saved.horizontalCandidate &&
                        !saved.verticalCandidate &&
                        !saved.diagonalCandidate &&
                        !saved.shapeCandidate)
                    {
                        saved.manualCandidate = true;
                    }

                    RefreshCandidateState(saved);

                    cells[saved.x, saved.y] = saved;
                }
            }

            RefreshAllCandidateStates();

            randomMapGenerated = file.randomMapGenerated;
            startCoord = file.startCoord;

            generatedNodes.Clear();
            generatedEdges.Clear();
            activeCoords.Clear();

            if (randomMapGenerated)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    for (int x = 0; x < gridWidth; x++)
                    {
                        CellData cell = cells[x, y];

                        if (cell.candidate)
                            activeCoords.Add(new Vector2Int(x, y));

                        if (cell.hasNode)
                            generatedNodes[new Vector2Int(x, y)] = cell;
                    }
                }

                if (file.edges != null)
                {
                    foreach (EdgeData edge in file.edges)
                    {
                        if (!generatedNodes.ContainsKey(edge.a) ||
                            !generatedNodes.ContainsKey(edge.b))
                            continue;

                        generatedEdges.Add(new Edge(edge.a, edge.b));
                    }
                }
            }

            lastGeneratedNodeCount = generatedNodes.Count;

            selectedCell = randomMapGenerated
                ? (Vector2Int?)startCoord
                : null;

            lastFilePath = path;

            paintedCells.Clear();
            lastPaintedCell = null;

            Repaint();
        }
        catch (Exception e)
        {
            EditorUtility.DisplayDialog(
                "Import Failed",
                e.Message,
                "OK"
            );
        }
    }

    private Vector2 TransformShapePoint(Vector2 point)
    {
        if (mirrorHorizontal)
            point.x = 1f - point.x;

        if (mirrorVertical)
            point.y = 1f - point.y;

        return point;
    }

    private Vector2 ToPhysical(
        Vector2 normalized,
        float width,
        float height)
    {
        return new Vector2(
            normalized.x * width,
            normalized.y * height
        );
    }

    private void SyncTargetNodeCount()
    {
        if (mode != EditorMode.RandomGeneration)
            return;

        targetNodeCount = CountCandidates();

        targetNodeCount = Mathf.Max(1, targetNodeCount);
    }
}

