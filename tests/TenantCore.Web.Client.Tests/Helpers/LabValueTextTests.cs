using FluentAssertions;
using TenantCore.Web.Client.Helpers;

namespace TenantCore.Web.Client.Tests.Helpers;

/// <summary>OBS-IPDC-02: "2.1 lakh" was shown as "2.1 lakh lakh/cumm" on the card, pack and panel.</summary>
public class LabValueTextTests
{
    [Theory]
    [InlineData("11.2", "g/dL", "11.2 g/dL")]           // plain number → catalogue unit added
    [InlineData("2.1", "lakh/cumm", "2.1 lakh/cumm")]
    [InlineData("2.1 lakh", "lakh/cumm", "2.1 lakh")]   // the reported case: unit word already typed
    [InlineData("2.1 Lakh/cumm", "lakh/cumm", "2.1 Lakh/cumm")]
    [InlineData("4500 /cumm", "/cumm", "4500 /cumm")]
    [InlineData("12 sec", "sec", "12 sec")]
    [InlineData("11.2 g", "g/dL", "11.2 g")]
    [InlineData("Negative", "g/dL", "Negative g/dL")]   // "g" inside a word is not the unit
    [InlineData("Non-reactive", null, "Non-reactive")]  // no catalogue unit
    [InlineData("  B+  ", null, "B+")]
    [InlineData("", "g/dL", "")]
    [InlineData(null, "g/dL", "")]
    public void Format(string? value, string? unit, string expected)
        => LabValueText.Format(value, unit).Should().Be(expected);
}
