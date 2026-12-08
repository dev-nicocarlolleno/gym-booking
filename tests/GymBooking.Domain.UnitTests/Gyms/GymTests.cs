using GymBooking.Domain.Gyms;

namespace GymBooking.Domain.UnitTests.Gyms;

public sealed class GymTests
{
    [Fact]
    public void Create_WithValidDetails_CreatesTheGym()
    {
        var gym = Gym.Create(" Downtown Fitness ", "downtown-fitness", "Asia/Manila", BookingPolicy.Default).Value;

        gym.Name.ShouldBe("Downtown Fitness");
        gym.Slug.ShouldBe("downtown-fitness");
        gym.BookingPolicy.ShouldBe(BookingPolicy.Default);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("Downtown")]
    [InlineData("downtown--fitness")]
    [InlineData("-downtown")]
    [InlineData("downtown fitness")]
    public void Create_WithABadSlug_Fails(string slug)
    {
        Gym.Create("Downtown Fitness", slug, "Asia/Manila", BookingPolicy.Default).Error.ShouldBe(GymErrors.InvalidSlug);
    }

    [Fact]
    public void Create_WithAnUnknownTimeZone_Fails()
    {
        Gym.Create("Downtown Fitness", "downtown", "Mars/Olympus_Mons", BookingPolicy.Default).Error.ShouldBe(GymErrors.UnknownTimeZone);
    }

    [Fact]
    public void Create_WithoutName_Fails()
    {
        Gym.Create(" ", "downtown", "Asia/Manila", BookingPolicy.Default).Error.ShouldBe(GymErrors.NameRequired);
    }

    [Fact]
    public void ChangeBookingPolicy_ReplacesThePolicy()
    {
        var gym = Gym.Create("Downtown Fitness", "downtown", "Asia/Manila", BookingPolicy.Default).Value;
        var stricter = BookingPolicy.Create(TimeSpan.FromDays(2), TimeSpan.FromHours(12), TimeSpan.FromMinutes(10), TimeSpan.Zero, 0).Value;

        gym.ChangeBookingPolicy(stricter);

        gym.BookingPolicy.ShouldBe(stricter);
    }
}