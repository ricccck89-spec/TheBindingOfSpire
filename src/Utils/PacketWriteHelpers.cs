using System;
using Godot;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace BindingOfTheSpire.Utils;

public static class PacketWriteHelpers
{
	public static void WriteLongEnum<TEnum>(this PacketWriter writer, TEnum enumValue) where TEnum : struct, Enum
	{
		Type backing = Enum.GetUnderlyingType(typeof(TEnum));
		if (!typeof(long).IsAssignableFrom(backing))
		{
			throw new InvalidOperationException($"Enum {typeof(TEnum).Name} cannot widen to Int64.");
		}

		double maxVal = EnumRangeCache.GetLong<TEnum>();
		int width = Mathf.CeilToInt(Math.Log2(maxVal) + 1.0);
		writer.WriteLong(Convert.ToInt64(enumValue), width);
	}
}
