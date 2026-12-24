#:property PublishAot=false
// Execute a partir da raiz, após dotnet build: dotnet run --file Testes/Verificar.cs
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

var pasta = Path.GetFullPath("Presentation");
var dll = Path.Combine(pasta, "bin", "Debug", "net10.0", "Presentation.dll");
if (!File.Exists(dll))
    throw new FileNotFoundException("Execute dotnet build na raiz da solução antes do teste.", dll);

var temporario = Directory.CreateTempSubdirectory("TesteCursos-");
var banco = Path.Combine(temporario.FullName, "teste.db");
int total = 0;
try
{
    await ComServidorAsync(TestarCadastroAsync);
    await ComServidorAsync(TestarPersistenciaAsync);
    Console.WriteLine($"Sucesso em {total} requisições. O banco temporário será removido.");
}
finally
{
    for (int tentativa = 1; tentativa <= 10; tentativa++)
    {
        try
        {
            temporario.Delete(true);
            break;
        }
        catch (IOException) when (tentativa < 10)
        {
            await Task.Delay(500);
        }
        catch (IOException)
        {
            Console.WriteLine($"Aviso: não foi possível remover a pasta temporária: {temporario.FullName}");
        }
    }
}

async Task ComServidorAsync(Func<HttpClient, Task> testar)
{
    var inicio = new ProcessStartInfo("dotnet")
    {
        WorkingDirectory = pasta,
        UseShellExecute = false,
        RedirectStandardOutput = true,
        ArgumentList = { dll, "--urls", "http://127.0.0.1:0" }
    };
    inicio.Environment["ConnectionStrings__Cursos"] = $"Data Source=\"{banco}\";Foreign Keys=True";
    inicio.Environment["Logging__LogLevel__Microsoft.Hosting.Lifetime"] = "Information";
    var endereco = new TaskCompletionSource<Uri>(TaskCreationOptions.RunContinuationsAsynchronously);
    using var servidor = new Process { StartInfo = inicio, EnableRaisingEvents = true };
    servidor.OutputDataReceived += (_, linha) =>
    {
        const string prefixo = "Now listening on: ";
        if (linha.Data is not string texto) return;
        int posicao = texto.IndexOf(prefixo, StringComparison.Ordinal);
        if (posicao >= 0)
            endereco.TrySetResult(new Uri(texto[(posicao + prefixo.Length)..].Trim()));
        else if (texto.Contains("fail:")) Console.WriteLine(texto);
    };
    servidor.Exited += (_, _) => endereco.TrySetException(new Exception("A API encerrou antes de iniciar."));
    servidor.Start();
    try
    {
        servidor.BeginOutputReadLine();
        using var cliente = new HttpClient(new HttpClientHandler { UseProxy = false })
        {
            BaseAddress = await endereco.Task.WaitAsync(TimeSpan.FromSeconds(45))
        };
        await testar(cliente);
    }
    finally
    {
        if (!servidor.HasExited) servidor.Kill();
        await servidor.WaitForExitAsync();
    }
}

static void Verificar(bool condicao, string mensagem)
{
    if (!condicao) throw new InvalidOperationException(mensagem);
}

async Task<JsonNode> Enviar(HttpClient cliente, string metodo, string rota, int esperado,
    object? dados = null, string tipo = "application/json")
{
    using var pedido = new HttpRequestMessage(new HttpMethod(metodo), rota);
    if (dados != null)
        pedido.Content = new StringContent(dados as string ?? JsonSerializer.Serialize(dados), Encoding.UTF8, tipo);

    using var resposta = await cliente.SendAsync(pedido);
    var texto = await resposta.Content.ReadAsStringAsync();
    Verificar((int)resposta.StatusCode == esperado,
        $"{metodo} {rota}: esperado {esperado}, recebido {(int)resposta.StatusCode}. {texto}");
    if (esperado == 204) Verificar(texto.Length == 0, "204 com conteúdo.");
    var json = texto.Length > 0 ? JsonNode.Parse(texto)! : new JsonObject();
    if (esperado == 201)
        Verificar(resposta.Headers.Location?.AbsolutePath == $"{rota}/{json["id"]}", "Location incorreto.");
    if (esperado >= 400)
        Verificar((int?)json["status"] == esperado && json["detail"] != null, "Erro sem ProblemDetails.");
    Console.WriteLine($"OK  {esperado}  {metodo} {rota}");
    total++;
    return json;
}

