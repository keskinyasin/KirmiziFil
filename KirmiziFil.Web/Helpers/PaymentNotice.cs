using System.Text.Json;
using KirmiziFil.Business.Services;
using KirmiziFil.Dto;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace KirmiziFil.Web.Helpers;

/// <summary>Kayıttan sonra (yönlendirme ötesine) rezervasyon ödeme bilgisini taşır.</summary>
public static class PaymentNotice
{
    private const string Key = "RegistrationPayment";

    public static async Task StoreAsync(ITempDataDictionary tempData, IPaymentService payments, RegistrationTarget target, int activityId, string email)
    {
        var info = await payments.FindPendingAsync(target, activityId, email);

        if (info is not null)
        {
            tempData[Key] = JsonSerializer.Serialize(info);
        }
    }

    public static PaymentInfoDto? Read(ITempDataDictionary tempData)
    {
        if (tempData[Key] is not string json)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<PaymentInfoDto>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>Kayıt formundaki rezervasyon ücreti notu ve "iade edilmez" kutusu.</summary>
public sealed record DepositNoticeViewModel(decimal Deposit, decimal Price, bool Accepted);
