using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using SistemaCursos.Application.CasosDeUso;
using SistemaCursos.Application.DTOs;

namespace SistemaCursos.Presentation.Controllers;

[ApiController]
[Route("api/cursos")]
[ProducesResponseType<ProblemDetails>(500)]
public sealed class CursosController(CasosDeUsoCurso cursos, CasosDeUsoMatricula matriculas) : ControllerBase
{
    /// <summary>Lista cursos por nome, com a quantidade de matrículas.</summary>
    [HttpGet]
    [ProducesResponseType<List<CursoDto>>(200)]
    public async Task<ActionResult<List<CursoDto>>> Listar(CancellationToken ct)
        => Ok(await cursos.ListarAsync(ct));

    /// <summary>Consulta um curso pelo ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType<CursoDto>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<CursoDto>> Consultar([Range(1, int.MaxValue)] int id, CancellationToken ct)
        => Ok(await cursos.ConsultarAsync(id, ct));

    /// <summary>Cadastra um curso com nome único. A capacidade padrão é de 30 vagas.</summary>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType<CursoDto>(201)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ProblemDetails>(415)]
    public async Task<ActionResult<CursoDto>> Cadastrar([FromBody] DadosCurso dados, CancellationToken ct)
    {
        var curso = await cursos.CadastrarAsync(dados, ct);
        return CreatedAtAction(nameof(Consultar), new { id = curso.Id }, curso);
    }

    /// <summary>Atualiza o curso. Se vagas for omitido, mantém a capacidade atual.</summary>
    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType<CursoDto>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    [ProducesResponseType<ProblemDetails>(415)]
    public async Task<ActionResult<CursoDto>> Atualizar([Range(1, int.MaxValue)] int id,
        [FromBody] DadosCurso dados, CancellationToken ct)
        => Ok(await cursos.AtualizarAsync(id, dados, ct));

    /// <summary>Exclui um curso sem matrículas vinculadas.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(204)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    [ProducesResponseType<ProblemDetails>(409)]
    public async Task<IActionResult> Excluir([Range(1, int.MaxValue)] int id, CancellationToken ct)
    {
        await cursos.ExcluirAsync(id, ct);
        return NoContent();
    }

    /// <summary>Lista os alunos matriculados no curso, por nome.</summary>
    [HttpGet("{id:int}/matriculas")]
    [ProducesResponseType<List<MatriculaDto>>(200)]
    [ProducesResponseType<ProblemDetails>(400)]
    [ProducesResponseType<ProblemDetails>(404)]
    public async Task<ActionResult<List<MatriculaDto>>> ListarMatriculas([Range(1, int.MaxValue)] int id,
        CancellationToken ct)
        => Ok(await matriculas.ListarPorCursoAsync(id, ct));
}
