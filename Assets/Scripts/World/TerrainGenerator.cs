using UnityEngine;
using UnityEngine.Tilemaps;

[System.Serializable]
public class WeightedTile
{
    public TileBase tile;
    [Min(0)] public float weight = 1f;
}

[System.Serializable]
public class WeightedObstaclePattern
{
    public GameObject prefab;
    [Min(0)] public float weight = 1f;

    [HideInInspector]
    public Vector2Int size;
    [HideInInspector]
    public Vector3Int minPosition;
}

public class TerrainGenerator : MonoBehaviour
{
    
    [Header("Ground Settings")]
    [SerializeField] private WeightedTile[] groundTiles;

    [Header("Obstacle Settings")]
    [SerializeField] private WeightedObstaclePattern[] obstaclePatterns;
    [SerializeField, Range(0f, 1f)] private float obstacleProbability = 0.01f;

    [SerializeField] private int safeZoneRadius = 10;
    [SerializeField] private Vector2Int playerStartPosition = Vector2Int.zero;

    private bool[,] occupiedPositions;
    [SerializeField] private int obstacleSpacing = 10;

    private Chunk chunk;
    
    private void Awake()
    {
        chunk = GetComponent<Chunk>();
        if (chunk == null) {
            Debug.LogError("Chunk component is missing on the GameObject.");
        }
    }

    public void Generate()
    {
        if (chunk == null) {
            Debug.LogError("Chunk reference is not assigned.");
            return;
        }

        foreach (WeightedObstaclePattern pattern in obstaclePatterns) {
            if(pattern.prefab != null) {
                CalculatePatternSize(pattern);
            }
        }

        occupiedPositions = new bool[chunk.ChunkSize, chunk.ChunkSize];
        
        GenerateGround();
        GenerateObstacles();   
        chunk.SetGenerated(true);
    }

    private void GenerateGround()
    {
        if(groundTiles == null || groundTiles.Length == 0)
        {
            Debug.LogError("Ground tiles are not assigned.");
            return;
        }
        for(int x = 0; x < chunk.ChunkSize; x++) {
            for(int y = 0; y < chunk.ChunkSize; y++) {
                Vector3Int position = new Vector3Int(x, y, 0);
                TileBase tile = GetRandomGroundTile();
                chunk.GroundTilemap.SetTile(position, tile);
            }
        }
    }

    private TileBase GetRandomGroundTile()
    {
        float totalWeight = 0f;

        foreach(WeightedTile groundTile in groundTiles)
        {
            totalWeight += groundTile.weight;
        }

        float randomValue = Random.Range(0f, totalWeight);

        foreach(WeightedTile groundTile in groundTiles)
        {
            randomValue -= groundTile.weight;

            if(randomValue <= 0f)
            {
                return groundTile.tile;
            }
        }

        return groundTiles[groundTiles.Length - 1].tile;
    }

    private void CalculatePatternSize(WeightedObstaclePattern pattern)
    {
        Tilemap tilemap = pattern.prefab.GetComponentInChildren<Tilemap>();

        if(tilemap == null) {
            Debug.LogError($"No Tilemap found in {pattern.prefab.name}");
            return;
        }

        BoundsInt bounds = tilemap.cellBounds;

        bool found = false;
        Vector3Int min = Vector3Int.zero;
        Vector3Int max = Vector3Int.zero;

        foreach (Vector3Int position in bounds.allPositionsWithin) {
            if (!tilemap.HasTile(position)) {
                continue;
            }
            if(!found) {
                min = max = position;
                found = true;
            }
            else {
                min = Vector3Int.Min(min, position);
                max = Vector3Int.Max(max, position);
            }
        }

        if(!found) {
            return;
        }

        pattern.minPosition = min;
        pattern.size = new Vector2Int(
            max.x - min.x + 1,
            max.y - min.y + 1
        );
    }

    private void GenerateObstacles()
    {
        for(int x = 0; x < chunk.ChunkSize; x++) {
            for(int y = 0; y < chunk.ChunkSize; y++) {
                if(Random.value > obstacleProbability) {
                    continue;
                }
                Vector2Int position = new Vector2Int(x, y);
                if(IsInsideSafeZone(position)) {
                    continue;
                }
                WeightedObstaclePattern selectedPattern = GetRandomObstaclePattern();
                if(selectedPattern == null || selectedPattern.prefab == null) {
                    continue;
                }
                if(!CanPlaceObstacle(position, selectedPattern.size)) {
                    continue;
                }
                PlacePattern(position, selectedPattern);
            }
        }
    }

    private bool IsInsideSafeZone(Vector2Int position)
    {
        Vector2Int worldPosition = chunk.ChunkPosition * chunk.ChunkSize + position;
        Vector2Int difference = worldPosition - playerStartPosition;
        return difference.sqrMagnitude <= safeZoneRadius * safeZoneRadius;
    }

    private WeightedObstaclePattern GetRandomObstaclePattern()
    {
        float totalWeight = 0f;
        foreach(WeightedObstaclePattern pattern in obstaclePatterns) {
            totalWeight += pattern.weight;
        }

        if(totalWeight <= 0f) {
            return null;
        }

        float randomValue = Random.Range(0f, totalWeight);

        foreach(WeightedObstaclePattern pattern in obstaclePatterns) {
            randomValue -= pattern.weight;
            if(randomValue <= 0f) {
                return pattern;
            }
        }
        return obstaclePatterns[obstaclePatterns.Length - 1];
    }

    private bool CanPlaceObstacle(Vector2Int position, Vector2Int size)
    {
        int minX = position.x - obstacleSpacing;
        int minY = position.y - obstacleSpacing;
        int maxX = position.x + size.x + obstacleSpacing;
        int maxY = position.y + size.y + obstacleSpacing;

        if(position.x < 0 || position.y < 0 || position.x + size.x > chunk.ChunkSize || position.y + size.y > chunk.ChunkSize) {
            return false;
        }
        for(int x = minX; x < maxX; x++) {
            for(int y = minY; y < maxY; y++) {
                if (x < 0 || y < 0 || x >= chunk.ChunkSize || y >= chunk.ChunkSize) {
                    continue;
                }

                if(occupiedPositions[x, y]) {
                    return false;
                }
            }
        }
        return true;
    }

    private void PlacePattern(Vector2Int position, WeightedObstaclePattern pattern)
    {
        Vector3Int cell = new Vector3Int(position.x, position.y, 0);
        Vector3Int origin = cell - pattern.minPosition;

        Vector3 localPosition = chunk.GroundTilemap.CellToLocal(origin);

        GameObject obstacle = Instantiate(pattern.prefab, chunk.transform);
        obstacle.transform.localPosition = localPosition;
        for(int x = position.x; x < position.x + pattern.size.x; x++) {
            for(int y = position.y; y < position.y + pattern.size.y; y++) {
                occupiedPositions[x, y] = true;
            }
        }
    }
}