using UnityEngine;
using System.Collections.Generic;

[ExecuteAlways] // Ensures the script runs in editor
public class WorldGrid : MonoBehaviour
{
    public RoomSequencer roomSequencer;
    
    public enum CellType { None, Room }

    public float gridScale = 1;
    public int gridX = 2;
    public int gridY = 2;

    [Header("Debug")]
    public float gizmoSize = 0.08f;
    public Vector2 vertexSpacing = new Vector2(1f, 1f);

    [System.Serializable]

    public class Vertice
    {
        public Vector3 verticeWorldPosition;

        public int stackID = 0;
    }

    [System.Serializable]
    public class Cell
    {
        public Vector3 cellWorldPosition;
        public int stackID;
        public bool occupied;
    }
    [System.Serializable]
    public class doorTransformationData
    {
        public Vector3 position;
        public Quaternion rotation;
    }

    public List<Vertice> vertex = new List<Vertice>();
    public List<Cell> cells = new List<Cell>();
    public List<doorTransformationData> doorTransformations = new List<doorTransformationData>();


    void OnValidate()
    {
        CreateVertices();
        CreateCells();
    }

    void CreateCells()
    {
        cells.Clear();

        // Not enough vertices to form cells
        if (gridX < 2 || gridY < 2)
            return;

        for (int x = 0; x < gridX - 1; x++)
        {
            for (int y = 0; y < gridY - 1; y++)
            {
                int bottomLeftIndex  = x * gridY + y;
                int topLeftIndex     = x * gridY + (y + 1);
                int bottomRightIndex = (x + 1) * gridY + y;
                int topRightIndex    = (x + 1) * gridY + (y + 1);

                Vertice bl = vertex[bottomLeftIndex];
                Vertice tl = vertex[topLeftIndex];
                Vertice br = vertex[bottomRightIndex];
                Vertice tr = vertex[topRightIndex];

                // Center of the 4 vertices
                Vector3 cellCenter =
                    (bl.verticeWorldPosition +
                    tl.verticeWorldPosition +
                    br.verticeWorldPosition +
                    tr.verticeWorldPosition) / 4f;

                bool occupied =
                    bl.stackID > 0 &&
                    tl.stackID > 0 &&
                    br.stackID > 0 &&
                    tr.stackID > 0;

                int cellStackID = Mathf.Min(
                    bl.stackID,
                    tl.stackID,
                    br.stackID,
                    tr.stackID
                );

                Cell cell = new Cell
                {
                    cellWorldPosition = cellCenter,
                    occupied = occupied,
                    stackID = occupied ? cellStackID : 0
                };

                cells.Add(cell);
            }
        }
    }

    void CreateVertices()
    {
        vertex.Clear();

        for (int x = 0; x < gridX; x++)
        {
            for (int y = 0; y < gridY; y++)
            {
                Vector3 localPos = new Vector3(
                    x * vertexSpacing.x,
                    0f,
                    y * vertexSpacing.y
                );

                Vector3 worldPos = transform.TransformPoint(localPos);

                Vertice vertice = new Vertice
                {
                    verticeWorldPosition = worldPos,
                    stackID = 0
                };

                vertex.Add(vertice);
            }
        }
    }

    void OnDrawGizmos()
    {

        if (gridX <= 0 || gridY <= 0)
            return;

        if (vertex == null || vertex.Count == 0)
            return;

        foreach (var vertextInfo in vertex)
        {
            // Base position from X/Z
            Vector3 localPoint = new Vector3(
                vertextInfo.verticeWorldPosition.x - transform.position.x,
                0f,
                vertextInfo.verticeWorldPosition.z - transform.position.z
            );

            // Add Y offset based on ID/stackID
            float yOffset = 0.5f * vertextInfo.stackID;
            localPoint.y += yOffset;

            // Convert back to world space
            Vector3 worldPoint = transform.TransformPoint(localPoint);

            // Draw sphere
            Gizmos.color = Color.white;
            Gizmos.DrawSphere(worldPoint, gizmoSize);
        }
        if (cells != null)
        {
            foreach (var cell in cells)
            {
                Gizmos.color = cell.occupied ? new Color(0,1,0,1) : new Color(1,1,1,0.25f);
                Vector3 cubePosition = cell.cellWorldPosition;
                if (cell.occupied)
                    cubePosition.y += 2f;
                Gizmos.DrawCube(cubePosition, new Vector3(vertexSpacing.x * 0.9f, 0.01f, vertexSpacing.y * 0.9f));
            }
        }

    }
    public void UpdateGrid(LocalGrid localGrid, float tolerance = 0.01f)
    {
        if (localGrid == null || localGrid.cellVertices == null)
            return;

        foreach (var cell in vertex)
        {
            foreach (var vertex in localGrid.cellVertices)
            {
                Vector3 vertexWorldPos =
                    localGrid.transform.TransformPoint(vertex.vertexPosition);

                if (Vector3.Distance(cell.verticeWorldPosition, vertexWorldPos) <= tolerance)
                {
                    cell.stackID++;
                }
            }
            foreach (var vertex in localGrid.internalCellVertices)
            {
                Vector3 vertexWorldPos =
                    localGrid.transform.TransformPoint(vertex.vertexPosition);

                if (Vector3.Distance(cell.verticeWorldPosition, vertexWorldPos) <= tolerance)
                {
                    cell.stackID++;
                }
            }
        }

        // 🔴 THIS WAS MISSING
        CreateCells();
    }


}

