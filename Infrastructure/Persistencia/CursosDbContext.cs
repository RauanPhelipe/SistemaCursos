using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SistemaCursos.Application;
using SistemaCursos.Domain;

namespace SistemaCursos.Infrastructure.Persistencia;

internal sealed class CursosDbContext(DbContextOptions<CursosDbContext> options) : DbContext(options)
{
    public DbSet<Curso> Cursos => Set<Curso>();
    public DbSet<Matricula> Matriculas => Set<Matricula>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new CursoMap());
        modelBuilder.ApplyConfiguration(new MatriculaMap());
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        // Outra requisição pode alterar o banco entre a validação e a gravação.
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflitoException("Registro alterado ou removido. Consulte novamente.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            if (ex.Entries.Any(e => e.Entity is Matricula))
                throw new ConflitoException("O aluno já está matriculado neste curso.");
            throw new ConflitoException("Já existe um curso com este nome.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 787 or 1811 })
        {
            throw new ConflitoException("O vínculo entre curso e matrícula mudou. Consulte novamente.");
        }
    }
}
