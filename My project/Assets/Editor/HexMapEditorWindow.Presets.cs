
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public partial class HexMapEditorWindow
{
    // =========================================================
    // Preset Data
    // =========================================================

    [Serializable]
    private class MapPresetCollection
    {
        public int selectedIndex;
        public List<MapPresetEntry> presets = new List<MapPresetEntry>();
    }

    [Serializable]
    private class MapPresetEntry
    {
        public string mapName;
        public MapPresetSnapshot data;
    }

    [Serializable]
    private class MapPresetSnapshot
    {
        // Grid
        public int gridWidth;
        public int gridHeight;
        public float cellSize;

        // Mode
        public EditorMode mode;
        public bool randomMapGenerated;

        // Shape
        public int presetThickness;
        public bool mirrorHorizontal;
        public bool mirrorVertical;
        public ShapePreset selectedShapePreset;

        // Drawing
        public bool drawingEnabled;
        public DrawingMode drawingMode;
        public List<Vector2Int> paintedCells = new List<Vector2Int>();

        // Generator Settings
        public float hexSize;

        public bool useRandomOffset;
        public float randomOffsetPower;

        public int targetNodeCount;
        public int extraEdgeCount;

        public int lessLenFromBoss;
        public int lessLenEliteBattle;
        public int lessLenShop;
        public int minShopDistance;

        public int normalBattleCount;
        public int eliteBattleCount;
        public int bossCount;
        public int shopCount;
        public int obstacleCount;

        // Generated Data
        public Vector2Int startCoord;
        public int lastGeneratedNodeCount;

        public bool hasSelectedCell;
        public Vector2Int selectedCell;

        // Cells / Edges
        public List<CellData> cells = new List<CellData>();
        public List<EdgeData> edges = new List<EdgeData>();
    }

    // =========================================================
    // Preset State
    // =========================================================

    private MapPresetCollection presetCollection =
        new MapPresetCollection();

    private int selectedPresetIndex;

    private string presetSavePath =>
        Path.GetFullPath(
            Path.Combine(
                Application.dataPath,
                "../Library/HexMapEditorPresets.json"
            )
        );

    // =========================================================
    // Load / Save
    // =========================================================

    private void LoadMapPresets()
    {
        try
        {
            if (File.Exists(presetSavePath))
            {
                string json = File.ReadAllText(presetSavePath);

                presetCollection =
                    JsonUtility.FromJson<MapPresetCollection>(json);
            }
        }
        catch (Exception e)
        {
            Debug.LogError(
                "맵 프리셋을 불러오지 못했습니다.\n" + e
            );
        }

        if (presetCollection == null)
            presetCollection = new MapPresetCollection();

        if (presetCollection.presets == null)
            presetCollection.presets = new List<MapPresetEntry>();

        // 처음 실행한 경우 기본 맵 3개 생성
        if (presetCollection.presets.Count == 0)
        {
            for (int i = 0; i < 3; i++)
            {
                presetCollection.presets.Add(
                    new MapPresetEntry
                    {
                        mapName = $"맵{i + 1}",
                        data = CaptureCurrentPreset()
                    }
                );
            }
        }

        selectedPresetIndex = Mathf.Clamp(
            presetCollection.selectedIndex,
            0,
            presetCollection.presets.Count - 1
        );

        RestorePreset(
            presetCollection.presets[selectedPresetIndex].data
        );

        SaveMapPresets();
    }

    private void SaveMapPresets()
    {
        if (presetCollection == null)
            return;

        try
        {
            presetCollection.selectedIndex = selectedPresetIndex;

            string directory = Path.GetDirectoryName(presetSavePath);

            if (!Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            string json = JsonUtility.ToJson(
                presetCollection,
                true
            );

            File.WriteAllText(presetSavePath, json);
        }
        catch (Exception e)
        {
            Debug.LogError(
                "맵 프리셋 저장 실패\n" + e
            );
        }
    }

    // =========================================================
    // Preset UI
    // =========================================================

    private void DrawMapPresetPanel()
    {
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        EditorGUILayout.BeginHorizontal();

        GUILayout.Label(
            "MAP PRESETS",
            EditorStyles.boldLabel
        );

        GUILayout.FlexibleSpace();

        GUILayout.Label(
            $"{selectedPresetIndex + 1} / {presetCollection.presets.Count}",
            EditorStyles.miniLabel
        );

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(5);

        EditorGUILayout.BeginHorizontal();

        for (int i = 0; i < presetCollection.presets.Count; i++)
        {
            int index = i;

            MapPresetEntry preset = presetCollection.presets[i];

            bool selected = selectedPresetIndex == index;

            Color previousColor = GUI.backgroundColor;

            GUI.backgroundColor = selected
                ? new Color(0.35f, 0.65f, 0.9f)
                : new Color(0.75f, 0.75f, 0.75f);

            if (GUILayout.Button(
                preset.mapName,
                GUILayout.Height(30)))
            {
                SwitchPreset(index);
            }

            GUI.backgroundColor = previousColor;
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(5);

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("+ 추가", GUILayout.Height(25)))
        {
            AddPreset();
        }

        if (GUILayout.Button("이름 변경", GUILayout.Height(25)))
        {
            RenamePreset();
        }

        using (new EditorGUI.DisabledScope(
            presetCollection.presets.Count <= 1))
        {
            if (GUILayout.Button("삭제", GUILayout.Height(25)))
            {
                DeletePreset();
            }
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(5);

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button(
            "현재 맵 저장",
            GUILayout.Height(28)))
        {
            SaveCurrentPreset();
        }

        if (GUILayout.Button(
            "전체 맵 CSV 내보내기",
            GUILayout.Height(28)))
        {
            ExportAllPresetsCsv();
        }

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.BeginHorizontal();

        DrawCandidateCSVButtons();

        EditorGUILayout.EndHorizontal();

        EditorGUILayout.EndVertical();
    }

    // =========================================================
    // Switch Preset
    // =========================================================

    private void SwitchPreset(int index)
    {
        if (index < 0 ||
            index >= presetCollection.presets.Count)
            return;

        if (index == selectedPresetIndex)
            return;

        // 기존 맵을 먼저 저장
        SaveCurrentPreset();

        selectedPresetIndex = index;

        MapPresetEntry preset =
            presetCollection.presets[index];

        RestorePreset(preset.data);

        presetCollection.selectedIndex = index;

        SaveMapPresets();

        selectedCell = null;

        RefreshPreview();

        Repaint();
    }

    // =========================================================
    // Add Preset
    // =========================================================

    private void AddPreset()
    {
        SaveCurrentPreset();

        MapPresetSnapshot snapshot = CaptureCurrentPreset();

        // 새 맵은 현재 설정을 기본값으로 사용하되
        // 후보와 노드 데이터는 초기화한다.
        foreach (CellData cell in snapshot.cells)
        {
            cell.candidate = false;

            cell.manualCandidate = false;
            cell.horizontalCandidate = false;
            cell.verticalCandidate = false;
            cell.diagonalCandidate = false;
            cell.shapeCandidate = false;

            cell.blockedCandidate = false;

            cell.hasNode = false;
            cell.startCandidate = false;
            cell.isStart = false;

            cell.type = NodeType.Normal;
            cell.zone = HexNode.ZoneType.Street;

            cell.distance = 0;
            cell.offset = Vector2.zero;
        }

        snapshot.edges.Clear();
        snapshot.paintedCells.Clear();

        snapshot.randomMapGenerated = false;
        snapshot.startCoord = Vector2Int.zero;
        snapshot.lastGeneratedNodeCount = 0;

        snapshot.hasSelectedCell = false;
        snapshot.selectedCell = Vector2Int.zero;

        snapshot.selectedShapePreset = ShapePreset.None;

        snapshot.drawingEnabled = false;

        MapPresetEntry entry = new MapPresetEntry
        {
            mapName = $"맵{presetCollection.presets.Count + 1}",
            data = snapshot
        };

        presetCollection.presets.Add(entry);

        selectedPresetIndex =
            presetCollection.presets.Count - 1;

        RestorePreset(snapshot);

        SaveMapPresets();

        RefreshPreview();

        Repaint();
    }

    // =========================================================
    // Rename Preset
    // =========================================================

    private void RenamePreset()
    {
        if (presetCollection.presets.Count == 0)
            return;

        MapPresetEntry preset =
            presetCollection.presets[selectedPresetIndex];

        string newName = EditorInputDialog.Show(
            "맵 이름 변경",
            "새로운 맵 이름을 입력하세요.",
            preset.mapName
        );

        if (string.IsNullOrWhiteSpace(newName))
            return;

        preset.mapName = newName.Trim();

        SaveMapPresets();

        Repaint();
    }

    // =========================================================
    // Delete Preset
    // =========================================================

    private void DeletePreset()
    {
        if (presetCollection.presets.Count <= 1)
            return;

        MapPresetEntry preset =
            presetCollection.presets[selectedPresetIndex];

        bool confirm = EditorUtility.DisplayDialog(
            "맵 삭제",
            $"{preset.mapName}을 삭제할까요?",
            "삭제",
            "취소"
        );

        if (!confirm)
            return;

        presetCollection.presets.RemoveAt(selectedPresetIndex);

        selectedPresetIndex = Mathf.Clamp(
            selectedPresetIndex,
            0,
            presetCollection.presets.Count - 1
        );

        RestorePreset(
            presetCollection.presets[selectedPresetIndex].data
        );

        SaveMapPresets();

        RefreshPreview();

        Repaint();
    }

    // =========================================================
    // Save Current Preset
    // =========================================================

    private void SaveCurrentPreset()
    {
        if (presetCollection == null ||
            presetCollection.presets == null ||
            presetCollection.presets.Count == 0)
            return;

        if (selectedPresetIndex < 0 ||
            selectedPresetIndex >= presetCollection.presets.Count)
            return;

        presetCollection.presets[selectedPresetIndex].data =
            CaptureCurrentPreset();

        SaveMapPresets();
    }

    // =========================================================
    // Capture Current State
    // =========================================================

    private MapPresetSnapshot CaptureCurrentPreset()
    {
        MapPresetSnapshot snapshot = new MapPresetSnapshot();

        snapshot.gridWidth = gridWidth;
        snapshot.gridHeight = gridHeight;
        snapshot.cellSize = cellSize;

        snapshot.mode = mode;
        snapshot.randomMapGenerated = randomMapGenerated;

        snapshot.presetThickness = presetThickness;
        snapshot.mirrorHorizontal = mirrorHorizontal;
        snapshot.mirrorVertical = mirrorVertical;
        snapshot.selectedShapePreset = selectedShapePreset;

        snapshot.drawingEnabled = drawingEnabled;
        snapshot.drawingMode = drawingMode;

        snapshot.paintedCells = paintedCells.ToList();

        snapshot.hexSize = hexSize;

        snapshot.useRandomOffset = useRandomOffset;
        snapshot.randomOffsetPower = randomOffsetPower;

        snapshot.targetNodeCount = targetNodeCount;
        snapshot.extraEdgeCount = extraEdgeCount;

        snapshot.lessLenFromBoss = lessLenFromBoss;
        snapshot.lessLenEliteBattle = lessLenEliteBattle;
        snapshot.lessLenShop = lessLenShop;
        snapshot.minShopDistance = minShopDistance;

        snapshot.normalBattleCount = normalBattleCount;
        snapshot.eliteBattleCount = eliteBattleCount;
        snapshot.bossCount = bossCount;
        snapshot.shopCount = shopCount;
        snapshot.obstacleCount = obstacleCount;

        snapshot.startCoord = startCoord;
        snapshot.lastGeneratedNodeCount = lastGeneratedNodeCount;

        snapshot.hasSelectedCell = selectedCell.HasValue;

        if (selectedCell.HasValue)
            snapshot.selectedCell = selectedCell.Value;

        snapshot.cells = new List<CellData>();
        snapshot.edges = new List<EdgeData>();

        if (cells != null)
        {
            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    CellData source = cells[x, y];

                    if (source == null)
                        continue;

                    // 원본과 프리셋 데이터가 같은 객체를 참조하지 않도록 복사
                    CellData copy = JsonUtility.FromJson<CellData>(
                        JsonUtility.ToJson(source)
                    );

                    snapshot.cells.Add(copy);
                }
            }
        }

        foreach (Edge edge in generatedEdges)
        {
            snapshot.edges.Add(new EdgeData
            {
                a = edge.a,
                b = edge.b
            });
        }

        return snapshot;
    }

    // =========================================================
    // Restore Preset
    // =========================================================

    private void RestorePreset(MapPresetSnapshot snapshot)
    {
        if (snapshot == null)
            return;

        gridWidth = Mathf.Clamp(snapshot.gridWidth, 1, 40);
        gridHeight = Mathf.Clamp(snapshot.gridHeight, 1, 40);

        cellSize = snapshot.cellSize;

        mode = snapshot.mode;
        randomMapGenerated = snapshot.randomMapGenerated;

        presetThickness = snapshot.presetThickness;
        mirrorHorizontal = snapshot.mirrorHorizontal;
        mirrorVertical = snapshot.mirrorVertical;
        selectedShapePreset = snapshot.selectedShapePreset;

        drawingEnabled = snapshot.drawingEnabled;
        drawingMode = snapshot.drawingMode;

        paintedCells.Clear();

        if (snapshot.paintedCells != null)
        {
            foreach (Vector2Int coord in snapshot.paintedCells)
            {
                if (IsInsideGrid(coord))
                    paintedCells.Add(coord);
            }
        }

        lastPaintedCell = null;

        hexSize = snapshot.hexSize;

        useRandomOffset = snapshot.useRandomOffset;
        randomOffsetPower = snapshot.randomOffsetPower;

        targetNodeCount = snapshot.targetNodeCount;
        extraEdgeCount = snapshot.extraEdgeCount;

        lessLenFromBoss = snapshot.lessLenFromBoss;
        lessLenEliteBattle = snapshot.lessLenEliteBattle;
        lessLenShop = snapshot.lessLenShop;
        minShopDistance = snapshot.minShopDistance;

        normalBattleCount = snapshot.normalBattleCount;
        eliteBattleCount = snapshot.eliteBattleCount;
        bossCount = snapshot.bossCount;
        shopCount = snapshot.shopCount;
        obstacleCount = snapshot.obstacleCount;

        startCoord = snapshot.startCoord;
        lastGeneratedNodeCount = snapshot.lastGeneratedNodeCount;

        // Grid 생성
        cells = new CellData[gridWidth, gridHeight];

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                cells[x, y] = new CellData
                {
                    x = x,
                    y = y,

                    type = NodeType.Normal,
                    zone = HexNode.ZoneType.Street
                };
            }
        }

        // Cell 복원
        if (snapshot.cells != null)
        {
            foreach (CellData saved in snapshot.cells)
            {
                if (saved == null)
                    continue;

                Vector2Int coord =
                    new Vector2Int(saved.x, saved.y);

                if (!IsInsideGrid(coord))
                    continue;

                CellData copy = JsonUtility.FromJson<CellData>(
                    JsonUtility.ToJson(saved)
                );

                RefreshCandidateState(copy);

                cells[coord.x, coord.y] = copy;
            }
        }

        // 생성 데이터 복원
        generatedNodes.Clear();
        generatedEdges.Clear();
        activeCoords.Clear();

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

        if (snapshot.edges != null)
        {
            foreach (EdgeData edge in snapshot.edges)
            {
                if (edge == null)
                    continue;

                if (!generatedNodes.ContainsKey(edge.a) ||
                    !generatedNodes.ContainsKey(edge.b))
                    continue;

                generatedEdges.Add(new Edge(edge.a, edge.b));
            }
        }

        lastGeneratedNodeCount = generatedNodes.Count;

        selectedCell = snapshot.hasSelectedCell &&
                       IsInsideGrid(snapshot.selectedCell)
            ? snapshot.selectedCell
            : (Vector2Int?)null;

        gridScroll = Vector2.zero;
    }

    // =========================================================
    // CSV Export
    // =========================================================

    private void ExportAllPresetsCsv()
    {
        if (presetCollection == null ||
            presetCollection.presets == null ||
            presetCollection.presets.Count == 0)
        {
            EditorUtility.DisplayDialog(
                "CSV Export",
                "내보낼 맵이 없습니다.",
                "확인"
            );

            return;
        }

        // 현재 편집 내용도 먼저 저장
        SaveCurrentPreset();

        string path = EditorUtility.SaveFilePanel(
            "Export All Hex Maps",
            Application.dataPath,
            "HexMaps.csv",
            "csv"
        );

        if (string.IsNullOrEmpty(path))
            return;

        StringBuilder csv = new StringBuilder();

        csv.AppendLine(
            "MapName,RecordType,X,Y,ToX,ToY," +
            "Candidate,ManualCandidate,HorizontalCandidate," +
            "VerticalCandidate,DiagonalCandidate,ShapeCandidate," +
            "BlockedCandidate,StartCandidate,HasNode,IsStart," +
            "NodeType,Zone,Distance,OffsetX,OffsetY," +
            "GridWidth,GridHeight,CellSize,Mode,RandomMapGenerated," +
            "HexSize,UseRandomOffset,RandomOffsetPower," +
            "TargetNodeCount,ExtraEdgeCount," +
            "BossDistance,EliteMinDistance,ShopMinDistance,ShopSeparation," +
            "NormalBattleCount,EliteBattleCount,BossCount,ShopCount,ObstacleCount," +
            "PresetThickness,MirrorHorizontal,MirrorVertical,SelectedShapePreset"
        );

        foreach (MapPresetEntry preset in presetCollection.presets)
        {
            if (preset == null || preset.data == null)
                continue;

            MapPresetSnapshot data = preset.data;

            string mapName = EscapeCsv(preset.mapName);

            string[] settings =
            {
                data.gridWidth.ToString(),
                data.gridHeight.ToString(),
                data.cellSize.ToString(),
                data.mode.ToString(),
                data.randomMapGenerated.ToString(),

                data.hexSize.ToString(),
                data.useRandomOffset.ToString(),
                data.randomOffsetPower.ToString(),

                data.targetNodeCount.ToString(),
                data.extraEdgeCount.ToString(),

                data.lessLenFromBoss.ToString(),
                data.lessLenEliteBattle.ToString(),
                data.lessLenShop.ToString(),
                data.minShopDistance.ToString(),

                data.normalBattleCount.ToString(),
                data.eliteBattleCount.ToString(),
                data.bossCount.ToString(),
                data.shopCount.ToString(),
                data.obstacleCount.ToString(),

                data.presetThickness.ToString(),
                data.mirrorHorizontal.ToString(),
                data.mirrorVertical.ToString(),
                data.selectedShapePreset.ToString()
            };

            string settingsText = string.Join(",", settings);

            // 셀 데이터
            if (data.cells != null)
            {
                foreach (CellData cell in data.cells)
                {
                    if (cell == null)
                        continue;

                    csv.AppendLine(
                        $"{mapName},Cell," +
                        $"{cell.x},{cell.y},,," +
                        $"{cell.candidate}," +
                        $"{cell.manualCandidate}," +
                        $"{cell.horizontalCandidate}," +
                        $"{cell.verticalCandidate}," +
                        $"{cell.diagonalCandidate}," +
                        $"{cell.shapeCandidate}," +
                        $"{cell.blockedCandidate}," +
                        $"{cell.startCandidate}," +
                        $"{cell.hasNode}," +
                        $"{cell.isStart}," +
                        $"{cell.type}," +
                        $"{cell.zone}," +
                        $"{cell.distance}," +
                        $"{cell.offset.x}," +
                        $"{cell.offset.y}," +
                        settingsText
                    );
                }
            }

            // 연결선 데이터
            if (data.edges != null)
            {
                foreach (EdgeData edge in data.edges)
                {
                    if (edge == null)
                        continue;

                    csv.AppendLine(
                        $"{mapName},Edge," +
                        $"{edge.a.x},{edge.a.y}," +
                        $"{edge.b.x},{edge.b.y}," +
                        ",,,,,,,,,,,,,,," +
                        settingsText
                    );
                }
            }
        }

        try
        {
            // Excel에서 한글이 깨지지 않도록 UTF-8 BOM 사용
            File.WriteAllText(
                path,
                "\uFEFF" + csv,
                new UTF8Encoding(true)
            );

            EditorUtility.DisplayDialog(
                "CSV Export Complete",
                $"전체 맵 데이터를 내보냈습니다.\n\n{path}",
                "확인"
            );

            EditorUtility.RevealInFinder(path);
        }
        catch (Exception e)
        {
            EditorUtility.DisplayDialog(
                "CSV Export Failed",
                e.Message,
                "확인"
            );
        }
    }

    private string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        return "\"" +
               value.Replace("\"", "\"\"") +
               "\"";
    }
}

