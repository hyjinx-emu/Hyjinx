namespace Hyjinx.Common.Configuration.Hid;

public abstract class InputConfig
{
    public InputBackendType Backend { get; set; }

    /// <summary>
    /// Controller id
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    ///  Controller's Type
    /// </summary>
    public ControllerType ControllerType { get; set; }

    /// <summary>
    ///  Player's Index for the controller
    /// </summary>
    public PlayerIndex PlayerIndex { get; set; }
}