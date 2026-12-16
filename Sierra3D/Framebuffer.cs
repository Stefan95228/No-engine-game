namespace Sierra3D;

public class Framebuffer
{
    public readonly int Width;
    public readonly int Height;
    public readonly uint[] Pixels;
    public readonly float[] Depthbuffer;

    public Framebuffer(int width, int height)
    {
        Width = width;
        Height = height;
        Pixels = new uint[width * height];
        Depthbuffer = new float[width * height];
    }

    public static uint PackColor(byte r, byte g, byte b)
    {
        return 0xFF000000u | ((uint)r << 16) | ((uint)g << 8) | b;
    }

    public void Clear(uint color)
    {
        Array.Fill(Pixels, color);
        Array.Fill(Depthbuffer, float.PositiveInfinity);
        
        
    }

    public void SetPixel(int x, int y, float depth, uint color)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return;

        int index = y * Width + x;
        if (depth < Depthbuffer[index])
        {
            Depthbuffer[index] = depth;
            Pixels[index] = color;
        }
    }

    public void DrawLine(int x1, int y1, int x2, int y2, uint color)
    {
       int dx = x2 - x1;
       int dy = y2 - y1;
       int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
       float xInc = dx / (float)steps;
       float yInc = dy / (float)steps;
       float x = x1;
       float y = y1;
           

       if (steps == 0)
       {
           SetPixel(x1, y1, 0f, color);
           return;
       }

       for (int i = 0; i < steps; i++)
       {
           SetPixel((int)MathF.Round(x), (int)Math.Round(y), 0f, color);
           x += xInc;
           y += yInc;
       }
    }
}