using System.Collections.Generic;
using UnityEngine;

public class RoomInformation : MonoBehaviour
{
    [System.Serializable]
    public class RoomData
    {
        [Header("Room Info")]
        public string roomName;
        public int roomID;
        public GameObject roomPrefab;
        public float spawnChance;
        public int maxSpawns;
    }
    
    public List<RoomData> roomsInDatabase = new List<RoomData>();
}
