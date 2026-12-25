using System;
using Godot;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace BindingOfTheSpire.Utils;

public static class PacketReadHelpers
{
	public static TEnum ReadLongEnum<TEnum>(this PacketReader reader) where TEnum : struct, Enum
	{
		Type backing = Enum.GetUnderlyingType(typeof(TEnum));
		if (!typeof(long).IsAssignableFrom(backing))
		{
			throw new InvalidOperationException($"Enum {typeof(TEnum).Name} cannot widen to Int64.");
		}

		double maxVal = EnumRangeCache.GetLong<TEnum>();
		int width = Mathf.CeilToInt(Math.Log2(maxVal) + 1.0);
		return (TEnum)Enum.ToObject(typeof(TEnum), reader.ReadLong(width));
	}
}
