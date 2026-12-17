using System.ComponentModel.DataAnnotations;

namespace EtkinlikApi.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter | AttributeTargets.Field)]
public sealed class TcKimlikNoAttribute : ValidationAttribute
{
    public TcKimlikNoAttribute()
        : base("{0} geçerli bir T.C. Kimlik Numarası değildir.") { }

    public override bool IsValid(object? value)
    {
        if (value is null) return true;
        if (value is not string tc) return false;

        if (tc.Length != 11 || !tc.All(char.IsAsciiDigit) || tc[0] == '0')
            return false;

        int[] d = tc.Select(c => c - '0').ToArray();

        int tekToplam = d[0] + d[2] + d[4] + d[6] + d[8];
        int ciftToplam = d[1] + d[3] + d[5] + d[7];

        int hane10 = ((tekToplam * 7) - ciftToplam) % 10;
        if (hane10 < 0) hane10 += 10;

        int hane11 = d.Take(10).Sum() % 10;

        return d[9] == hane10 && d[10] == hane11;
    }
}
