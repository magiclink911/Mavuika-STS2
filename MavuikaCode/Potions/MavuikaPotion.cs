using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using Mavuika.MavuikaCode.Character;
using Mavuika.MavuikaCode.Extensions;

namespace Mavuika.MavuikaCode.Potions;

[Pool(typeof(MavuikaPotionPool))]
public abstract class MavuikaPotion : CustomPotionModel
{
	public override string? CustomPackedImagePath =>
		$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionImagePath();
	public override string? CustomPackedOutlinePath =>
		$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".PotionOutlineImagePath();
}