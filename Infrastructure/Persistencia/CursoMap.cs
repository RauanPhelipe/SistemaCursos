using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SistemaCursos.Domain;

namespace SistemaCursos.Infrastructure.Persistencia;

internal sealed class CursoMap : IEntityTypeConfiguration<Curso>
{
    public void Configure(EntityTypeBuilder<Curso> builder)
    {
        builder.ToTable("Cursos", tabela =>
        {
            tabela.HasCheckConstraint("CK_Cursos_CargaHoraria", "CargaHoraria > 0");
            tabela.HasCheckConstraint("CK_Cursos_Vagas", "Vagas > 0");
        });
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedOnAdd();
        builder.Property(c => c.Nome).IsRequired().UseCollation("NOCASE");
        builder.Property(c => c.NomeNormalizado).IsRequired();
        builder.HasIndex(c => c.NomeNormalizado).IsUnique();
        builder.Property(c => c.Vagas).HasDefaultValue(Curso.VagasPadrao);
        builder.Property(c => c.Descricao).IsRequired();
    }
}
