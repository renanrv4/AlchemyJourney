using UnityEngine;
using System.Collections.Generic;

public class WorldManager : MonoBehaviour
{
    private Dictionary<Vector2Int, ChunkData> chunkDataDictionary = new Dictionary<Vector2Int, ChunkData>();

    public ChunkData GetChunkData(Vector2Int chunkCoord)
    {
        if(!chunkDataDictionary.ContainsKey(chunkCoord)) {
            chunkDataDictionary[chunkCoord] = new ChunkData(chunkCoord);
        }
        return chunkDataDictionary[chunkCoord];
    }
    public void SaveChunkData(ChunkData data)
    {
        chunkDataDictionary[data.coordinate] = data;
    }
}