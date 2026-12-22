using SistemaCursos.Application.DTOs;
using SistemaCursos.Domain;

namespace SistemaCursos.Application.Repositorios;

public interface ICursoRepository
{
    Task<List<CursoDto>> ListarAsync(CancellationToken ct);
    Task<CursoDto?> ConsultarAsync(int id, CancellationToken ct);
    Task<Curso?> BuscarAsync(int id, CancellationToken ct);
    Task<bool> NomeEmUsoAsync(string nome, int excetoId, CancellationToken ct);
    Task InserirAsync(Curso curso, CancellationToken ct);
    Task AtualizarAsync(Curso curso, CancellationToken ct);
    Task ExcluirAsync(Curso curso, CancellationToken ct);
}
