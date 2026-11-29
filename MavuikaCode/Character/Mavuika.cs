using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using Mavuika.MavuikaCode.Cards;
using Mavuika.MavuikaCode.Extensions;
using Mavuika.MavuikaCode.Relics;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace Mavuika.MavuikaCode.Character;

public class Mavuika : PlaceholderCharacterModel
{
    public const string CharacterId = "Mavuika";

    public static readonly Color Color = new("ff7338");

    public override Color NameColor => Color;
    public override Color DialogueColor => new("ff8a4c");
    public override Color MapDrawingColor => new("ff6c3e");
    public override Color RemoteTargetingLineColor => new("6cf7e3");
    public override Color RemoteTargetingLineOutline => new("ff6c3e");
    public override CharacterGender Gender => CharacterGender.Feminine;
    public override int StartingHp => 99;

    public override IEnumerable<CardModel> StartingDeck =>
    [
        ModelDb.Card<StrikeMavuika>(),
        ModelDb.Card<StrikeMavuika>(),
        ModelDb.Card<StrikeMavuika>(),
        ModelDb.Card<StrikeMavuika>(),
        ModelDb.Card<DefendMavuika>(),
        ModelDb.Card<DefendMavuika>(),
        ModelDb.Card<DefendMavuika>(),
        ModelDb.Card<DefendMavuika>(),
        ModelDb.Card<Liberation>(),
        ModelDb.Card<FateWeaverStrike>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<HeartOfFire>()
    ];

    public override CardPoolModel CardPool => ModelDb.CardPool<MavuikaCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<MavuikaRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<MavuikaPotionPool>();

    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }
    public override string CustomIconTexturePath => "character_icon_char_name.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => "char_select_char_name.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_char_name_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker_char_name.png".CharacterUiPath();

    public override float DeathAnimTime => 0.9f;
    public override NCreatureVisuals? CreateCustomVisuals() => UI.MavuikaCombatVisuals.Create();
}
