using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SistemaCursos.Infrastructure.Persistencia;

// Usada somente pelas ferramentas dotnet ef, sem iniciar a API.
internal sealed class FabricaContexto : IDesignTimeDbContextFactory<CursosDbContext>
{
    public CursosDbContext CreateDbContext(string[] args)
    {
        var conexao = Environment.GetEnvironmentVariable("ConnectionStrings__Cursos")
            ?? "Data Source=cursos-api.db;Foreign Keys=True";
        return new CursosDbContext(new DbContextOptionsBuilder<CursosDbContext>()
            .UseSqlite(conexao).Options);
    }
}
