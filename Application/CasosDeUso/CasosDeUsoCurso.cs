using SistemaCursos.Application.DTOs;
using SistemaCursos.Application.Repositorios;
using SistemaCursos.Domain;
using SistemaCursos.Domain.Servicos;

namespace SistemaCursos.Application.CasosDeUso;

public sealed class CasosDeUsoCurso(ICursoRepository cursos, IMatriculaRepository matriculas,
    ICursoService regras, IUnidadeDeTrabalho unidade)
{
    public Task<List<CursoDto>> ListarAsync(CancellationToken ct) => cursos.ListarAsync(ct);

    public async Task<CursoDto> ConsultarAsync(int id, CancellationToken ct)
        => await cursos.ConsultarAsync(id, ct) ?? throw new NaoEncontradoException("Curso não encontrado.");

    public Task<CursoDto> CadastrarAsync(DadosCurso dados, CancellationToken ct)
        => unidade.ExecutarAsync(async () =>
        {
            var curso = new Curso(dados.Nome, dados.CargaHoraria, dados.Descricao, dados.Vagas ?? Curso.VagasPadrao);
            bool nomeEmUso = await cursos.NomeEmUsoAsync(curso.NomeNormalizado, curso.Id, ct);
            regras.ValidarGravacao(curso, nomeEmUso, 0);
            await cursos.InserirAsync(curso, ct);
            return await ConsultarAsync(curso.Id, ct);
        }, ct);

    public Task<CursoDto> AtualizarAsync(int id, DadosCurso dados, CancellationToken ct)
        => unidade.ExecutarAsync(async () =>
        {
            var curso = await ObterCursoAsync(id, ct);
            curso.Atualizar(dados.Nome, dados.CargaHoraria, dados.Descricao, dados.Vagas ?? curso.Vagas);
            bool nomeEmUso = await cursos.NomeEmUsoAsync(curso.NomeNormalizado, id, ct);
            int total = await matriculas.ContarPorCursoAsync(id, ct);
            regras.ValidarGravacao(curso, nomeEmUso, total);
            await cursos.AtualizarAsync(curso, ct);
            return await ConsultarAsync(id, ct);
        }, ct);

    public async Task ExcluirAsync(int id, CancellationToken ct)
    {
        var curso = await ObterCursoAsync(id, ct);
        regras.ValidarExclusao(await matriculas.ContarPorCursoAsync(id, ct));
        await cursos.ExcluirAsync(curso, ct);
    }

    private async Task<Curso> ObterCursoAsync(int id, CancellationToken ct)
        => await cursos.BuscarAsync(id, ct) ?? throw new NaoEncontradoException("Curso não encontrado.");
}