async Task TestarCadastroAsync(HttpClient api)
{
    var swagger = await Enviar(api, "GET", "/swagger/v1/swagger.json", 200);
    Verificar(swagger["paths"]!.AsObject().Sum(p => p.Value!.AsObject().Count) == 12, "Revise o OpenAPI.");
    const string cursos = "/api/cursos";
    const string matriculas = "/api/matriculas";
    var curso = new { nome = " Web II ", cargaHoraria = 60, descricao = " APIs " };
    var aluno = new { nomeAluno = " Ana ", dataMatricula = "2024-02-29", cursoId = 1 };

    Verificar((await Enviar(api, "GET", cursos, 200)).AsArray().Count == 0, "Banco não está vazio.");
    await Enviar(api, "POST", matriculas, 404, aluno);
    await Enviar(api, "POST", cursos, 400, curso with { cargaHoraria = 0 });
    await Enviar(api, "POST", cursos, 400, curso with { nome = "  " });
    await Enviar(api, "POST", cursos, 400, curso with { descricao = "  " });
    await Enviar(api, "POST", cursos, 400, "{");
    await Enviar(api, "POST", cursos, 415, curso, "text/plain");
    await Enviar(api, "GET", cursos + "/0", 400);
    await Enviar(api, "GET", cursos + "/abc", 404);
    await Enviar(api, "PATCH", cursos + "/1", 405);
    var criado = await Enviar(api, "POST", cursos, 201, curso);
    Verificar((string?)criado["nome"] == "Web II" && (int?)criado["totalMatriculas"] == 0, "Curso incorreto.");
    await Enviar(api, "POST", cursos, 409, curso with { nome = "web ii" });
    await Enviar(api, "POST", cursos, 201, curso with { nome = "Algoritmos" });
    await Enviar(api, "PUT", cursos + "/2", 409, curso);
    await Enviar(api, "PUT", cursos + "/1", 200, curso with { cargaHoraria = 80 });
    var lista = await Enviar(api, "GET", cursos, 200);
    Verificar((int?)lista[0]!["id"] == 2 && (int?)lista[1]!["cargaHoraria"] == 80, "Ordem ou edição incorreta.");
    await Enviar(api, "GET", cursos + "/99/matriculas", 404);
    await Enviar(api, "POST", matriculas, 400, aluno with { nomeAluno = " " });
    await Enviar(api, "POST", matriculas, 400, aluno with { dataMatricula = "9999-12-31" });
    await Enviar(api, "POST", matriculas, 400, aluno with { dataMatricula = "2025-02-29" });
    await Enviar(api, "POST", matriculas, 400, aluno with { cursoId = -1 });
    await Enviar(api, "POST", matriculas, 400, new { nomeAluno = "Ana", cursoId = 1 });
    await Enviar(api, "POST", matriculas, 201, aluno with { nomeAluno = "Bia" });
    var ana = await Enviar(api, "POST", matriculas, 201, aluno);
    Verificar((string?)ana["nomeAluno"] == "Ana" && (int?)ana["cargaHorariaCurso"] == 80, "Vínculo incorreto.");
    await Enviar(api, "DELETE", cursos + "/1", 409);
    var filtradas = await Enviar(api, "GET", cursos + "/1/matriculas", 200);
    Verificar(filtradas.AsArray().Count == 2 && (string?)filtradas[0]!["nomeAluno"] == "Ana", "Filtro incorreto.");
    await Enviar(api, "PUT", matriculas + "/2", 404, aluno with { cursoId = 99 });
    await Enviar(api, "PUT", matriculas + "/2", 200, aluno with { cursoId = 2, nomeAluno = "Carla" });
    var relatorio = await Enviar(api, "GET", matriculas + "/relatorio", 200);
    Verificar((string?)relatorio[0]!["nomeCurso"] == "Algoritmos" &&
        (string?)relatorio[0]!["nomeAluno"] == "Carla" && (int?)relatorio[1]!["matriculaId"] == 1,
        "Relatório fora de ordem ou com dados incorretos.");
}

