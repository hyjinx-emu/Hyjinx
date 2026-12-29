using Hyjinx.Ava.UI.Models.Input;
using Hyjinx.Common.Configuration.Hid;
using Hyjinx.Common.Configuration.Hid.Keyboard;

namespace Hyjinx.Tests.Ava.UI.Models.Input;

internal class KeyboardInputConfigTests
{
    [Test]
    public void Works()
    {
        var config = new StandardKeyboardInputConfig
        {
            Id = "123",
            Backend = InputBackendType.WindowKeyboard,
            ControllerType = ControllerType.ProController,
            PlayerIndex = PlayerIndex.Player1,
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
            LeftJoyconStick = new JoyconConfigKeyboardStick<Key>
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
            }
        };

        var target = new KeyboardInputConfig(config);

        Assert.That(target.Id, Is.EqualTo("123"));
        Assert.That(target.ControllerType, Is.EqualTo(ControllerType.ProController));
        Assert.That(target.PlayerIndex, Is.EqualTo(PlayerIndex.Player1));
        Assert.That(target.LeftStickUp, Is.EqualTo(Key.W));
        Assert.That(target.LeftStickDown, Is.EqualTo(Key.S));
        Assert.That(target.LeftStickLeft, Is.EqualTo(Key.A));
        Assert.That(target.LeftStickRight, Is.EqualTo(Key.D));
        Assert.That(target.LeftStickButton, Is.EqualTo(Key.F));

        Assert.That(target.RightStickUp, Is.EqualTo(Key.I));
        Assert.That(target.RightStickDown, Is.EqualTo(Key.K));
        Assert.That(target.RightStickLeft, Is.EqualTo(Key.J));
        Assert.That(target.RightStickRight, Is.EqualTo(Key.L));
        Assert.That(target.RightStickButton, Is.EqualTo(Key.H));

        Assert.That(target.DpadUp, Is.EqualTo(Key.Up));
        Assert.That(target.DpadDown, Is.EqualTo(Key.Down));
        Assert.That(target.DpadLeft, Is.EqualTo(Key.Left));
        Assert.That(target.DpadRight, Is.EqualTo(Key.Right));
        Assert.That(target.ButtonL, Is.EqualTo(Key.E));
        Assert.That(target.ButtonMinus, Is.EqualTo(Key.Minus));
        Assert.That(target.LeftButtonSl, Is.EqualTo(Key.Unbound));
        Assert.That(target.LeftButtonSr, Is.EqualTo(Key.Unbound));
        Assert.That(target.ButtonZl, Is.EqualTo(Key.Q));

        Assert.That(target.ButtonA, Is.EqualTo(Key.Z));
        Assert.That(target.ButtonB, Is.EqualTo(Key.X));
        Assert.That(target.ButtonX, Is.EqualTo(Key.C));
        Assert.That(target.ButtonY, Is.EqualTo(Key.V));
        Assert.That(target.ButtonR, Is.EqualTo(Key.U));
        Assert.That(target.ButtonPlus, Is.EqualTo(Key.Plus));
        Assert.That(target.RightButtonSl, Is.EqualTo(Key.Unbound));
        Assert.That(target.RightButtonSr, Is.EqualTo(Key.Unbound));
        Assert.That(target.ButtonZr, Is.EqualTo(Key.O));
    }
}
