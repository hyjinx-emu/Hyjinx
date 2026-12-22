namespace Hyjinx.Common.Configuration.Hid.Keyboard;

public class StandardKeyboardInputConfig : GenericKeyboardInputConfig<Key>
{
    public static StandardKeyboardInputConfig CreateDefault() =>
        new StandardKeyboardInputConfig
        {
            Backend = InputBackendType.WindowKeyboard,
            ControllerType = ControllerType.ProController,
            LeftJoycon = new LeftJoyconCommonConfig<Key>
            {
                DpadUp = Key.Up,
                DpadDown = Key.Down,
                DpadLeft = Key.Left,
                DpadRight = Key.Right,
                ButtonMinus = Key.Minus,
                ButtonL = Key.E,
                ButtonZl = Key.Q,
                ButtonSl = Key.Unbound,
                ButtonSr = Key.Unbound,
            },
            LeftJoyconStick =
                    new JoyconConfigKeyboardStick<Key>
                    {
                        StickUp = Key.W,
                        StickDown = Key.S,
                        StickLeft = Key.A,
                        StickRight = Key.D,
                        StickButton = Key.F,
                    },
            RightJoycon = new RightJoyconCommonConfig<Key>
            {
                ButtonA = Key.Z,
                ButtonB = Key.X,
                ButtonX = Key.C,
                ButtonY = Key.V,
                ButtonPlus = Key.Plus,
                ButtonR = Key.U,
                ButtonZr = Key.O,
                ButtonSl = Key.Unbound,
                ButtonSr = Key.Unbound,
            },
            RightJoyconStick = new JoyconConfigKeyboardStick<Key>
            {
                StickUp = Key.I,
                StickDown = Key.K,
                StickLeft = Key.J,
                StickRight = Key.L,
                StickButton = Key.H,
            },
        };
}