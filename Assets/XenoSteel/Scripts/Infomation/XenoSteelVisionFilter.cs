using System.Collections.Generic;
using TurnBasedStrategyFramework.Common.Cells;
using TurnBasedStrategyFramework.Common.Controllers;
using TurnBasedStrategyFramework.Common.Units;
using TurnBasedStrategyFramework.Unity.Utilities;
using UnityEngine;
using UnityEngine.Rendering;

namespace XenoSteel.Information
{
    [DisallowMultipleComponent]
    [AddComponentMenu("XenoSteel/Vision Filter")]
    public sealed class XenoSteelVisionFilter : MonoBehaviour
    {
        [SerializeField] private Material filterMaterial;
        [SerializeField, ColorUsage(false)] private Color color = new(0.025f, 0.025f, 0.025f, 1f);
        [SerializeField, Range(0f, 1f)] private float opacity = 0.35f;
        [SerializeField] private float surfaceOffset = 0.502f;
        [SerializeField] private Vector2 cellSize = Vector2.one;

        private static readonly int Tint = Shader.PropertyToID("_Tint");
        private readonly XenoSteelVisionSystem vision = new();
        private readonly HashSet<ICell> visible = new();
        private readonly List<ICell> cells = new();
        private readonly List<Vector3> vertices = new();
        private readonly List<int> triangles = new();
        private IGridController grid;
        private IUnit viewer;
        private ICell enteredCell;
        private int viewRange;
        private Mesh mesh;
        private MeshRenderer overlay;
        private MaterialPropertyBlock properties;
        private bool appearanceDirty;
        private Vector2 builtCellSize;

        private void OnEnable()
        {
            if (enteredCell != null)
                SetVisibleCells(vision.GetVisibleCellsFromCell(enteredCell, grid, viewRange));
            RebuildOverlay();
        }

        private void OnDisable()
        {
            if (overlay != null)
                overlay.enabled = false;
        }

        private void OnDestroy()
        {
            SetTurnViewer(null);
            if (overlay != null)
                Destroy(overlay.gameObject);
            if (mesh != null)
                Destroy(mesh);
        }

        private void OnValidate() => appearanceDirty = true;

        private void LateUpdate()
        {
            if (!appearanceDirty)
                return;

            appearanceDirty = false;
            RebuildOverlay();
        }

        internal void SetTurnViewer(IUnit unit)
        {
            var next = unit?.PlayerNumber == 0 ? unit : null;
            if (ReferenceEquals(viewer, next))
                return;

            if (viewer != null)
                viewer.UnitEnteredCell -= OnCellEntered;
            viewer = next;
            enteredCell = null;
            if (viewer != null)
                viewer.UnitEnteredCell += OnCellEntered;
        }

        internal void Refresh(IGridController controller, IReadOnlyList<ICell> visibleCells, int range)
        {
            if (!ReferenceEquals(grid, controller))
            {
                grid = controller;
                cells.Clear();
                foreach (var cell in controller.CellManager.GetCells())
                {
                    if (cell != null)
                        cells.Add(cell);
                }
                builtCellSize = default;
            }
            viewRange = range;
            enteredCell = null;
            SetVisibleCells(visibleCells);
            RebuildOverlay();
        }

        private void OnCellEntered(UnitChangedGridPositionEventArgs args)
        {
            if (grid == null || args.EnteredCell == null)
                return;

            enteredCell = args.EnteredCell;
            if (!isActiveAndEnabled)
                return;

            // Keep the drawing in step with the move without advancing gameplay visibility.
            SetVisibleCells(vision.GetVisibleCellsFromCell(enteredCell, grid, viewRange));
            RebuildOverlay();
        }

        private void SetVisibleCells(IReadOnlyList<ICell> visibleCells)
        {
            visible.Clear();
            visible.UnionWith(visibleCells);
        }

        private void RebuildOverlay()
        {
            if (!isActiveAndEnabled || cells.Count == 0 || filterMaterial == null || opacity <= 0f)
            {
                if (overlay != null)
                    overlay.enabled = false;
                return;
            }

            EnsureMesh();
            if (builtCellSize != cellSize || mesh.vertexCount != cells.Count * 4)
                BuildCellVertices();

            triangles.Clear();
            for (int index = 0; index < cells.Count; index++)
            {
                if (visible.Contains(cells[index]))
                    continue;

                int first = index * 4;
                triangles.Add(first);
                triangles.Add(first + 1);
                triangles.Add(first + 2);
                triangles.Add(first);
                triangles.Add(first + 2);
                triangles.Add(first + 3);
            }

            mesh.SetTriangles(triangles, 0, false);
            overlay.sharedMaterial = filterMaterial;
            overlay.transform.localPosition = transform.InverseTransformVector(Vector3.up * surfaceOffset);
            var tint = color;
            tint.a = opacity;
            properties.SetColor(Tint, tint);
            overlay.SetPropertyBlock(properties);
            overlay.enabled = triangles.Count > 0;
        }

        private void EnsureMesh()
        {
            if (mesh != null)
                return;

            var surface = new GameObject("Vision Filter Mesh");
            surface.transform.SetParent(transform, false);
            surface.layer = gameObject.layer;
            mesh = new Mesh { name = "Vision Filter Cells" };
            mesh.MarkDynamic();
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            overlay = surface.AddComponent<MeshRenderer>();
            overlay.shadowCastingMode = ShadowCastingMode.Off;
            overlay.receiveShadows = false;
            overlay.lightProbeUsage = LightProbeUsage.Off;
            overlay.reflectionProbeUsage = ReflectionProbeUsage.Off;
            properties = new MaterialPropertyBlock();
        }

        private void BuildCellVertices()
        {
            builtCellSize = cellSize;
            var left = Vector3.left * (Mathf.Max(0.01f, cellSize.x) * 0.5f);
            var back = Vector3.back * (Mathf.Max(0.01f, cellSize.y) * 0.5f);
            vertices.Clear();
            foreach (var cell in cells)
            {
                var center = cell.WorldPosition.ToVector3();
                vertices.Add(transform.InverseTransformPoint(center + left + back));
                vertices.Add(transform.InverseTransformPoint(center + left - back));
                vertices.Add(transform.InverseTransformPoint(center - left - back));
                vertices.Add(transform.InverseTransformPoint(center - left + back));
            }
            mesh.Clear();
            mesh.indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.RecalculateBounds();
        }
    }
}