async Task TestarPersistenciaAsync(HttpClient api)
{
    var curso = await Enviar(api, "GET", "/api/cursos/1", 200);
    Verificar((int?)curso["totalMatriculas"] == 1, "Contagem incorreta após a transferência.");
    var matricula = await Enviar(api, "GET", "/api/matriculas/2", 200);
    Verificar((int?)matricula["cursoId"] == 2 && (string?)matricula["dataMatricula"] == "2024-02-29",
        "A matrícula não foi persistida corretamente.");
    var lista = await Enviar(api, "GET", "/api/matriculas", 200);
    Verificar(lista.AsArray().Count == 2 && (int?)lista[0]!["id"] == 1, "Lista incorreta.");
    foreach (int id in new[] { 1, 2 })
    {
        await Enviar(api, "DELETE", $"/api/matriculas/{id}", 204);
        await Enviar(api, "GET", $"/api/matriculas/{id}", 404);
        var vazia = await Enviar(api, "GET", $"/api/cursos/{id}/matriculas", 200);
        Verificar(vazia.AsArray().Count == 0, "Vínculo residual.");
        await Enviar(api, "DELETE", $"/api/cursos/{id}", 204);
        await Enviar(api, "GET", $"/api/cursos/{id}", 404);
    }
    var relatorio = await Enviar(api, "GET", "/api/matriculas/relatorio", 200);
    Verificar(relatorio.AsArray().Count == 0, "Relatório deveria estar vazio.");
    await TestarRegrasAsync(api);
}

