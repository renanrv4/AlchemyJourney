using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ObstacleData
{
    public Vector2Int position;
    public int patternIndex;

    public ObstacleData(Vector2Int position, int patternIndex)
    {
        this.position = position;
        this.patternIndex = patternIndex;
    }
}

[System.Serializable]
public class ChunkData
{
    public Vector2Int coordinate;
    public bool obstaclesGenerated;
    public List<ObstacleData> obstacles = new List<ObstacleData>();

    public ChunkData(Vector2Int position)
    {
        coordinate = position;
        obstaclesGenerated = false;
    }
}