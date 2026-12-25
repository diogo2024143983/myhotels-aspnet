using MyHotels.Admin.Interfaces;

namespace MyHotels.Admin.Services;

/// <summary>
/// Mensagem de sucesso/erro a mostrar ao utilizador. Fica pendente até um componente Aviso a retirar,
/// o que permite mostrá-la na própria página ou na página seguinte depois de uma navegação.
/// </summary>
public class MensagensService : IMensagensService
{
    private Mensagem? _pendente;

    public event Action? Alterada;

    public void Sucesso(string texto) => Definir(new Mensagem(texto, true));

    public void Erro(string texto) => Definir(new Mensagem(texto, false));

    public Mensagem? Retira()
    {
        var atual = _pendente;
        _pendente = null;
        return atual;
    }

    private void Definir(Mensagem mensagem)
    {
        _pendente = mensagem;
        Alterada?.Invoke();
    }
}
