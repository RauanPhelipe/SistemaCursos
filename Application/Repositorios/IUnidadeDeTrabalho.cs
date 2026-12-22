namespace SistemaCursos.Application.Repositorios;

public interface IUnidadeDeTrabalho
{
    Task<T> ExecutarAsync<T>(Func<Task<T>> operacao, CancellationToken ct);
}
