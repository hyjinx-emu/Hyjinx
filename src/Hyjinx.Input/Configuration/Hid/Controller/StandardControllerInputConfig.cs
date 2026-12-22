using Hyjinx.Common.Configuration.Hid.Controller.Motion;

namespace Hyjinx.Common.Configuration.Hid.Controller;

public class StandardControllerInputConfig : GenericControllerInputConfig<GamepadInputId, StickInputId>
{
    public static StandardControllerInputConfig CreateDefault() =>
        new StandardControllerInputConfig
        {
            Backend = InputBackendType.GamepadSDL2,
            ControllerType = ControllerType.ProController,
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
                ButtonSr = GamepadInputId.Unbound,
            },
            LeftJoyconStick = new JoyconConfigControllerStick<GamepadInputId, StickInputId>
            {
                Joystick = StickInputId.Left,
                StickButton = GamepadInputId.LeftStick,
                InvertStickX = false,
                InvertStickY = false,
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
                ButtonSr = GamepadInputId.Unbound,
            },
            RightJoyconStick = new JoyconConfigControllerStick<GamepadInputId, StickInputId>
            {
                Joystick = StickInputId.Right,
                StickButton = GamepadInputId.RightStick,
                InvertStickX = false,
                InvertStickY = false,
            },
            Motion = new StandardMotionConfigController
            {
                MotionBackend = MotionInputBackendType.GamepadDriver,
                EnableMotion = true,
                Sensitivity = 100,
                GyroDeadzone = 1,
            },
            Rumble = new RumbleConfigController
            {
                StrongRumble = 1f,
                WeakRumble = 1f,
                EnableRumble = false,
            },
        };
}