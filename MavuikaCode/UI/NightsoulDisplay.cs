using Godot;
using System.Linq;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Mavuika.MavuikaCode.UI;

/// <summary>
/// 夜魂显示：火苗图标 + 火焰色大号数字，跟着角色走，贴在人物右侧。
/// </summary>
public partial class NightsoulDisplay : HBoxContainer
{
    private Player? _player;
    private Label? _amount;
    private NCreature? _anchor;

    public NightsoulDisplay Setup(Player player)
    {
        _player = player;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 4);

        var icon = new TextureRect
        {
            Texture = GD.Load<Texture2D>("res://Mavuika/images/ui/nightsoul_large.png"),
            CustomMinimumSize = new Vector2(52, 52),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        AddChild(icon);

        _amount = new Label
        {
            Text = "0",
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _amount.AddThemeFontSizeOverride("font_size", 44);
        _amount.AddThemeColorOverride("font_color", new Color("ff8a1e"));
        _amount.AddThemeColorOverride("font_outline_color", new Color("3d1200"));
        _amount.AddThemeConstantOverride("outline_size", 10);
        AddChild(_amount);

        return this;
    }

    public override void _Process(double delta)
    {
        if (_player is null || _amount is null)
        {
            return;
        }

        _amount.Text = Nightsoul.Get(_player).ToString();

        // 贴到角色右侧。
        if (_anchor is null || !IsInstanceValid(_anchor))
        {
            _anchor = NCombatRoom.Instance?.CreatureNodes
                .FirstOrDefault(c => c.Entity.Player is not null && c.Entity.Player == _player);
        }

        if (_anchor is not null && IsInstanceValid(_anchor))
        {
            // VfxSpawnPosition 是角色身上的特效锚点（大概胸口高度），从这里往右上挪，避开血条。
            var anchorPoint = _anchor.VfxSpawnPosition;
            GlobalPosition = anchorPoint + new Vector2(96f, -80f);
        }
    }
}
