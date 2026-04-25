using SunriseSunset.Internal.Utils;

namespace SunriseSunset.Internal.Calculations;

internal static class Earth
{
    private static double EarthPeriodicTermSummation(double[][] terms, int count, double jme)
    {
        double sum = 0;
        for (int i = 0; i < count; i++)
        {
            sum += terms[i][SpaConstants.TermA]
                * Math.Cos(terms[i][SpaConstants.TermB] + terms[i][SpaConstants.TermC] * jme);
        }
        return sum;
    }

    private static double EarthValues(double[] termSum, int count, double jme)
    {
        double sum = 0;
        for (int i = 0; i < count; i++)
        {
            sum += termSum[i] * Math.Pow(jme, i);
        }
        return sum / 1.0e8;
    }

    public static double HeliocentricLongitude(double jme)
    {
        var sum = new double[SpaConstants.LCount];
        for (int i = 0; i < SpaConstants.LCount; i++)
        {
            sum[i] = EarthPeriodicTermSummation(SpaConstants.LTerms[i], SpaConstants.LSubcount[i], jme);
        }
        return MathUtils.LimitDegrees(MathUtils.Rad2Deg(EarthValues(sum, SpaConstants.LCount, jme)));
    }

    public static double HeliocentricLatitude(double jme)
    {
        var sum = new double[SpaConstants.BCount];
        for (int i = 0; i < SpaConstants.BCount; i++)
        {
            sum[i] = EarthPeriodicTermSummation(SpaConstants.BTerms[i], SpaConstants.BSubcount[i], jme);
        }
        return MathUtils.Rad2Deg(EarthValues(sum, SpaConstants.BCount, jme));
    }

    public static double RadiusVector(double jme)
    {
        var sum = new double[SpaConstants.RCount];
        for (int i = 0; i < SpaConstants.RCount; i++)
        {
            sum[i] = EarthPeriodicTermSummation(SpaConstants.RTerms[i], SpaConstants.RSubcount[i], jme);
        }
        return EarthValues(sum, SpaConstants.RCount, jme);
    }
}
