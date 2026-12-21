using System.ComponentModel.Design;
using System.Xml;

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

    public Framebuffer(int width, int height, uint[] pixels, float[] depthbuffer)
    {
        Width = width;
        Height = height;
        Pixels = pixels;
        Depthbuffer = depthbuffer;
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

    public void FillTriangle(int x0, int y0, float z0, int x1, int y1, float z1, int x2, int y2, float z2, uint color)
    {
        int minX = Math.Max(0, Math.Min(x0, Math.Min(x1, x2)));
        int maxX = Math.Min(Width - 1, Math.Max(x0, Math.Max(x1, x2)));
        int minY = Math.Max(0, Math.Min(y0, Math.Min(y1, y2)));
        int maxY = Math.Min(Height - 1, Math.Max(y0, Math.Max(y1, y2)));
        float area = Edge(x0, y0, x1, y1, x2, y2);
      
        
        if (Math.Abs(area) < 0.001f)
        {
            return;
        }

        for (int py = minY; py <= maxY; py++)
        {
            for (int px = minX; px <= maxX; px++)
            {
                float cx = px + 0.5f;
                float cy = py + 0.5f;
                float w0 = Edge(x1, y1, x2, y2, cx, cy);
                float w1 = Edge(x2, y2, x0, y0, cx, cy);
                float w2 = Edge(x0, y0, x1, y1, cx, cy);
                
                if ((w0 >= 0 && w1 >= 0 && w2 >= 0) || (w0 <= 0 && w1 <= 0 && w2 <= 0))
                {
                    w0 /= area;
                    w1 /= area;
                    w2 /= area;
                    float depth = w0 * z0 + w1 * z1 + w2 * z2;
                    SetPixel(px, py, depth, color);
                }
            }
        }
        


    }

    public void DrawRect(int x, int y, int w, int h, uint color)
    {
       
        for (int py = y; py < y + h; py++)
        {
            for (int px = x; px < x + w; px++)
            {
                if (px >= 0 && px < Width && py >= 0 && py < Height)
                {
                    Pixels[py * Width + px] = color;
                }
            }
        }
        
    }
    
    static readonly string[] Font3x5 = {"111101101101111", "010110010010111","111001111100111", "111001111001111", "101101111001001", "111100111001111", "111100111101111", "111001001001001", "111101111101111", "111101111001111"};

    public void DrawDigit(int digit, int x, int y, int scale, uint color)
    {
        for (int row = 0; row < 5; row++)
        {
            for (int col = 0; col < 3; col++)
            {
                if (Font3x5[digit][row * 3 + col] == '1')
                {
                    DrawRect(x + col * scale , y + row * scale, scale, scale, color);
                }
            }
        }
    }

    public void DrawNumber(int number, int x, int y, int scale, uint color)
    {
        string s = number.ToString();
        for (int i = 0; i < s.Length; i++)
        {
            int d = s[i] - '0';
            DrawDigit(d, x + i * (4 * scale), y, scale, color);
        }
    }

    private static string GetGlyph3x5(char c)
    {
        if (c >= '0' && c <= '9')
            return Font3x5[c - '0'];
        return char.ToUpperInvariant(c)
            switch 
            {
                'A' => "010101111101101", 'B' => "110101110101110", 'C' => "111100100100111", 'D' => "110101101101110", 'E' => "111100111100111", 'F' => "111100111100100", 'G' => "111100101101111",
                'H' => "101101111101101", 'I' => "111010010010111", 'L' =>"100100100100111", 'M' => "101111111101101", 'N' => "111101101101101",
                'O' => "111101101101111", 'P' => "111101111100100", 'R' => "110101110101101", 'S' => "111100111001111", 'T' => "111010010010010",
                'U' => "101101101101111", 'V' => "101101101101010", 'W' => "101101111111101", 'Y' => "101101010010010", _ => "000000000000000"
            };
    }

    public void DrawText(string text, int x, int y, int scale, uint color)
    {
        for (int i = 0; i < text.Length; i++)
        {
            string glyph = GetGlyph3x5(text[i]);
            for (int row = 0; row < 5; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    if (glyph[row * 3 + col] == '1')
                    {
                        DrawRect(x + i * (4 * scale) + col * scale, y + row * scale, scale, scale, color);
                    }
                }
            }
        }
    }
    

    private static float Edge(float ax, float ay, float bx, float by, float px, float py)
    {
       
        return ((px - ax) * (by - ay) - (py - ay) * (bx - ax));
        
    }
    
}