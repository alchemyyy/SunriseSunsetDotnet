namespace SunriseSunset.Tests;

public class SunriseSunsetTests
{
    private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(30);

    [Fact]
    public void Sunrise_London_2000_01_21_GMT_matches_expected_within_30s()
    {
        var date = new DateTimeOffset(2000, 1, 21, 12, 0, 0, TimeSpan.Zero);
        var result = SpaCalculator.GetSunrise(51.1788, -1.8262, date);

        Assert.NotNull(result);
        var expected = new DateTimeOffset(2000, 1, 21, 7, 59, 50, TimeSpan.Zero);
        Assert.True(
            (result!.Value - expected).Duration() < Tolerance,
            $"Expected sunrise near {expected:O}, got {result:O}");
    }

    [Fact]
    public void Sunrise_returns_null_during_polar_day_in_Reine_Norway()
    {
        // 67.9°N on June 1: midnight sun, sun never crosses the horizon.
        var date = new DateTimeOffset(2022, 6, 1, 12, 0, 0, TimeSpan.Zero);
        var result = SpaCalculator.GetSunrise(67.9323866, 13.0887329, date);

        Assert.Null(result);
    }

    [Fact]
    public void Sunset_returns_null_during_polar_day_in_Reine_Norway()
    {
        var date = new DateTimeOffset(2022, 6, 1, 12, 0, 0, TimeSpan.Zero);
        var result = SpaCalculator.GetSunset(67.9323866, 13.0887329, date);

        Assert.Null(result);
    }

    [Fact]
    public void Sunrise_and_sunset_are_present_at_Reine_on_equinox()
    {
        var date = new DateTimeOffset(2022, 3, 21, 12, 0, 0, TimeSpan.Zero);
        var sunrise = SpaCalculator.GetSunrise(67.9323866, 13.0887329, date);
        var sunset = SpaCalculator.GetSunset(67.9323866, 13.0887329, date);

        Assert.NotNull(sunrise);
        Assert.NotNull(sunset);
    }

    [Fact]
    public void Sunset_London_2000_01_21_GMT_matches_expected_within_30s()
    {
        var date = new DateTimeOffset(2000, 1, 21, 12, 0, 0, TimeSpan.Zero);
        var result = SpaCalculator.GetSunset(51.1788, -1.8262, date);

        Assert.NotNull(result);
        var expected = new DateTimeOffset(2000, 1, 21, 16, 37, 34, TimeSpan.Zero);
        Assert.True(
            (result!.Value - expected).Duration() < Tolerance,
            $"Expected sunset near {expected:O}, got {result:O}");
    }

    [Fact]
    public void Sunrise_Zermatt_CEST_matches_expected_within_30s()
    {
        // 'Sat Apr 13 2019 21:51:00 GMT+0200' == 2019-04-13T19:51:00Z
        var date = new DateTimeOffset(2019, 4, 13, 21, 51, 0, TimeSpan.FromHours(2));
        var result = SpaCalculator.GetSunrise(46.0207, 7.7491, date);

        Assert.NotNull(result);
        var expected = new DateTimeOffset(2019, 4, 13, 4, 47, 16, TimeSpan.Zero);
        Assert.True(
            (result!.Value - expected).Duration() < Tolerance,
            $"Expected sunrise near {expected:O}, got {result:O}");
    }

    [Fact]
    public void SolarNoon_London_summer_solstice_is_close_to_UTC_noon()
    {
        var date = new DateTimeOffset(2024, 6, 21, 12, 0, 0, TimeSpan.Zero);
        var result = SpaCalculator.GetSolarNoon(51.5074, -0.1278, date);

        Assert.NotNull(result);
        var utcHour = result!.Value.UtcDateTime.Hour;
        Assert.InRange(utcHour, 11, 13);
    }

    [Fact]
    public void SolarPosition_returns_values_in_expected_ranges()
    {
        var date = new DateTimeOffset(2024, 6, 21, 12, 0, 0, TimeSpan.Zero);
        var result = SpaCalculator.GetSolarPosition(51.5074, -0.1278, date);

        Assert.NotNull(result);
        Assert.InRange(result!.Zenith, 0.0, 180.0);
        Assert.InRange(result.Azimuth, 0.0, 360.0);
        Assert.InRange(result.Elevation, -90.0, 90.0);
    }

    [Fact]
    public void Twilight_on_equinox_in_London_returns_all_windows()
    {
        var date = new DateTimeOffset(2024, 3, 21, 12, 0, 0, TimeSpan.Zero);
        var result = SpaCalculator.GetTwilight(51.5074, -0.1278, date);

        Assert.NotNull(result);
        Assert.NotNull(result!.CivilDawn);
        Assert.NotNull(result.CivilDusk);
        Assert.NotNull(result.NauticalDawn);
        Assert.NotNull(result.NauticalDusk);
        Assert.NotNull(result.AstronomicalDawn);
        Assert.NotNull(result.AstronomicalDusk);

        Assert.True(result.CivilDawn < result.CivilDusk);
    }

    [Fact]
    public void GetSunTimes_returns_internally_consistent_values()
    {
        var date = new DateTimeOffset(2024, 6, 21, 12, 0, 0, TimeSpan.Zero);
        var result = SpaCalculator.GetSunTimes(51.5074, -0.1278, date);

        Assert.NotNull(result.Sunrise);
        Assert.NotNull(result.Sunset);
        Assert.NotNull(result.SolarNoon);
        Assert.NotNull(result.Twilight);

        Assert.True(result.Sunrise < result.SolarNoon);
        Assert.True(result.SolarNoon < result.Sunset);
    }

    [Fact]
    public void Polar_night_in_Tromso_returns_null_for_both()
    {
        var date = new DateTimeOffset(2024, 12, 21, 12, 0, 0, TimeSpan.Zero);
        var sunrise = SpaCalculator.GetSunrise(69.6496, 18.9560, date);
        var sunset = SpaCalculator.GetSunset(69.6496, 18.9560, date);

        Assert.Null(sunrise);
        Assert.Null(sunset);
    }

    [Fact]
    public void TimezoneId_resolves_to_same_instant_as_explicit_offset()
    {
        var date = new DateTimeOffset(2024, 6, 21, 12, 0, 0, TimeSpan.Zero);

        var utc = SpaCalculator.GetSunTimes(16, 108, date, new SpaOptions { TimezoneId = "UTC" });
        var hoChiMinh = SpaCalculator.GetSunTimes(16, 108, date, new SpaOptions { TimezoneId = "Asia/Ho_Chi_Minh" });
        var explicitOffset = SpaCalculator.GetSunTimes(16, 108, date, new SpaOptions { TimezoneOffsetHours = 7 });

        Assert.NotNull(utc.Sunrise);
        Assert.NotNull(hoChiMinh.Sunrise);
        Assert.NotNull(explicitOffset.Sunrise);

        // DateTimeOffset == compares the underlying instant, ignoring offset.
        Assert.Equal(explicitOffset.Sunrise!.Value, hoChiMinh.Sunrise!.Value);
        Assert.NotEqual(utc.Sunrise!.Value, hoChiMinh.Sunrise.Value);
    }
}
