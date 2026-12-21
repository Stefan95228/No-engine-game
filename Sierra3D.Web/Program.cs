using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.JavaScript;
using Sierra3D;

Console.WriteLine("SpaceShooter 3D WASM Ready!");

public static partial class GameBridge
{


    private static  Mesh playerMesh = Mesh.CreateShip();
    private static Mesh laserMesh = Mesh.CreateLaser();
    private static Mesh asteroidMesh = Mesh.CreateAsteroids();
    private static Mesh enemyMesh = Mesh.CreateEnemyShip();
    private static Mesh powerUpMesh = Mesh.CreatePowerUp();
    private static Mesh bossMesh = Mesh.CreateBoss();
        
    private static List<Vec3> lasers = new List<Vec3>();
    private static List<Vec3> enemyLasers = new List<Vec3>();
    private static List <Asteroid> asteroids = new List<Asteroid>();
    private static List<Particle> particles = new List<Particle>();
    private static List<Enemy> enemies = new List<Enemy>();
    private static List<PowerUp> powerUps = new List<PowerUp>();

    private static float fireCooldown = 0f;
    private static float shipX = 0f, shipY = -0.6f, shipZ = 5.5f;
    private static float shipRoll = 0f, shipPitch = 0f;
    private static float spawnTimer = 0f;
    private static float enemyTimer = 2.5f;
    private static float tripleTimer = 0f;
    private static float bossPhase = 0f;
    private static float bossFireTimer = 1.5f;
    private static float bossHitFlash = 0f;
    private static float invulnTimer = 0f;
    private static float shakeTimer = 0f;

    private static int score = 0;
    private static int shields = 3;
    private static int bossHp = 0;
    private static int bossMaxHp = 25;
    private static int nextBossScore = 1500;
    private static int bossCount = 0;
    private static int bestScore = 0;

    private static bool started = false;
    private static bool gameOver = false;
    private static bool bossActive = false;
        

    private static Random rng = new Random();

    private static Vec3 lightDir = new Vec3(0.4f, 0.7f, -0.6f).Normalize();
    private static Vec3[] stars = new Vec3[120];
    private static Vec3 bossPos = new Vec3(0f, 0.8f, 35f);
    
    private const int width = 800;
    private const int height = 600;
    private static Framebuffer fb = new Framebuffer(width, height);
    private static HashSet<string> keysDown = new HashSet<string>();
    private static byte[] rgba = new byte[width * height * 4];

    static GameBridge()
    {
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i] = new Vec3((float)(rng.NextDouble() * 24.0f - 12.0f), (float)(rng.NextDouble() * 14.0f - 7.0f), (float)(rng.NextDouble() * 29.0f + 1.0f));
        }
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

    [JSExport]
    public static void SetKey(string code, bool down)
    {
        if (down)
        {
            keysDown.Add(code);
        }
        else
        {
            {
                keysDown.Remove(code);
            }
        }
    }

    [JSExport]
    public static void Tick(double dtDouble)
    {
        float dt = (float)dtDouble;

        keysDown.Contains("KeyW");
         fb.Clear(Framebuffer.PackColor(5, 8, 16));
            if (shakeTimer > 0f)
            {
                shakeTimer -= dt;
            }

            int shakeX = shakeTimer > 0f ? rng.Next(-6, 7) : 0;
            int shakeY = shakeTimer > 0f ? rng.Next(-6, 7) : 0;
            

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

                if (keysDown.Contains("KeyA") || keysDown.Contains("keyLeft"))
                {
                    moveX -= 1f;
                }

                if (keysDown.Contains("KeyD") || keysDown.Contains("keyRight"))
                {
                    moveX += 1f;
                }

                if (keysDown.Contains("KeyW") || keysDown.Contains("keyUp"))
                {
                    moveY += 1f;

                }

                if (keysDown.Contains("KeyS") || keysDown.Contains("keyDown"))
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

                if (keysDown.Contains("Space") && fireCooldown <= 0f)
                {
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
                if (keysDown.Contains("KeyW") || keysDown.Contains("KeyD") ||
                    keysDown.Contains("KeyS") || keysDown.Contains("KeyA"))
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
                if (keysDown.Contains("KeyR"))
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




            

    }

    [JSExport]
    public static byte[] GetFrameByte()
    {
        for (int i = 0; i < fb.Pixels.Length; i++)
        {
            uint c = fb.Pixels[i];
            rgba[i * 4 + 0] = (byte)((c >> 16) & 0xFF);
            rgba[i * 4 + 1] = (byte)((c >> 8) & 0xFF);
            rgba[i * 4 + 2] = (byte)(c & 0xFF);
            rgba[i * 4 + 3] = 255;
        }

        return rgba;
    }
}
