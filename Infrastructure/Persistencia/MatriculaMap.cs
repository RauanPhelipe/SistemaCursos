using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SistemaCursos.Domain;

namespace SistemaCursos.Infrastructure.Persistencia;

internal sealed class MatriculaMap : IEntityTypeConfiguration<Matricula>
{
    public void Configure(EntityTypeBuilder<Matricula> builder)
    {
        builder.ToTable("Matriculas");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedOnAdd();
        builder.Property(m => m.NomeAluno).IsRequired();
        builder.Property(m => m.AlunoNormalizado).IsRequired();
        builder.HasIndex(m => new { m.AlunoNormalizado, m.CursoId }).IsUnique();
        builder.Property(m => m.DataMatricula).HasColumnType("TEXT").IsRequired();
        builder.HasIndex(m => m.CursoId);
        builder.HasOne(m => m.Curso)
            .WithMany(c => c.Matriculas)
            .HasForeignKey(m => m.CursoId)
            .HasConstraintName("FK_Matriculas_Cursos")
            .OnDelete(DeleteBehavior.Restrict);
    }
}
