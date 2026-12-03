namespace GeometryWars.GameEngine
{
    public enum Key { None, W, A, S, D, Up, Down, Left, Right, Enter, Escape, Space, R, P, Tab, F11, Back, Delete, Plus, Minus, Home }

    /// <summary>Snapshot of player input for one frame. The platform layer (WinForms) fills this in.</summary>
    public class InputState
    {
        public bool Up, Down, Left, Right;     // WASD
        public float MouseX, MouseY;           // logical coordinates
        public bool MouseDown;                 // held
        public bool SpecialPressed;            // edge
        public void Clear() { Up = Down = Left = Right = MouseDown = SpecialPressed = false; }
    }

    /// <summary>Collects raw key / mouse events between frames and produces edge-triggered UI input.</summary>
    public class InputManager
    {
        readonly System.Collections.Generic.HashSet<Key> held = new System.Collections.Generic.HashSet<Key>();
        readonly System.Collections.Generic.List<Key> pressedQueue = new System.Collections.Generic.List<Key>();
        public float MouseX, MouseY;
        public bool MouseHeld, MouseClickEdge, MouseReleaseEdge;
        public int Wheel;

        public void KeyDown(Key k)
        {
            if (k == Key.None) return;
            if (held.Add(k)) pressedQueue.Add(k);
        }
        public void KeyUp(Key k) { held.Remove(k); }
        public bool IsHeld(Key k) { return held.Contains(k); }
        public void MouseMove(float x, float y) { MouseX = x; MouseY = y; }
        public void MouseButton(bool down) { if (down && !MouseHeld) MouseClickEdge = true; if (!down && MouseHeld) MouseReleaseEdge = true; MouseHeld = down; }
        public void LoseFocus() { held.Clear(); MouseHeld = false; }

        public UiInput Poll()
        {
            var ui = new UiInput { MouseX = MouseX, MouseY = MouseY, MouseDown = MouseHeld, Clicked = MouseClickEdge, Released = MouseReleaseEdge, Wheel = Wheel };
            ui.Pressed.AddRange(pressedQueue);
            ui.Game.Up = IsHeld(Key.W); ui.Game.Down = IsHeld(Key.S); ui.Game.Left = IsHeld(Key.A); ui.Game.Right = IsHeld(Key.D);
            ui.Game.MouseX = MouseX; ui.Game.MouseY = MouseY; ui.Game.MouseDown = MouseHeld;
            ui.Game.SpecialPressed = pressedQueue.Contains(Key.Space);
            pressedQueue.Clear(); MouseClickEdge = false; MouseReleaseEdge = false; Wheel = 0;
            return ui;
        }
    }

    public class UiInput
    {
        public float MouseX, MouseY;
        public bool MouseDown, Clicked, Released;
        public int Wheel;
        public readonly System.Collections.Generic.List<Key> Pressed = new System.Collections.Generic.List<Key>();
        public readonly InputState Game = new InputState();
        public bool Has(Key k) { return Pressed.Contains(k); }
    }
}
