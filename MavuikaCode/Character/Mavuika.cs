using BaseLib.Abstracts;
using BaseLib.Patches.UI;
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
    public override string CustomCharacterSelectTransitionPath => "res://Mavuika/materials/mavuika_transition_mat.tres";
    public override string CustomMapMarkerPath => "map_marker_char_name.png".CharacterUiPath();

    public override string CustomArmPointingTexturePath => "multiplayer_hand_mavuika_point.png".CharacterUiPath();
    public override string CustomArmRockTexturePath => "multiplayer_hand_mavuika_rock.png".CharacterUiPath();
    public override string CustomArmScissorsTexturePath => "multiplayer_hand_mavuika_scissors.png".CharacterUiPath();
    public override string CustomArmPaperTexturePath => "multiplayer_hand_mavuika_paper.png".CharacterUiPath();

    public override RelicIconData CustomYummyCookie => new(
        BigIconPath: "yummy_cookie_mavuika.png".BigRelicImagePath(),
        PackedIconPath: "yummy_cookie_mavuika.png".RelicImagePath(),
        PackedIconOutlinePath: "yummy_cookie_mavuika_outline.png".RelicImagePath());

    public override string CharacterSelectSfx => "res://Mavuika/audio/mavuika_select.ogg";
    public override string CustomAttackSfx => "res://Mavuika/audio/mavuika_attack.ogg";
    public override string CustomCastSfx => "res://Mavuika/audio/mavuika_cast.ogg";
    public override string CustomDeathSfx => "res://Mavuika/audio/mavuika_death.ogg";

    public override CustomEnergyCounter? CustomEnergyCounter => new(
        layer => $"energy_orb/layer{layer}.png".CharacterUiPath(),
        outlineColor: new Color("4d1c0a"),
        burstColor: new Color("ff9a45")
    );

    public override float DeathAnimTime => 0.80f;
    public override NCreatureVisuals? CreateCustomVisuals() => UI.MavuikaCombatVisuals.Create();
}
