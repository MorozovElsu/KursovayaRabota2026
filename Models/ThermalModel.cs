using System.Globalization;

namespace LayerHeat.Models;

public record Parameter(string Key, string Label, string Unit, double Default, double Min, double Max);

public record Inputs(double H, double D, double Tin, double GasIn, double Speed,
    double GasCapacity, double Flow, double Capacity, double Alpha)
{
    public static readonly Parameter[] Fields =
    [
        new("H", "Высота слоя", "м", 5, 0.001, 100),
        new("D", "Диаметр аппарата", "м", 2.3, 0.001, 100),
        new("Tin", "Материал на входе", "°C", 5, -273.15, 5000),
        new("GasIn", "Газ на входе", "°C", 750, -273.15, 5000),
        new("Speed", "Скорость газа", "м/с", 0.72, 0.0001, 1000),
        new("GasCapacity", "Теплоёмкость газа", "кДж/(м³·К)", 0.9, 0.0001, 1000),
        new("Flow", "Расход материала", "кг/с", 1.66, 0.0001, 100000),
        new("Capacity", "Теплоёмкость материала", "кДж/(кг·К)", 1.49, 0.0001, 1000),
        new("Alpha", "Коэф. теплоотдачи", "Вт/(м³·К)", 2430, 0.001, 10000000)
    ];

    public static Inputs From(double[] v) => new(v[0],v[1],v[2],v[3],v[4],v[5],v[6],v[7],v[8]);
    public double[] Values => [H,D,Tin,GasIn,Speed,GasCapacity,Flow,Capacity,Alpha];
    public static Inputs Baseline => From(Fields.Select(f => f.Default).ToArray());
}

public record Sample(double Depth, double Y, double Phi, double Theta, double Solid, double Gas)
{
    public double Gap => Gas - Solid;
}

public record Result(double Area, double Wm, double Wg, double M, double Y0,
    Sample[] Points, Sample[] Curve, double Qm, double Qg, double MeanGap);

public static class ThermalModel
{
    // exp(x) - 1 loses precision when the capacity rates are nearly equal.
    private static double Expm1(double x) => Math.Abs(x) < 1e-5
        ? x * (1 + x * (0.5 + x / 6)) : Math.Exp(x) - 1;

    public static Result Calculate(Inputs p)
    {
        double area = Math.PI * p.D * p.D / 4;
        double wm = p.Flow * p.Capacity;
        double wg = p.Speed * area * p.GasCapacity;
        double m = wm / wg;
        double y0 = p.Alpha * p.H / (1000 * p.Speed * p.GasCapacity);
        double k = (m - 1) / m;
        double span = p.GasIn - p.Tin;

        Sample At(double fraction)
        {
            double y = fraction * y0;
            double phi, theta;
            if (m == 1)
            {
                phi = y / (1 + y0);
                theta = (1 + y) / (1 + y0);
            }
            else
            {
                // For m > 1 divide both terms by exp(k*Y0) to avoid overflow.
                double scale = m > 1 ? Math.Exp(k * (y - y0)) : 1;
                double denominator = m > 1
                    ? m - 1 - Expm1(-k * y0)
                    : m - 1 + m * Expm1(k * y0);
                phi = scale * (m > 1 ? -Expm1(-k * y) : Expm1(k * y)) / denominator;
                theta = phi + (m - 1) * (m > 1 ? scale : Math.Exp(k * y)) / denominator;
            }
            if (fraction == 1) theta = 1;
            return new(p.H * fraction, y, phi, theta, p.Tin + span * phi, p.Tin + span * theta);
        }

        Sample[] Grid(int n) => Enumerable.Range(0,n+1).Select(i => At((double)i/n)).ToArray();
        var points = Grid((int)Math.Ceiling(p.H / 0.5));
        double qm = wm * (points[^1].Solid - p.Tin);
        double qg = wg * (p.GasIn - points[0].Gas);
        return new(area, wm, wg, m, y0, points, Grid(200), qm, qg,
            1000 * qm / (p.Alpha * area * p.H));
    }
}
