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

        while (running)
        {
            ulong now = sdl.GetTicks64();
            float dt = Math.Min((now - lastTicks) / 1000f, 0.05f);
            lastTicks = now;

            Event ev;
            while (sdl.PollEvent(&ev) != 0)
            {
                if (ev.Type == (uint)EventType.Quit);
                running = false;
            }

            fb.Clear(Framebuffer.PackColor(18, 22, 36));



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


        



