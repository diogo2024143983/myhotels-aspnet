namespace MyHotels.Admin.Helpers;

/// <summary>Estado de ordenação de uma listagem: campo atual e sentido. Clicar no mesmo campo inverte o sentido.</summary>
public sealed class Ordenacao(string campo, bool descendente = false)
{
    public string Campo { get; private set; } = campo;
    public bool Descendente { get; private set; } = descendente;

    public void Alternar(string campo)
    {
        if (Campo == campo)
        {
            Descendente = !Descendente;
        }
        else
        {
            Campo = campo;
            Descendente = false;
        }
    }

    /// <summary>Aplica a ordenação escolhida usando o seletor de chave correspondente ao campo.</summary>
    public IEnumerable<T> Aplicar<T>(IEnumerable<T> origem, IReadOnlyDictionary<string, Func<T, object?>> chaves)
    {
        if (!chaves.TryGetValue(Campo, out var chave))
        {
            return origem;
        }

        return Descendente ? origem.OrderByDescending(chave) : origem.OrderBy(chave);
    }
}

/// <summary>Paginação em memória de uma listagem já filtrada e ordenada.</summary>
public static class Paginas
{
    public static int Total(int registos, int tamanho) => Math.Max(1, (int)Math.Ceiling(registos / (double)tamanho));

    public static IEnumerable<T> Pagina<T>(IEnumerable<T> origem, int pagina, int tamanho) =>
        origem.Skip(pagina * tamanho).Take(tamanho);
}
