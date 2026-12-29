using UnityEngine;

public enum FXShape { Glow, Star, Square, Coin, Ring, Rock, Plus }

// Draws the particle pictures in code, so the effects need no extra image files.
public static class FXShapes
{
    // x and y go from -1 to 1. The result is multiplied by the colour of the particle.
    public static Color Pixel(FXShape shape, float x, float y)
    {
        float r = Mathf.Sqrt(x * x + y * y);
        float shade = 1f;
        float alpha = 0f;
        switch (shape)
        {
            case FXShape.Glow:
                alpha = Mathf.Pow(Mathf.Clamp01(1f - r), 1.6f);
                break;
            case FXShape.Star: // four-pointed twinkle with a bright core
                float rays = Mathf.Clamp01(1f - (Mathf.Sqrt(Mathf.Abs(x)) + Mathf.Sqrt(Mathf.Abs(y))));
                alpha = Mathf.Clamp01(rays * 3f + Mathf.Pow(Mathf.Clamp01(1f - r * 2.2f), 2f));
                break;
            case FXShape.Square:
                alpha = Edge(0.8f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)));
                break;
            case FXShape.Coin: // darker rim, bright inner circle and a glint
                alpha = Edge(0.92f - r);
                shade = r > 0.7f ? 0.72f : r > 0.62f ? 0.5f : 0.95f;
                if (r < 0.62f && Mathf.Abs(x + y * 0.5f + 0.15f) < 0.12f) shade = 1.25f;
                break;
            case FXShape.Ring:
                alpha = Mathf.Clamp01(1f - Mathf.Abs(r - 0.8f) / 0.16f);
                break;
            case FXShape.Rock: // uneven outline, lit from the top left
                float angle = Mathf.Atan2(y, x);
                float outline = 0.72f + 0.1f * Mathf.Sin(angle * 3f + 1f) + 0.07f * Mathf.Sin(angle * 5f);
                alpha = Edge(outline - r);
                shade = Mathf.Clamp(0.78f + (y - x) * 0.25f, 0.45f, 1f);
                break;
            case FXShape.Plus:
                float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                float arm = Mathf.Max(Mathf.Min(0.28f - ax, 0.85f - ay), Mathf.Min(0.28f - ay, 0.85f - ax));
                alpha = Edge(arm);
                break;
        }
        return new Color(Mathf.Clamp01(shade), Mathf.Clamp01(shade), Mathf.Clamp01(shade), alpha);
    }

    static float Edge(float distance)
    {
        return Mathf.Clamp01(distance * 24f);
    }

    public static Texture2D Create(FXShape shape, int size = 64)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true);
        texture.name = "FX " + shape;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        var pixels = new Color[size * size];
        for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
                pixels[py * size + px] = Pixel(shape, (px + 0.5f) / size * 2f - 1f, (py + 0.5f) / size * 2f - 1f);
        texture.SetPixels(pixels);
        texture.Apply(true, true);
        return texture;
    }
}
