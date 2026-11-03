using UnityEngine;
using UnityEngine.Tilemaps;

public class Chunk : MonoBehaviour
{
    [Header("Chunk Settings")]
    [SerializeField] private Vector2Int chunkPosition;
    [SerializeField] private int chunkSize = 32;

    [Header("Tilemap")]
    [SerializeField] private Tilemap groundTilemap;

    private bool isGenerated;

    private TerrainGenerator terrainGenerator;

    public Vector2Int ChunkPosition => chunkPosition;
    public int ChunkSize => chunkSize;
    public Tilemap GroundTilemap => groundTilemap;
    public bool IsGenerated => isGenerated;
    public TerrainGenerator TerrainGenerator => terrainGenerator;

    private void Awake()
    {
        terrainGenerator = GetComponent<TerrainGenerator>();
        if (terrainGenerator == null)
        {
            Debug.LogError("TerrainGenerator component is missing on the GameObject.");
        }
    }

    public void Initialize(Vector2Int position, int size)
    {
        chunkPosition = position;
        chunkSize = size;
        isGenerated = false;

        transform.position = new Vector3(chunkPosition.x * chunkSize, chunkPosition.y * chunkSize, 0);
    }

    public void SetGenerated(bool generated)
    {
        isGenerated = generated;
    }

    public Vector2Int GetWorldPosition(Vector2Int localPosition)
    {
        return chunkPosition * chunkSize + localPosition;
    }
}
