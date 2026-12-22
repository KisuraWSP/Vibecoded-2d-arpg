using Microsoft.Xna.Framework;
using V = Microsoft.Xna.Framework.Vector2;

partial class World
{
    public byte[] Explored { get; set; } = new byte[W * H];
    public void Reveal(V pos)
    {
        int x = (int)pos.X / T, y = (int)pos.Y / T;
        for (int row = Math.Max(0, y - 8); row <= Math.Min(H - 1, y + 8); row++)
            for (int col = Math.Max(0, x - 13); col <= Math.Min(W - 1, x + 13); col++)
                if ((col - x) * (col - x) + 2 * (row - y) * (row - y) <= 169) Explored[row * W + col] = 1;
    }
}

partial class Emberfall
{
    bool map;
    void DrawMap()
    {
        const uint gold = 0xffc76c, white = 0xfff4d0;
        Box(0, 0, 480, 270, 0x100e24, .8f);
        Box(55, 28, 370, 214, 0x18152d);
        Frame(55, 28, 370, 214, 0x986780);
        Text("EXPLORER MAP", 240, 41, gold, 2, true);
        Text("WEST", 70, 59); Text("EAST", 394, 59);
        Box(70, 70, 340, 104, 0x0f0e20);
        Frame(69, 69, 342, 106, 0x463856);
        for (int y = 0; y < World.H; y++)
            for (int x = 0; x < World.W; x++)
            {
                if (w.Explored[y * World.W + x] == 0) continue;
                uint color = w.Tile(x, y) switch
                {
                    1 => 0xbc725b,
                    2 => 0x665879,
                    3 => 0x62dfef,
                    4 => gold,
                    5 => 0x524369,
                    _ => y < w.Surface[x] ? 0x486688u : 0x282040u
                };
                Box(x + 70, y + 70, 1, 1, color);
            }
        Box(238, 88, 5, 4, gold);
        for (int i = 0; i < 3; i++)
        {
            var loc = w.Shrine(i) / 16;
            int x = 70 + (int)loc.X, y = 70 + (int)loc.Y;
            Frame(x - 3, y - 3, 7, 7, hues[i]);
            if (w.Lit(i)) Box(x - 1, y - 1, 3, 3, hues[i]);
            int label = 123 + 117 * i;
            Text(places[i], label, 185, hues[i], 1, true);
            Text(w.Lit(i) ? rewards[i] : "DORMANT", label, 195, white, 1, true);
        }
        int px = (int)p.X / 16 + 70, py = (int)p.Y / 16 + 70;
        Box(px - 2, py, 5, 1, white); Box(px, py - 2, 1, 5, white);
        Text(" + YOU    GOLD HOME    " + w.Count + "/3 SHRINES", 240, 212, gold, 1, true);
        Text(controller ? "L3 CLOSE MAP" : "M CLOSE MAP", 240, 226, white, 1, true);
    }
}
