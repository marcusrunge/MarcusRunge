using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace MarcusRunge.Toolbox.Localization.Core
{
    /// <summary>
    /// Provides localized descriptions for enumeration values based on <see cref="DescriptionAttribute"/>.
    /// </summary>
    public static class EnumDescriptionProvider
    {
        private static readonly ConditionalWeakTable<Type, EnumDescriptionMetadata> _metadata = new();

        /// <summary>
        /// Gets the description of the specified enumeration value for the current user-interface culture.
        /// </summary>
        /// <param name="value">The enumeration value.</param>
        /// <returns>
        /// The localized description when available; otherwise, the textual representation of
        /// <paramref name="value"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="value"/> is <see langword="null"/>.
        /// </exception>
        public static string GetDescription(Enum value) => GetDescription(value, CultureInfo.CurrentUICulture);

        /// <summary>
        /// Gets the description of the specified enumeration value for the specified culture.
        /// </summary>
        /// <param name="value">The enumeration value.</param>
        /// <param name="culture">
        /// The culture used to resolve localized descriptions. When <see langword="null"/>,
        /// <see cref="CultureInfo.CurrentUICulture"/> is used.
        /// </param>
        /// <returns>
        /// The localized description when available; otherwise, the textual representation of
        /// <paramref name="value"/>. For enum fields that share the same underlying value, the first
        /// declared field supplies the description and name.
        /// </returns>
        /// <exception cref="ArgumentNullException">
        /// <paramref name="value"/> is <see langword="null"/>.
        /// </exception>
        public static string GetDescription(Enum value, CultureInfo? culture)
        {
            if (value is null) throw new ArgumentNullException(nameof(value));

            var enumType = value.GetType();
            var metadata = _metadata.GetValue(enumType, CreateMetadata);
            if (metadata.FieldsByValue.TryGetValue(value, out var field)) return GetFieldDescription(field, culture) ?? field.Name;
            if (!metadata.IsFlags) return value.ToString();
            var names = value.ToString().Split([','], StringSplitOptions.RemoveEmptyEntries);
            if (names.Length == 0) return value.ToString();
            var descriptions = new string[names.Length];
            for (var index = 0; index < names.Length; index++)
            {
                var name = names[index].Trim();
                descriptions[index] = metadata.FieldsByName.TryGetValue(name, out field) ? GetFieldDescription(field, culture) ?? name : name;
            }

            return string.Join(", ", descriptions);
        }

        private static EnumDescriptionMetadata CreateMetadata(Type enumType)
        {
            var fieldsByValue = new Dictionary<Enum, EnumFieldDescription>();
            var fieldsByName = new Dictionary<string, EnumFieldDescription>(StringComparer.Ordinal);

            foreach (var fieldInfo in enumType.GetFields(BindingFlags.Public | BindingFlags.Static).OrderBy(field => field.MetadataToken))
            {
                var field = new EnumFieldDescription(
                    fieldInfo.Name,
                    (Enum)Enum.ToObject(enumType, fieldInfo.GetRawConstantValue()!),
                    fieldInfo.GetCustomAttribute<DescriptionAttribute>(false));

                fieldsByValue.TryAdd(field.Value, field);
                fieldsByName.Add(field.Name, field);
            }

            return new EnumDescriptionMetadata(enumType.IsDefined(typeof(FlagsAttribute), false), fieldsByValue, fieldsByName);
        }

        private static string? GetFieldDescription(EnumFieldDescription field, CultureInfo? culture)
        {
            if (field.Attribute is LocalizedDescriptionAttribute localizedAttribute) return localizedAttribute.GetDescription(culture);
            return field.Attribute?.Description is string description && !string.IsNullOrWhiteSpace(description) ? description : null;
        }

        private sealed class EnumDescriptionMetadata(bool isFlags, Dictionary<Enum, EnumFieldDescription> fieldsByValue, Dictionary<string, EnumFieldDescription> fieldsByName)
        {
            internal bool IsFlags { get; } = isFlags;
            internal Dictionary<Enum, EnumFieldDescription> FieldsByValue { get; } = fieldsByValue;
            internal Dictionary<string, EnumFieldDescription> FieldsByName { get; } = fieldsByName;
        }

        private sealed class EnumFieldDescription(string name, Enum value, DescriptionAttribute? attribute)
        {
            internal string Name { get; } = name;
            internal Enum Value { get; } = value;
            internal DescriptionAttribute? Attribute { get; } = attribute;
        }
    }
}