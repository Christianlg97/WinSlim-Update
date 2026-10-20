# Entrada para agentes

WinSlim Update: C# / WinForms / .NET Framework 4.6.1 / Windows x64, UAC obligatorio. Solucion `Source/wumgr.sln`; proyecto clasico `Source/wumgr/wumgr.csproj` (cada `.cs` nuevo se registra a mano). Usuario, UI y logs en espanol.

## Presupuesto de contexto

- Antes de explorar, abre [docs/AI_MAP.md](docs/AI_MAP.md) y lee solo la fila del enrutador de tu tarea y su contrato. No leas el mapa entero ni todo el codigo. El codigo es la autoridad: verifica cada simbolo con `rg -n` y lee el bloque afectado y sus llamadores.
- No leas completos los archivos grandes: `ModernUi.cs` (~3400 lineas), `WuMgr.cs` y `WuAgent.cs` (~1500), `WinGetPackageManager.cs`, `ModernUpdateList.cs`, `WuMgr.Designer.cs` y `OtaUpdates.cs` (~950-1000). Busca el simbolo y lee 40-80 lineas alrededor.
- Documentacion humana solo si la tarea es de producto/historial: `README.md` raiz (34 KB, portada de GitHub), `Source/DOCUMENTACION.md` (~700 lineas), `CHANGELOG.md`. Raiz y `Source/` tienen copias distintas de README/CHANGELOG/PRIVACY.
- `Source/wumgr/bin/` y `obj/` estan versionados aunque `.gitignore` los excluye: `rg` los omite, pero `git grep`, `git ls-files` y busquedas amplias no. Excluye tambien `Source/.build-deps/`, `Release/` y ejecutables. Los INI/cache de `bin` no son valores predeterminados.

## Reglas

- Conserva funcionalidad, estetica (paleta, fuentes, medidas), UAC y compatibilidad salvo peticion expresa.
- `WuMgr.cs`, `ModernUi.cs`, `PackageUpdates.cs`, `OtaUpdates.cs` y `WuMgr.Designer.cs` son la misma clase parcial `WuMgr`. Los controles heredados ocultos siguen teniendo eventos y estado; no los elimines.
- No cambies configuracion real de Windows (servicios, directivas, registro, actualizaciones) para validar una correccion.
- Archivos con CRLF y BOM UTF-8 mixto: conserva el formato de cada archivo. Scripts `.ps1` se ejecutan en PowerShell 5.1: sin caracteres no ASCII salvo que el archivo tenga BOM.

## Compilar y probar

- Compilar: `powershell -NoProfile -ExecutionPolicy Bypass -File Source/build-release.ps1`. Puede instalar Build Tools y descargar referencias oficiales si faltan; `-NoInstall` lo impide; `-CopyToRelease` prepara la distribucion con sus DLL.
- Regresiones: `Source/tests/run-regressions.ps1` (HTTP, descargador, instalador; compila con Roslyn sin la app). `run-ui-layout.ps1` y `run-search-regressions.ps1` cargan `Source/wumgr/bin/Release/WinSlimUpdate.exe`: compila Release antes. `run-segmented-downloads.ps1` usa servidor local. `measure-microsoft-ranges.ps1` usa red real (24 MiB) y no es regresion.
- La sesion del agente no esta elevada y el manifiesto exige UAC: no se puede lanzar la app real. `AppLog` no escribe a disco (consola y "Ver actividad"). Para fallos reales de Windows Update del usuario sigue la seccion de diagnostico del mapa.

## Mantenimiento del mapa

Al cambiar responsabilidades, flujos, dependencias o validaciones, actualiza la fila o el contrato del mapa en una o dos lineas. El mapa no es un changelog: no anadas historial de ajustes, mediciones ni "revisado/pendiente" salvo que cambien una decision; eso va al commit o a `CHANGELOG.md`. No dupliques este indice en otros documentos.
