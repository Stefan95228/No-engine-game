using Sierra3D;
using System;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.Design;
using System.Runtime.Versioning;
using Silk.NET.SDL;

unsafe class Program
{
    static void Main()
    {
        const int width = 640;
        const int height = 360;

        var sdl = Sdl.GetApi();
        if (sdl.Init(Sdl.InitVideo) != 0)
            throw new InvalidOperationException($"SDL initialization failed: {sdl.GetErrorS()}");

        var window = sdl.CreateWindow("SpaceShooter 3D", Sdl.WindowposCentered, Sdl.WindowposCentered, width * 2, height * 2,
            (uint)WindowFlags.Shown);

        var renderer = sdl.CreateRenderer(window, -1, (uint)RendererFlags.Accelerated);
        var texture = sdl.CreateTexture(renderer, (uint)PixelFormatEnum.Argb8888, (int)TextureAccess.Streaming, width,
            height);

        var fb = new Framebuffer(width, height);
        bool running = true;
        ulong lastTicks = sdl.GetTicks64();


        Mesh playerMesh = Mesh.CreateShip();
        Mesh laserMesh = Mesh.CreateLaser();
        Mesh asteroidMesh = Mesh.CreateAsteroids();
        List<Vec3> lasers = new List<Vec3>();
        List <Asteroid> asteroids = new List<Asteroid>();
        List<Particle> particles = new List<Particle>();

        float fireCooldown = 0f;
        float shipX = 0f, shipY = -0.6f, shipZ = 5.5f;
        float shipRoll = 0f, shipPitch = 0f;
        float spawnTimer = 0f;

        int score = 0;
        int shields = 3;

        bool GameOver = false;

        var rng = new Random();

        Vec3 lightDir = new Vec3(0.4f, 0.7f, -0.6f).Normalize();
        Vec3[] stars = new Vec3[120];


        for (int i = 0; i < 120; i++)
        {
            stars[i] = new Vec3((float)(rng.NextDouble() * 24.0 - 12.0),
                (float)(rng.NextDouble() * 14.0 - 7.0), (float)(rng.NextDouble() * 29.0 + 1.0));
        }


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

            fb.Clear(Framebuffer.PackColor(5, 8, 16));

            byte* keys = sdl.GetKeyboardState(null);

            float moveX = 0f;
            float moveY = 0f;



            if (fireCooldown > 0f)
            {
                fireCooldown -= dt;
            }

            for (int i = lasers.Count - 1; i >= 0; i--)
            {
                Vec3 b = lasers[i];
                b.Z += 45f * dt;
                lasers[i] = b;
                if (b.Z > 45f)
                {
                    lasers.RemoveAt(i);
                    continue;
                }
                else
                {
                    DrawMesh(fb, laserMesh, b, new Vec3(0f, 0f, 0f), 80, 255, 120, lightDir, width, height);
                }
            }




            for (int i = particles.Count - 1; i >= 0; i--)
            {
                Particle pt = particles[i];
                pt.Life -= dt;
                pt.Pos = new Vec3(pt.Pos.X + pt.Vel.X * dt, pt.Pos.Y + pt.Vel.Y * dt, pt.Pos.Z + pt.Vel.Z * dt);
                particles[i] = pt;

                if (pt.Life <= 0f)
                {
                    particles.RemoveAt(i);
                    continue;
                }

                if (pt.Pos.Z <= 0.2f)
                {
                    continue;
                }
                int sx = (int)((pt.Pos.X / pt.Pos.Z) * 320f + width / 2f);
                int sy = (int)((pt.Pos.Y / pt.Pos.Z) * 320f + height / 2f);
                uint sparkColor = Framebuffer.PackColor(255, 190, 50);

                fb.SetPixel(sx, sy, pt.Pos.Z, sparkColor);
                fb.SetPixel(sx+1, sy, pt.Pos.Z, sparkColor);
                fb.SetPixel(sx, sy+1, pt.Pos.Z, sparkColor);
                fb.SetPixel(sx+1, sy+1, pt.Pos.Z, sparkColor);
            }

            if (!GameOver)
            {
                if (keys[(int)Scancode.ScancodeA] != 0 || keys[(int)Scancode.ScancodeLeft] != 0)
                {
                    moveX -= 1f;
                }

                if (keys[(int)Scancode.ScancodeD] != 0 || keys[(int)Scancode.ScancodeRight] != 0)
                {
                    moveX += 1f;
                }

                if (keys[(int)Scancode.ScancodeW] != 0 || keys[(int)Scancode.ScancodeUp] != 0)
                {
                    moveY += 1f;

                }

                if (keys[(int)Scancode.ScancodeS] != 0 || keys[(int)Scancode.ScancodeDown] != 0)
                {
                    moveY -= 1f;
                }

                if (keys[(int)Scancode.ScancodeSpace] != 0 && fireCooldown <= 0f)
                {
                    lasers.Add(new Vec3(shipX - 0.85f, shipY - 0.1f, shipZ + 1.0f));
                    lasers.Add(new Vec3(shipX + 0.85f, shipY - 0.1f, shipZ + 1.0f));
                    fireCooldown = 0.18f;
                }

                spawnTimer -= dt;
                if (spawnTimer <= 0f)
                {
                    asteroids.Add(new Asteroid(new Vec3((float)(rng.NextDouble() * 6.8f - 3.4f), (float)(rng.NextDouble() * 3.8f - 1.9f), 38f), new Vec3(0f, 0f, 0f), new Vec3((float)(rng.NextDouble() * 2.0 + 1.0),(float)(rng.NextDouble() * 2.0 + 1.0), 0f), 12f));
                    spawnTimer = 0.9f;
                }

                 for (int i = asteroids.Count - 1; i >= 0; i--)
                {
                    Asteroid a = asteroids[i];
                    a.Pos.Z -= a.Speed * dt;
                    a.Rot = new Vec3(a.Rot.X + a.RotSpeed.X * dt, a.Rot.Y + a.RotSpeed.Y * dt, a.Rot.Z + a.RotSpeed.Z * dt);
                    asteroids[i] = a;
                    if (Vec3.Distance(a.Pos, new Vec3(shipX, shipY, shipZ)) < 1.3f)
                    {
                        for (int p = 0; p < 15; p++)
                        {
                            Vec3 Vel = new Vec3((float)(rng.NextDouble() * 12.0f - 6.0f),
                            (float)(rng.NextDouble() * 12.0f - 6.0f), (float)(rng.NextDouble() * 12.0f - 6.0f));
                            particles.Add(new Particle(new Vec3(shipX, shipY, shipZ), Vel, 0.5f));
                        }
                        asteroids.RemoveAt(i);
                        shields--;
                        sdl.SetWindowTitle(window, $"SpaceShooter 3D | Score: {score} | Shields: {shields}");
                        if (shields <= 0)
                        {
                          GameOver = true;
                          sdl.SetWindowTitle(window, $"GAME OVER! Score: {score} - Press R to restart");
                        }
                        continue;
                    }
                    if (a.Pos.Z < 1.0f)
                    {
                    asteroids.RemoveAt(i);
                    continue;
                    }
                    else
                    {
                    DrawMesh(fb, asteroidMesh, a.Pos, a.Rot, 165, 150, 140, lightDir, width, height);
                    }

                    for (int j = lasers.Count - 1; j >= 0; j--)
                    {
                        if (Vec3.Distance(lasers[j], asteroids[i].Pos) < 1.25f)
                        {
                            for (int p = 0; p < 12; p++)
                            {
                                Vec3 Vel = new Vec3((float)(rng.NextDouble() * 12.0f - 6.0f),
                                (float)(rng.NextDouble() * 12.0f - 6.0f), (float)(rng.NextDouble() * 12.0f - 6.0f));
                                float Life = 0.45f;
                                particles.Add(new Particle(asteroids[i].Pos, Vel, Life));
                            }
                            lasers.RemoveAt(j);
                            asteroids.RemoveAt(i);
                            score += 100;
                            sdl.SetWindowTitle(window, $"SpaceShooter 3D | Score: {score} | Shields: {shields}");
                            break;

                        }
                    }


                }
            }
            else if (keys[(int)Scancode.ScancodeR] != 0)
            {
                score = 0;
                shields = 3;
                shipX = 0f;
                shipY = -0.6f;
                asteroids.Clear();
                lasers.Clear();
                particles.Clear();
                sdl.SetWindowTitle(window, $"SpaceShooter 3D | Score: {score} | Shields: {shields}");
                GameOver = false;
            }










            shipX = Math.Clamp(shipX + moveX * 5.5f * dt, -3.2f, 3.2f);
            shipY = Math.Clamp(shipY + moveY * 4.0f * dt, -1.8f, 1.8f);
            shipPitch += (-moveY * 0.25f - shipPitch) * 10f * dt;
            shipRoll += (-moveX * 0.5f - shipRoll) * 10f * dt;

            DrawMesh(fb, playerMesh, new Vec3(shipX, shipY, shipZ), new Vec3(shipPitch, 0f, shipRoll), 90,190, 255, lightDir, width, height);

            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].Z -= 22f * dt;

