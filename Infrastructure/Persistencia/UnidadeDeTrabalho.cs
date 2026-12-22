using Microsoft.EntityFrameworkCore;
using SistemaCursos.Application.Repositorios;

namespace SistemaCursos.Infrastructure.Persistencia;

internal sealed class UnidadeDeTrabalho(CursosDbContext db) : IUnidadeDeTrabalho
{
    public async Task<T> ExecutarAsync<T>(Func<Task<T>> operacao, CancellationToken ct)
    {
        // No SQLite a transação de escrita reserva o acesso antes de conferir as vagas.
        // Se alguma regra falhar, o descarte sem commit desfaz a operação.
        await using var transacao = await db.Database.BeginTransactionAsync(ct);
        var resultado = await operacao();
        await transacao.CommitAsync(ct);
        return resultado;
    }
}
