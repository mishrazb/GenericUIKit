using UnityEngine;
using UnityEngine.UI;

namespace GenericUIKit
{
    /// <summary>
    /// Reflows a Grid Layout Group by available width: as many columns as fit with the minimum cell width,
    /// from one column on a phone in portrait up to Max Columns on wide screens. The cell width is computed so the
    /// columns fill the row exactly; the cell height is yours. Add it to a container that has a Grid Layout Group.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GridLayoutGroup))]
    [AddComponentMenu("Mishraz/Generic UI Kit/Ui Adaptive Layout")]
    public class UiAdaptiveLayout : MonoBehaviour, ILayoutElement
    {
        [Min(1f), Tooltip("Narrowest a cell may get, in canvas units. Columns are added while this still fits.")]
        public float minCellWidth = 320f;
        [Range(1, 6), Tooltip("Never use more columns than this.")]
        public int maxColumns = 4;

        GridLayoutGroup _grid;
        RectTransform _rect;
        float _lastWidth = -1f;

        void OnEnable() { _lastWidth = -1f; Apply(); }

        void OnRectTransformDimensionsChange() { Apply(); }

        void OnValidate() { _lastWidth = -1f; }

        // A Grid Layout Group reports "columns x cell width" as its minimum width, which would keep a parent layout
        // from ever making it narrower (so it could never drop to fewer columns). Report 0 instead and let the
        // parent decide the width; heights and the preferred/flexible widths still come from the grid.
        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() { }
        public float minWidth { get { return 0f; } }
        public float preferredWidth { get { return -1f; } }
        public float flexibleWidth { get { return -1f; } }
        public float minHeight { get { return -1f; } }
        public float preferredHeight { get { return -1f; } }
        public float flexibleHeight { get { return -1f; } }
        public int layoutPriority { get { return 2; } }

        /// <summary>Number of columns that fit a container of the given width.</summary>
        public int ColumnsFor(float width)
        {
            if (_grid == null) _grid = GetComponent<GridLayoutGroup>();
            float spacing = _grid != null ? _grid.spacing.x : 0f;
            float padding = _grid != null ? _grid.padding.left + _grid.padding.right : 0f;
            int columns = Mathf.FloorToInt((width - padding + spacing) / (minCellWidth + spacing));
            return Mathf.Clamp(columns, 1, Mathf.Max(1, maxColumns));
        }

        /// <summary>Recomputes columns and cell width. Called automatically; public for tests.</summary>
        public void Apply()
        {
            if (!isActiveAndEnabled) return;
            if (_grid == null) _grid = GetComponent<GridLayoutGroup>();
            if (_rect == null) _rect = (RectTransform)transform;
            if (_grid == null) return;

            float width = _rect.rect.width;
            if (width <= 0f || Mathf.Approximately(width, _lastWidth)) return;
            _lastWidth = width;

            int columns = ColumnsFor(width);
            float usable = width - _grid.padding.left - _grid.padding.right - _grid.spacing.x * (columns - 1);
            float cell = Mathf.Max(1f, Mathf.Floor(usable / columns));

            _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            _grid.constraintCount = columns;
            var size = _grid.cellSize;
            if (!Mathf.Approximately(size.x, cell))
            {
                size.x = cell;
                _grid.cellSize = size;
            }
        }
    }
}
