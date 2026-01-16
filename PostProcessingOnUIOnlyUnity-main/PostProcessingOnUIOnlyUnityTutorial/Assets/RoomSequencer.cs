using System.Threading.Tasks;
using UnityEngine;

public class RoomSequencer : MonoBehaviour
{
    public WorldGrid worldGridObject;          // Assign in Inspector
    public  GameObject currentRoom;   // Optional for future use
    public RoomInformation roomInformationObject; // Assign in Inspector
    public ControlSettings controlSettingsObject; // Assign in Inspector
    public int maxRooms = 10;
    private int roomsSpawned = 0;

    void Start()
    {
        Task.Delay(100).Wait(); // Small delay to ensure WorldGrid initializes first
        SpawnFirstRoom();
        SpawnNextRoom();
    }

    void SpawnFirstRoom()
    {
        // Null checks
        if (roomInformationObject == null || roomInformationObject.roomsInDatabase.Count == 0)
        {
            Debug.LogWarning("No rooms assigned in RoomInformation!");
            return;
        }

        if (worldGridObject == null)
        {
            Debug.LogWarning("WorldGrid not assigned!");
            return;
        }

        // Pick the first room
        RoomInformation.RoomData firstRoom = roomInformationObject.roomsInDatabase[Random.Range(0, roomInformationObject.roomsInDatabase.Count)];

        if (firstRoom.roomPrefab == null)
        {
            Debug.LogWarning("Room prefab is null!");
            return;
        }

        // Find the "center vertex" index
        int centerXIndex = Mathf.FloorToInt(worldGridObject.gridX / 2f);
        int centerYIndex = Mathf.FloorToInt(worldGridObject.gridY / 2f);

        // Calculate local position of that vertex
        Vector3 centerVertexLocal = new Vector3(
            centerXIndex * worldGridObject.vertexSpacing.x,
            0f,
            centerYIndex * worldGridObject.vertexSpacing.y
        );

        // Convert to world position
        Vector3 centerVertexWorld = worldGridObject.transform.TransformPoint(centerVertexLocal);

        // Random 90-degree rotation
        int randomRotation = Random.Range(0, 4);
        Quaternion rotation = Quaternion.Euler(0f, 90f * randomRotation, 0f);

        // Spawn the room
        GameObject roomInstance = Instantiate(firstRoom.roomPrefab, centerVertexWorld, rotation);
        roomInstance.name = firstRoom.roomName;

        Debug.Log($"Spawned room '{firstRoom.roomName}' on vertex ({centerXIndex},{centerYIndex}) at {centerVertexWorld} with rotation {rotation.eulerAngles.y}°");

        currentRoom = roomInstance;

        LocalGrid roomLocalGrid = roomInstance.GetComponent<LocalGrid>();
        
        worldGridObject.UpdateGrid(roomLocalGrid, 0.01f);
        foreach (var doorTransforms in roomLocalGrid.doorTransforms)
        {
            // Convert door local position to world position
            worldGridObject.doorTransformations.Add(new WorldGrid.doorTransformationData
            {
                position = doorTransforms.position,
                rotation = doorTransforms.rotation
            });
        }
        
        roomsSpawned++;
    }

    void SpawnNextRoom()
    {
        // Future implementation for spawning additional rooms
    }
}
