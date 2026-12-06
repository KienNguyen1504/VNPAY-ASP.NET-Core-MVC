using Microsoft.Extensions.Options;
using VnPayMvc.Web.Config;
using VnPayMvc.Web.Helpers;
using VnPayMvc.Web.Models;
using VnPayMvc.Web.Services;

namespace VnPayMvc.Tests;

public class VnPayServiceTests
{
    private readonly VnPayService _service = new(Options.Create(new VnPayConfig
    {
        TmnCode = "TESTTMN1",
        HashSecret = "FAKE_KEY_FOR_UNIT_TESTS_ONLY",
        ReturnUrl = "https://localhost:7017/Payment/VnPayReturn"
    }));

    [Fact]
    public void PaymentUrl_HasCorrectAmount_Signature_AndReference()
    {
        var order = new Order { OrderCode = "ORDUNITTEST111", TotalAmount = 150000m };
        var payment = new Payment { TxnRef = "TXUNITTEST111", Amount = 150000m };
        var url = _service.CreatePaymentUrl(order, payment, "127.0.0.1");
        var uri = new Uri(url);
        Assert.Equal("sandbox.vnpayment.vn", uri.Host);

        var data = uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Split('=', 2))
            .ToDictionary(x => System.Net.WebUtility.UrlDecode(x[0]),
                          x => System.Net.WebUtility.UrlDecode(x[1]));
        Assert.Equal("15000000", data["vnp_Amount"]);
        Assert.Equal("TXUNITTEST111", data["vnp_TxnRef"]);
        Assert.Equal("2.1.0", data["vnp_Version"]);
        Assert.Equal("TESTTMN1", data["vnp_TmnCode"]);
        Assert.True(_service.ValidateSignature(data));
        Assert.True(_service.MatchesMerchant(data));
        Assert.Equal(128, data["vnp_SecureHash"].Length);
    }

    [Fact]
    public void PaymentAmount_MustBeValidVnd()
    {
        Assert.Equal(15000000, _service.ToVnpayAmount(150000m));
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.ToVnpayAmount(4999m));
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.ToVnpayAmount(150000.25m));
    }
}
