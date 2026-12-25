namespace MyHotels.Admin.Interfaces;

public record Mensagem(string Texto, bool Sucesso);

public interface IMensagensService
{
    /// <summary>Disparado quando é registada uma nova mensagem (o componente Aviso mostra-a logo).</summary>
    event Action? Alterada;

    void Sucesso(string texto);
    void Erro(string texto);

    Mensagem? Retira();
}
