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
        Sound.Init(sdl);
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
        Mesh enemyMesh = Mesh.CreateEnemyShip();
        Mesh powerUpMesh = Mesh.CreatePowerUp();
        Mesh bossMesh = Mesh.CreateBoss();
        
        List<Vec3> lasers = new List<Vec3>();
        List<Vec3> enemyLasers = new List<Vec3>();
        List <Asteroid> asteroids = new List<Asteroid>();
        List<Particle> particles = new List<Particle>();
        List<Enemy> enemies = new List<Enemy>();
        List<PowerUp> powerUps = new List<PowerUp>();

        float fireCooldown = 0f;
        float shipX = 0f, shipY = -0.6f, shipZ = 5.5f;
        float shipRoll = 0f, shipPitch = 0f;
        float spawnTimer = 0f;
        float enemyTimer = 2.5f;
        float tripleTimer = 0f;
        float bossPhase = 0f;
        float bossFireTimer = 1.5f;
        float bossHitFlash = 0f;
        float invulnTimer = 0f;
        float shakeTimer = 0f;

        int score = 0;
        int shields = 3;
        int bossHp = 0;
        int bossMaxHp = 25;
        int nextBossScore = 1500;
        int bossCount = 0;
        int bestScore = File.Exists("highscore.txt") && int.TryParse(File.ReadAllText("highscore.txt"), out int savedBest) ? savedBest : 0;

        bool started = false;
        bool gameOver = false;
        bool bossActive = false;
        

        var rng = new Random();

        Vec3 lightDir = new Vec3(0.4f, 0.7f, -0.6f).Normalize();
        Vec3[] stars = new Vec3[120];
        Vec3 bossPos = new Vec3(0f, 0.8f, 35f);
        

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
            if (shakeTimer > 0f)
            {
                shakeTimer -= dt;
            }

            int shakeX = shakeTimer > 0f ? rng.Next(-6, 7) : 0;
            int shakeY = shakeTimer > 0f ? rng.Next(-6, 7) : 0;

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
                fb.SetPixel(sx + 1, sy, pt.Pos.Z, sparkColor);
                fb.SetPixel(sx, sy + 1, pt.Pos.Z, sparkColor);
                fb.SetPixel(sx + 1, sy + 1, pt.Pos.Z, sparkColor);
            }

            if (started && !gameOver)
            {
                int wave = 1 + score / 1000;
                float waveMult = 1f + (wave - 1) * 0.15f;

                if (invulnTimer > 0f)
                {
                    invulnTimer -= dt;
                }
                
                DrawMesh(fb, playerMesh, new Vec3(shipX, shipY, shipZ), new Vec3(shipPitch, 0f, shipRoll), 90,190, 255, lightDir, width, height,shakeX, shakeY);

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
                
                fb.DrawNumber(score, width - 160, 14, 3, Framebuffer.PackColor(255, 220, 80));
                fb.DrawText("BEST", width - 240, 42, 2, Framebuffer.PackColor(180, 190, 220));
                fb.DrawNumber(bestScore, width - 160, 42, 2, Framebuffer.PackColor(180, 190, 220));
                fb.DrawRect(14, 14, 106, 16, Framebuffer.PackColor(30, 40, 60));
                for (int s = 0; s < shields; s++)
                {
                    if (shields > 1)
                    {
                        uint ShieldColor = Framebuffer.PackColor(60, 240, 120);
                        fb.DrawRect(17 + s * 34, 17, 30, 10, ShieldColor);
                    }
                    else if (shields == 1)
                    {
                        uint ShieldColor = Framebuffer.PackColor(255, 60, 60);
                        fb.DrawRect(17 + s * 34, 17, 30, 10, ShieldColor);
                    }
                }

                if (keys[(int)Scancode.ScancodeSpace] != 0 && fireCooldown <= 0f)
                {
                    Sound.TonePlay(880f, 320f, 0.08f, 0.16f);
                    lasers.Add(new Vec3(shipX - 0.85f, shipY - 0.1f, shipZ + 1.0f));
                    lasers.Add(new Vec3(shipX + 0.85f, shipY - 0.1f, shipZ + 1.0f));
                    if (tripleTimer > 0f)
                    {
                        lasers.Add(new Vec3(shipX, shipY + 0.05f, shipZ + 1.3f));
                    }
                    fireCooldown = 0.25f;
                }

                spawnTimer -= dt;
                if (spawnTimer <= 0f && !bossActive)
                {
                    asteroids.Add(new Asteroid(
                        new Vec3((float)(rng.NextDouble() * 6.8f - 3.4f), (float)(rng.NextDouble() * 3.8f - 1.9f), 38f),
                        new Vec3(0f, 0f, 0f),
                        new Vec3((float)(rng.NextDouble() * 2.0 + 1.0), (float)(rng.NextDouble() * 2.0 + 1.0), 0f),
                        12f * waveMult));
                    spawnTimer = Math.Max(0.38f, 0.9f / waveMult);
                }

                for (int i = asteroids.Count - 1; i >= 0; i--)
                {
                    Asteroid a = asteroids[i];
                    a.Pos.Z -= a.Speed * dt;
                    a.Rot = new Vec3(a.Rot.X + a.RotSpeed.X * dt, a.Rot.Y + a.RotSpeed.Y * dt,
                        a.Rot.Z + a.RotSpeed.Z * dt);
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
                        shakeTimer = 0.25f;
                        Sound.TonePlay(160f, 40f, 0.26f, 0.28f, noise : true);
                        if (shields <= 0)
                        {
                            gameOver = true;
                            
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
                            Sound.TonePlay(160f, 40f, 0.26f, 0.28f, noise : true);
                            break;

                        }
                    }


                }

                enemyTimer -= dt;
                if (enemyTimer <= 0f && !bossActive)
                {
                    float bx = (float)(rng.NextDouble() * 4.8f - 2.4f);
                    float ey = (float)(rng.NextDouble() * 2.8f - 1.4f);
                    Vec3 spawnPos = new Vec3(bx, ey, 40f);
                    bool blocked = false;
                    foreach (var a in asteroids)
                    {
                        if (Vec3.Distance(a.Pos, spawnPos) < 2.8f)
                        {
                            blocked = true;
                            break;
                        }
                    }

                    if (!blocked)
                    {
                        enemies.Add(new Enemy(new Vec3(bx, ey, 40f), bx, (float)(rng.NextDouble() * 6.28f), 14f * waveMult, 3));
                        enemyTimer = Math.Max(1.0f, 2.4f / waveMult);
                    }
                    
                   
                }

                fb.DrawNumber(wave, 56, 36, 2, Framebuffer.PackColor(90, 210, 255));
                fb.DrawText("WAVE", 14, 36, 2, Framebuffer.PackColor(90, 210, 255));

                for (int i = enemies.Count - 1; i >= 0; i--)
                {

                    Enemy e = enemies[i];
                    if (e.HitFlash > 0f)
                    {
                        e.HitFlash -= dt;
                    }

                    e.Pos.Z -= e.Speed * dt;
                    e.Phase += 3.2f * dt;
                    e.Pos.X = e.BaseX + MathF.Sin(e.Phase) * 1.4f;
                    e.FireTimer -= dt;
                    if (e.FireTimer <= 0f && e.Pos.Z > 10f)
                    {
                        enemyLasers.Add(new Vec3(-0.85f, e.Pos.Y, e.Pos.Z - 1.5f));
                        enemyLasers.Add(new Vec3(0.85f, e.Pos.Y, e.Pos.Z - 1.5f));
                        e.FireTimer = 1.6f;
                    }

                    enemies[i] = e;

                    if (e.Pos.Z < 1.0f)
                    {
                        enemies.RemoveAt(i);
                        continue;
                    }

                    if (Vec3.Distance(e.Pos, new Vec3(shipX, shipY, shipZ)) < 1.3f)
                    {
                        for (int p = 0; p < 15; p++)
                        {
                            Vec3 Vel = new Vec3((float)(rng.NextDouble() * 12.0f - 6.0f),
                                (float)(rng.NextDouble() * 12.0f - 6.0f), (float)(rng.NextDouble() * 12.0f - 6.0f));
                            particles.Add(new Particle(new Vec3(shipX, shipY, shipZ), Vel, 0.5f));
                        }

                        enemies.RemoveAt(i);
                        shields--;
                        shakeTimer = 0.25f;
                        Sound.TonePlay(160f, 40f, 0.26f, 0.28f, noise : true);
                        if (shields <= 0)
                        {
                            gameOver = true;
                        }

                        continue;
                    }

                    byte er = e.HitFlash > 0f ? (byte)255 : (byte)255;
                    byte eg = e.HitFlash > 0f ? (byte)255 : (byte)65;
                    byte eb = e.HitFlash > 0f ? (byte)255 : (byte)85;
                    DrawMesh(fb, enemyMesh, e.Pos, new Vec3(0f, 0f, MathF.Cos(e.Phase) * 0.45f), er, eg, eb, lightDir,
                        width, height);
                    for (int j = lasers.Count - 1; j >= 0; j--)
                    {
                        if (Vec3.Distance(lasers[j], enemies[i].Pos) < 1.3f)
                        {
                            Enemy hitEnemy = enemies[i];
                            hitEnemy.Hp--;
                            hitEnemy.HitFlash = 0.1f;
                            if (hitEnemy.Hp > 0)
                            {
                                Sound.TonePlay(260f, 140f, 0.06f, 0.20f);
                                enemies[i] = hitEnemy;
                                for (int p = 0; p < 6; p++)
                                {
                                    Vec3 Vel = new Vec3((float)(rng.NextDouble() * 12.0f - 6.0f),
                                        (float)(rng.NextDouble() * 12.0f - 6.0f),
                                        (float)(rng.NextDouble() * 12.0f - 6.0f));
                                    particles.Add(new Particle(new Vec3(hitEnemy.Pos.X, hitEnemy.Pos.Y, hitEnemy.Pos.Z),
                                        Vel, 0.5f));
                                }

                                lasers.RemoveAt(j);
                                break;
                            }
                            else if (hitEnemy.Hp <= 0)
                            {
                                for (int p = 0; p < 17; p++)
                                {
                                    Vec3 Vel = new Vec3((float)(rng.NextDouble() * 12.0f - 6.0f),
                                        (float)(rng.NextDouble() * 12.0f - 6.0f),
                                        (float)(rng.NextDouble() * 12.0f - 6.0f));
                                    particles.Add(new Particle(new Vec3(hitEnemy.Pos.X, hitEnemy.Pos.Y, hitEnemy.Pos.Z),
                                        Vel, 0.5f));
                                }

                                if (rng.NextDouble() < 0.35)
                                {
                                    powerUps.Add(new PowerUp(hitEnemy.Pos, rng.Next(0, 2)));
                                }

                                lasers.RemoveAt(j);
                                enemies.RemoveAt(i);
                                score += 250;
                                Sound.TonePlay(160f, 40f, 0.26f, 0.28f, noise : true);
                                break;
                            }



                        }
                    }


                }

                for (int i = enemyLasers.Count - 1; i >= 0; i--)
                {
                    Vec3 eb = enemyLasers[i];
                    eb.Z -= 24f * dt;
                    enemyLasers[i] = eb;
                    if (eb.Z < 1.0f)
                    {
                        enemyLasers.RemoveAt(i);
                        continue;
                    }

                    if (Vec3.Distance(eb, new Vec3(shipX, shipY, shipZ)) < 1.0f)
                    {
                        for (int p = 0; p < 13; p++)
                        {
                            Vec3 Vel = new Vec3((float)(rng.NextDouble() * 12.0f - 6.0f),
                                (float)(rng.NextDouble() * 12.0f - 6.0f), (float)(rng.NextDouble() * 12.0f - 6.0f));
                            particles.Add(new Particle(new Vec3(shipX, shipY, shipZ), Vel, 0.5f));
                        }

                        enemyLasers.RemoveAt(i);
                        if (invulnTimer <= 0f)
                        {
                            shields--;
                            shakeTimer = 0.25f;
                        }
                        if (shields <= 0)
                        {
                            gameOver = true;

                        }

                        continue;

                    }

                    DrawMesh(fb, laserMesh, eb, new Vec3(0f, 0f, 0f), 255, 110, 30, lightDir, width, height);
                }

                if (tripleTimer > 0f)
                {
                    tripleTimer -= dt;
                    fb.DrawRect(14, 54, (int)(110 * (tripleTimer / 8.0f)), 6, Framebuffer.PackColor(255, 215, 50));
                }

                for (int i = powerUps.Count - 1; i >= 0; i--)
                {
                    PowerUp p = powerUps[i];
                    p.Pos.Z -= 9f * dt;
                    p.RotY += 3.5f * dt;
                    powerUps[i] = p;
                    if (p.Pos.Z < 1.0f)
                    {
                        powerUps.RemoveAt(i);
                        continue;
                    }

                    if (Vec3.Distance(p.Pos, new Vec3(shipX, shipY, shipZ)) < 1.2f)
                    {
                        if (p.Type == 0)
                        {
                            shields = Math.Min(3, shields + 1);
                            Sound.TonePlay(520f, 1040f, 0.15f, 0.20f);
                            for (int r = 0; r < 11; r++)
                            {
                                Vec3 Vel = new Vec3((float)(rng.NextDouble() * 12.0f - 6.0f),
                                    (float)(rng.NextDouble() * 12.0f - 6.0f), (float)(rng.NextDouble() * 12.0f - 6.0f));
                                particles.Add(new Particle(new Vec3(shipX, shipY, shipZ), Vel, 0.5f));
                            } 
                        }
                        else if (p.Type == 1)
                        {
                            tripleTimer = 8.0f;
                        }
                        for (int r = 0; r < 11; r++)
                        {
                            Vec3 Vel = new Vec3((float)(rng.NextDouble() * 12.0f - 6.0f),
                                (float)(rng.NextDouble() * 12.0f - 6.0f), (float)(rng.NextDouble() * 12.0f - 6.0f));
                            particles.Add(new Particle(new Vec3(shipX, shipY, shipZ), Vel, 0.5f));
                        } 
                        powerUps.RemoveAt(i);
                        continue;
                    }

                    if (p.Type == 0)
                    {
                        DrawMesh(fb, powerUpMesh, p.Pos, new Vec3(40.4f, p.RotY, 0f), 60, 240, 255, lightDir, width, height);
                    }
                    else if (p.Type == 1)
                    {
                        DrawMesh(fb, powerUpMesh, p.Pos, new Vec3(40.4f, p.RotY, 0f), 255, 215, 50, lightDir, width, height);
                    }
                }

                if (!bossActive && score >= nextBossScore)
                {
                    bossCount++;
                    bossActive = true;
                    bossMaxHp = 25 + (bossCount * 10);
                    bossHp = bossMaxHp;
                    bossPos = new Vec3(0f, 0.6f, 36f);
                    bossFireTimer = 1.5f;
                    nextBossScore = 2500;
                }

                if (bossActive)
                {
                    if (bossPos.Z <= 16f)
                    {
                        bossPhase += (1.6f + bossCount * 0.25f) * dt;
                        bossPos.X = MathF.Sin(bossPhase) * 2.3f;
                        bossFireTimer -= dt;
                        if (bossFireTimer <= 0f)
                        {
                            enemyLasers.Add(new Vec3(bossPos.X - 2.1f, bossPos.Y, bossPos.Z - 1.8f));
                            enemyLasers.Add(new Vec3(bossPos.X, bossPos.Y, bossPos.Z - 1.8f));
                            enemyLasers.Add(new Vec3(bossPos.X + 2.1f, bossPos.Y, bossPos.Z - 1.8f));
                            if (bossCount >= 2)
                            {
                                enemyLasers.Add(new Vec3(bossPos.X- 1.05f, bossPos.Y, bossPos.Z - 1.8f));
                        enemyLasers.Add(new Vec3(bossPos.X + 1.05f, bossPos.Y, bossPos.Z - 1.8f));
                            }

                            bossFireTimer = Math.Max(0.95f, 1.7f - bossCount * 0.15f);
                        }

                        for ( int j = lasers.Count - 1; j >= 0; j--)
                        {
                            if (Vec3.Distance(lasers[j], bossPos) < 2.1f)
                            {
                               bossHp--; 
                               bossHitFlash = 0.08f;
                               lasers.RemoveAt(j);
                               if (bossHp > 0)
                               {
                                   Sound.TonePlay(260f, 140f, 0.06f, 0.20f);
                               }
                                                       
                            }
                        }
                        if (bossHp <= 0)
                        {
                            for (int p = 0; p < 46; p++)
                            {
                                Vec3 Vel = new Vec3((float)(rng.NextDouble() * 12.0f - 6.0f),
                                    (float)(rng.NextDouble() * 12.0f - 6.0f), (float)(rng.NextDouble() * 12.0f - 6.0f));
                                particles.Add(new Particle(new Vec3(bossPos.X, bossPos.Y, bossPos.Z), Vel, 0.5f));
                                
                            } 
                            powerUps.Add(new PowerUp(bossPos, rng.Next(0, 2))); 
                            score += 1000;
                            shakeTimer = 0.45f;
                            Sound.TonePlay(160f, 40f, 0.26f, 0.28f, noise : true);
                            nextBossScore = score + 2500;
                            bossActive = false;
                           
                        }
                    }
                    else
                    {
                        bossPos.Z -= 8f * dt;
                    }
                    byte br = bossHitFlash > 0f ? (byte)255 : (byte)220;
                    byte bg = bossHitFlash > 0f ? (byte)255 : (byte)45;
                    byte bb = bossHitFlash > 0f ? (byte)255 : (byte)130;

                    if (bossHitFlash > 0f)
                    {
                        bossHitFlash -= dt;
                        
                    }
                    DrawMesh(fb, bossMesh, bossPos, new Vec3(0f, 0f, MathF.Cos(bossPhase) * 0.25f), br, bg, bb, lightDir, width, height, shakeX, shakeY);
                    int barW = 240;
                    int filledW = (int)(barW * (bossHp / (float)bossMaxHp));
                    fb.DrawRect(width / 2 - barW / 2 - 3, 14, barW + 6, 16, Framebuffer.PackColor(40, 20, 45));
                    fb.DrawRect(width / 2 - barW / 2, 17, filledW, 10, Framebuffer.PackColor(255, 55, 95));
                    
                    shipX = Math.Clamp(shipX + moveX * 5.5f * dt, -2.5f, 2.5f);
                    shipY = Math.Clamp(shipY + moveY * 4.0f * dt, -1.4f, 1.4f);

                }

                if (score > bestScore)
                {
                    bestScore = score;
                    File.WriteAllText("highscore.txt", bestScore.ToString());
                }

                

            }
            else if (!started)
            {
                fb.DrawText("SPACESHOOTER 3D", width / 2 - 240, height / 2 - 50, 8,
                    Framebuffer.PackColor(90, 220, 255));
                fb.DrawText("PRESS WASD TO LAUNCH", width / 2 - 210, height / 2 + 20, 5,
                    Framebuffer.PackColor(255, 220, 80));
                if (keys[(int)Scancode.ScancodeW] != 0 || keys[(int)Scancode.ScancodeA] != 0 ||
                    keys[(int)Scancode.ScancodeS] != 0 || keys[(int)Scancode.ScancodeD] != 0)
                {
                    started = true;
                    fireCooldown = 0.25f;
                }
            }
            else if (gameOver)
            {
                fb.DrawText("GAME OVER", width / 2 - 180, height / 2 - 55, 10, Framebuffer.PackColor(255, 60, 75));
                fb.DrawText("PRESS R TO RESTART", width / 2 - 180, height / 2 + 20, 5, Framebuffer.PackColor(240, 240, 255));
                fb.DrawText("FINAL SCORE", width / 2 - 150, height / 2 + 65, 3, Framebuffer.PackColor(255, 220, 80));
                fb.DrawNumber(score, width / 2 + 10, height / 2 + 65, 3, Framebuffer.PackColor(255, 220, 80));
                if (keys[(int)Scancode.ScancodeR] != 0)
                {
                    score = 0;
                    shields = 3;
                    nextBossScore = 1500;
                    bossCount = 0;
                    shipX = 0f;
                    shipY = -0.6f;
                    tripleTimer = 0f;
                    invulnTimer = 0f;
                    shakeTimer = 0f;
                    bossActive = false;
                    asteroids.Clear();
                    lasers.Clear();
                    particles.Clear();
                    enemies.Clear();
                    enemyLasers.Clear();
                    powerUps.Clear();
                    gameOver = false;
                }
                
            }

            shipX = Math.Clamp(shipX + moveX * 5.5f * dt, -3.2f, 3.2f);
            shipY = Math.Clamp(shipY + moveY * 4.0f * dt, -1.8f, 1.8f);
            shipPitch += (-moveY * 0.25f - shipPitch) * 10f * dt;
            shipRoll += (-moveX * 0.5f - shipRoll) * 10f * dt;

            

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
        Sound.Close();
        sdl.Quit();


    }
    static void DrawMesh(Framebuffer fb, Mesh mesh, Vec3 pos, Vec3 rot, byte baseR, byte baseG, byte baseB,
        Vec3 lightDir, int width, int height, int ox = 0, int oy = 0)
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
            screenX[i] = (int)((v.X /v.Z) * 320f + width / 2f) + ox;
            screenY[i] = (int)((-v.Y /v.Z) * 320f + height / 2f) + oy;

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





