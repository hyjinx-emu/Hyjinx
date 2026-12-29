using Hyjinx.Ava.UI.Models.Input;
using Hyjinx.Common.Configuration.Hid;
using Hyjinx.Common.Configuration.Hid.Controller;
using Hyjinx.Common.Configuration.Hid.Controller.Motion;

namespace Hyjinx.Tests.Ava.UI.Models.Input;

internal class GamepadInputConfigTests
{
    [Test]
    public void Works()
    {
        var config = new StandardControllerInputConfig
        {
            Id = "123",
            ControllerType = ControllerType.ProController,
            PlayerIndex = PlayerIndex.Player1,
            DeadzoneLeft = 0.1f,
            DeadzoneRight = 0.1f,
            RangeLeft = 1.0f,
            RangeRight = 1.0f,
            TriggerThreshold = 0.5f,
            LeftJoycon = new LeftJoyconCommonConfig<GamepadInputId>
            {
                DpadUp = GamepadInputId.DpadUp,
                DpadDown = GamepadInputId.DpadDown,
                DpadLeft = GamepadInputId.DpadLeft,
                DpadRight = GamepadInputId.DpadRight,
                ButtonMinus = GamepadInputId.Minus,
                ButtonL = GamepadInputId.LeftShoulder,
                ButtonZl = GamepadInputId.LeftTrigger,
                ButtonSl = GamepadInputId.Unbound,
                ButtonSr = GamepadInputId.Unbound
            },
            LeftJoyconStick = new JoyconConfigControllerStick<GamepadInputId, StickInputId>
            {
                Joystick = StickInputId.Left,
                StickButton = GamepadInputId.LeftStick,
                InvertStickX = false,
                InvertStickY = false,
                Rotate90CW = false
            },
            RightJoycon = new RightJoyconCommonConfig<GamepadInputId>
            {
                ButtonA = GamepadInputId.A,
                ButtonB = GamepadInputId.B,
                ButtonX = GamepadInputId.X,
                ButtonY = GamepadInputId.Y,
                ButtonPlus = GamepadInputId.Plus,
                ButtonR = GamepadInputId.RightShoulder,
                ButtonZr = GamepadInputId.RightTrigger,
                ButtonSl = GamepadInputId.Unbound,
                ButtonSr = GamepadInputId.Unbound
            },
            RightJoyconStick = new JoyconConfigControllerStick<GamepadInputId, StickInputId>
            {
                Joystick = StickInputId.Right,
                StickButton = GamepadInputId.RightStick,
                InvertStickX = false,
                InvertStickY = false,
                Rotate90CW = false
            },
            Motion = new StandardMotionConfigController
            {
                MotionBackend = MotionInputBackendType.GamepadDriver,
                EnableMotion = true,
                Sensitivity = 100,
                GyroDeadzone = 1
            },
            Rumble = new RumbleConfigController
            {
                StrongRumble = 1f,
                WeakRumble = 1f,
                EnableRumble = true
            }
        };

        var target = new GamepadInputConfig(config);

        Assert.That(target.Id, Is.EqualTo("123"));
        Assert.That(target.ControllerType, Is.EqualTo(ControllerType.ProController));
        Assert.That(target.PlayerIndex, Is.EqualTo(PlayerIndex.Player1));

        Assert.That(target.LeftJoystick, Is.EqualTo(StickInputId.Left));
        Assert.That(target.LeftInvertStickX, Is.False);
        Assert.That(target.LeftInvertStickY, Is.False);
        Assert.That(target.LeftRotate90, Is.False);
        Assert.That(target.LeftStickButton, Is.EqualTo(GamepadInputId.LeftStick));

        Assert.That(target.RightJoystick, Is.EqualTo(StickInputId.Right));
        Assert.That(target.RightInvertStickX, Is.False);
        Assert.That(target.RightInvertStickY, Is.False);
        Assert.That(target.RightRotate90, Is.False);
        Assert.That(target.RightStickButton, Is.EqualTo(GamepadInputId.RightStick));

        Assert.That(target.DpadUp, Is.EqualTo(GamepadInputId.DpadUp));
        Assert.That(target.DpadDown, Is.EqualTo(GamepadInputId.DpadDown));
        Assert.That(target.DpadLeft, Is.EqualTo(GamepadInputId.DpadLeft));
        Assert.That(target.DpadRight, Is.EqualTo(GamepadInputId.DpadRight));
        Assert.That(target.ButtonL, Is.EqualTo(GamepadInputId.LeftShoulder));
        Assert.That(target.ButtonMinus, Is.EqualTo(GamepadInputId.Minus));
        Assert.That(target.LeftButtonSl, Is.EqualTo(GamepadInputId.Unbound));
        Assert.That(target.LeftButtonSr, Is.EqualTo(GamepadInputId.Unbound));
        Assert.That(target.ButtonZl, Is.EqualTo(GamepadInputId.LeftTrigger));

        Assert.That(target.ButtonA, Is.EqualTo(GamepadInputId.A));
        Assert.That(target.ButtonB, Is.EqualTo(GamepadInputId.B));
        Assert.That(target.ButtonX, Is.EqualTo(GamepadInputId.X));
        Assert.That(target.ButtonY, Is.EqualTo(GamepadInputId.Y));
        Assert.That(target.ButtonR, Is.EqualTo(GamepadInputId.RightShoulder));
        Assert.That(target.ButtonPlus, Is.EqualTo(GamepadInputId.Plus));
        Assert.That(target.RightButtonSl, Is.EqualTo(GamepadInputId.Unbound));
        Assert.That(target.RightButtonSr, Is.EqualTo(GamepadInputId.Unbound));
        Assert.That(target.ButtonZr, Is.EqualTo(GamepadInputId.RightTrigger));

        Assert.That(target.DeadzoneLeft, Is.EqualTo(0.1f));
        Assert.That(target.DeadzoneRight, Is.EqualTo(0.1f));
        Assert.That(target.RangeLeft, Is.EqualTo(1.0f));
        Assert.That(target.RangeRight, Is.EqualTo(1.0f));
        Assert.That(target.TriggerThreshold, Is.EqualTo(0.5f));

        Assert.That(target.EnableMotion, Is.True);
        Assert.That(target.GyroDeadzone, Is.EqualTo(1));
        Assert.That(target.Sensitivity, Is.EqualTo(100));

        Assert.That(target.EnableCemuHookMotion, Is.False);

        Assert.That(target.EnableRumble, Is.True);
        Assert.That(target.WeakRumble, Is.EqualTo(1f));
        Assert.That(target.StrongRumble, Is.EqualTo(1f));
    }

