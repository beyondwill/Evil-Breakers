
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public partial class HexMapEditorWindow : EditorWindow
{
    private const string CandidateCsvHeader =
        "x,y,manualCandidate,horizontalCandidate,verticalCandidate,diagonalCandidate,shapeCandidate,blockedCandidate,candidate";

    // =========================================================
    // CSV Export
    // =========================================================

    private void ExportCandidateMapCSV()
    {
        if (cells == null)
        {
            EditorUtility.DisplayDialog(
                "CSV Export",
                "저장할 맵 데이터가 없습니다.",
                "확인"
            );
            return;
        }

        string path = EditorUtility.SaveFilePanel(
            "Export Candidate Map",
            Application.dataPath,
            "CandidateMap",
            "csv"
        );

        if (string.IsNullOrEmpty(path))
            return;

        StringBuilder builder = new StringBuilder();

        // 첫 번째 줄: 맵 크기
        builder.AppendLine(
            $"GRID,{gridWidth},{gridHeight}"
        );

        // 두 번째 줄: 컬럼
        builder.AppendLine(CandidateCsvHeader);

        // 후보 데이터
        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                CellData cell = cells[x, y];

                builder.Append(x).Append(',');
                builder.Append(y).Append(',');

                builder.Append(cell.manualCandidate ? "true" : "false").Append(',');
                builder.Append(cell.horizontalCandidate ? "true" : "false").Append(',');
                builder.Append(cell.verticalCandidate ? "true" : "false").Append(',');
                builder.Append(cell.diagonalCandidate ? "true" : "false").Append(',');
                builder.Append(cell.shapeCandidate ? "true" : "false").Append(',');
                builder.Append(cell.blockedCandidate ? "true" : "false").Append(',');
                builder.Append(cell.candidate ? "true" : "false");

                builder.AppendLine();
            }
        }

        // Excel 호환 UTF-8 BOM
        File.WriteAllText(
            path,
            builder.ToString(),
            new UTF8Encoding(true)
        );

        lastFilePath = path;

        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "CSV Export Complete",
            "후보 맵 데이터를 CSV로 저장했습니다.",
            "확인"
        );
    }

    // =========================================================
    // CSV Import
    // =========================================================

    private void LoadCandidateMapCSV()
    {
        string path = EditorUtility.OpenFilePanel(
            "Import Candidate Map",
            Application.dataPath,
            "csv"
        );

        if (string.IsNullOrEmpty(path))
            return;

        try
        {
            ImportCandidateMapCSV(path);
        }
        catch (Exception e)
        {
            Debug.LogException(e);

            EditorUtility.DisplayDialog(
                "CSV Import Failed",
                e.Message,
                "확인"
            );
        }
    }

    private void ImportCandidateMapCSV(string path)
    {
        if (!File.Exists(path))
            throw new Exception("파일을 찾을 수 없습니다.");

        string[] lines = File.ReadAllLines(
            path,
            Encoding.UTF8
        );

        if (lines.Length < 2)
            throw new Exception("CSV 데이터가 부족합니다.");

        // -----------------------------------------------------
        // 맵 크기 확인
        // -----------------------------------------------------

        string[] gridInfo = lines[0].Trim().Split(',');

        if (gridInfo.Length != 3 ||
            gridInfo[0] != "GRID")
        {
            throw new Exception(
                "올바른 후보 맵 CSV 파일이 아닙니다."
            );
        }

        if (!int.TryParse(
                gridInfo[1],
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out int csvWidth) ||
            !int.TryParse(
                gridInfo[2],
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out int csvHeight))
        {
            throw new Exception("맵 크기 정보가 잘못되었습니다.");
        }

        if (csvWidth < 1 || csvWidth > 40 ||
            csvHeight < 1 || csvHeight > 40)
        {
            throw new Exception("맵 크기가 허용 범위를 벗어났습니다.");
        }

        if (csvWidth != gridWidth || csvHeight != gridHeight)
        {
            EditorUtility.DisplayDialog(
                "CSV Import",
                $"맵 크기가 일치하지 않습니다.\n\n" +
                $"현재 맵: {gridWidth} x {gridHeight}\n" +
                $"CSV 맵: {csvWidth} x {csvHeight}\n\n" +
                "현재 격자 크기를 먼저 변경해주세요.",
                "확인"
            );

            return;
        }

        if (cells == null)
            throw new Exception("현재 맵 데이터가 없습니다.");

        // -----------------------------------------------------
        // 헤더 확인
        // -----------------------------------------------------

        string header = lines[1].Trim();

        if (header != CandidateCsvHeader)
        {
            throw new Exception(
                "CSV 컬럼 구성이 올바르지 않습니다."
            );
        }

        // -----------------------------------------------------
        // 데이터 검증
        // -----------------------------------------------------

        bool[,] received = new bool[gridWidth, gridHeight];

        // 데이터를 먼저 임시 저장한다.
        // 중간에 오류가 생겨도 기존 맵이 부분적으로 변경되지 않는다.
        CandidateCsvData[,] imported =
            new CandidateCsvData[gridWidth, gridHeight];

        for (int i = 2; i < lines.Length; i++)
        {
            string line = lines[i].Trim();

            if (string.IsNullOrEmpty(line))
                continue;

            string[] values = line.Split(',');

            if (values.Length != 9)
                throw new Exception(
                    $"{i + 1}번째 줄의 컬럼 개수가 올바르지 않습니다."
                );

            if (!int.TryParse(values[0], out int x) ||
                !int.TryParse(values[1], out int y))
            {
                throw new Exception(
                    $"{i + 1}번째 줄의 좌표가 잘못되었습니다."
                );
            }

            if (x < 0 || x >= gridWidth ||
                y < 0 || y >= gridHeight)
            {
                throw new Exception(
                    $"{i + 1}번째 줄의 좌표가 맵 범위를 벗어났습니다."
                );
            }

            if (received[x, y])
            {
                throw new Exception(
                    $"좌표 ({x}, {y})가 중복되어 있습니다."
                );
            }

            if (!TryParseBool(values[2], out bool manual) ||
                !TryParseBool(values[3], out bool horizontal) ||
                !TryParseBool(values[4], out bool vertical) ||
                !TryParseBool(values[5], out bool diagonal) ||
                !TryParseBool(values[6], out bool shape) ||
                !TryParseBool(values[7], out bool blocked) ||
                !TryParseBool(values[8], out bool candidate))
            {
                throw new Exception(
                    $"{i + 1}번째 줄의 후보 데이터가 잘못되었습니다."
                );
            }

            imported[x, y] = new CandidateCsvData
            {
                manualCandidate = manual,
                horizontalCandidate = horizontal,
                verticalCandidate = vertical,
                diagonalCandidate = diagonal,
                shapeCandidate = shape,
                blockedCandidate = blocked
            };

            received[x, y] = true;
        }

        // 모든 좌표가 포함되어 있는지 확인
        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                if (!received[x, y])
                {
                    throw new Exception(
                        $"좌표 ({x}, {y})의 데이터가 없습니다."
                    );
                }
            }
        }

        // -----------------------------------------------------
        // 후보 데이터 적용
        // -----------------------------------------------------

        for (int y = 0; y < gridHeight; y++)
        {
            for (int x = 0; x < gridWidth; x++)
            {
                CellData cell = cells[x, y];
                CandidateCsvData data = imported[x, y];

                cell.manualCandidate = data.manualCandidate;
                cell.horizontalCandidate = data.horizontalCandidate;
                cell.verticalCandidate = data.verticalCandidate;
                cell.diagonalCandidate = data.diagonalCandidate;
                cell.shapeCandidate = data.shapeCandidate;
                cell.blockedCandidate = data.blockedCandidate;

                // 최종 후보 상태 계산
                cell.candidate =
                    !cell.blockedCandidate &&
                    (
                        cell.manualCandidate ||
                        cell.horizontalCandidate ||
                        cell.verticalCandidate ||
                        cell.diagonalCandidate ||
                        cell.shapeCandidate
                    );
            }
        }

        lastFilePath = path;

        Repaint();

        EditorUtility.DisplayDialog(
            "CSV Import Complete",
            "후보 맵 데이터를 불러왔습니다.",
            "확인"
        );
    }

    // =========================================================
    // CSV Data
    // =========================================================

    private struct CandidateCsvData
    {
        public bool manualCandidate;
        public bool horizontalCandidate;
        public bool verticalCandidate;
        public bool diagonalCandidate;
        public bool shapeCandidate;
        public bool blockedCandidate;
    }

    private bool TryParseBool(string value, out bool result)
    {
        return bool.TryParse(value, out result);
    }

    // =========================================================
    // Candidate CSV UI
    // =========================================================

    private void DrawCandidateCSVButtons()
    {
        EditorGUILayout.BeginHorizontal();

        if (GUILayout.Button("Export CSV", GUILayout.Height(28)))
            ExportCandidateMapCSV();

        if (GUILayout.Button("Import CSV", GUILayout.Height(28)))
            LoadCandidateMapCSV();

        EditorGUILayout.EndHorizontal();
    }
}
