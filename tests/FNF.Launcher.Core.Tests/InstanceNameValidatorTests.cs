using FNF.Launcher.Util;

namespace FNF.Launcher.Core.Tests;

public class InstanceNameValidatorTests
{
    [Theory]
    [InlineData("../escape", false)]
    [InlineData("..", false)]
    [InlineData(".", false)]
    [InlineData("a/b", false)]
    [InlineData("a\\b", false)]
    [InlineData("trailing.", false)]
    [InlineData(" leading", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("ok", true)]
    [InlineData("psych 1.5", true)]
    [InlineData("¿puede?", false)]  // '?' es inválido
    public void IsValid_BlocksTraversalAndInvalidChars(string? name, bool expected)
        => Assert.Equal(expected, InstanceName.IsValid(name));

    [Fact]
    public void IsValid_RejectsNamesLongerThan64Chars()
    {
        Assert.True(InstanceName.IsValid(new string('a', 64)));
        Assert.False(InstanceName.IsValid(new string('a', 65)));
    }

    [Fact]
    public void ValidateOrThrow_ThrowsArgumentExceptionOnTraversal()
    {
        Assert.Throws<ArgumentException>(() => InstanceName.ValidateOrThrow("../../../etc"));
        Assert.Equal("ok", InstanceName.ValidateOrThrow("ok"));
    }
}
