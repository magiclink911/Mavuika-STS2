using BaseLib.Abstracts;
using Mavuika.MavuikaCode.Extensions;
using Godot;

namespace Mavuika.MavuikaCode.Character;

public class MavuikaCardPool : CustomCardPoolModel
{
    public override string Title => Mavuika.CharacterId; //This is not a display name.
    
    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();


    /* These HSV values will determine the color of your card back.
    They are applied as a shader onto an already colored image,
    so it may take some experimentation to find a color you like.
    Generally they should be values between 0 and 1. */
    public override float H => 0.04f; //Hue; 兜底明亮珊瑚橙（非先古牌优先走彩焰双色着色器）
    public override float S => 1.15f; //Saturation
    public override float V => 1.15f; //Brightness
    
    //Alternatively, leave these values at 1 and provide a custom frame image.
    /*public override Texture2D CustomFrame(CustomCardModel card)
    {
        //This will attempt to load Mavuika/images/cards/frame.png
        return PreloadManager.Cache.GetTexture2D("cards/frame.png".ImagePath());
    }*/

    //Color of small card icons
    public override Color DeckEntryCardColor => new("ff7a3c");
    
    public override bool IsColorless => false;
}