using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Godot;
using Mavuika.MavuikaCode.Character;
using Mavuika.MavuikaCode.Extensions;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;

namespace Mavuika.MavuikaCode.Cards;

/// <summary>
/// This is the base class for your mod's cards, which is set up to load the card's images from your mod's resources.
/// When creating a card, right click the Cards folder and create a new file with the Custom Card template.
/// This will generate a class that extends this one.
/// You can also just create the class manually; just make sure to inherit from this class.
/// </summary>
[Pool(typeof(MavuikaCardPool))]
public abstract class MavuikaCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    CustomCardModel(cost, type, rarity, target)
{
    //Image size:
    //Normal art: 1000x760 (Using 500x380 should also work, it will simply be scaled.)
    //Full art: 606x852
    public override string CustomPortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();
    
    //Smaller variants of card images for efficiency:
    //Smaller variant of fullart: 250x350
    //Smaller variant of normalart: 250x190
    
    //Uses card_portraits/card_name.png as image path. These should be smaller images.
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    public override string BetaPortraitPath => $"beta/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();

    // 使用明亮版「彩焰」双色着色器染色普通/罕见/稀有卡框，保留先古卡框原貌。
    public override Material? CreateCustomFrameMaterial =>
        Rarity == CardRarity.Ancient ? null : UI.CaiflameCardFrame.GetMaterialFor(this);

    /// <summary>供迸发相关卡牌复用的「夜魂」静态资源提示。</summary>
    protected static IHoverTip NightsoulHoverTip => new HoverTip(
        new LocString("static_hover_tips", "MAVUIKA_NIGHTSOUL.title"),
        new LocString("static_hover_tips", "MAVUIKA_NIGHTSOUL.description"));

    /// <summary>当因自定义条件不可打出时，返回角色头顶气泡提示文本。</summary>
    public virtual MegaCrit.Sts2.Core.Localization.LocString? GetCustomUnplayableDialogue() => null;
}