async Task TestarRegrasAsync(HttpClient api)
{
    const string cursos = "/api/cursos";
    const string matriculas = "/api/matriculas";
    var curso = new { nome = "Programação", descricao = "Prática", cargaHoraria = 24, vagas = 2 };
    var aluno = new { nomeAluno = "  João  ", dataMatricula = "2025-01-15", cursoId = 0 };
    await Enviar(api, "POST", cursos, 400, curso with { vagas = 0 });
    await Enviar(api, "POST", cursos, 400, curso with { vagas = -1 });
    var padrao = await Enviar(api, "POST", cursos, 201, new { curso.nome, curso.descricao, curso.cargaHoraria });
    int a = (int)padrao["id"]!;
    Verificar((int?)padrao["vagas"] == 30 && (int?)padrao["vagasDisponiveis"] == 30, "Padrão de vagas incorreto.");
    await Enviar(api, "POST", cursos, 409, curso with { nome = "  PROGRAMAÇÃO " });
    await Enviar(api, "PUT", $"{cursos}/{a}", 400, curso with { vagas = 0 });
    await Enviar(api, "PUT", $"{cursos}/{a}", 200, curso);
    var semVagasNoJson = await Enviar(api, "PUT", $"{cursos}/{a}", 200, new { curso.nome, curso.descricao, curso.cargaHoraria });
    Verificar((int?)semVagasNoJson["vagas"] == 2, "Uma edição sem vagas alterou a capacidade.");

    async Task<int> CriarCurso(string nome, int vagas)
        => (int)(await Enviar(api, "POST", cursos, 201, curso with { nome = nome, vagas = vagas }))["id"]!;
    int b = await CriarCurso("Redes", 2);
    int c = await CriarCurso("Banco de dados", 2);
    int d = await CriarCurso("Cálculo", 2);

    var primeira = await Enviar(api, "POST", matriculas, 201, aluno with { cursoId = a });
    int joao = (int)primeira["id"]!;
    Verificar((string?)primeira["nomeAluno"] == "João", "O nome deve ser salvo sem espaços nas pontas.");
    var repetida = await Enviar(api, "POST", matriculas, 409, aluno with { nomeAluno = "JOÃO", cursoId = a });
    Verificar(repetida["detail"]!.ToString().Contains("já está matriculado"), "Faltou validar duplicidade.");
    var segunda = await Enviar(api, "POST", matriculas, 201, aluno with { nomeAluno = "Lia", cursoId = a });
    var lotado = await Enviar(api, "GET", $"{cursos}/{a}", 200);
    Verificar((int?)lotado["vagasDisponiveis"] == 0, "Contagem de vagas incorreta.");
    await Enviar(api, "POST", matriculas, 409, aluno with { nomeAluno = "Ivo", cursoId = a });
    await Enviar(api, "PUT", $"{cursos}/{a}", 409, curso with { vagas = 1, nome = "Não salvar" });
    var intacto = await Enviar(api, "GET", $"{cursos}/{a}", 200);
    Verificar((int?)intacto["vagas"] == 2 && (string?)intacto["nome"] == curso.nome, "Alteração parcial após erro.");
    await Enviar(api, "PUT", $"{cursos}/{a}", 200, curso);
    await Enviar(api, "PUT", $"{matriculas}/{joao}", 200, aluno with { cursoId = a, dataMatricula = "2025-02-01" });
    await Enviar(api, "PUT", $"{matriculas}/{segunda["id"]}", 409, aluno with { cursoId = a });

    var ivo = await Enviar(api, "POST", matriculas, 201, aluno with { nomeAluno = "Ivo", cursoId = b });
    await Enviar(api, "PUT", $"{matriculas}/{ivo["id"]}", 409, aluno with { nomeAluno = "Ivo", cursoId = a });
    var original = await Enviar(api, "GET", $"{matriculas}/{ivo["id"]}", 200);
    Verificar((int?)original["cursoId"] == b, "Transferência recusada mudou o vínculo.");

    await Enviar(api, "POST", matriculas, 201, aluno with { cursoId = b });
    await Enviar(api, "POST", matriculas, 201, aluno with { cursoId = c });
    var limite = await Enviar(api, "POST", matriculas, 409, aluno with { nomeAluno = "joão", cursoId = d });
    Verificar(limite["detail"]!.ToString().Contains("3 cursos"), "Faltou validar o limite de cursos.");
    await Enviar(api, "PUT", $"{matriculas}/{ivo["id"]}", 409, aluno with { cursoId = d });
    await Enviar(api, "PUT", $"{matriculas}/{joao}", 409, aluno with { cursoId = c });
    await Enviar(api, "PUT", $"{matriculas}/{joao}", 200, aluno with { cursoId = d });
    var origem = await Enviar(api, "GET", $"{cursos}/{a}", 200);
    Verificar((int?)origem["vagasDisponiveis"] == 1, "Transferência não liberou a vaga na origem.");
    await Enviar(api, "PUT", $"{matriculas}/{ivo["id"]}", 200, aluno with { nomeAluno = "Ivo", cursoId = a });

    // Duas requisições concorrem pela última vaga.
    int unico = await CriarCurso("Sistemas", 1);
    async Task<int> TentarMatricular(string nome)
    {
        using var corpo = new StringContent(JsonSerializer.Serialize(aluno with { nomeAluno = nome, cursoId = unico }),
            Encoding.UTF8, "application/json");
        using var resposta = await api.PostAsync(matriculas, corpo);
        return (int)resposta.StatusCode;
    }
    var codigos = await Task.WhenAll(TentarMatricular("Rui"), TentarMatricular("Mari"));
    Verificar(codigos.Order().SequenceEqual(new[] { 201, 409 }), "A disputa pela vaga não foi resolvida corretamente.");
    total += 2;
    Console.WriteLine("OK  201 e 409  POST simultâneos para uma vaga");
    var final = await Enviar(api, "GET", $"{cursos}/{unico}", 200);
    Verificar((int?)final["totalMatriculas"] == 1, "O curso ultrapassou a capacidade.");
}