// =============================================================
// Editor Input Dialog
// =============================================================

public class EditorInputDialog : EditorWindow
{
    private string inputText;
    private string titleText;
    private string messageText;

    private bool confirmed;
    private bool cancelled;

    public static string Show(
        string title,
        string message,
        string defaultValue)
    {
        EditorInputDialog window =
            CreateInstance<EditorInputDialog>();

        window.titleText = title;
        window.messageText = message;
        window.inputText = defaultValue;

        window.titleContent = new GUIContent(title);

        window.minSize = new Vector2(300, 120);
        window.maxSize = new Vector2(300, 120);

        window.ShowModalUtility();

        return window.confirmed
            ? window.inputText
            : null;
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(10);

        EditorGUILayout.LabelField(
            messageText,
            EditorStyles.wordWrappedLabel
        );

        EditorGUILayout.Space(8);

        GUI.SetNextControlName("PresetNameInput");

        inputText = EditorGUILayout.TextField(inputText);

        EditorGUILayout.Space(10);

        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("확인"))
        {
            confirmed = true;
            Close();
        }

        if (GUILayout.Button("취소"))
        {
            cancelled = true;
            Close();
        }

        EditorGUILayout.EndHorizontal();

        if (Event.current.type == EventType.KeyDown &&
            Event.current.keyCode == KeyCode.Return)
        {
            confirmed = true;
            Close();

            Event.current.Use();
        }

        if (Event.current.type == EventType.KeyDown &&
            Event.current.keyCode == KeyCode.Escape)
        {
            cancelled = true;
            Close();

            Event.current.Use();
        }
    }
}
