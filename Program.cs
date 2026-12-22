using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Audio;
using System.Text.Json;
using V = Microsoft.Xna.Framework.Vector2;

if (args.Contains("--test")) { World.Test(); return; }
using var game = new Emberfall(args.Contains("--smoke"));
game.Run();

class World
{
    public const int W = 340, H = 104, T = 16, Home = W / 2;
    public byte[] Blocks { get; set; } = new byte[W * H];
    public int[] Surface { get; set; } = new int[W];
    public int[] Bag { get; set; } = [0, 16, 0, 0, 6];
    public int XP { get; set; }
    public bool Forged { get; set; }
    public bool Won { get; set; }
    public int Seed { get; set; }
    public int Level => 1 + XP / 60;
    public int MaxHP => 80 + 10 * Level;
    public V Spawn => new(Home * T + 8, Surface[Home] * T - 12);
    public int Tile(int x, int y) => x < 0 || x >= W || y >= H ? 5 : y < 0 ? 0 : Blocks[y * W + x];
    public bool Solid(int x, int y) => Tile(x, y) is >= 1 and <= 3 or 5;
    public static World Generate(int seed)
    {
        var w = new World { Seed = seed };
        Random r = new(seed);
        for (int x = 0; x < W; x++)
        {
            int d = Math.Abs(x - Home);
            int h = w.Surface[x] = 22 + (int)(Math.Min(1, d / 14f) * (4 * Math.Sin(x * .12) + 2 * Math.Sin(x * .29)));
            for (int y = h; y < H; y++) w.Blocks[x + y * W] = (byte)(y == H - 1 ? 5 : y < h + 4 ? 1 : r.Next(23) == 0 ? 3 : 2);
        }
        for (int i = 0; i < 92; i++)
        {
            int x = r.Next(4, W - 4), y = r.Next(34, H - 5);
            for (int j = 0; j < 22; j++)
            {
                for (int a = -3; a <= 3; a++) for (int b = -2; b <= 2; b++)
                    if (a * a + b * b * 2 < 10) w.Blocks[x + a + (y + b) * W] = 0;
                x = Math.Clamp(x + r.Next(-2, 3), 4, W - 5);
                y = Math.Clamp(y + r.Next(-1, 2), 32, H - 4);
            }
        }
        for (int s = -1; s <= 1; s += 2)
        {
            for (int i = 0; i < 14; i++)
            {
                int x = Home + s * (9 + i);
                for (int y = 16; y < 25 + i; y++) w.Blocks[x + y * W] = 0;
                w.Blocks[x + (25 + i) * W] = (byte)(i % 3 == 1 ? 3 : 2);
            }
        }
        foreach (int dx in new[] { -5, -4, 4, 5 }) w.Blocks[Home + dx + 23 * W] = 3;
        return w;
    }
    public bool Hits(V p, int rx, int ry)
    {
        for (int x = (int)MathF.Floor((p.X - rx) / T); x <= MathF.Floor((p.X + rx - .01f) / T); x++)
            for (int y = (int)MathF.Floor((p.Y - ry) / T); y <= MathF.Floor((p.Y + ry - .01f) / T); y++)
                if (Solid(x, y)) return true;
        return false;
    }
    public bool Move(ref V p, V delta, int rx, int ry)
    {
        int n = (int)Math.Ceiling(delta.Length());
        for (int i = 0; i < n; i++)
        {
            if (Hits(p + delta / n, rx, ry)) return false;
            p += delta / n;
        }
        return true;
    }
    public bool Edit(int x, int y, int put, V player)
    {
        int old = Tile(x, y);
        if (y < 1 || old == 5 || V.Distance(player, new V(x * T + 8, y * T + 8)) > 84) return false;
        if (put == 0)
        {
            if (old == 0) return false;
            Bag[old]++;
        }
        else
        {
            if (old != 0 || Bag[put] == 0 || x == Home && y is 20 or 21) return false;
            if (put != 4 && Math.Abs(player.X - x * T - 8) < 14 && Math.Abs(player.Y - y * T - 8) < 20) return false;
            Bag[put]--;
        }
        Blocks[x + y * W] = (byte)put;
        return true;
    }
    public static void Test()
    {
        for (int i = 0; i < 32; i++)
        {
            var w = Generate(i);
            var p = w.Spawn;
            if (w.Hits(p, 6, 12) || w.Move(ref p, new V(0, 6), 6, 12)) throw new Exception("spawn");
            if (!w.Edit(Home + 4, 23, 0, p) || w.Bag[3] != 1 || !w.Edit(Home + 4, 23, 3, p)
                || w.Edit(Home, 21, 1, p) || w.Edit(Home + 9, 32, 0, p)) throw new Exception("edit");
            var copy = JsonSerializer.Deserialize<World>(JsonSerializer.Serialize(w));
            if (!copy.Blocks.SequenceEqual(w.Blocks) || copy.Spawn != p) throw new Exception("save");
        }
        Console.WriteLine("32 worlds passed");
    }
}

