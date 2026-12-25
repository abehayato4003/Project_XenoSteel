using System.Collections.Generic;
using System.Linq;
using TurnBasedStrategyFramework.Unity.Cells;
using TurnBasedStrategyFramework.Unity.Units;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace XenoSteel.Editor
{
    public sealed class BattleGridWindow : EditorWindow
    {
        private RegularCellManager manager;
        private readonly Vector3[] corners = new Vector3[4];

        [MenuItem("Tools/XenoSteel/Battle Grid")]
        private static void Open() => GetWindow<BattleGridWindow>("Battle Grid");

        private void OnEnable()
        {
            SceneView.duringSceneGui += DrawGrid;
            Undo.undoRedoPerformed += Refresh;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawGrid;
            Undo.undoRedoPerformed -= Refresh;
            SceneView.RepaintAll();
        }

        private void OnSelectionChange() => Repaint();

        private void Refresh()
        {
            Repaint();
            SceneView.RepaintAll();
        }

        private bool CanEdit => manager && !EditorApplication.isPlayingOrWillChangePlaymode &&
            PrefabStageUtility.GetCurrentPrefabStage() == null &&
            manager.gameObject.scene == SceneManager.GetActiveScene();

        // 初期配置の片側だけが設定されているセルも保護する。
        private HashSet<GameObject> UnitCells()
        {
            return manager.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Unit>(true))
                .Select(unit => unit.CurrentCell as Cell)
                .Where(cell => cell)
                .Select(cell => cell.gameObject)
                .ToHashSet();
        }

        private Square[] SelectedCells()
        {
            var occupied = UnitCells();
            return Selection.gameObjects.Select(obj => obj.GetComponent<Square>())
                .Where(cell => cell && cell.isActiveAndEnabled &&
                    cell.GetComponentInParent<RegularCellManager>() == manager &&
                    cell.CurrentUnits.Count == 0 && !occupied.Contains(cell.gameObject))
                .ToArray();
        }

        private void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            manager = (RegularCellManager)EditorGUILayout.ObjectField("Cell Manager", manager, typeof(RegularCellManager), true);
            if (EditorGUI.EndChangeCheck())
                SceneView.RepaintAll();
            if (!CanEdit)
                return;

            var cells = SelectedCells();
            EditorGUILayout.LabelField("緑：通行可　赤：障害物　黄：ユニット参照");
            EditorGUILayout.LabelField($"選択中の編集可能セル数：{cells.Length}");
            using (new EditorGUI.DisabledScope(cells.Length == 0))
            {
                if (GUILayout.Button("障害物に設定"))
                    SetObstacles(cells, true);
                if (GUILayout.Button("通行可能に戻す"))
                    SetObstacles(cells, false);
            }
        }

        private void SetObstacles(Square[] cells, bool blocked)
        {
            var changes = cells.Where(cell => cell.IsTaken != blocked).ToArray();
            if (changes.Length == 0)
                return;

            Undo.RecordObjects(changes, "Change battle obstacles");
            foreach (var cell in changes)
            {
                cell.IsTaken = blocked;
                PrefabUtility.RecordPrefabInstancePropertyModifications(cell);
            }
            Refresh();
        }

        private void DrawGrid(SceneView view)
        {
            if (!CanEdit || Event.current.type != EventType.Repaint)
                return;

            var occupied = UnitCells();
            foreach (var cell in manager.GetComponentsInChildren<Square>())
            {
                bool hasUnit = cell.CurrentUnits.Count > 0 || occupied.Contains(cell.gameObject);
                var color = hasUnit ? Color.yellow : cell.IsTaken ? Color.red : Color.green;
                var center = cell.transform.position + Vector3.up * 0.51f;
                var right = Vector3.right * (cell.CellDimensions.x * 0.5f);
                var forward = Vector3.forward * (cell.CellDimensions.z * 0.5f);
                corners[0] = center - right - forward;
                corners[1] = center - right + forward;
                corners[2] = center + right + forward;
                corners[3] = center + right - forward;
                var fill = color;
                fill.a = 0.25f;
                Handles.DrawSolidRectangleWithOutline(corners, fill, color);
            }
        }
    }
}
