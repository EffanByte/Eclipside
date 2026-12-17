using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
internal sealed class SpriteBurst : MonoBehaviour
{
    private SpriteRenderer image;
    private Sprite[] frames;
    private float frameRate;
    private float elapsed;
    private bool loop;

    internal static SpriteRenderer Play(string effectName, Sprite[] frames, float frameRate, Vector2 origin,
        float scale, Renderer source, Color tint, Transform parent = null, bool loop = false, float phase = 0f)
    {
        if (frames == null || frames.Length == 0 || frames[0] == null || frameRate <= 0f) return null;

        var effect = new GameObject(effectName, typeof(SpriteBurst));
        effect.transform.position = origin;
        effect.transform.localScale = new Vector3(scale, scale, 1f);
        if (parent != null) effect.transform.SetParent(parent, true);

        var burst = effect.GetComponent<SpriteBurst>();
        burst.frames = frames;
        burst.frameRate = frameRate;
        burst.loop = loop;
        burst.elapsed = loop ? Mathf.Repeat(phase, 1f) * frames.Length / frameRate : 0f;
        burst.image = effect.GetComponent<SpriteRenderer>();
        burst.image.sprite = frames[Mathf.FloorToInt(burst.elapsed * frameRate) % frames.Length];
        burst.image.color = tint;
        burst.image.sortingLayerID = source.sortingLayerID;
        burst.image.sortingOrder = source.sortingOrder + 1;
        return burst.image;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (loop) elapsed %= frames.Length / frameRate;
        int frame = Mathf.FloorToInt(elapsed * frameRate);
        if (frame >= frames.Length)
        {
            Destroy(gameObject);
            return;
        }

        image.sprite = frames[frame];
    }
}
