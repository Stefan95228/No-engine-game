using System;
using Sierra3D;
using Silk.NET.SDL;

unsafe class Program
{
    static void Main()
    {
        const int width = 640;
        const int height = 360;

        var sdl = Sdl.GetApi();
        sdl.Init(Sdl.InitVideo);

        var window = sdl.CreateWindow("Sierra3D", Sdl.WindowposCentered, Sdl.WindowposCentered, width * 2, height * 2,
            (uint)WindowFlags.Shown);

        var renderer = sdl.CreateRenderer(window, -1, (uint)RendererFlags.Accelerated);
        var texture = sdl.CreateTexture(renderer, (uint)PixelFormatEnum.Argb8888, (int)TextureAccess.Streaming, width,
            height);
        
        var fb = new Framebuffer(width, height);
        bool running = true;
        ulong lastTicks = sdl.GetTicks64();

        Vec3[] vertices =
        {
            new Vec3(-1, -1, -1), new Vec3(1, -1, -1), new Vec3(1, 1, -1), new Vec3(-1, 1, -1), new Vec3(-1, -1, 1),
            new Vec3(1, -1, 1), new Vec3(1, 1, 1), new Vec3(-1, 1, 1)
        };

        int[,] edges =
        {
            { 0, 1 }, { 1, 2 }, { 2, 3 }, { 3, 0 }, { 4, 5 }, { 5, 6 }, { 6, 7 }, { 7, 4 }, { 0, 4 }, { 1, 5 },
            { 2, 6 }, { 3, 7 }
        };
        int[,] triangles =
        {
            { 0, 1, 2 }, { 0, 2, 3 }, { 5, 4, 7 }, { 5, 7, 6 }, { 4, 0, 3 }, { 4, 3, 7 }, { 1, 5, 6 }, { 1, 6, 2 },
            { 3, 2, 6 }, { 3, 6, 7 }, { 4, 5, 1 }, { 4, 1, 0 }
        };

        int[] screenX = new int[8];
        int[] screenY = new int[8];
        Vec3[] rotatedVerts = new Vec3[8];
        float angle = 0f;
        Vec3 lightDir = new Vec3(0.4f, 0.7f, -0.6f).Normalize();
        

        while (running)
        {
            ulong now = sdl.GetTicks64();
            float dt = Math.Min((now - lastTicks) / 1000f, 0.05f);
            lastTicks = now;

            Event ev;
            while (sdl.PollEvent(&ev) != 0)
            {
                if (ev.Type == (uint)EventType.Quit)
                running = false;
            }

            fb.Clear(Framebuffer.PackColor(18, 22, 36)); 
            angle += dt;

            for (int i = 0; i < 8; i++)
            {
                Vec3 rotated = vertices[i].RotateY(angle).RotateX(angle * 0.5f);

                float z = rotated.Z + 4f;
                rotated.Z = z;
                rotatedVerts[i] = rotated;
                screenX[i] = (int)((rotated.X / z) * 320f + width / 2f);
                screenY[i] = (int)((-rotated.Y / z) * 320f + height / 2f);
            }

            for (int i = 0; i < 12; i++)
            {

                int i0 = triangles[i, 0];
                int i1 = triangles[i, 1];
                int i2 = triangles[i, 2];
                Vec3 v0 = rotatedVerts[i0];
                Vec3 v1 = rotatedVerts[i1];
                Vec3 v2 = rotatedVerts[i2];
                Vec3 normal = Vec3.Cross(v2 - v0, v1 - v0).Normalize();
                float light = Math.Clamp(Vec3.Dot(normal, lightDir), 0.15f, 1.0f);
                byte red = (byte)(70 * light);
                byte green = (byte)(180 * light);
                byte blue = (byte)(255 * light);
                uint shadedColor = Framebuffer.PackColor(red, green, blue);
                fb.FillTriangle(screenX[i0], screenY[i0], v0.Z, screenX[i1], screenY[i1], v1.Z, screenX[i2], screenY[i2], v2.Z, shadedColor);
            }

            

 

            fixed (uint* p = fb.Pixels)
                sdl.UpdateTexture(texture, null, p, width * sizeof(uint));
            
            sdl.RenderClear(renderer);
            sdl.RenderCopy(renderer, texture, null, null);
            sdl.RenderPresent(renderer);
        }
        
        sdl.DestroyTexture(texture);
        sdl.DestroyRenderer(renderer);
        sdl.DestroyWindow(window);
        sdl.Quit();
    }
}


        



