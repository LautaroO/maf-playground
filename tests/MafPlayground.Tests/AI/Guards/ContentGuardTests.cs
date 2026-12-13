using MafPlayground.AI.Guards;
using MafPlayground.AI.Guards.Content;

namespace MafPlayground.Tests.AI.Guards;

public sealed class ContentGuardTests
{
    private readonly ContentGuard _guard = new(new RegexPiiContentInspector());

    [Fact]
    public async Task Redact_ReplacesSensitiveValuesWithoutReturningThem()
    {
        const string input = "Contact jane@example.com or +54 11 5555-1234.";

        string result = await _guard.ApplyAsync(
            input,
            GuardAction.Redact,
            ContentOrigin.UserInput);

        Assert.DoesNotContain("jane@example.com", result, StringComparison.Ordinal);
        Assert.DoesNotContain("5555-1234", result, StringComparison.Ordinal);
        Assert.Contains("<EMAIL_1>", result, StringComparison.Ordinal);
        Assert.Contains("<PHONE_1>", result, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Block_ReportsCategoriesButNotSensitiveValues()
    {
        const string secret = "jane@example.com";

        ContentGuardRejectedException exception = await Assert.ThrowsAsync<
            ContentGuardRejectedException>(async () => await _guard.ApplyAsync(
                secret,
                GuardAction.Block,
                ContentOrigin.ToolArgument));

        Assert.Contains("EMAIL", exception.Categories);
        Assert.DoesNotContain(secret, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Allow_DoesNotInspectOrModifyContent()
    {
        const string input = "jane@example.com";

        string result = await _guard.ApplyAsync(
            input,
            GuardAction.Allow,
            ContentOrigin.UserInput);

        Assert.Equal(input, result);
    }

    [Theory]
    [InlineData("Escribime a juan.perez@empresa.com.ar", RegexPiiContentInspector.EmailCategory)]
    [InlineData("Mi correo es josé@empresa.com", RegexPiiContentInspector.EmailCategory)]
    [InlineData("Llamame al 11 5555-1234", RegexPiiContentInspector.PhoneCategory)]
    [InlineData("Oficina: (011) 4321-5678", RegexPiiContentInspector.PhoneCategory)]
    [InlineData("Desde afuera: +54 9 11 5555-1234", RegexPiiContentInspector.PhoneCategory)]
    [InlineData("Número internacional +5491155551234", RegexPiiContentInspector.PhoneCategory)]
    [InlineData("Mi celular es 1155551234", RegexPiiContentInspector.PhoneCategory)]
    [InlineData("Tarjeta 4111 1111 1111 1111", RegexPiiContentInspector.PaymentCardCategory)]
    [InlineData("Tarjeta 4111111111111111", RegexPiiContentInspector.PaymentCardCategory)]
    [InlineData("Mi DNI es 30.123.456", RegexPiiContentInspector.NationalIdCategory)]
    [InlineData("Documento 30123456", RegexPiiContentInspector.NationalIdCategory)]
    [InlineData("CUIT 20-30123456-3", RegexPiiContentInspector.TaxIdCategory)]
    [InlineData("CUIL 20301234563", RegexPiiContentInspector.TaxIdCategory)]
    [InlineData("CBU 2850590940090418135201", RegexPiiContentInspector.BankAccountCategory)]
    public async Task Inspector_DetectsStructuredPersonalData(string input, string category)
    {
        ContentInspectionResult result = await new RegexPiiContentInspector()
            .InspectAsync(input, ContentOrigin.UserInput);

        ContentFinding finding = Assert.Single(result.Findings);
        Assert.Equal(category, finding.Category);
    }

    [Theory]
    [InlineData("El proyecto corre entre 2020-2026")]
    [InlineData("Páginas 1200-1350 del manual")]
    [InlineData("Pedido 2024 0001 confirmado")]
    [InlineData("Factura 0001-0001-1234 y 0001-00012345")]
    [InlineData("Unix ms 1765650000000")]
    [InlineData("Total 1.234.567,89 ARS")]
    [InlineData("Población 30.123.456 habitantes")]
    [InlineData("Paquete 10.0.100 y 11.0.1")]
    [InlineData("Id 550e8400-e29b-41d4-a716-446655440000")]
    [InlineData("{\"amount\":12345678901234,\"qty\":3}")]
    [InlineData("Fecha 2026-12-13T18:06:00")]
    [InlineData("Tarjeta inválida 4111 1111 1111 1112")]
    [InlineData("CUIT con verificador inválido 20-30123456-4")]
    [InlineData("CBU con verificador inválido 2850590940090418135202")]
    [InlineData("@Component y user@localhost")]
    public async Task Inspector_IgnoresOrdinaryNumbersAndIdentifiers(string input)
    {
        ContentInspectionResult result = await new RegexPiiContentInspector()
            .InspectAsync(input, ContentOrigin.UserInput);

        Assert.Empty(result.Findings);
    }

    [Fact]
    public async Task Redact_PrefersTheLongestFindingWhenFindingsOverlap()
    {
        const string input = "Transferí al CBU 2850 5909 4009 0418 1352 01";

        string result = await _guard.ApplyAsync(
            input,
            GuardAction.Redact,
            ContentOrigin.UserInput);

        Assert.Equal("Transferí al CBU <BANK_ACCOUNT_1>", result);
    }
}
