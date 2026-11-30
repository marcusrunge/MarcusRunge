using System.ComponentModel;
using MarcusRunge.Toolbox.Localization.Core;

namespace MarcusRunge.Base.Test
{
    /// <summary>
    /// Contains regression tests for localized enum description lookup.
    /// </summary>
    public class EnumDescriptionProviderTest
    {
        [Fact]
        public void GetDescription_WhenValuesAreAliases_UsesFirstDeclaredField()
        {
            var description = EnumDescriptionProvider.GetDescription(AliasedValue.First);

            Assert.Equal("First description", description);
        }

        [Fact]
        public void GetDescription_WhenFlagsAreCombined_ResolvesEachDescription()
        {
            var description = EnumDescriptionProvider.GetDescription(FlagValue.First | FlagValue.Second);

            Assert.Equal("First description, Second description", description);
        }

        private enum AliasedValue
        {
            [Description("First description")]
            First = 1,
            [Description("Second description")]
            Second = 1
        }

        [Flags]
        private enum FlagValue
        {
            [Description("First description")]
            First = 1,
            [Description("Second description")]
            Second = 2
        }
    }
}