                if (stars[i].Z <= 0.3f)
                {
                    stars[i] = new Vec3((float)(rng.NextDouble() * 24.0 - 12.0), (float)(rng.NextDouble() * 14.0 - 7.0),  30f);
                }

                int sx = (int)((stars[i].X / stars[i].Z) * 320f + width / 2f);
                int sy = (int)((-stars[i].Y / stars[i].Z) * 320f + height / 2f);

                byte bright = (byte)Math.Clamp(255f - stars[i].Z * 7f, 60f, 255f);
                fb.SetPixel(sx, sy, stars[i].Z, Framebuffer.PackColor(bright, bright, 255));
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
    static void DrawMesh(Framebuffer fb, Mesh mesh, Vec3 pos, Vec3 rot, byte baseR, byte baseG, byte baseB,
        Vec3 lightDir, int width, int height)
    {
        int vCount = mesh.Vertices.Length;
        Vec3[] rotatedVerts = new Vec3[vCount];
        int[] screenX = new int[vCount];
        int[] screenY = new int[vCount];

        for (int i = 0; i < vCount; i++)
        {
            Vec3 v = mesh.Vertices[i].RotateZ(rot.Z).RotateX(rot.X).RotateY(rot.Y);

            v = new Vec3(v.X + pos.X, v.Y + pos.Y, v.Z + pos.Z);
            if (v.Z <= 0.1f) v.Z = 0.1f;
            rotatedVerts[i] = v;
            screenX[i] = ((int)((v.X /v.Z) * 320f + width / 2f));
            screenY[i] = ((int)((-v.Y /v.Z) * 320f + height / 2f));

        }

        for (int i = 0; i < mesh.Triangles.GetLength(0); i++)
        {
            int i0 = mesh.Triangles[i, 0];
            int i1 = mesh.Triangles[i, 1];
            int i2 = mesh.Triangles[i, 2];


            Vec3 v0 = rotatedVerts[i0];
            Vec3 v1 = rotatedVerts[i1];
            Vec3 v2 = rotatedVerts[i2];

            Vec3 normal = Vec3.Cross(v2 - v0, v1 - v0).Normalize();
            float light = Math.Clamp(Vec3.Dot(normal, lightDir), 0.18f, 1.0f);

            byte BaseRed = (byte)(baseR * light);
            byte BaseGreen = (byte)(baseG * light);
            byte BaseBlue = (byte)(baseB * light);
            uint shadedColor = Framebuffer.PackColor(BaseRed, BaseGreen, BaseBlue);
            fb.FillTriangle(screenX[i0], screenY[i0], v0.Z, screenX[i1], screenY[i1], v1.Z, screenX[i2], screenY[i2], v2.Z, shadedColor );
        }



    }
}





