namespace Nucleo.Repository;

/// <summary>Unidade de trabalho: grava de uma vez tudo que os repositórios alteraram.</summary>
public interface IUnitOfWork
{
    /// <summary>Repositório da entidade, no mesmo contexto desta unidade de trabalho.</summary>
    IRepository<T> Repository<T>() where T : class;

    /// <summary>Grava as alterações pendentes. Retorna o número de linhas afetadas.</summary>
    Task<int> CommitAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Executa <paramref name="work"/> numa transação do banco e faz commit no fim.
    /// Se der erro, desfaz a transação e as alterações pendentes.
    /// </summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> work, CancellationToken cancellationToken = default);

    /// <summary>
    /// Desfaz o que ainda não foi gravado (inclusões são descartadas, alterações voltam ao valor
    /// original) sem desanexar as entidades já carregadas.
    /// </summary>
    void DiscardChanges();
}
