namespace SistemaCursos.Application.DTOs;

public sealed record DadosMatricula
{
    public required string NomeAluno { get; init; }
    public required DateOnly DataMatricula { get; init; }
    public required int CursoId { get; init; }
}

public sealed record MatriculaDto(int Id, string NomeAluno, DateOnly DataMatricula,
    int CursoId, string NomeCurso, int CargaHorariaCurso);

public sealed record LinhaRelatorio(int MatriculaId, string NomeCurso, string NomeAluno, DateOnly DataMatricula);
