using Microsoft.EntityFrameworkCore;
using SistemaCursos.Application.DTOs;
using SistemaCursos.Application.Repositorios;
using SistemaCursos.Domain;
using SistemaCursos.Infrastructure.Persistencia;

namespace SistemaCursos.Infrastructure.Repositorios;

internal sealed class CursoRepository(CursosDbContext db) : ICursoRepository
{
    private static IQueryable<CursoDto> Consultar(IQueryable<Curso> cursos)
        => cursos.AsNoTracking().Select(c =>
            new CursoDto(c.Id, c.Nome, c.CargaHoraria, c.Descricao, c.Vagas, c.Matriculas.Count));

    public Task<List<CursoDto>> ListarAsync(CancellationToken ct)
        => Consultar(db.Cursos.OrderBy(c => c.Nome)).ToListAsync(ct);

    public Task<CursoDto?> ConsultarAsync(int id, CancellationToken ct)
        => Consultar(db.Cursos.Where(c => c.Id == id)).SingleOrDefaultAsync(ct);

    public Task<Curso?> BuscarAsync(int id, CancellationToken ct)
        => db.Cursos.SingleOrDefaultAsync(c => c.Id == id, ct);

    public Task<bool> NomeEmUsoAsync(string nome, int excetoId, CancellationToken ct)
        => db.Cursos.AnyAsync(c => c.NomeNormalizado == nome && c.Id != excetoId, ct);

    public async Task InserirAsync(Curso curso, CancellationToken ct)
    {
        db.Cursos.Add(curso);
        await db.SaveChangesAsync(ct);
    }

    public async Task AtualizarAsync(Curso curso, CancellationToken ct)
    {
        db.Cursos.Update(curso);
        await db.SaveChangesAsync(ct);
    }

    public async Task ExcluirAsync(Curso curso, CancellationToken ct)
    {
        db.Cursos.Remove(curso);
        await db.SaveChangesAsync(ct);
    }
}