    [Test]
    public void WorksWithCemu()
    {
        var config = new StandardControllerInputConfig
        {
            Id = "123",
            ControllerType = ControllerType.ProController,
            PlayerIndex = PlayerIndex.Player1,
            DeadzoneLeft = 0.1f,
            DeadzoneRight = 0.1f,
            RangeLeft = 1.0f,
            RangeRight = 1.0f,
            TriggerThreshold = 0.5f,
            LeftJoycon = new LeftJoyconCommonConfig<GamepadInputId>
            {
                DpadUp = GamepadInputId.DpadUp,
                DpadDown = GamepadInputId.DpadDown,
                DpadLeft = GamepadInputId.DpadLeft,
                DpadRight = GamepadInputId.DpadRight,
                ButtonMinus = GamepadInputId.Minus,
                ButtonL = GamepadInputId.LeftShoulder,
                ButtonZl = GamepadInputId.LeftTrigger,
                ButtonSl = GamepadInputId.Unbound,
                ButtonSr = GamepadInputId.Unbound
            },
            LeftJoyconStick = new JoyconConfigControllerStick<GamepadInputId, StickInputId>
            {
                Joystick = StickInputId.Left,
                StickButton = GamepadInputId.LeftStick,
                InvertStickX = false,
                InvertStickY = false,
                Rotate90CW = false
            },
            RightJoycon = new RightJoyconCommonConfig<GamepadInputId>
            {
                ButtonA = GamepadInputId.A,
                ButtonB = GamepadInputId.B,
                ButtonX = GamepadInputId.X,
                ButtonY = GamepadInputId.Y,
                ButtonPlus = GamepadInputId.Plus,
                ButtonR = GamepadInputId.RightShoulder,
                ButtonZr = GamepadInputId.RightTrigger,
                ButtonSl = GamepadInputId.Unbound,
                ButtonSr = GamepadInputId.Unbound
            },
            RightJoyconStick = new JoyconConfigControllerStick<GamepadInputId, StickInputId>
            {
                Joystick = StickInputId.Right,
                StickButton = GamepadInputId.RightStick,
                InvertStickX = false,
                InvertStickY = false,
                Rotate90CW = false
            },
            Motion = new CemuHookMotionConfigController
            {
                MotionBackend = MotionInputBackendType.GamepadDriver,
                EnableMotion = true,
                Sensitivity = 100,
                GyroDeadzone = 1,
                DsuServerHost = "127.0.0.1",
                DsuServerPort = 9000,
                Slot = 1,
                AltSlot = 2,
                MirrorInput = true
            },
            Rumble = new RumbleConfigController
            {
                StrongRumble = 1f,
                WeakRumble = 1f,
                EnableRumble = true
            },
        };

        var target = new GamepadInputConfig(config);

        Assert.That(target.Id, Is.EqualTo("123"));
        Assert.That(target.ControllerType, Is.EqualTo(ControllerType.ProController));
        Assert.That(target.PlayerIndex, Is.EqualTo(PlayerIndex.Player1));

        Assert.That(target.LeftJoystick, Is.EqualTo(StickInputId.Left));
        Assert.That(target.LeftInvertStickX, Is.False);
        Assert.That(target.LeftInvertStickY, Is.False);
        Assert.That(target.LeftRotate90, Is.False);
        Assert.That(target.LeftStickButton, Is.EqualTo(GamepadInputId.LeftStick));

        Assert.That(target.RightJoystick, Is.EqualTo(StickInputId.Right));
        Assert.That(target.RightInvertStickX, Is.False);
        Assert.That(target.RightInvertStickY, Is.False);
        Assert.That(target.RightRotate90, Is.False);
        Assert.That(target.RightStickButton, Is.EqualTo(GamepadInputId.RightStick));

        Assert.That(target.DpadUp, Is.EqualTo(GamepadInputId.DpadUp));
        Assert.That(target.DpadDown, Is.EqualTo(GamepadInputId.DpadDown));
        Assert.That(target.DpadLeft, Is.EqualTo(GamepadInputId.DpadLeft));
        Assert.That(target.DpadRight, Is.EqualTo(GamepadInputId.DpadRight));
        Assert.That(target.ButtonL, Is.EqualTo(GamepadInputId.LeftShoulder));
        Assert.That(target.ButtonMinus, Is.EqualTo(GamepadInputId.Minus));
        Assert.That(target.LeftButtonSl, Is.EqualTo(GamepadInputId.Unbound));
        Assert.That(target.LeftButtonSr, Is.EqualTo(GamepadInputId.Unbound));
        Assert.That(target.ButtonZl, Is.EqualTo(GamepadInputId.LeftTrigger));

        Assert.That(target.ButtonA, Is.EqualTo(GamepadInputId.A));
        Assert.That(target.ButtonB, Is.EqualTo(GamepadInputId.B));
        Assert.That(target.ButtonX, Is.EqualTo(GamepadInputId.X));
        Assert.That(target.ButtonY, Is.EqualTo(GamepadInputId.Y));
        Assert.That(target.ButtonR, Is.EqualTo(GamepadInputId.RightShoulder));
        Assert.That(target.ButtonPlus, Is.EqualTo(GamepadInputId.Plus));
        Assert.That(target.RightButtonSl, Is.EqualTo(GamepadInputId.Unbound));
        Assert.That(target.RightButtonSr, Is.EqualTo(GamepadInputId.Unbound));
        Assert.That(target.ButtonZr, Is.EqualTo(GamepadInputId.RightTrigger));

        Assert.That(target.DeadzoneLeft, Is.EqualTo(0.1f));
        Assert.That(target.DeadzoneRight, Is.EqualTo(0.1f));
        Assert.That(target.RangeLeft, Is.EqualTo(1.0f));
        Assert.That(target.RangeRight, Is.EqualTo(1.0f));
        Assert.That(target.TriggerThreshold, Is.EqualTo(0.5f));

        Assert.That(target.EnableMotion, Is.True);
        Assert.That(target.GyroDeadzone, Is.EqualTo(1));
        Assert.That(target.Sensitivity, Is.EqualTo(100));

        Assert.That(target.EnableCemuHookMotion, Is.True);
        Assert.That(target.DsuServerHost, Is.EqualTo("127.0.0.1"));
        Assert.That(target.DsuServerPort, Is.EqualTo(9000));
        Assert.That(target.Slot, Is.EqualTo(1));
        Assert.That(target.AltSlot, Is.EqualTo(2));
        Assert.That(target.MirrorInput, Is.True);

        Assert.That(target.EnableRumble, Is.True);
        Assert.That(target.WeakRumble, Is.EqualTo(1f));
        Assert.That(target.StrongRumble, Is.EqualTo(1f));
    }
}
