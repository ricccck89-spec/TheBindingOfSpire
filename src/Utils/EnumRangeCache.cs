using System;
using System.Collections.Generic;
using System.Linq;

namespace BindingOfTheSpire.Utils;

public static class EnumRangeCache
{
	private static readonly Dictionary<Type, long> _maxEnumValues = new();

	public static long GetLong<T>() where T : struct, Enum
	{
		Type enumType = typeof(T);
		if (_maxEnumValues.TryGetValue(enumType, out long cachedMax))
		{
			return cachedMax;
		}

		if (!typeof(long).IsAssignableFrom(Enum.GetUnderlyingType(enumType)))
		{
			throw new InvalidOperationException($"Trying to get max value for enum type {enumType} that is not assignable to long!");
		}

		long maxValue = Enum.GetValues<T>().Max(enumValue => Convert.ToInt64(enumValue));
		_maxEnumValues[enumType] = maxValue;
		return maxValue;
	}
}
