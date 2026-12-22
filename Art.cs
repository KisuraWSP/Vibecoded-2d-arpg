using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using V = Microsoft.Xna.Framework.Vector2;

partial class Emberfall
{
    static Color Ink(uint c) => new((byte)(c >> 16), (byte)(c >> 8), (byte)c);
    void Box(int x, int y, int a, int b, uint c, float alpha = 1)
    {
        if (a > 0 && b > 0) batch.Draw(pixel, new Rectangle(x, y, a, b), Ink(c) * alpha);
    }
    void Line(int x, int y, int a, int b, uint c, int size = 1)
    {
        var d = new V(a - x, b - y);
        batch.Draw(pixel, new V(x, y), null, Ink(c), MathF.Atan2(d.Y, d.X), V.Zero, new V(d.Length() + 1, size), SpriteEffects.None, 0);
    }
    void Orb(int x, int y, int r, uint c, float alpha = 1)
    {
        for (int i = -r; i <= r; i++)
        {
            int n = (int)Math.Sqrt(r * r - i * i);
            Box(x - n, y + i, n * 2 + 1, 1, c, alpha);
        }
    }
    void Frame(int x, int y, int a, int b, uint c)
    {
        Box(x, y, a, 1, c); Box(x, y + b - 1, a, 1, c); Box(x, y, 1, b, c); Box(x + a - 1, y, 1, b, c);
    }
    const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 /-+.";
    static readonly string[] glyphs = "25755 65656 34443 65556 74647 74644 34553 55755 72227 11152 55655 44447 57555 57575 25552 65644 25573 65655 34216 72222 55557 55552 55775 55255 55222 71247 75557 26227 71247 71217 55711 74617 74657 71122 75757 75717 00000 11244 00700 02720 00002".Split();
    void Text(string str, int x, int y, uint color = 0xffedcf, int s = 1, bool center = false)
    {
        if (center) x -= str.Length * 2 * s;
        foreach (char ch in str)
        {
            int k = letters.IndexOf(ch);
            if (k >= 0) for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++)
                if (((glyphs[k][i] - 48) & (4 >> j)) != 0) Box(x + j * s, y + i * s, s, s, color);
            x += 4 * s;
        }
    }
    static int Hash(int x, int y)
    {
        uint a = unchecked((uint)(x * 374761393 + y * 668265263));
        a = (a ^ (a >> 13)) * 1274126177;
        return (int)((a ^ (a >> 16)) & 0x7fffffff);
    }
    void Pine(int x, int y, int h, uint c)
    {
        Box(x - 1, y - h, 3, h, c);
        for (int j = 0; j < 5; j++)
        {
            int top = y - h + j * h / 7;
            for (int i = 0; i < h / 4; i += 2)
            {
                int a = i * (5 + j) / 10;
                Box(x - a, top + i, 2 * a + 1, 2, c);
            }
        }
    }
    void Sky(V cam)
    {
        int off = (int)(cam.Y - 185) / 3;
        for (int i = 0; i < Height; i++)
        {
            float f = Math.Clamp((i + off) / 160f, 0, 1);
            Color c = f < .58f ? Color.Lerp(Ink(0x373064), Ink(0xde6886), f / .58f) : Color.Lerp(Ink(0xde6886), Ink(0xffcf85), (f - .58f) / .42f);
            batch.Draw(pixel, new Rectangle(0, i, 480, 1), c);
        }
        for (int i = 0; i < 74; i++) Box(Hash(i, 2) % 480, Hash(i, 3) % 79 - off, 1, 1, 0xfff3df, .6f + .4f * MathF.Sin(i + tick * .04f));
        int sun = 358 - (int)((cam.X - 2488) * .03), sy = 85 - off;
        Orb(sun, sy, 42, 0xffbf83, .13f); Orb(sun, sy, 32, 0xffd580, .23f); Orb(sun, sy, 23, 0xffedaa);
        for (int i = 0; i < 26; i++)
        {
            int x = (Hash(i, 5) % 620 + 620 - (int)(cam.X * .09f + tick * .045f) % 620) % 620 - 80;
            int y = 37 + Hash(i, 9) % 65 - off;
            Box(x, y, 37 + i % 7 * 7, 2, 0xffb999, .4f); Box(x + 13, y - 2, 24, 2, 0xffb999, .36f);
        }
        for (int j = 0; j < 3; j++)
        {
            int shift = (int)(cam.X * (.13 + j * .12));
            uint c = j == 0 ? 0x9e527bU : j == 1 ? 0x633f70U : 0x382f57U;
            for (int i = 0; i < 480; i += 2)
            {
                int a = i + shift;
                int y = 114 + j * 27 - off + (int)(Math.Sin(a * .038) * 13 + Math.Sin(a * .012 + j) * 21 + Math.Sin(a * .102) * 4);
                Box(i, y, 2, 270 - y, c);
                if (j > 0 && a % 10 < 2) Pine(i, y + 4, 13 + Hash(a / 10, j) % (j * 18), c);
            }
        }
        for (int x = (int)cam.X / 16 - 3; x < cam.X / 16 + 34; x++)
        {
            if (x < 0 || x >= World.W) continue;
            int a = x * 16 - (int)cam.X, b = w.Surface[x] * 16 - (int)cam.Y;
            if (title)
            {
                int top = 202 + (int)(Math.Sin(x * .34) * 14);
                Box(a, top, 16, 270 - top, 0x17162d);
                Pine(a, top + 10, 36 + Hash(x, 2) % 62, 0x17162d);
                continue;
            }
            Box(a, b, 16, 270 - b, 0x211d38);
            for (int row = Math.Max(w.Surface[x], (int)cam.Y / 16); row < cam.Y / 16 + 17; row++)
            {
                int at = row * 16 - (int)cam.Y;
                int grain = Hash(x, row);
                Box(a + grain % 6, at + 2, 9, 6, 0x2a2241);
                Box(a + 3, at + 10, grain % 11 + 3, 3, 0x19182f);
            }
            if (Math.Abs(x - World.Home) > 3 && Hash(x, w.Seed) % 5 == 0) Pine(a, b, 54 + Hash(x, 2) % 62, 0x27233f);
        }
        for (int i = 0; i < 55; i++)
        {
            int x = (Hash(i, 1) % 480 + (int)(6 * Math.Sin(tick * .021 + i)));
            int y = Hash(i, 8) % 138 + 98 + (int)(5 * Math.Cos(tick * .032 + i));
            Box(x, y, 2, 1, 0xffcf78, .45f + .4f * MathF.Sin(tick * .045f + i));
        }
    }
    void Terrain()
    {
        var lights = new List<V> { p };
        for (int i = (int)cam.X / 16 - 5; i < cam.X / 16 + 36; i++)
            for (int j = (int)cam.Y / 16 - 5; j < cam.Y / 16 + 23; j++)
                if (w.Tile(i, j) == 4) lights.Add(new(i * 16 + 8, j * 16 + 5));
        for (int i = (int)cam.X / 16; i <= cam.X / 16 + 30; i++)
            for (int j = (int)cam.Y / 16; j <= cam.Y / 16 + 17; j++)
            {
                int t = w.Tile(i, j), x = i * 16 - (int)cam.X, y = j * 16 - (int)cam.Y, h = Hash(i, j);
                if (t == 4)
                {
                    Box(x + 7, y + 6, 2, 10, 0xb37750); Orb(x + 8, y + 5, 10, 0xff9035, .18f);
                    Orb(x + 8, y + 5, 3, 0xff822e); Box(x + 7, y + 3 - tick / 8 % 2, 2, 4, 0xfff89e);
                }
                else if (t != 0)
                {
                    bool dirt = t == 1;
                    Box(x, y, 16, 16, dirt ? 0x553045u : 0x302944u);
                    for (int a = 0; a < 8; a++)
                    {
                        int b = Hash(h, a);
                        Box(x + b % 12, y + b / 23 % 14, 2 + b % 3, 2, dirt ? (a % 2 == 0 ? 0x783e4cu : 0x44283fu) : (a % 2 == 0 ? 0x453651u : 0x242039u));
                    }
                    if (!w.Solid(i, j - 1))
                    {
                        Box(x, y, 16, 2, dirt ? 0xffc756u : 0x81607au);
                        if (dirt)
                        {
                            Box(x, y + 2, 16, 3, 0xbc593f);
                            for (int a = 0; a < 5; a++)
                            {
                                int l = Hash(h, a) % 5;
                                Box(x + 3 * a, y - l, 2, l, 0xffb447); Box(x + 3 * a, y + 4, 3, l, 0x974340);
                            }
                            if (h % 3 == 0) { Box(x + 7, y - 8, 1, 8, 0x659478); Box(x + 6, y - 9, 4, 3, 0xff7680); }
                        }
                    }
                    if (!w.Solid(i - 1, j)) Box(x, y + 2, 1, 14, 0x87546a);
                    if (t == 3)
                    {
                        Orb(x + 8, y + 8, 11, 0x35ffec, .12f);
                        for (int a = 0; a < 3; a++)
                        {
                            int b = x + 3 + a * 4, c = y + 6 + Hash(h, a) % 6;
                            Box(b, c - 3, 3, 6, 0x20b6cf); Box(b, c - 3, 2, 4, 0x76ffff); Box(b + 1, c - 4, 1, 2, 0xeaffff);
                        }
                    }
                }
                if (j > 22 && t != 3)
                {
                    V mid = new(i * 16 + 8, j * 16 + 8);
                    float dist = 130;
                    foreach (var l in lights) dist = Math.Min(dist, V.Distance(mid, l));
                    Box(x, y, 16, 16, 0x100d24, Math.Clamp((dist - 34) / 100, 0, .85f) * Math.Min(1, (j - 22) / 9f));
                }
            }
    }
    void Hero()
    {
        int x = (int)(p.X - cam.X), y = (int)(p.Y - cam.Y);
        if (hurt > 0 && hurt < 50 && hurt % 6 < 2) return;
        int step = Math.Abs(v.X) > .3 ? tick / 6 % 2 * 3 : 0;
        Box(x - 5 - step, y + 6, 4, 6, 0x171932); Box(x + 2 + step, y + 6, 4, 6, 0x171932);
        Box(x - 6, y - 2, 12, 11, 0x172039); Box(x - 4, y, 8, 6, 0x447b96); Box(x - 5, y + 5, 10, 2, 0xeb9851);
        Box(x - 7, y - 10, 14, 10, 0x18182f); Box(x - 5, y - 13, 10, 4, 0x18203d);
        Box(x - 5, y - 11, 10, 3, 0x416587); Box(x - 4, y - 12, 8, 1, 0x90a2b6);
        Box(x + face * 3 - 2, y - 6, 4, 2, 0x8cffff);
        Box(x - 6, y - 2, 13, 3, 0x1bdac6);
        for (int i = 0; i < 15; i++) Box(x - face * (5 + i), y - 2 + (int)(2 * Math.Sin(i * .34 + tick * .15)), 1, 3, 0x19bba9);
        uint glow = w.Forged ? 0x69fff1u : 0xffedc5u;
        float angle = swing == 0 ? -.95f : 1.25f - swing * .145f;
        int length = swing == 0 ? 16 : w.Forged ? 58 : 40;
        V Origin = new(x + face * 6, y + 2);
        V Tip(float a, float l) => Origin + new V(face * MathF.Cos(a), MathF.Sin(a)) * l;
        if (swing > 0) for (int i = 1; i < 13; i++)
        {
            V a = Tip(angle - i * .06f, length - i * .75f);
            Box((int)a.X, (int)a.Y, 3, 3, glow, 1 - i * .07f);
        }
        var end = Tip(angle, length);
        Line((int)Origin.X, y + 2, (int)end.X, (int)end.Y, glow, 2);
        Box(x + face * 6 - 2, y, 5, 5, 0xffb553);
    }
    void Monster(Mob e)
    {
        int x = (int)(e.p.X - cam.X), y = (int)(e.p.Y - cam.Y);
        uint c = e.flash > 0 ? 0xffffffu : 0xf45168u;
        if (e.type == 0)
        {
            Orb(x, y, 8, 0x60214a); Orb(x, y - 1, 7, c); Box(x - 8, y + 4, 17, 4, 0xa23257); Box(x - 4, y - 6, 5, 2, 0xffb296);
        }
        else
        {
            int r = e.type == 2 ? 15 : 6;
            for (int s = -1; s <= 1; s += 2) for (int i = 0; i < r * 2; i++)
            {
                int b = (int)(Math.Sin(tick * .18) * i * .65);
                Box(x + s * (r - 1 + i), y + b - r / 2, 2, r - i / 3, 0x261534);
                Box(x + s * (r - 1 + i), y + b - r / 2, 2, 2, c);
            }
            Orb(x, y, r, 0x251930); Orb(x, y, r - 2, 0x713768);
            if (e.type == 2)
            {
                for (int i = -1; i <= 1; i++) Box(x + i * 8 - 2, y - 20, 5, 9, 0xffbc47);
                Box(x - 10, y - 15, 21, 5, 0xffda76);
                if (e.timer % 120 > 66 && e.timer % 120 < 85) Orb(x, y, 22, c, .4f);
            }
        }
        Box(x - 4, y - 2, 3, 4, 0x31162e); Box(x + 2, y - 2, 3, 4, 0x31162e);
        Box(x - 4, y - 2, 2, 2, 0xfff18c); Box(x + 2, y - 2, 2, 2, 0xfff18c);
        if (e.hp < e.max) { Box(x - 10, y - 13, 20, 2, 0x251931); Box(x - 10, y - 13, 20 * e.hp / e.max, 2, c); }
        if (e.type == 2) { Box(170, 39, 140, 4, 0x21162d); Box(170, 39, 140 * e.hp / e.max, 4, c); }
    }
    void Hud()
    {
        const uint dark = 0x18152c, gold = 0xffc566, mint = 0x72ffdf;
        void Panel(int x, int y, int a, int b)
        {
            Box(x, y, a, b, dark, .94f); Frame(x, y, a, b, 0x765475);
        }
        Panel(7, 7, 119, 28);
        Text("LV " + w.Level, 13, 13, gold);
        Box(38, 13, 80, 6, 0x533049); Box(38, 13, 80 * hp / w.MaxHP, 6, 0xf65366);
        Box(38, 13, 80 * hp / w.MaxHP, 2, 0xff997a);
        Text(hp + "/" + w.MaxHP, 13, 24);
        Box(49, 25, 69, 3, 0x443655); Box(49, 25, 69 * (w.XP % 60) / 60, 3, mint);
        Panel(340, 7, 133, 28);
        Text(Region, 347, 12, gold, 2);
        Text(controller ? "SHARE HELP" : "H HELP", controller ? 427 : 442, 14);
        Text(Objective(), 347, 25, mint);
        string[] names = ["", "SOIL", "STONE", "SHARD", "TORCH"];
        uint[] colors = [0, 0xd88454, 0x91819c, mint, gold];
        for (int i = 1; i <= 4; i++)
        {
            int a = 148 + (i - 1) * 46;
            Panel(a, 239, 44, 25);
            if (slot == i) Frame(a, 239, 44, 25, gold);
            Text(i + " " + names[i], a + 5, 244, colors[i]); Text("" + w.Bag[i], a + 5, 254);
        }
        Panel(7, 242, 124, 20); Text((controller ? "R2 ATTACK   L2 MINE   L3 MAP" : "LEFT ATTACK  RIGHT MINE  M MAP"), 13, 246);
        Text((controller ? "SQUARE PLACE   CIRCLE DASH" : "E PLACE   SHIFT DASH"), 13, 254, mint);
        Panel(349, 242, 124, 20); Text((controller ? "TRIANGLE HEAL " : "F HEAL ") + (heal == 0 ? "READY" : (heal / 60 + 1) + "S"), 355, 246, heal == 0 ? mint : gold);
        Text((controller ? "DOWN HOME    LEFT TORCHES" : "R HOME    T TORCHES"), 355, 254);
        if (notice > 0 || failed)
        {
            Panel(162, 216, 156, 15); Text(failed ? "SAVE UNAVAILABLE" : msg, 240, 221, gold, 1, true);
        }
        if (map) { DrawMap(); return; }
        if (pause || dead)
        {
            Box(0, 0, 480, 270, dark, .68f);
            Panel(101, 52, 278, 166);
            Text(dead ? "FALLEN" : help ? "FIELD GUIDE" : "PAUSED", 240, 68, gold, 3, true);
            string[] rows = dead ? [controller ? "CROSS TO RETURN HOME" : "ENTER TO RETURN HOME", "YOUR GEAR IS SAFE"] :
            controller ?
            ["LEFT STICK MOVE    CROSS JUMP    CIRCLE DASH",
             "R2 ATTACK    TRIANGLE HEAL    DOWN HOME",
             "RIGHT STICK AIM    R3 RESET CURSOR",
             "L2 MINE    SQUARE PLACE    L1/R1 SELECT",
             "LEFT CRAFT TORCHES    UP FORGE WITH 6 SHARDS",
             "RIGHT SUMMON KING    SHARE GUIDE",
             "OPTIONS RESUME    TRIANGLE SAVE TO MENU"] :
            ["A D MOVE    SPACE JUMP    SHIFT DASH", "LEFT CLICK OR J ATTACK    F HEAL", "HOLD RIGHT CLICK TO MINE NEARBY BLOCKS", "1-4 OR SCROLL SELECT    E PLACE", "T CRAFT 4 TORCHES FROM 2 STONE", "C FORGE WITH 6 BLUE SHARDS    B CALL KING", "R RECALL    ESC RESUME    Q SAVE TO MENU"];
            for (int i = 0; i < rows.Length; i++) Text(rows[i], 240, 102 + i * 14, i % 2 == 0 ? mint : 0xffedcf, 1, true);
        }
        else
        {
            int x = tx * 16 - (int)cam.X, y = ty * 16 - (int)cam.Y;
            if (V.Distance(p, new V(tx * 16 + 8, ty * 16 + 8)) <= 84)
            {
                Frame(x, y, 16, 16, 0xffdd88); Box(x, y + 13, work * 16 / (w.Tile(tx, ty) == 1 ? 9 : 18), 2, mint);
            }
        }
        if (controller && (pause || dead)) return;
        int mx = (int)mouse.X, my = (int)mouse.Y;
        Box(mx - 4, my - 1, 9, 3, dark); Box(mx - 1, my - 4, 3, 9, dark);
        Box(mx - 3, my, 7, 1, 0xffffff); Box(mx, my - 3, 1, 7, 0xffffff);
    }
    int previewIndex;
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(canvas);
        GraphicsDevice.Clear(Color.Black);
        batch.Begin(samplerState: SamplerState.PointClamp);
        Sky(title ? new V(2488 + MathF.Sin(tick * .002f) * 110, 150) : cam);
        if (title) DrawTitle();
        else
        {
            Terrain();
            if (Region == "DUSKWOOD") Box(0, 0, 480, 270, 0x116776, .21f);
            if (Region == "SUNSPIRE") Box(0, 0, 480, 270, 0xff8425, .13f);
            DrawShrines();
            foreach (var e in enemies) Monster(e);
            Hero();
            foreach (var a in sparks) Box((int)(a.pos.X - cam.X), (int)(a.pos.Y - cam.Y), 2, 2, a.color);
            Hud();
        }
        batch.End();
        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        batch.Begin(samplerState: SamplerState.PointClamp);
        batch.Draw(canvas, View(), Color.White);
        batch.End();
        if (smoke)
        {
            using var output = File.Create(previewIndex == 0 ? "bin/preview.png" : $"bin/scene{previewIndex}.png");
            canvas.SaveAsPng(output, Width, Height);
            if (++previewIndex == 5) Exit();
            else
            {
                title = false;
                if (previewIndex == 4) { map = pause = true; }
                else p = previewIndex == 1 ? w.Spawn : w.Shrine(previewIndex - 2) - new V(48, 0);
                w.Reveal(p);
                Camera();
            }
        }
        base.Draw(gameTime);
    }
}
