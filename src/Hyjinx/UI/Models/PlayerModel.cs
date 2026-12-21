using Avalonia;
using Hyjinx.Common.Configuration.Hid;

namespace Hyjinx.Ava.UI.Models;

public class PlayerModel : AvaloniaObject
{
    public static readonly StyledProperty<PlayerIndex> IdProperty =
        AvaloniaProperty.Register<PlayerModel, PlayerIndex>(nameof(Id));

    public PlayerIndex Id
    {
        get => GetValue(IdProperty);
        set => SetValue(IdProperty, value);
    }

    public static readonly StyledProperty<string> NameProperty =
        AvaloniaProperty.Register<PlayerModel, string>(nameof(Name));

    public string Name
    {
        get => GetValue(NameProperty);
        set => SetValue(NameProperty, value);
    }
}