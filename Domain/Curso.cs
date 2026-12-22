using System.ComponentModel.DataAnnotations;

namespace SistemaCursos.Domain;

public sealed class Curso
{
    public const int VagasPadrao = 30;

    public int Id { get; private set; }
    public string Nome { get; private set; } = "";
    public string NomeNormalizado { get; private set; } = "";
    public int CargaHoraria { get; private set; }
    public string Descricao { get; private set; } = "";
    public int Vagas { get; private set; }
    public ICollection<Matricula> Matriculas { get; } = new List<Matricula>();

    private Curso() { }

    public Curso(string nome, int cargaHoraria, string descricao, int vagas = VagasPadrao)
        => Atualizar(nome, cargaHoraria, descricao, vagas);

    public void Atualizar(string nome, int cargaHoraria, string descricao, int vagas)
    {
        if (string.IsNullOrWhiteSpace(nome))
            throw new ValidationException("Informe o nome do curso.");
        if (cargaHoraria <= 0)
            throw new ValidationException("A carga horária deve ser maior que zero.");
        if (string.IsNullOrWhiteSpace(descricao))
            throw new ValidationException("Informe a descrição do curso.");
        if (vagas <= 0)
            throw new ValidationException("O número de vagas deve ser maior que zero.");

        Nome = nome.Trim();
        NomeNormalizado = Nome.Normalize().ToUpperInvariant();
        CargaHoraria = cargaHoraria;
        Descricao = descricao.Trim();
        Vagas = vagas;
    }
}
