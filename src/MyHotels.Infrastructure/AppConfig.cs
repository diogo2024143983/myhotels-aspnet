namespace MyHotels.Infrastructure;

public static class AppConfig
{
    public const string ConnectionStringName = "MyHotels";

    // Utilizadores de demonstração criados pela Inicializacao.
    public const string AdminEmail = "admin@myhotels.local";
    public const string AdminPassword = "Admin#2026!";
    public const string StaffEmail = "funcionario@myhotels.local";
    public const string Staff2Email = "funcionario.inativo@myhotels.local";
    public const string StaffPassword = "Staff#2026!";
    public const string ClienteEmail = "cliente@myhotels.local";
    public const string Cliente2Email = "joao@myhotels.local";
    public const string ClientePendenteEmail = "maria.pendente@myhotels.local";
    public const string ClienteInativoEmail = "rui.inativo@myhotels.local";
    public const string ClientePassword = "Cliente#2026!";

    /// <summary>Margem aplicada ao preço base para obter o preço final de venda.</summary>
    public const decimal DefaultMarkupPercent = 15m;

    /// <summary>Preço final = preço base + margem, arredondado ao cêntimo.</summary>
    public static decimal PrecoFinal(decimal precoBase) =>
        Math.Round(precoBase * (1 + DefaultMarkupPercent / 100m), 2);
}
