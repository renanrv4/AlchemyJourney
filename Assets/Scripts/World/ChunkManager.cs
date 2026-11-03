using UnityEngine;
using System.Collections.Generic;

public class ChunkManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerTransform;
    [SerializeField] private GameObject chunkPrefab;
    [SerializeField] private WorldManager worldManager;

    [Header("Settings")]
    [SerializeField] private int chunkSize = 32;
    [SerializeField] private int viewDistance = 1;

    private Dictionary<Vector2Int, Chunk> chunks = new Dictionary<Vector2Int, Chunk>();

    private Vector2Int currentChunkCoord;

    private void Start()
    {
        currentChunkCoord = GetPlayerChunkCoord();
        GenerateChunksAroundPlayer();
    }

    private void Update()
    {
        Vector2Int playerChunk = GetPlayerChunkCoord();

        if(playerChunk == currentChunkCoord) {
            return;
        }

        currentChunkCoord = playerChunk;

        GenerateChunksAroundPlayer();  
        UnloadChunks();  
    }

    private Vector2Int GetPlayerChunkCoord()
    {
        return new Vector2Int(
            Mathf.FloorToInt(playerTransform.position.x / chunkSize),
            Mathf.FloorToInt(playerTransform.position.y / chunkSize)
        );
    }

    private void GenerateChunksAroundPlayer()
    {
        for(int x = -viewDistance; x <= viewDistance; x++) {
            for(int y = -viewDistance; y <= viewDistance; y++) {
                Vector2Int chunkCoord = new Vector2Int(currentChunkCoord.x + x, currentChunkCoord.y + y);
                if(chunks.ContainsKey(chunkCoord)) {
                    continue;
                }
                GameObject chunkObject = Instantiate(chunkPrefab, transform);
                Chunk chunk = chunkObject.GetComponent<Chunk>();
                
                ChunkData chunkData = worldManager.GetChunkData(chunkCoord);

                chunk.Initialize(chunkCoord, chunkSize, chunkData);
                chunks.Add(chunkCoord, chunk);
                chunk.TerrainGenerator.Generate();
            }
        }
    }

    private void UnloadChunks()
    {
        List<Vector2Int> chunksToRemove = new List<Vector2Int>();

        foreach(var entry in chunks) {
            Vector2Int coord = entry.Key;

            int distanceX = Mathf.Abs(coord.x - currentChunkCoord.x);
            int distanceY = Mathf.Abs(coord.y - currentChunkCoord.y);

            if(distanceX > viewDistance || distanceY > viewDistance) {
                chunksToRemove.Add(coord);
            }
        }

        foreach(Vector2Int coord in chunksToRemove) {
            worldManager.SaveChunkData(chunks[coord].ChunkData);
            Destroy(chunks[coord].gameObject);
            chunks.Remove(coord);
        }
    }
}