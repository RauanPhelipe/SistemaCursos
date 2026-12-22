using SistemaCursos.Application.DTOs;
using SistemaCursos.Domain;

namespace SistemaCursos.Application.Repositorios;

public interface IMatriculaRepository
{
    Task<List<MatriculaDto>> ListarAsync(CancellationToken ct);
    Task<List<MatriculaDto>> ListarPorCursoAsync(int cursoId, CancellationToken ct);
    Task<List<LinhaRelatorio>> RelatorioAsync(CancellationToken ct);
    Task<MatriculaDto?> ConsultarAsync(int id, CancellationToken ct);
    Task<Matricula?> BuscarAsync(int id, CancellationToken ct);
    Task<int> ContarPorCursoAsync(int cursoId, CancellationToken ct, int excetoId = 0);
    Task<List<int>> CursosDoAlunoAsync(string alunoNormalizado, int excetoId, CancellationToken ct);
    Task InserirAsync(Matricula matricula, CancellationToken ct);
    Task AtualizarAsync(Matricula matricula, CancellationToken ct);
    Task ExcluirAsync(Matricula matricula, CancellationToken ct);
}
