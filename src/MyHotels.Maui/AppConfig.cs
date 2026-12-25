namespace MyHotels.Maui;

public static class AppConfig
{
    /// <summary>
    /// Endereço da MyHotels.Api. Em Windows (Windows Machine) basta o endereço local.
    /// Num emulador/dispositivo Android ou iOS, "localhost" é o próprio dispositivo:
    /// criar um Dev Tunnel público para a API e colocar aqui o endereço https://....devtunnels.ms/
    /// </summary>
    public const string ApiBaseUrl = "https://localhost:7280/";
}
