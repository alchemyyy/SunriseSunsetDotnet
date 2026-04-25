using SunriseSunset.Internal.Utils;

namespace SunriseSunset.Internal.Calculations;

internal readonly record struct RaDecResult(double Alpha, double Delta, double Nu);

internal readonly record struct RtsResult(
    double Sunrise,
    double Suntransit,
    double Sunset,
    double Srha,
    double Ssha,
    double Sta,
    double Eot);

internal readonly record struct CustomZenithTimes(double? Sunrise, double? Sunset);

internal static class Rts
{
    private const int JdMinus = 0;
    private const int JdZero = 1;
    private const int JdPlus = 2;
    private const int JdCount = 3;

    private const int SunTransit = 0;
    private const int SunRise = 1;
    private const int SunSet = 2;
    private const int SunCount = 3;

    /// <summary>Sun hour angle at rise/set for a given zenith. Returns INVALID for polar day/night.</summary>
    public static double SunHourAngleAtRiseSet(double latitude, double deltaZero, double h0Prime)
    {
        var latitudeRad = MathUtils.Deg2Rad(latitude);
        var deltaZeroRad = MathUtils.Deg2Rad(deltaZero);

        var argument =
            (Math.Sin(MathUtils.Deg2Rad(h0Prime))
                - Math.Sin(latitudeRad) * Math.Sin(deltaZeroRad))
            / (Math.Cos(latitudeRad) * Math.Cos(deltaZeroRad));

        if (Math.Abs(argument) <= 1)
        {
            return MathUtils.LimitDegrees180(MathUtils.Rad2Deg(Math.Acos(argument)));
        }

        return SpaConstants.InvalidValue;
    }

    public static double ApproxSunTransitTime(double alphaZero, double longitude, double nu)
        => (alphaZero - longitude - nu) / 360.0;

    public static void ApproxSunRiseAndSet(double[] mRts, double h0)
    {
        var h0Dfrac = h0 / 360.0;
        mRts[SunRise] = MathUtils.LimitZero2One(mRts[SunTransit] - h0Dfrac);
        mRts[SunSet] = MathUtils.LimitZero2One(mRts[SunTransit] + h0Dfrac);
        mRts[SunTransit] = MathUtils.LimitZero2One(mRts[SunTransit]);
    }

    public static double RtsAlphaDeltaPrime(double[] ad, double n)
    {
        var a = ad[JdZero] - ad[JdMinus];
        var b = ad[JdPlus] - ad[JdZero];

        if (Math.Abs(a) >= 2.0)
        {
            a = MathUtils.LimitZero2One(a);
        }
        if (Math.Abs(b) >= 2.0)
        {
            b = MathUtils.LimitZero2One(b);
        }

        return ad[JdZero] + (n * (a + b + (b - a) * n)) / 2.0;
    }

    public static double RtsSunAltitude(double latitude, double deltaPrime, double hPrime)
    {
        var latitudeRad = MathUtils.Deg2Rad(latitude);
        var deltaPrimeRad = MathUtils.Deg2Rad(deltaPrime);

        return MathUtils.Rad2Deg(
            Math.Asin(
                Math.Sin(latitudeRad) * Math.Sin(deltaPrimeRad)
                    + Math.Cos(latitudeRad) * Math.Cos(deltaPrimeRad) * Math.Cos(MathUtils.Deg2Rad(hPrime))));
    }

    public static double SunRiseAndSet(
        double[] mRts,
        double[] hRts,
        double[] deltaPrime,
        double latitude,
        double[] hPrime,
        double h0Prime,
        int sun)
    {
        return mRts[sun]
            + (hRts[sun] - h0Prime)
                / (360.0
                    * Math.Cos(MathUtils.Deg2Rad(deltaPrime[sun]))
                    * Math.Cos(MathUtils.Deg2Rad(latitude))
                    * Math.Sin(MathUtils.Deg2Rad(hPrime[sun])));
    }

    public static double EquationOfTime(double m, double alpha, double delPsi, double epsilon)
        => MathUtils.LimitMinutes(
            4.0 * (m - 0.0057183 - alpha + delPsi * Math.Cos(MathUtils.Deg2Rad(epsilon))));

