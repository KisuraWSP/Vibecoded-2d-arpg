using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using V = Microsoft.Xna.Framework.Vector2;

partial class Emberfall
{
    GamePadState previousPad;
    bool controller;
    V cursorOffset = new(32, 0);

    static V MoveCursor(V offset, V stick)
    {
        if (stick.LengthSquared() < .12f * .12f) return offset;
        offset += new V(stick.X, -stick.Y) * 2.6f;
        // Leave room for snapping to the center of a 16-pixel tile.
        return offset.Length() > 72 ? V.Normalize(offset) * 72 : offset;
    }

    void ReadInput(KeyboardState k, MouseState m, GamePadState pad, Rectangle view, bool active)
    {
        bool Held(Buttons button) => pad.IsButtonDown(button);
        bool Tap(Buttons button) => Held(button) && previousPad.IsButtonUp(button);
        bool Down(Keys key) => k.IsKeyDown(key);
        bool Press(Keys key) => Down(key) && prev.IsKeyUp(key);
        var move = pad.ThumbSticks.Left.X;
        var aim = pad.ThumbSticks.Right;
        bool mining = pad.Triggers.Left > .25f;
        bool attacking = pad.Triggers.Right > .25f;
        bool usingPad = pad.IsConnected && (!previousPad.IsConnected || Math.Abs(move) > .12f ||
            aim.LengthSquared() > .0144f || mining || attacking ||
            Held(Buttons.A) || Held(Buttons.B) || Held(Buttons.X) || Held(Buttons.Y) ||
            Held(Buttons.Start) || Held(Buttons.Back) || Held(Buttons.LeftShoulder) ||
            Held(Buttons.RightShoulder) || Held(Buttons.RightStick) || Held(Buttons.LeftStick) || Held(Buttons.DPadLeft) ||
            Held(Buttons.DPadRight) || Held(Buttons.DPadUp) || Held(Buttons.DPadDown));
        if (controller && !pad.IsConnected && !dead) { pause = true; Save(); }
        if (usingPad) controller = true;
        else if (!pad.IsConnected || m != last || k.GetPressedKeyCount() > 0) controller = false;
        if (!controller) mouse = new V((m.X - view.X) * 480f / view.Width, (m.Y - view.Y) * 270f / view.Height);
        if (title)
        {
            float stick = pad.ThumbSticks.Left.Y, old = previousPad.ThumbSticks.Left.Y;
            bool up = Press(Keys.Up) || Press(Keys.W) || Tap(Buttons.DPadUp) || stick > .6f && old <= .6f;
            bool down = Press(Keys.Down) || Press(Keys.S) || Tap(Buttons.DPadDown) || stick < -.6f && old >= -.6f;
            if (active) MenuInput(up ? -1 : down ? 1 : 0, Press(Keys.Enter) || Press(Keys.Space) || Tap(Buttons.A) || Tap(Buttons.Start),
                Press(Keys.Escape) || Tap(Buttons.B), m.LeftButton == ButtonState.Pressed && last.LeftButton == ButtonState.Released, m.Position != last.Position);
            prev = k; last = m; previousPad = pad;
            return;
        }
        if (!active && !smoke && !pause && tick > 0) { pause = true; Save(); }
        if (active && !dead && (Press(Keys.M) || Tap(Buttons.LeftStick)))
        {
            map = !map; pause = map; help = false;
            if (map) Save();
        }
        bool pauseBeforeInput = pause;
        if (active && !dead && (Press(Keys.Escape) || Tap(Buttons.Start))) { pause = !pause; map = help = false; if (pause) Save(); }
        if (active && !dead && (Press(Keys.H) || Tap(Buttons.Back))) { map = false; help = !help; pause = help; }
        if (active && (pause || dead) && (Press(Keys.Q) || (pauseBeforeInput && pause && Tap(Buttons.Y))))
        {
            Save(); map = false; title = true; choice = 0; pause = help = false;
            if (dead) Respawn();
            prev = k; last = m; previousPad = pad;
            return;
        }
        bool respawning = active && dead && (Press(Keys.Enter) || Tap(Buttons.A));
        if (respawning) { pause = help = false; Respawn(); }
        if (active && !pause && !dead && !respawning)
        {
            tick++; if (tick % 1800 == 0) Save();
            if (notice > 0) notice--;
            if (hurt > 0) hurt--;
            if (swing > 0) swing--;
            if (cool > 0) cool--;
            if (heal > 0) heal--;
            if (tick % 90 == 0 && hurt == 0) hp = Math.Min(w.MaxHP, hp + 2);
            int dir = (Down(Keys.D) ? 1 : 0) - (Down(Keys.A) ? 1 : 0);
            float movement = dir != 0 ? dir : Math.Abs(move) > .12f ? move : 0;
            if (movement != 0) face = Math.Sign(movement);
            if (w.Hits(p + V.UnitY, 6, 12)) { grace = 6; airJump = w.Lit(0); } else if (grace > 0) grace--;
            if ((Press(Keys.Space) || Press(Keys.W) || Tap(Buttons.A)) && (grace > 0 || airJump))
            {
                if (grace == 0) { airJump = false; Burst(p, hues[0], 10); }
                v.Y = -5.7f; grace = 0; Play(4);
            }
            if ((Press(Keys.LeftShift) || Tap(Buttons.B)) && cool == 0) { dash = 9; cool = 46; hurt = Math.Max(hurt, 12); Play(0); }
            if (dash > 0) { dash--; v = new(face * 5, 0); Burst(p, 0x4effde, 2); }
            else { v.X = MathHelper.Lerp(v.X, movement * (w.Lit(1) ? 2.55f : 1.95f), .32f); v.Y = Math.Min(7, v.Y + .23f); }
            w.Move(ref p, new V(v.X, 0), 6, 12);
            if (!w.Move(ref p, new V(0, v.Y), 6, 12)) v.Y = 0;
            Camera();
            Explore();
            for (int i = 0; i < 4; i++) if (Press(Keys.D1 + i)) slot = i + 1;
            slot = 1 + (slot + 3 + (Tap(Buttons.RightShoulder) ? 1 : 0) - (Tap(Buttons.LeftShoulder) ? 1 : 0) - Math.Sign(m.ScrollWheelValue - last.ScrollWheelValue)) % 4;
            if ((Press(Keys.R) || Tap(Buttons.DPadDown))) { dash = 0; p = w.Spawn; v = V.Zero; Camera(); Say("RECALLED"); }
            if ((Press(Keys.F) || Tap(Buttons.Y)) && heal == 0 && hp < w.MaxHP) { hp = Math.Min(w.MaxHP, hp + 40); heal = 900; Play(3); Burst(p, 0xff6868, 16); }
            if ((Press(Keys.T) || Tap(Buttons.DPadLeft)))
            {
                if (w.Bag[2] < 2) Say("NEED 2 STONE");
                else { w.Bag[2] -= 2; w.Bag[4] += 4; Say("CRAFTED 4 TORCHES"); Play(3); }
            }
            if ((Press(Keys.C) || Tap(Buttons.DPadUp)) && !w.Forged)
            {
                if (w.Bag[3] < 6) Say("NEED 6 SHARDS");
                else { w.Bag[3] -= 6; w.Forged = true; Say("STAR BLADE FORGED"); Play(3); Burst(p, 0x6cffff, 25); }
            }
            if ((Press(Keys.B) || Tap(Buttons.DPadRight)) && !Boss)
            {
                if (!w.Ready) Say(w.Count < 3 ? "AWAKEN ALL THREE SHRINES" : "FORGE THE STAR BLADE");
                else { enemies.Add(new(2, p + new V(135, -80), 360)); Say("THE HOLLOW KING"); }
            }
            if (controller)
            {
                cursorOffset = Tap(Buttons.RightStick) ? new V(face * 32, 0) : MoveCursor(cursorOffset, aim);
                mouse = p - cam + cursorOffset;
            }
            bool clicking = !controller && m.LeftButton == ButtonState.Pressed;
            if ((Down(Keys.J) || clicking || attacking) && swing == 0)
            {
                if (clicking) face = mouse.X + cam.X >= p.X ? 1 : -1;
                else if (attacking && Math.Abs(aim.X) > .2f) face = Math.Sign(aim.X);
                Attack();
            }
            int x = (int)(mouse.X + cam.X) / 16, y = (int)(mouse.Y + cam.Y) / 16;
            if (x != tx || y != ty) work = 0;
            tx = x; ty = y;
            int tile = w.Tile(x, y);
            if ((controller || view.Contains(m.Position)) && V.Distance(p, new V(x * 16 + 8, y * 16 + 8)) <= 84)
            {
                if ((mining || (!controller && m.RightButton == ButtonState.Pressed)) && tile is > 0 and < 5)
                {
                    if (++work >= (tile == 1 ? 9 : tile == 4 ? 1 : 18))
                    {
                        if (w.Edit(x, y, 0, p)) { Play(1); Burst(mouse + cam, tile == 3 ? 0x6affffu : 0xcc9479u, 9); }
                        work = 0;
                    }
                }
                else work = 0;
                if ((Down(Keys.E) || Held(Buttons.X)) && !enemies.Any(e => Math.Abs(e.p.X - x * 16 - 8) < 16 && Math.Abs(e.p.Y - y * 16 - 8) < 16) && w.Edit(x, y, slot, p)) Play(0);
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
        prev = k; last = m; previousPad = pad;
    }
}
