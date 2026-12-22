using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using V = Microsoft.Xna.Framework.Vector2;

partial class Emberfall
{
    public void TestController()
    {
        w = World.Generate(37);
        Respawn();
        void Step(Buttons button = 0, float left = 0, float right = 0, V aim = default, float move = 0)
        {
            var state = new GamePadState(new V(move, 0), aim, left, right, button);
            ReadInput(default, default, state, new Rectangle(0, 0, 480, 270), true);
        }
        static void Check(bool ok, string action)
        {
            if (!ok) throw new Exception("Controller failed " + action);
        }
        Step();
        Check(controller, "connect");
        for (int i = 0; i < 10; i++) Step(aim: -V.UnitY);
        Check(ty == 22, "aim down");
        for (int i = 0; i < 9; i++) Step(left: 1);
        Check(w.Tile(tx, ty) == 0, "mine");
        Step(Buttons.X);
        Check(w.Tile(tx, ty) == 1, "place");
        Step(Buttons.LeftShoulder);
        Step(Buttons.LeftShoulder);
        Check(slot == 4, "cycle once");
        Step(Buttons.RightShoulder);
        Check(slot == 1, "wrap");
        Step(right: 1);
        Check(swing > 0, "sword");
        Step(Buttons.A, move: 1);
        Check(v.Y < 0 && p.X > w.Spawn.X, "move and jump");
        Step(Buttons.B);
        Check(dash > 0, "dash");
        Step(Buttons.DPadDown);
        Check(p == w.Spawn, "home");
        hp = 10;
        Step(Buttons.Y);
        Check(hp == 50, "heal");
        w.Bag[2] = 2;
        Step(Buttons.DPadLeft);
        Check(w.Bag[4] == 10, "torches");
        w.Bag[3] = 6;
        Step(Buttons.DPadUp);
        Step(Buttons.DPadRight);
        Check(w.Forged && Boss, "forge and summon");
        Step(Buttons.Back);
        Check(pause && help, "guide");
        Step(Buttons.Start);
        Check(!pause, "resume");
        dead = true;
        Step(Buttons.A);
        Check(!dead && hp == w.MaxHP, "respawn");
        ReadInput(default, default, default, new Rectangle(0, 0, 480, 270), true);
        Check(pause && !controller, "disconnect");
        Console.WriteLine("Controller simulation passed");
    }
}
