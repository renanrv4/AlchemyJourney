using UnityEngine;
using UnityEngine.Tilemaps;

[System.Serializable]
public class WeightedTile
{
    public TileBase tile;
    [Min(0)] public float weight = 1f;
}

public class TerrainGenerator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Tilemap groundTilemap;
    
    [SerializeField] private WeightedTile[] groundTiles;

    [Header("Chunk Settings")]
    [SerializeField] private int chunkSize = 32;

    private void Start()
    {
        GenerateGround();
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

    private void GenerateGround()
    {
        if(groundTiles == null || groundTiles.Length == 0)
        {
            Debug.LogError("Ground tiles are not assigned.");
            return;
        }
        for(int x = 0; x < chunkSize; x++) {
            for(int y = 0; y < chunkSize; y++) {
                Vector3Int position = new Vector3Int(x, y, 0);
                TileBase tile = GetRandomGroundTile();
                groundTilemap.SetTile(position, tile);
            }
        }
    }
}