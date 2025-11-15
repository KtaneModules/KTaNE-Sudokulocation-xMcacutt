using UnityEngine;
using UnityEngine.UI;

namespace DefaultNamespace
{
    public class VisualizerPanel : MonoBehaviour
    {
        public static VisualizerPanel Instance;

        public RectTransform panelRoot;
        public GridLayoutGroup gridLayout;
        public Text cellPrefab;
        public RectTransform arrow;

        private Text[,] cellTexts;
        private int size;

        private void Awake()
        {
            Instance = this;
            
        }

        /// <summary>
        /// Creates the panel UI for debugging.
        /// Call once during module start.
        /// </summary>
        public void Initialize(int gridSize, int[] gridData)
        {
            size = gridSize;

            cellTexts = new Text[size, size];
            var cellSize = gridSize == 9 ? 20 : 45;
            gridLayout.cellSize = new Vector2(cellSize, cellSize);
            var textSize = gridSize == 9 ? 18 : 25;
            // Create the grid display
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    var t = Instantiate(cellPrefab, gridLayout.transform);

                    t.rectTransform.sizeDelta = new Vector2(cellSize, cellSize);
                    t.fontSize = textSize;
                    t.text = gridData[r * size + c].ToString();
                    cellTexts[r, c] = t;
                }
            }
            Canvas.ForceUpdateCanvases(); 
            arrow.SetAsLastSibling(); // ensure arrow on top
        }

        /// <summary>
        /// Updates a single cell's displayed value.
        /// </summary>
        public void UpdateCell(int row, int col, int value)
        {
            if (cellTexts != null)
                cellTexts[row, col].text = value.ToString();
        }

        /// <summary>
        /// Moves the arrow to new cell position.
        /// </summary>
        public void UpdateArrowPosition(int row, int col)
        {
            if (arrow == null || cellTexts == null)
                return;

            var cell = cellTexts[row, col].GetComponent<RectTransform>();
            arrow.position = cell.position;
        }

        /// <summary>
        /// Sets arrow rotation from direction char.
        /// </summary>
        public void SetArrowFacing(char direction)
        {
            switch (direction)
            {
                case 'U': arrow.localEulerAngles = Quaternion.Euler(0, 0, 180).eulerAngles; break;
                case 'R': arrow.localEulerAngles = Quaternion.Euler(0, 0, -90).eulerAngles; break;
                case 'D': arrow.localEulerAngles = Quaternion.Euler(0, 0, 0).eulerAngles; break;
                case 'L': arrow.localEulerAngles = Quaternion.Euler(0, 0, 90).eulerAngles; break;
            }
        }
    }
}