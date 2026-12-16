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

        int[] screenX = new int[8];
        int[] screenY = new int[8];
        float angle = 0f;
        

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
                screenX[i] = (int)((rotated.X / z) * 320f + width / 2f);
                screenY[i] = (int)((-rotated.Y / z) * 320f + height / 2f);
            }

            for (int i = 0; i < 12; i++)
            {
                int a = edges[i, 0];
                int b = edges[i, 1];
                fb.DrawLine(screenX[a], screenY[a], screenX[b], screenY[b], Framebuffer.PackColor(255, 255, 255));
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


        