partial class Emberfall : Game
{
    const int Width = 480, Height = 270;
    readonly GraphicsDeviceManager graphics;
    SpriteBatch batch;
    RenderTarget2D canvas;
    Texture2D pixel;
    readonly string save = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Emberfall", "world.json");
    World w;
    V p, v, cam, mouse;
    int tick, hp, face = 1, grace, swing, hurt, dash, cool, slot = 1, work, tx, ty, notice, heal, spawnTimer;
    bool pause, help, dead, failed;
    string msg = "";
    KeyboardState prev;
    MouseState last;
    readonly Random rng = new();
    class Mob(int kind, V pos, int life)
    {
        public int type = kind, hp = life, max = life, flash, timer;
        public V p = pos, v;
    }
    readonly List<Mob> enemies = [];
    readonly List<(V pos, V speed, int life, uint color)> sparks = [];
    readonly List<SoundEffect> sounds = [];
    bool Boss => enemies.Any(e => e.type == 2);
    readonly bool smoke;
    public Emberfall(bool smoke)
    {
        this.smoke = smoke;
        graphics = new(this) { PreferredBackBufferWidth = 1440, PreferredBackBufferHeight = 810 };
        Window.Title = "Emberfall";
        Window.AllowUserResizing = true;
        IsMouseVisible = false;
        Exiting += (_, _) => Save();
    }
    protected override void LoadContent()
    {
        batch = new(GraphicsDevice);
        canvas = new(GraphicsDevice, Width, Height);
        pixel = new(GraphicsDevice, 1, 1);
        pixel.SetData(new[] { Color.White });
        try
        {
            if (!smoke && File.Exists(save)) w = JsonSerializer.Deserialize<World>(File.ReadAllText(save));
        }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); failed = true; }
        w ??= World.Generate(smoke ? 37 : rng.Next());
        Respawn();
        try
        {
            foreach (int hz in new[] { 170, 420, 92, 800, 280 })
            {
                byte[] data = new byte[8000];
                for (int i = 0; i < 4000; i++)
                {
                    double t = i / 4000.0;
                    short value = (short)(4200 * (1 - t) * (1 - t) * Math.Sin(hz * t * (1.2 - .45 * t)));
                    BitConverter.TryWriteBytes(data.AsSpan(i * 2), value);
                }
                sounds.Add(new SoundEffect(data, 22050, AudioChannels.Mono));
            }
        }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); }
    }
    void Play(int i) { if (i < sounds.Count) sounds[i].Play(); }
    void Save()
    {
        if (smoke || failed || w == null) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(save));
            File.WriteAllText(save + ".tmp", JsonSerializer.Serialize(w));
            File.Move(save + ".tmp", save, true);
        }
        catch (Exception ex) { Console.Error.WriteLine(ex.Message); failed = true; }
    }
    void Respawn()
    {
        p = w.Spawn; v = V.Zero; hp = w.MaxHP; dead = false; hurt = 60; spawnTimer = 165; dash = 0; enemies.Clear();
        enemies.Add(new(0, p + new V(112, 4), 30));
        Camera();
    }
    void Camera() => cam = new(Math.Clamp((int)p.X - 240, 0, World.W * 16 - Width), Math.Clamp((int)p.Y - 155, 0, World.H * 16 - Height));
    void Say(string s) { notice = 125; msg = s; }
    void Burst(V at, uint c, int n)
    {
        for (int i = 0; i < n; i++) sparks.Add((at, new V(rng.NextSingle() * 4 - 2, -rng.NextSingle() * 3), rng.Next(10, 26), c));
    }
    Rectangle View()
    {
        var b = GraphicsDevice.Viewport;
        float s = Math.Min(b.Width / 480f, b.Height / 270f);
        int a = Math.Max(1, (int)(480 * s)), h = Math.Max(1, (int)(270 * s));
        return new((b.Width - a) / 2, (b.Height - h) / 2, a, h);
    }
    protected override void Update(GameTime time)
    {
        var k = Keyboard.GetState(); var m = Mouse.GetState();
        bool Down(Keys key) => k.IsKeyDown(key);
        bool Press(Keys key) => Down(key) && prev.IsKeyUp(key);
        var view = View();
        mouse = new V((m.X - view.X) * 480f / view.Width, (m.Y - view.Y) * 270f / view.Height);
        if (!IsActive && !smoke && !pause && tick > 0) { pause = true; Save(); }
        if (Press(Keys.Escape)) { pause = !pause; help = false; if (pause) Save(); }
        if (Press(Keys.H)) { help = !help; pause = help; }
        if ((pause || dead) && Press(Keys.Q)) Exit();
        if (dead && Press(Keys.Enter)) Respawn();
        if (IsActive && !pause && !dead)
        {
            tick++; if (tick % 1800 == 0) Save();
            if (notice > 0) notice--;
            if (hurt > 0) hurt--;
            if (swing > 0) swing--;
            if (cool > 0) cool--;
            if (heal > 0) heal--;
            if (tick % 90 == 0 && hurt == 0) hp = Math.Min(w.MaxHP, hp + 2);
            int dir = (Down(Keys.D) ? 1 : 0) - (Down(Keys.A) ? 1 : 0);
            if (dir != 0) face = dir;
            if (w.Hits(p + V.UnitY, 6, 12)) grace = 6; else if (grace > 0) grace--;
            if ((Press(Keys.Space) || Press(Keys.W)) && grace > 0) { v.Y = -5.7f; grace = 0; Play(4); }
            if (Press(Keys.LeftShift) && cool == 0) { dash = 9; cool = 46; hurt = Math.Max(hurt, 12); Play(0); }
            if (dash > 0) { dash--; v = new(face * 5, 0); Burst(p, 0x4effde, 2); }
            else { v.X = MathHelper.Lerp(v.X, dir * 1.95f, .32f); v.Y = Math.Min(7, v.Y + .23f); }
            w.Move(ref p, new V(v.X, 0), 6, 12);
            if (!w.Move(ref p, new V(0, v.Y), 6, 12)) v.Y = 0;
            Camera();
            for (int i = 0; i < 4; i++) if (Press(Keys.D1 + i)) slot = i + 1;
            slot = 1 + (slot + 3 - Math.Sign(m.ScrollWheelValue - last.ScrollWheelValue)) % 4;
            if (Press(Keys.R)) { dash = 0; p = w.Spawn; v = V.Zero; Camera(); Say("RECALLED"); }
            if (Press(Keys.F) && heal == 0 && hp < w.MaxHP) { hp = Math.Min(w.MaxHP, hp + 40); heal = 900; Play(3); Burst(p, 0xff6868, 16); }
            if (Press(Keys.T))
            {
                if (w.Bag[2] < 2) Say("NEED 2 STONE");
                else { w.Bag[2] -= 2; w.Bag[4] += 4; Say("CRAFTED 4 TORCHES"); Play(3); }
            }
            if (Press(Keys.C) && !w.Forged)
            {
                if (w.Bag[3] < 6) Say("NEED 6 SHARDS");
                else { w.Bag[3] -= 6; w.Forged = true; Say("STAR BLADE FORGED"); Play(3); Burst(p, 0x6cffff, 25); }
            }
            if (Press(Keys.B) && w.Forged && !Boss) { enemies.Add(new(2, p + new V(135, -80), 360)); Say("THE HOLLOW KING"); }
            bool clicking = m.LeftButton == ButtonState.Pressed;
            if ((Down(Keys.J) || clicking) && swing == 0)
            {
                if (clicking) face = mouse.X + cam.X >= p.X ? 1 : -1;
                Attack();
            }
            int x = (int)(mouse.X + cam.X) / 16, y = (int)(mouse.Y + cam.Y) / 16;
            if (x != tx || y != ty) work = 0;
            tx = x; ty = y;
            int tile = w.Tile(x, y);
            if (view.Contains(m.Position) && V.Distance(p, new V(x * 16 + 8, y * 16 + 8)) <= 84)
            {
                if (m.RightButton == ButtonState.Pressed && tile is > 0 and < 5)
                {
                    if (++work >= (tile == 1 ? 9 : tile == 4 ? 1 : 18))
                    {
                        if (w.Edit(x, y, 0, p)) { Play(1); Burst(mouse + cam, tile == 3 ? 0x6affffu : 0xcc9479u, 9); }
                        work = 0;
                    }
                }
                else work = 0;
                if (Down(Keys.E) && !enemies.Any(e => Math.Abs(e.p.X - x * 16 - 8) < 16 && Math.Abs(e.p.Y - y * 16 - 8) < 16) && w.Edit(x, y, slot, p)) Play(0);
            }
            else work = 0;
            Monsters();
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var a = sparks[i];
                if (a.life <= 0) sparks.RemoveAt(i);
                else sparks[i] = (a.pos + a.speed, a.speed + new V(0, .12f), a.life - 1, a.color);
            }
        }
        prev = k; last = m;
        base.Update(time);
    }
    void Attack()
    {
        swing = 19; Play(0);
        foreach (var e in enemies.ToArray())
        {
            V d = e.p - p;
            if (d.X * face < -12 || d.Length() > (w.Forged ? 63 : 46) + (e.type == 2 ? 12 : 0)) continue;
            e.hp -= 10 + 2 * w.Level + (w.Forged ? 14 : 0);
            e.flash = 7; e.v = new(face * 3, -2); Burst(e.p, 0xffc770, 9);
            if (e.hp > 0) continue;
            enemies.Remove(e);
            int level = w.Level;
            w.XP += e.type == 2 ? 120 : 20;
            if (level != w.Level) { hp = w.MaxHP; Say("LEVEL UP"); Play(3); }
            if (e.type == 2) { w.Won = true; Say("KING DEFEATED"); Burst(e.p, 0xffce64, 70); Save(); }
        }
    }
    void Monsters()
    {
        if (--spawnTimer <= 0 && enemies.Count < 7)
        {
            spawnTimer = 165;
            int x = Math.Clamp((int)p.X / 16 + (rng.Next(2) * 2 - 1) * 14, 1, World.W - 2);
            bool bat = p.Y > 450 || rng.Next(3) == 0;
            V pos = new(x * 16 + 8, bat ? p.Y - 68 : w.Surface[x] * 16 - 8);
            if (bat || !w.Hits(pos, 8, 8)) enemies.Add(new(bat ? 1 : 0, pos, bat ? 22 : 30));
        }
        foreach (var e in enemies.ToArray())
        {
            V d = p - e.p;
            if (e.type != 2 && d.Length() > 440) { enemies.Remove(e); continue; }
            e.timer++;
            if (e.flash > 0) e.flash--;
            if (e.type == 0)
            {
                if (w.Hits(e.p + V.UnitY, 8, 8) && e.timer > 45) { e.v = new(Math.Sign(d.X) * 1.25f, -4.6f); e.timer = 0; }
                e.v.Y = Math.Min(e.v.Y + .2f, 6);
                w.Move(ref e.p, new V(e.v.X, 0), 8, 8);
                if (!w.Move(ref e.p, new V(0, e.v.Y), 8, 8)) e.v = V.Zero;
            }
            else
            {
                int t = e.timer % 120;
                if (e.type == 2 && t == 85) e.v = d / Math.Max(1, d.Length()) * 4;
                if (e.type == 1 || t < 85)
                {
                    if (e.type == 2) d += new V(75 * MathF.Sin(e.timer * .035f), -53);
                    e.v = V.Lerp(e.v, d / Math.Max(1, d.Length()) * (e.type == 1 ? 1.12f : 1.8f), .07f);
                }
                e.p += e.v;
            }
            if (hurt == 0 && V.Distance(p, e.p) < (e.type == 2 ? 25 : 17))
            {
                hp = Math.Max(0, hp - (e.type == 2 ? 24 : 12)); hurt = 52; v = new(Math.Sign(d.X) * 3, -3); Play(2); Burst(p, 0xff5555, 12);
                if (hp == 0) dead = true;
            }
        }
    }
}
