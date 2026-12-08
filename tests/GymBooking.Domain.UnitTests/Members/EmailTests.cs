using GymBooking.Domain.Members;

namespace GymBooking.Domain.UnitTests.Members;

public sealed class EmailTests
{
    [Theory]
    [InlineData("sam@example.com")]
    [InlineData("  sam.cruz+gym@mail.example.org  ")]
    public void Create_WithAValidAddress_TrimsAndKeepsIt(string value)
    {
        Email.Create(value).Value.Value.ShouldBe(value.Trim());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithNothing_IsRequired(string? value)
    {
        Email.Create(value).Error.ShouldBe(MemberErrors.EmailRequired);
    }

    [Theory]
    [InlineData("sam")]
    [InlineData("@example.com")]
    [InlineData("sam@")]
    [InlineData("sam@@example.com")]
    [InlineData("sam cruz@example.com")]
    [InlineData("sam\t@example.com")]
    [InlineData("sam\u0007@example.com")]
    public void Create_WithABadShape_IsInvalid(string value)
    {
        Email.Create(value).Error.ShouldBe(MemberErrors.EmailInvalid);
    }

    [Fact]
    public void Emails_DifferingOnlyInCase_AreEqual_SoOnePersonCannotRegisterTwice()
    {
        var typed = Email.Create("John@Gym.com").Value;
        var lower = Email.Create("john@gym.com").Value;

        typed.ShouldBe(lower);
        typed.GetHashCode().ShouldBe(lower.GetHashCode());
        typed.Value.ShouldBe("John@Gym.com");
    }
}