    /// <summary>
    /// Calculate equation of time and sun rise/transit/set times. Handles high-latitude polar cases.
    /// </summary>
    public static RtsResult CalculateEotAndSunRiseTransitSet(SpaData spa, Func<double, double, RaDecResult> calculateRaDec)
    {
        var h0Prime = -1 * (SpaConstants.SunRadius + spa.AtmosphericRefraction);

        var sunRtsJd = DateUtils.JulianDay(spa.Year, spa.Month, spa.Day, 0, 0, 0, 0, 0);

        var rtsNoon = calculateRaDec(sunRtsJd, spa.DeltaT);
        var nu = rtsNoon.Nu;

        var m = Sun.SunMeanLongitude(spa.Jme);
        var eot = EquationOfTime(m, spa.Alpha, spa.DelPsi, spa.Epsilon);

        var alpha = new double[JdCount];
        var delta = new double[JdCount];
        for (int i = 0; i < JdCount; i++)
        {
            var result = calculateRaDec(sunRtsJd + i - 1, spa.DeltaT);
            alpha[i] = result.Alpha;
            delta[i] = result.Delta;
        }

        var mRts = new double[SunCount];
        mRts[SunTransit] = ApproxSunTransitTime(alpha[JdZero], spa.Longitude, nu);

        var h0 = SunHourAngleAtRiseSet(spa.Latitude, delta[JdZero], h0Prime);

        if (h0 == SpaConstants.InvalidValue)
        {
            return new RtsResult(
                Sunrise: SpaConstants.InvalidValue,
                Suntransit: SpaConstants.InvalidValue,
                Sunset: SpaConstants.InvalidValue,
                Srha: SpaConstants.InvalidValue,
                Ssha: SpaConstants.InvalidValue,
                Sta: SpaConstants.InvalidValue,
                Eot: eot);
        }

        ApproxSunRiseAndSet(mRts, h0);

        var nuRts = new double[SunCount];
        var hPrime = new double[SunCount];
        var alphaPrime = new double[SunCount];
        var deltaPrime = new double[SunCount];
        var hRts = new double[SunCount];

        for (int i = 0; i < SunCount; i++)
        {
            nuRts[i] = nu + 360.985647 * mRts[i];
            var n = mRts[i] + spa.DeltaT / 86400.0;
            alphaPrime[i] = RtsAlphaDeltaPrime(alpha, n);
            deltaPrime[i] = RtsAlphaDeltaPrime(delta, n);
            hPrime[i] = MathUtils.LimitDegrees180Pm(nuRts[i] + spa.Longitude - alphaPrime[i]);
            hRts[i] = RtsSunAltitude(spa.Latitude, deltaPrime[i], hPrime[i]);
        }

        var srha = hPrime[SunRise];
        var ssha = hPrime[SunSet];
        var sta = hRts[SunTransit];

        var suntransit = TimeUtils.DayfracToLocalHr(
            mRts[SunTransit] - hPrime[SunTransit] / 360.0,
            spa.Timezone);

        var sunrise = TimeUtils.DayfracToLocalHr(
            SunRiseAndSet(mRts, hRts, deltaPrime, spa.Latitude, hPrime, h0Prime, SunRise),
            spa.Timezone);

        var sunset = TimeUtils.DayfracToLocalHr(
            SunRiseAndSet(mRts, hRts, deltaPrime, spa.Latitude, hPrime, h0Prime, SunSet),
            spa.Timezone);

        return new RtsResult(sunrise, suntransit, sunset, srha, ssha, sta, eot);
    }

    /// <summary>
    /// Calculate sunrise/sunset for a custom zenith angle (used for twilight/golden/blue calculations).
    /// </summary>
    public static CustomZenithTimes CalculateCustomZenithTimes(
        double latitude,
        double delta,
        double suntransit,
        double zenithAngle)
    {
        var latRad = MathUtils.Deg2Rad(latitude);
        var deltaRad = MathUtils.Deg2Rad(delta);
        var zenithRad = MathUtils.Deg2Rad(zenithAngle);

        var cosH0 =
            (Math.Cos(zenithRad) - Math.Sin(latRad) * Math.Sin(deltaRad))
            / (Math.Cos(latRad) * Math.Cos(deltaRad));

        if (cosH0 < -1 || cosH0 > 1)
        {
            return new CustomZenithTimes(null, null);
        }

        var h0H = MathUtils.Rad2Deg(Math.Acos(cosH0)) / 15.0;

        return new CustomZenithTimes(suntransit - h0H, suntransit + h0H);
    }
}
