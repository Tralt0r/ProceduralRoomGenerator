using UnityEngine;
using System.Collections.Generic;


public class LocalGrid : MonoBehaviour
{
    [System.Serializable]
    public class Vertices
    {
        public Vector3 vertexPosition; // LOCAL space
        public int cellID;
    }
    public List<Vertices> cellVertices;
    public List<Vertices> internalCellVertices;
    [System.Serializable]
    public class transformationData
    {
        public Vector3 position;
        public Quaternion rotation;
    }
    public List<transformationData> doorTransforms;

    void OnDrawGizmos()
    {
        if (cellVertices == null || cellVertices.Count < 2)
            return;

        // Draw lines
        Gizmos.color = Color.yellow;
        for (int i = 0; i < cellVertices.Count; i++)
        {
            Vector3 currentWorld = transform.TransformPoint(cellVertices[i].vertexPosition);
            Vector3 nextWorld = transform.TransformPoint(
                cellVertices[(i + 1) % cellVertices.Count].vertexPosition);

            Gizmos.DrawLine(currentWorld, nextWorld);
        }

        // Draw vertices
        for (int i = 0; i < cellVertices.Count; i++)
        {
            Gizmos.color = cellVertices[i].cellID > 0 ? Color.blue : Color.green;
            Vector3 worldPos = transform.TransformPoint(cellVertices[i].vertexPosition);
            Gizmos.DrawSphere(worldPos, 0.1f);
        }

        // Find matching ID pairs and draw cube
        DrawDoorCubes();
        // Draw filled mesh for the cell
        DrawFilledCellGrid();
    }

    void DrawDoorCubes()
    {
        Gizmos.color = new Color(0, 0, 1, 1f);

        for (int i = 0; i < cellVertices.Count; i++)
        {
            if (cellVertices[i].cellID <= 0)
                continue;

            for (int j = i + 1; j < cellVertices.Count; j++)
            {
                if (cellVertices[i].cellID != cellVertices[j].cellID)
                    continue;

                // Local positions
                Vector3 localA = cellVertices[i].vertexPosition;
                Vector3 localB = cellVertices[j].vertexPosition;

                // Midpoint (LOCAL)
                Vector3 localMid = (localA + localB) * 0.5f;

                // Convert midpoint to WORLD
                Vector3 worldPos = transform.TransformPoint(localMid);

                // Direction along wall (LOCAL → WORLD)
                Vector3 localDir = (localB - localA).normalized;
                Vector3 worldDir = transform.TransformDirection(localDir);

                // Perpendicular direction (door forward)
                Vector3 doorForward = Vector3.Cross(worldDir, Vector3.up);

                // Draw cube at midpoint
                Gizmos.DrawCube(worldPos, Vector3.one * 0.2f);

                // Draw arrow for rotation
                float arrowLength = 0.5f;
                Vector3 arrowEnd = worldPos + doorForward * arrowLength;
                Gizmos.DrawLine(worldPos, arrowEnd);

                // Optional: small lines for arrowhead
                Vector3 right = Quaternion.LookRotation(doorForward) * Quaternion.Euler(0, 150, 0) * Vector3.forward;
                Vector3 left  = Quaternion.LookRotation(doorForward) * Quaternion.Euler(0, -150, 0) * Vector3.forward;
                Gizmos.DrawLine(arrowEnd, arrowEnd + right * 0.1f);
                Gizmos.DrawLine(arrowEnd, arrowEnd + left * 0.1f);
            }
        }
    }

    void DrawFilledCellGrid()
    {
        if (cellVertices == null || cellVertices.Count < 3)
            return;

        // Convert vertices to world bounds
        Bounds b = new Bounds(
            transform.TransformPoint(cellVertices[0].vertexPosition),
            Vector3.zero
        );

        foreach (var v in cellVertices)
            b.Encapsulate(transform.TransformPoint(v.vertexPosition));

        Gizmos.color = new Color(1f, 0f, 0f, 0.25f);

        float step = 0.5f; // grid resolution (match your grid size)

        for (float x = b.min.x; x < b.max.x; x += step)
        {
            for (float z = b.min.z; z < b.max.z; z += step)
            {
                Vector3 p = new Vector3(
                    x + step * 0.5f,
                    b.center.y,
                    z + step * 0.5f
                );


                if (PointInsideGridShape(p))
                    Gizmos.DrawCube(p, new Vector3(step, 0.01f, step));
            }
        }
    }

    bool PointInsideGridShape(Vector3 worldPoint)
    {
        int crossings = 0;

        for (int i = 0; i < cellVertices.Count; i++)
        {
            Vector3 a = transform.TransformPoint(cellVertices[i].vertexPosition);
            Vector3 b = transform.TransformPoint(
                cellVertices[(i + 1) % cellVertices.Count].vertexPosition
            );

            // Only vertical edges count
            if (Mathf.Abs(a.x - b.x) > 0.01f)
                continue;

            if (worldPoint.z > Mathf.Min(a.z, b.z) &&
                worldPoint.z <= Mathf.Max(a.z, b.z) &&
                worldPoint.x < a.x)
            {
                crossings++;
            }
        }

        return (crossings % 2) == 1;
    }



    void StoreDoors()
    {
        if (doorTransforms == null)
            doorTransforms = new List<transformationData>();
        else
            doorTransforms.Clear();

        for (int i = 0; i < cellVertices.Count; i++)
        {
            if (cellVertices[i].cellID <= 0)
                continue;

            for (int j = i + 1; j < cellVertices.Count; j++)
            {
                if (cellVertices[i].cellID != cellVertices[j].cellID)
                    continue;

                Vector3 localA = cellVertices[i].vertexPosition;
                Vector3 localB = cellVertices[j].vertexPosition;

                Vector3 localMid = (localA + localB) * 0.5f;
                Vector3 worldPos = transform.TransformPoint(localMid);

                Vector3 localDir = (localB - localA).normalized;
                Vector3 worldDir = transform.TransformDirection(localDir);

                Vector3 doorForward = Vector3.Cross(worldDir, Vector3.up);

                // If doorForward is too small (parallel case), fallback
                if (doorForward.sqrMagnitude < 1e-6f)
                    doorForward = Vector3.forward;

                doorForward.y = 0; // make sure it’s flat
                doorForward.Normalize();

                // Compute Y rotation in degrees
                float yRotation = Mathf.Atan2(doorForward.x, doorForward.z) * Mathf.Rad2Deg;

                // Snap to nearest 90 degrees
                yRotation = Mathf.Round(yRotation / 90f) * 90f;

                Quaternion doorRotation = Quaternion.Euler(0, yRotation, 0);

                doorTransforms.Add(new transformationData
                {
                    position = worldPos,
                    rotation = doorRotation
                });
            }
        }
    }


    public void Awake()
    {
        StoreDoors();
    }
}
