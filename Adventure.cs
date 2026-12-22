using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using V = Microsoft.Xna.Framework.Vector2;

partial class World
{
    public int Shrines { get; set; }
    public bool Lit(int index) => (Shrines & (1 << index)) != 0;
    public V Shrine(int index)
    {
        int x = Home + (index == 0 ? -94 : index == 1 ? 110 : 31);
        return new(x * 16 + 8, (index == 2 ? 63 : Surface[x]) * 16 - 12);
    }
    public bool Ready => Forged && Shrines == 7;
    public int Count => (Lit(0) ? 1 : 0) + (Lit(1) ? 1 : 0) + (Lit(2) ? 1 : 0);

    void BuildTrails()
    {
        // A route across each ravine leaves gaps for descending into the mines.
        foreach (int side in new[] { -1, 1 })
            for (int i = 10; i < 23; i += 4)
            {
                int x = Home + side * i;
                int y = Surface[Home + side * 8] + (Surface[Home + side * 23] - Surface[Home + side * 8]) * (i - 8) / 15;
                for (int n = 0; n < 2; n++) Blocks[x + n * side + y * W] = 2;
            }
        for (int i = 0; i < 3; i++)
        {
            var at = Shrine(i);
            int x = (int)at.X / 16, floor = (int)(at.Y + 12) / 16;
            for (int a = -5; a <= 5; a++)
            {
                for (int b = 1; b <= 6; b++) Blocks[x + a + (floor - b) * W] = 0;
                Blocks[x + a + floor * W] = (byte)(Math.Abs(a) == 4 ? 3 : 2);
            }
        }
    }
}

partial class Emberfall
{
    static readonly string[] places = ["DUSKWOOD", "SUNSPIRE", "DEEP VAULT"];
    static readonly string[] rewards = ["DOUBLE JUMP", "SWIFT BOOTS", "30 MAX HP"];
    static readonly uint[] hues = [0x79ffcf, 0xffbb59, 0xc897ff];
    bool title = true, hasWorld, confirm, guide, airJump;
    int choice;
    string Region => p.Y > 720 ? "DEEP VAULT" : p.Y > 455 ? "OLD MINES" : p.X < w.Spawn.X - 720 ? "DUSKWOOD" : p.X > w.Spawn.X + 720 ? "SUNSPIRE" : "EMBER VALE";

    void Explore()
    {
        w.Reveal(p);
        for (int i = 0; i < 3; i++)
        {
            if (w.Lit(i) || V.Distance(p, w.Shrine(i)) > 32) continue;
            w.Shrines |= 1 << i;
            hp = w.MaxHP;
            Say(places[i] + "  + " + rewards[i]);
            Play(3); Burst(p, hues[i], 35);
            Save();
        }
    }

    string Objective()
    {
        if (Boss) return "DEFEAT THE HOLLOW KING";
        if (w.Won) return "CROWN CLAIMED";
        if (w.Count < 3)
        {
            int next = Enumerable.Range(0, 3).Where(i => !w.Lit(i)).MinBy(i => V.DistanceSquared(p, w.Shrine(i)) + (i == 2 && p.Y < 455 ? 4000000 : 0));
            V d = (w.Shrine(next) - p) / 16;
            string horizontal = Math.Abs(d.X) < 1 ? "" : (int)Math.Abs(d.X) + (d.X < 0 ? "W" : "E");
            string vertical = Math.Abs(d.Y) < 2 ? "" : (int)Math.Abs(d.Y) + (d.Y < 0 ? " UP" : " DOWN");
            return $"{w.Count}/3  {places[next]}  {horizontal} {vertical}";
        }
        if (!w.Forged) return (controller ? "UP" : "C") + " FORGE BLADE  " + w.Bag[3] + "/6 SHARDS";
        return controller ? "RIGHT SUMMON KING" : "B SUMMON HOLLOW KING";
    }

    void DrawShrines()
    {
        for (int i = 0; i < 3; i++)
        {
            var loc = w.Shrine(i) - cam;
            int x = (int)loc.X, y = (int)loc.Y + 12;
            if (x < -60 || x > 540 || y < 0 || y > 340) continue;
            uint tint = w.Lit(i) ? 0xffeb9c : hues[i];
            for (int s = -1; s <= 1; s += 2)
            {
                int a = x + 24 * s;
                Box(a - 4, y - 40, 9, 40, 0x241936); Box(a - 3, y - 39, 5, 39, 0x594064);
                Box(a - 6, y - 42, 13, 4, 0x966882); Box(a - 5, y - 38, 11, 1, tint);
                for (int j = 0; j < 3; j++) Box(a - 1, y - 30 + j * 9, 2, 4, tint);
                Box(a - 7, y - 5, 15, 5, 0x382943);
            }
            Box(x - 13, y - 5, 27, 5, 0x584061); Box(x - 11, y - 7, 23, 2, tint);
            int cy = y - 23 + (int)(Math.Sin(tick * .06) * 3);
            Orb(x, cy, 23, tint, .11f); Orb(x, cy, 14, tint, .16f);
            for (int j = -10; j <= 10; j++)
            {
                int a = (10 - Math.Abs(j)) * 2 / 3;
                Box(x - a, cy + j, a * 2 + 1, 1, tint);
                Box(x - a, cy + j, a, 1, 0xffffff, .45f);
            }
            if (w.Lit(i)) Box(x - 1, 0, 3, cy, tint, .22f);
            Box(x - 33, y - 58, 66, 11, 0x17152d, .94f);
            Text(w.Lit(i) ? "AWAKENED" : places[i], x, y - 55, tint, 1, true);
        }
    }

