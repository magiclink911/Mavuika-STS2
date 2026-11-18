using BaseLib.Abstracts;
using Mavuika.MavuikaCode.Extensions;
using Godot;

namespace Mavuika.MavuikaCode.Character;

public class MavuikaPotionPool : CustomPotionPoolModel
{
    public override Color LabOutlineColor => Mavuika.Color;
    

    public override string BigEnergyIconPath => "charui/big_energy.png".ImagePath();
    public override string TextEnergyIconPath => "charui/text_energy.png".ImagePath();
}