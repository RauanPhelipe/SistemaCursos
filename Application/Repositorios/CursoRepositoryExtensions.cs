using SistemaCursos.Domain;

namespace SistemaCursos.Application.Repositorios;

internal static class CursoRepositoryExtensions
{
    public static async Task<Curso> ObterAsync(this ICursoRepository cursos, int id, CancellationToken ct)
        => await cursos.BuscarAsync(id, ct) ?? throw new NaoEncontradoException("Curso não encontrado.");
}
