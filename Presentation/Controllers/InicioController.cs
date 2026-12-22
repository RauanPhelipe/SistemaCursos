using Microsoft.AspNetCore.Mvc;

namespace SistemaCursos.Presentation.Controllers;

[ApiController]
[ApiExplorerSettings(IgnoreApi = true)]
public sealed class InicioController : ControllerBase
{
    [HttpGet("/")]
    public IActionResult Inicio() => Redirect("/swagger");
}