    string[] MenuItems() => confirm ? ["KEEP CURRENT WORLD", "REPLACE WORLD"] :
        hasWorld ? ["CONTINUE", "NEW WORLD", "FIELD GUIDE", "QUIT"] : ["NEW WORLD", "FIELD GUIDE", "QUIT"];

    void MenuInput(int step, bool accept, bool cancel, bool click, bool moved)
    {
        tick++;
        if (guide || cancel)
        {
            if (cancel || accept || click) { guide = confirm = false; choice = 0; }
            return;
        }
        var items = MenuItems();
        if (step != 0) { choice = (choice + items.Length + step) % items.Length; Play(4); }
        if (!controller && (moved || click))
            for (int i = 0; i < items.Length; i++)
                if (new Rectangle(158, 118 + i * 23, 164, 20).Contains(mouse.ToPoint())) { choice = i; accept |= click; }
        if (!accept) return;
        Play(1);
        switch (items[choice])
        {
            case "QUIT": Exit(); return;
            case "FIELD GUIDE": guide = true; return;
            case "KEEP CURRENT WORLD": confirm = false; choice = 0; return;
            case "NEW WORLD" when hasWorld: confirm = true; choice = 0; return;
            case "REPLACE WORLD":
                if (!smoke && File.Exists(save))
                {
                    try { File.Copy(save, save + ".bak", true); }
                    catch (IOException) { failed = true; return; }
                    catch (UnauthorizedAccessException) { failed = true; return; }
                }
                goto case "NEW WORLD";
            case "NEW WORLD":
                w = World.Generate(smoke ? 37 : rng.Next());
                tick = heal = cool = swing = work = notice = 0; slot = face = 1;
                enemies.Clear(); sparks.Clear(); Respawn();
                Say("FIND THE THREE SHRINES");
                break;
        }
        w.Reveal(p); map = title = confirm = pause = help = false; hasWorld = true; choice = 0; Save();
    }

    void DrawTitle()
    {
        const uint gold = 0xffcc73, dark = 0x18152e, mint = 0x84ffdf;
        Box(0, 0, 480, 270, dark, .16f);
        Text("EMBERFALL", 242, 43, 0x4a2645, 7, true);
        Text("EMBERFALL", 240, 39, 0xffe3a3, 7, true);
        Box(131, 87, 40, 1, gold); Box(309, 87, 40, 1, gold);
        Text("THE THREE SHRINES", 240, 83, 0xfff3dc, 2, true);
        if (guide)
        {
            Box(83, 102, 314, 144, dark, .96f); Frame(83, 102, 314, 144, gold);
            Text("FIELD GUIDE", 240, 114, gold, 2, true);
            string[] lines = ["REACH THREE SHRINES TO AWAKEN THEIR GIFTS",
            "FOLLOW THE DISTANCES IN TILES  W WEST  E EAST",
            "BRIDGE THE RAVINES OR JUMP BETWEEN LEDGES",
            "DIG DOWN FOR THE VAULT AND MINE SIX BLUE SHARDS",
            "FORGE THE STAR BLADE AND SUMMON THE HOLLOW KING",
            controller?"L3 MAP    SHARE CONTROLS":"M MAP    H CONTROLS",
            controller?"CIRCLE BACK":"ESC BACK"];
            for (int i = 0; i < lines.Length; i++) Text(lines[i], 240, 137 + 14 * i, i >= 5 ? mint : 0xffebce, 1, true);
        }
        else
        {
            var items = MenuItems();
            Box(151, 111, 178, items.Length * 23 + 12, dark, .94f);
            Frame(151, 111, 178, items.Length * 23 + 12, 0x93617a);
            for (int i = 0; i < items.Length; i++)
            {
                int top = 118 + i * 23;
                if (i == choice) { Box(158, top, 164, 20, gold); Box(161, top + 3, 2, 14, dark); }
                Text(items[i], 240, top + 5, i == choice ? dark : 0xffedcf, 2, true);
            }
            string status = confirm ? "CURRENT WORLD WILL BE REPLACED" : hasWorld ? $"LEVEL {w.Level}    SHRINES {w.Count}/3    " + (w.Won ? "VICTORY" : Region) : "EXPLORE THE VALE AND AWAKEN THREE SHRINES";
            Text(failed ? "SAVE UNAVAILABLE" : status, 240, 224, mint, 1, true);
            Text(controller ? "D-PAD MOVE    CROSS SELECT" : "UP/DOWN MOVE    ENTER SELECT", 240, 248, gold, 1, true);
        }
        if (!controller) { Box((int)mouse.X - 3, (int)mouse.Y, 7, 1, mint); Box((int)mouse.X, (int)mouse.Y - 3, 1, 7, mint); }
    }
}
