using Microsoft.EntityFrameworkCore;
using SistemaCursos.Application.DTOs;
using SistemaCursos.Application.Repositorios;
using SistemaCursos.Domain;
using SistemaCursos.Infrastructure.Persistencia;

namespace SistemaCursos.Infrastructure.Repositorios;

internal sealed class MatriculaRepository(CursosDbContext db) : IMatriculaRepository
{
    // O EF traduz o acesso à navegação Curso para um JOIN na própria consulta.
    private static IQueryable<MatriculaDto> Consultar(IQueryable<Matricula> matriculas)
        => matriculas.AsNoTracking().Select(m => new MatriculaDto(m.Id, m.NomeAluno,
            m.DataMatricula, m.CursoId, m.Curso.Nome, m.Curso.CargaHoraria));

    public Task<List<MatriculaDto>> ListarAsync(CancellationToken ct)
        => Consultar(db.Matriculas.OrderBy(m => m.Id)).ToListAsync(ct);

    public Task<List<MatriculaDto>> ListarPorCursoAsync(int cursoId, CancellationToken ct)
        => Consultar(db.Matriculas.Where(m => m.CursoId == cursoId)
            .OrderBy(m => m.NomeAluno).ThenBy(m => m.Id)).ToListAsync(ct);

    public Task<List<LinhaRelatorio>> RelatorioAsync(CancellationToken ct)
        => db.Matriculas.AsNoTracking()
            .OrderBy(m => m.Curso.Nome).ThenBy(m => m.NomeAluno).ThenBy(m => m.Id)
            .Select(m => new LinhaRelatorio(m.Id, m.Curso.Nome, m.NomeAluno, m.DataMatricula))
            .ToListAsync(ct);

    public Task<MatriculaDto?> ConsultarAsync(int id, CancellationToken ct)
        => Consultar(db.Matriculas.Where(m => m.Id == id)).SingleOrDefaultAsync(ct);

    public Task<Matricula?> BuscarAsync(int id, CancellationToken ct)
        => db.Matriculas.SingleOrDefaultAsync(m => m.Id == id, ct);

    public Task<int> ContarPorCursoAsync(int cursoId, CancellationToken ct, int excetoId = 0)
        => db.Matriculas.CountAsync(m => m.CursoId == cursoId && m.Id != excetoId, ct);

    public Task<List<int>> CursosDoAlunoAsync(string alunoNormalizado, int excetoId, CancellationToken ct)
        => db.Matriculas.AsNoTracking()
            .Where(m => m.AlunoNormalizado == alunoNormalizado && m.Id != excetoId)
            .Select(m => m.CursoId).ToListAsync(ct);

    public async Task InserirAsync(Matricula matricula, CancellationToken ct)
    {
        db.Matriculas.Add(matricula);
        await db.SaveChangesAsync(ct);
    }

    public async Task AtualizarAsync(Matricula matricula, CancellationToken ct)
    {
        db.Matriculas.Update(matricula);
        await db.SaveChangesAsync(ct);
    }

    public async Task ExcluirAsync(Matricula matricula, CancellationToken ct)
    {
        db.Matriculas.Remove(matricula);
        await db.SaveChangesAsync(ct);
    }
}
