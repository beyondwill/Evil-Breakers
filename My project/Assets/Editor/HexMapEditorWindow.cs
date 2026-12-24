
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HexMapEditorWindow : EditorWindow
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

    [Serializable]
    private class CellData
    {
        public int x;
        public int y;

        public bool candidate;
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
    private int gridHeight = 5;
    private float cellSize = 62f;

    private CellData[,] cells;

    private Vector2 gridScroll;
    private Vector2 settingsScroll;

    private Vector2Int? selectedCell;

    private bool randomMapGenerated;
    private string lastFilePath = "";

    private bool IsRandomCandidateMode =>
        mode == EditorMode.RandomGeneration && !randomMapGenerated;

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

    // =========================================================
    // Preview Node Configuration
    // =========================================================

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

    // =========================================================
    // Preview Appearance
    // =========================================================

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

    // =========================================================
    // Preview Texture
    // =========================================================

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

    // =========================================================
    // Toolbar
    // =========================================================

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
        {
            if (EditorUtility.DisplayDialog(
                "Resize Grid",
                "격자 크기를 변경하면 후보 데이터가 초기화됩니다.",
                "Resize",
                "Cancel"))
            {
                CreateGrid(newWidth, newHeight);
            }
        }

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

        lessLenFromBoss = EditorGUILayout.IntField(
            "Boss Distance",
            lessLenFromBoss
        );

        lessLenEliteBattle = EditorGUILayout.IntField(
            "Elite Min Distance",
            lessLenEliteBattle
        );

        lessLenShop = EditorGUILayout.IntField(
            "Shop Min Distance",
            lessLenShop
        );

        minShopDistance = EditorGUILayout.IntField(
            "Shop Separation",
            minShopDistance
        );

        lessLenFromBoss = Mathf.Max(0, lessLenFromBoss);
        lessLenEliteBattle = Mathf.Max(0, lessLenEliteBattle);
        lessLenShop = Mathf.Max(0, lessLenShop);
        minShopDistance = Mathf.Max(0, minShopDistance);

        EditorGUILayout.Space(12);

        DrawSectionTitle("Node Counts");

        normalBattleCount = EditorGUILayout.IntField(
            "Normal Battle",
            normalBattleCount
        );

        eliteBattleCount = EditorGUILayout.IntField(
            "Elite Battle",
            eliteBattleCount
        );

        bossCount = EditorGUILayout.IntField("Boss", bossCount);
        shopCount = EditorGUILayout.IntField("Shop", shopCount);
        obstacleCount = EditorGUILayout.IntField("Obstacle", obstacleCount);

        normalBattleCount = Mathf.Max(0, normalBattleCount);
        eliteBattleCount = Mathf.Max(0, eliteBattleCount);
        bossCount = Mathf.Max(0, bossCount);
        shopCount = Mathf.Max(0, shopCount);
        obstacleCount = Mathf.Max(0, obstacleCount);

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
                ? "Blue: Candidate | Green: Start Candidate | Green Line: Available Path"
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

                        Handles.DrawAAPolyLine(
                            4f,
                            center,
                            nextPosition
                        );
                    }
                    else if (bothCandidates)
                    {
                        Handles.color =
                            new Color(0.35f, 0.85f, 0.65f, 0.9f);

                        Handles.DrawAAPolyLine(
                            3f,
                            center,
                            nextPosition
                        );
                    }
                    else
                    {
                        Handles.color =
                            new Color(0.40f, 0.44f, 0.53f, 0.25f);

                        Handles.DrawAAPolyLine(
                            1.5f,
                            center,
                            nextPosition
                        );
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
                edge.a,
                spacingX,
                spacingY,
                padding
            );

            Vector2 b = GetGeneratedPosition(
                edge.b,
                spacingX,
                spacingY,
                padding
            );

            bool selected =
                IsSelectedCell(edge.a) ||
                IsSelectedCell(edge.b);

            Handles.color = selected
                ? new Color(1f, 0.82f, 0.28f, 1f)
                : new Color(0.72f, 0.75f, 0.82f, 0.9f);

            Handles.DrawAAPolyLine(
                selected ? 4f : 2f,
                a,
                b
            );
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

        bool selected = IsSelectedCell(new Vector2Int(x, y));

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
            case NodeType.Normal:
                return HexNode.NodeType.Normal;

            case NodeType.Elite:
                return HexNode.NodeType.Elite;

            case NodeType.Shop:
                return HexNode.NodeType.Shop;

            case NodeType.Event:
                return HexNode.NodeType.Event;

            case NodeType.Trap:
                return HexNode.NodeType.Trap;

            case NodeType.Boss:
                return HexNode.NodeType.Boss;

            default:
                return HexNode.NodeType.Empty;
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

    private void HandleCellMouse(
        Vector2 center,
        float radius,
        int x,
        int y)
    {
        Event e = Event.current;

        if (e.type != EventType.MouseDown || e.button != 0)
            return;

        Vector2 delta = e.mousePosition - center;

        if (delta.sqrMagnitude > radius * radius)
            return;

        HandleCellClick(x, y);

        e.Use();
        Repaint();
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

            cell.candidate = EditorGUILayout.Toggle(
                "Candidate Node",
                cell.candidate
            );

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
        }
        else if (mode == EditorMode.RandomGeneration)
        {
            if (generatedNodes.TryGetValue(coord, out CellData cell))
            {
                EditorGUILayout.LabelField(
                    "Node Type",
                    cell.isStart ? "Start" : cell.type.ToString()
                );

                EditorGUILayout.LabelField(
                    "Distance",
                    cell.distance.ToString()
                );

                EditorGUILayout.LabelField(
                    "Zone",
                    cell.zone.ToString()
                );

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

            cell.candidate = !cell.candidate;

            if (!cell.candidate)
                cell.startCandidate = false;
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

        cells[coord.x, coord.y].candidate = true;
        cells[coord.x, coord.y].startCandidate = true;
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
    // Generate Map - Actual HexMapGenerator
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
            // -------------------------------------------------
            // 임시 Generator 생성
            // -------------------------------------------------

            temporaryObject = new GameObject(
                "TemporaryHexMapGenerator"
            );

            temporaryObject.hideFlags = HideFlags.HideAndDontSave;

            HexMapGenerator generator =
                temporaryObject.AddComponent<HexMapGenerator>();

            // -------------------------------------------------
            // Generator Settings
            // -------------------------------------------------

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

            // -------------------------------------------------
            // Candidate Mask
            // -------------------------------------------------

            StringBuilder maskBuilder = new StringBuilder();

            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    maskBuilder.Append(
                        cells[x, y].candidate ? '1' : '0'
                    );
                }

                if (y < gridHeight - 1)
                    maskBuilder.Append('\n');
            }

            generator.mask = maskBuilder.ToString();

            // -------------------------------------------------
            // Start Candidates
            // -------------------------------------------------

            generator.startCandidates = new List<Vector2Int>();

            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    if (cells[x, y].startCandidate)
                    {
                        generator.startCandidates.Add(
                            new Vector2Int(x, y)
                        );
                    }
                }
            }

            // -------------------------------------------------
            // Generate
            // 기존 HexMapGenerator 알고리즘만 사용
            // -------------------------------------------------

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

            // -------------------------------------------------
            // Generated Nodes
            // Reflection 없이 public nodes 직접 사용
            // -------------------------------------------------

            Dictionary<Vector2Int, HexNode> sourceNodes =
                generator.nodes;

            if (sourceNodes == null || sourceNodes.Count == 0)
            {
                throw new Exception(
                    "HexMapGenerator의 생성 결과가 비어 있습니다."
                );
            }

            // -------------------------------------------------
            // Start Coordinate
            // -------------------------------------------------

            startCoord = generator.EditorStartCoord;

            // -------------------------------------------------
            // Convert Nodes
            // -------------------------------------------------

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
                    hasNode = true,

                    startCandidate =
                        cells[coord.x, coord.y].startCandidate,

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

            // -------------------------------------------------
            // Convert Connections
            // HexMapGenerator의 실제 links 사용
            // -------------------------------------------------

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

            // -------------------------------------------------
            // Finalize
            // -------------------------------------------------

            if (generatedNodes.Count == 0)
            {
                throw new Exception(
                    "생성된 노드를 에디터 데이터로 변환하지 못했습니다."
                );
            }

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
            // 임시 Generator가 변경한 싱글톤 복원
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
                cells[x, y].candidate = false;
                cells[x, y].startCandidate = false;
                cells[x, y].hasNode = false;
                cells[x, y].isStart = false;
            }
        }

        generatedNodes.Clear();
        generatedEdges.Clear();
        activeCoords.Clear();

        randomMapGenerated = false;
        lastGeneratedNodeCount = 0;

        selectedCell = null;

        Repaint();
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
                cells[x, y].candidate = true;
        }

        Repaint();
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

        randomMapGenerated = false;
        lastGeneratedNodeCount = 0;

        selectedCell = null;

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
            case HexNode.NodeType.Normal:
                return NodeType.Normal;

            case HexNode.NodeType.Elite:
                return NodeType.Elite;

            case HexNode.NodeType.Shop:
                return NodeType.Shop;

            case HexNode.NodeType.Event:
                return NodeType.Event;

            case HexNode.NodeType.Trap:
                return NodeType.Trap;

            case HexNode.NodeType.Boss:
                return NodeType.Boss;

            case HexNode.NodeType.Start:
                return NodeType.Normal;

            default:
                return NodeType.Normal;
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

                    cells[saved.x, saved.y] = saved;
                }
            }

            // -------------------------------------------------
            // Generated Map 복원
            // -------------------------------------------------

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
                        {
                            generatedNodes[
                                new Vector2Int(x, y)
                            ] = cell;
                        }
                    }
                }

                if (file.edges != null)
                {
                    foreach (EdgeData edge in file.edges)
                    {
                        if (!generatedNodes.ContainsKey(edge.a) ||
                            !generatedNodes.ContainsKey(edge.b))
                            continue;

                        generatedEdges.Add(
                            new Edge(edge.a, edge.b)
                        );
                    }
                }
            }

            lastGeneratedNodeCount = generatedNodes.Count;

            selectedCell = randomMapGenerated
                ? (Vector2Int?)startCoord
                : null;

            lastFilePath = path;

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
}
