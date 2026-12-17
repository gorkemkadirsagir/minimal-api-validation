using System.ComponentModel.DataAnnotations;

namespace EtkinlikApi.Validation;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter | AttributeTargets.Field)]
public sealed class GelecekTarihAttribute : ValidationAttribute
{
    public int EnAzGunSonra { get; }

    public GelecekTarihAttribute(int enAzGunSonra = 0)
        : base("{0} alanı ileri bir tarih olmalıdır.")
    {
        EnAzGunSonra = enAzGunSonra;
    }

    public override bool IsValid(object? value)
    {
        if (value is null) return true;

        return value switch
        {
            DateTime dt => dt > DateTime.Now.AddDays(EnAzGunSonra),
            DateTimeOffset dto => dto > DateTimeOffset.Now.AddDays(EnAzGunSonra),
            DateOnly d => d > DateOnly.FromDateTime(DateTime.Today.AddDays(EnAzGunSonra)),
            _ => false
        };
    }

    public override string FormatErrorMessage(string name) =>
        EnAzGunSonra > 0
            ? $"{name} alanı bugünden en az {EnAzGunSonra} gün sonra olmalıdır."
            : base.FormatErrorMessage(name);
}
