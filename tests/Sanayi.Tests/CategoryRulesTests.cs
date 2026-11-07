using Sanayi.Application.Catalog;
using Xunit;

namespace Sanayi.Tests;

public class CategoryRulesTests
{
    [Theory]
    [InlineData("  تركيب   ستائر ", "تركيب ستائر")]
    [InlineData("سباكة", "سباكة")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void Names_are_trimmed_and_inner_spaces_squeezed(string? input, string expected)
    {
        Assert.Equal(expected, CategoryRules.CleanName(input));
    }

    [Theory]
    [InlineData("سباكة", " سباكة ", true)]
    [InlineData("تركيب ستائر", "تركيب   ستائر", true)]
    [InlineData("Curtains", "curtains", true)]
    [InlineData("سباكة", "كهرباء", false)]
    public void Duplicate_names_ignore_extra_spaces_and_letter_case(string a, string b, bool same)
    {
        Assert.Equal(same, CategoryRules.SameName(a, b));
    }

    [Fact]
    public void There_are_eight_picker_icons_and_each_one_is_accepted()
    {
        Assert.Equal(8, CategoryRules.PickerIcons.Count);
        Assert.All(CategoryRules.PickerIcons, icon => Assert.True(CategoryRules.IsPickerIcon(icon)));
    }

    [Theory]
    [InlineData("plumbing")]   // a base icon: fixed for the base categories, not offered for new ones
    [InlineData("rocket")]
    [InlineData("")]
    [InlineData(null)]
    public void Other_icons_are_refused(string? icon)
    {
        Assert.False(CategoryRules.IsPickerIcon(icon));
    }

    [Fact]
    public void The_name_limit_is_30_characters()
    {
        Assert.Equal(30, CategoryRules.MaxNameLength);
    }
}
