using Hyjinx.Ava.UI.ViewModels;
using Hyjinx.Common.Configuration.Hid;

namespace Hyjinx.Ava.UI.Models;

/// <summary>
/// Describes a player.
/// </summary>
public class PlayerModel : BaseModel
{
    public PlayerModel(PlayerIndex id, string name)
    {
        Id = id;
        Name = name;
    }

    /// <summary>
    /// The player id.
    /// </summary>
    public PlayerIndex Id { get; }

    /// <summary>
    /// The descriptive name of the player.
    /// </summary>
    public string Name { get; }
}