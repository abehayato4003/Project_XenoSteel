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
        private enum Mode { Select, Block, Clear }

        private RegularCellManager manager;
        private bool editing;
        private Mode mode;
        private int brushControl;
        private int undoGroup;
        private Ray previousRay;
        private readonly Vector3[] corners = new Vector3[4];
        private static readonly string[] Modes = { "セル選択", "障害物ブラシ", "通行可能ブラシ" };

        [MenuItem("Tools/XenoSteel/Battle Grid")]
        private static void Open() => GetWindow<BattleGridWindow>("Battle Grid");

        private void OnEnable()
        {
            editing = false;
            brushControl = 0;
            SceneView.duringSceneGui += DrawGrid;
            Undo.undoRedoPerformed += OnUndoRedo;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= DrawGrid;
            Undo.undoRedoPerformed -= OnUndoRedo;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            StopEditing();
        }

        private void OnSelectionChange() => Refresh();

        private void OnUndoRedo()
        {
            EndStroke();
            Refresh();
        }

        private void OnPlayModeChanged(PlayModeStateChange state) => StopEditing();

        private void StopEditing()
        {
            editing = false;
            EndStroke();
            Refresh();
        }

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

        private bool Managed(Square cell) => cell && cell.isActiveAndEnabled &&
            cell.GetComponentInParent<RegularCellManager>() == manager;

        private static bool HasUnit(Square cell, HashSet<GameObject> occupied) =>
            cell.CurrentUnits.Count > 0 || occupied.Contains(cell.gameObject);

        private Square[] SelectedCells()
        {
            var occupied = UnitCells();
            return Selection.gameObjects.Select(obj => obj.GetComponent<Square>())
                .Where(cell => Managed(cell) && !HasUnit(cell, occupied))
                .ToArray();
        }

        private void OnGUI()
        {
            EditorGUI.BeginChangeCheck();
            manager = (RegularCellManager)EditorGUILayout.ObjectField("Cell Manager", manager, typeof(RegularCellManager), true);
            if (EditorGUI.EndChangeCheck())
                StopEditing();
            if (!CanEdit)
                return;

            EditorGUI.BeginChangeCheck();
            editing = EditorGUILayout.Toggle("Sceneビューで編集", editing);
            using (new EditorGUI.DisabledScope(!editing))
                mode = (Mode)GUILayout.Toolbar((int)mode, Modes);
            if (EditorGUI.EndChangeCheck())
            {
                EndStroke();
                Refresh();
            }
            if (editing)
            {
                EditorGUILayout.LabelField("白枠：マウス位置　水色枠：選択中");
                EditorGUILayout.LabelField(mode == Mode.Select
                    ? "左クリックで選択、Shiftで追加・解除"
                    : "左クリック・ドラッグで編集");
            }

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

        // TBSFの水平XZグリッド。描画と入力の両方で各Squareの上面を使う。
        private static Vector3 Surface(Square cell) =>
            cell.transform.position + Vector3.up * (cell.CellDimensions.y * 0.5f);

        private static Square Pick(IEnumerable<Square> cells, Ray ray)
        {
            Square hit = null;
            float nearest = float.PositiveInfinity;
            foreach (var cell in cells)
            {
                var center = Surface(cell);
                if (!new Plane(Vector3.up, center).Raycast(ray, out float distance) || distance >= nearest)
                    continue;

                var offset = ray.GetPoint(distance) - center;
                var half = cell.CellDimensions * 0.5f;
                if (offset.x >= -half.x && offset.x < half.x && offset.z >= -half.z && offset.z < half.z)
                {
                    nearest = distance;
                    hit = cell;
                }
            }
            return hit;
        }

        private static void SelectCell(Square cell, bool toggle)
        {
            if (!toggle)
            {
                Selection.activeGameObject = cell.gameObject;
                return;
            }
            var selected = Selection.objects.ToList();
            if (!selected.Remove(cell.gameObject))
                selected.Add(cell.gameObject);
            Selection.objects = selected.ToArray();
        }

        private void BeginStroke(int id, Square cell, Ray ray)
        {
            GUIUtility.hotControl = brushControl = id;
            Undo.IncrementCurrentGroup();
            undoGroup = Undo.GetCurrentGroup();
            previousRay = ray;
            if (!HasUnit(cell, UnitCells()))
                SetObstacles(new[] { cell }, mode == Mode.Block);
        }

        private void ContinueStroke(Square[] cells, Square hover, Ray ray)
        {
            var occupied = UnitCells();
            var targets = cells.Where(cell => (cell == hover || Crosses(cell, previousRay, ray)) &&
                !HasUnit(cell, occupied)).ToArray();
            SetObstacles(targets, mode == Mode.Block);
            previousRay = ray;
        }

        private void EndStroke()
        {
            if (brushControl == 0)
                return;

            if (GUIUtility.hotControl == brushControl)
                GUIUtility.hotControl = 0;
            brushControl = 0;
            Undo.FlushUndoRecordObjects();
            Undo.CollapseUndoOperations(undoGroup);
            Undo.IncrementCurrentGroup();
        }

        // 高速ドラッグでイベントの間にあるセルも、実際に線分が通った場合だけ塗る。
        private static bool Crosses(Square cell, Ray from, Ray to)
        {
            var center = Surface(cell);
            var plane = new Plane(Vector3.up, center);
            if (!plane.Raycast(from, out float start) || !plane.Raycast(to, out float end))
                return false;

            var a = from.GetPoint(start);
            var delta = to.GetPoint(end) - a;
            // 角に触れただけの隣接セルを対角線のストロークに含めない。
            var bounds = new Bounds(center, cell.CellDimensions * 0.99999f);
            return bounds.IntersectRay(new Ray(a, delta), out float distance) && distance < delta.magnitude;
        }

        private void HandleInput(SceneView view, Square[] cells, Square hover, Ray ray)
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            bool navigating = e.alt || Tools.viewToolActive || e.button != 0 || e.control || e.command ||
                (e.shift && mode != Mode.Select);
            if (brushControl != 0)
            {
                if (GUIUtility.hotControl != brushControl || e.type == EventType.Ignore ||
                    e.type == EventType.MouseLeaveWindow || (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape))
                {
                    EndStroke();
                    return;
                }
                if (e.rawType == EventType.MouseUp && e.button == 0)
                {
                    EndStroke();
                    e.Use();
                }
                else if (e.type == EventType.MouseDrag && e.button == 0)
                {
                    if (navigating)
                    {
                        EndStroke();
                        return;
                    }
                    ContinueStroke(cells, hover, ray);
                    e.Use();
                }
                return;
            }

            if (e.type == EventType.MouseMove || e.type == EventType.MouseLeaveWindow)
                view.Repaint();
            if (!hover || navigating || GUIUtility.hotControl != 0)
                return;
            if (e.type == EventType.Layout)
                HandleUtility.AddControl(id, 0f);
            if (e.type != EventType.MouseDown || HandleUtility.nearestControl != id)
                return;

            if (mode == Mode.Select)
                SelectCell(hover, e.shift);
            else
                BeginStroke(id, hover, ray);
            e.Use();
            view.Repaint();
        }

        private void DrawGrid(SceneView view)
        {
            if (!CanEdit)
            {
                if (editing)
                    StopEditing();
                return;
            }
            var e = Event.current;
            bool repaint = e.type == EventType.Repaint;
            if (!repaint && !editing)
                return;

            var cells = manager.GetComponentsInChildren<Square>().Where(Managed).ToArray();
            Square hover = null;
            if (editing)
            {
                var ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
                if (EditorWindow.mouseOverWindow == view)
                    hover = Pick(cells, ray);
                HandleInput(view, cells, hover, ray);
            }
            if (!repaint)
                return;

            var selected = Selection.gameObjects.ToHashSet();
            var occupied = UnitCells();
            foreach (var cell in cells)
            {
                bool hasUnit = HasUnit(cell, occupied);
                var color = hasUnit ? Color.yellow : cell.IsTaken ? Color.red : Color.green;
                var center = Surface(cell) + Vector3.up * 0.01f;
                var right = Vector3.right * (cell.CellDimensions.x * 0.5f);
                var forward = Vector3.forward * (cell.CellDimensions.z * 0.5f);
                var fill = color;
                fill.a = 0.25f;
                DrawCell(center, right, forward, fill, color);
                if (editing && selected.Contains(cell.gameObject))
                    DrawCell(center, right * 0.82f, forward * 0.82f, Color.clear, Color.cyan);
                if (cell == hover)
                {
                    DrawCell(center, right * 0.94f, forward * 0.94f, Color.clear, Color.white);
                    var coords = cell.GridCoordinates;
                    Handles.Label(center, $"({coords.x}, {coords.y})");
                }
            }
        }

        private void DrawCell(Vector3 center, Vector3 right, Vector3 forward, Color fill, Color outline)
        {
            corners[0] = center - right - forward;
            corners[1] = center - right + forward;
            corners[2] = center + right + forward;
            corners[3] = center + right - forward;
            Handles.DrawSolidRectangleWithOutline(corners, fill, outline);
        }
    }
}
