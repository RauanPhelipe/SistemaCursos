namespace SistemaCursos.Application.DTOs;

public sealed record DadosCurso
{
    public required string Nome { get; init; }
    public required int CargaHoraria { get; init; }
    public required string Descricao { get; init; }
    public int? Vagas { get; init; }
}

public sealed record CursoDto(int Id, string Nome, int CargaHoraria, string Descricao, int Vagas, int TotalMatriculas)
{
    public int VagasDisponiveis => Vagas - TotalMatriculas;
}
