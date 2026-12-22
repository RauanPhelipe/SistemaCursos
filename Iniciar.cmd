@echo off
setlocal
cd /d "%~dp0"
echo Compilando os quatro projetos do SistemaCursos...
dotnet build SistemaCursos.slnx
if errorlevel 1 (
  echo Confira se o SDK .NET 10 esta instalado e se o NuGet esta acessivel.
  pause
  exit /b 1
)
echo Quando a API iniciar, abra http://localhost:5080/swagger no navegador.
echo Use Ctrl+C para encerrar.
dotnet run --project Presentation --no-build
if errorlevel 1 pause
