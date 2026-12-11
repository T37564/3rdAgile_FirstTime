using Fusion;
using UnityEngine;
using UnityEngine.UI;

public class DungeonMapGenerater : MonoBehaviour
{
    private const int PIXEL_PER_CHUNK = 16;

    private int minX;
    private int minY;

    private int mapWidthInChunks;
    private int mapHeightInChunks;

    public RectTransform MapRect => mapImage.rectTransform;

    [SerializeField] private DungeonMapSync mapSync;

    [SerializeField] private RawImage mapImage;

    [Header("Map Color")]
    [SerializeField] private Color roomColor = Color.cyan;
    [SerializeField] private Color corridorColor = Color.green;
    [SerializeField] private Color startRoomColor = Color.yellow;
    [SerializeField] private Color backgroundColor = Color.gray;

    private Texture2D generatedTexture;
    public bool IsGenerated {  get; private set; }

    [Header("Map Appearance")]
    [SerializeField, Range(0.1f, 1.0f)] private float corridorWidthRatio = 0.35f;

    private void Update()
    {
        if(IsGenerated) return;
        if(mapSync == null || mapSync.Object == null || !mapSync.Object.IsValid) return;
        if(!mapSync.IsMapReady) return;
        if (mapSync.ChunkCount <= 0) return;

        GenerateMap();

        IsGenerated = true;
    }

    private void GenerateMap()
    {
        int count = mapSync.ChunkCount;

        if (count <= 0) return;

        minX = int.MaxValue;
        minY = int.MaxValue;

        int maxX = int.MinValue;
        int maxY = int.MinValue;

        // ƒ}ƒbƒv‚Ì•`‰æ”ÍˆÍ‚ðŽæ“¾
        for (int i = 0; i < count; i++)
        {
            MapChunkData chunk = mapSync.Chunks[i];

            minX = Mathf.Min(minX, chunk.X);
            minY = Mathf.Min(minY, chunk.Y);

            maxX = Mathf.Max(maxX, chunk.X);
            maxY = Mathf.Max(maxY, chunk.Y);
        }

        mapWidthInChunks = maxX - minX + 1;
        mapHeightInChunks = maxY - minY + 1;

        int width = mapWidthInChunks * PIXEL_PER_CHUNK;
        int height = mapHeightInChunks * PIXEL_PER_CHUNK;

        // ƒeƒNƒXƒ`ƒƒ¶¬
        generatedTexture = new Texture2D(
            width,
            height,
            TextureFormat.RGBA32,
            false
        );

        generatedTexture.filterMode = FilterMode.Point;
        generatedTexture.wrapMode = TextureWrapMode.Clamp;

        // ”wŒiF‚Å‰Šú‰»
        Color[] pixels = new Color[width * height];

        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = backgroundColor;
        }

        generatedTexture.SetPixels(pixels);

        // •”‰®‚Æ’Ê˜H‚ð•`‰æ
        for (int i = 0; i < count; i++)
        {
            MapChunkData chunk = mapSync.Chunks[i];

            Color color = chunk.Type switch
            {
                MapChunkType.StartRoom => startRoomColor,
                MapChunkType.Room => roomColor,
                MapChunkType.Corridor => corridorColor,
                _ => backgroundColor
            };

            DrawChunk(generatedTexture, chunk, color);
        }

        generatedTexture.Apply();

        mapImage.texture = generatedTexture;
    }

    public Vector2 WorldToMapPosition(Vector3 worldPosition, Vector3 stageOrigin, float chunkSize)
    {
        float gridX = (worldPosition.x - stageOrigin.x) / chunkSize;
        float gridY = (worldPosition.z - stageOrigin.z) / chunkSize;

        float normalizedX = (gridX - minX + 0.5f) / mapWidthInChunks;
        float normalizedY = (gridY - minY + 0.5f) / mapHeightInChunks;

        Rect rect = MapRect.rect;

        return new Vector2((normalizedX - MapRect.pivot.x) * rect.width, (normalizedY - MapRect.pivot.y) * rect.height);
    }

    public Vector2 WorldToMapPosition(Vector3 worldPosition)
    {
        if(!IsGenerated || mapSync.ChunkSize <= 0.0f) return Vector2.zero;

        Vector3 origin = mapSync.StageOrigin;
        float chunkSize = mapSync.ChunkSize;

        float gridX = (worldPosition.x - origin.x) / chunkSize;
        float gridY = (worldPosition.z - origin.z) / chunkSize;

        float normalizedX = (gridX - minX + 0.5f) / mapWidthInChunks;
        float normalizedY = (gridY - minY + 0.5f) / mapHeightInChunks;

        Rect rect = MapRect.rect;

        return new Vector2((normalizedX - MapRect.pivot.x) * rect.width, (normalizedY - MapRect.pivot.y) * rect.height);
    }

    private void DrawChunk(Texture2D texture, MapChunkData chunk, Color color)
    {
        int size = PIXEL_PER_CHUNK;

        int startX = (chunk.X - minX) * size;
        int startY = (chunk.Y - minY) * size;

        int drawWidth = size;
        int drawHeight = size;

        // ’Ê˜H‚Ìê‡‚¾‚¯•`‰æ”ÍˆÍ‚ðk‚ß‚é
        if (chunk.Type == MapChunkType.Corridor)
        {
            int corridorWidth = Mathf.Clamp(
                Mathf.RoundToInt(size * corridorWidthRatio),
                1,
                size
            );

            bool isHorizontal = chunk.X % 2 != 0;

            if (isHorizontal)
            {
                // ‰¡’Ê˜HFc•‚ðk‚ß‚é
                drawHeight = corridorWidth;
                startY += (size - drawHeight) / 2;
            }
            else
            {
                // c’Ê˜HF‰¡•‚ðk‚ß‚é
                drawWidth = corridorWidth;
                startX += (size - drawWidth) / 2;
            }
        }

        // Žw’è”ÍˆÍ‚ð“h‚è‚Â‚Ô‚·
        for (int y = 0; y < drawHeight; y++)
        {
            for (int x = 0; x < drawWidth; x++)
            {
                texture.SetPixel(
                    startX + x,
                    startY + y,
                    color
                );
            }
        }
    }

    private void OnDestroy()
    {
        if (generatedTexture != null)
        {
            Destroy(generatedTexture);
        }
    }
}
