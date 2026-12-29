# Mapa de WinSlim Update para IA

Verificado: 2026-10-20. `W` = `Source/wumgr/`, `C` = `Source/wumgr/Common/`. Los simbolos son anclas para `rg -n`, no numeros de linea. Lee la fila de tu tarea y su contrato; amplia solo si aparecen dependencias nuevas.

## Enrutador: donde empezar

| Tarea / sintoma | Archivo y simbolos | Consumidor / comprobacion |
|---|---|---|
| Inicio, UAC, instancia unica, carpeta de trabajo, argumentos | W`Program.cs`: `Main`, `TestArg`, `GetArg`, `DoExec` | W`app.manifest`, C`PipeIPC.cs`, constructor `WuMgr` |
| Buscar / instalar / ocultar Windows Update | W`WuMgr.cs`: `btnSearch_Click`, `btnInstall_Click`, `btnHide_Click`, `OnFinished` | W`WuAgent.cs`: `SearchForUpdates`, `DownloadUpdates`, `HideUpdates` |
| COM, resultados, listas, progreso, cancelacion | W`WuAgent.cs`: `AgentOperation`, `RetCodes`, `UpdateCallback`, `OnUpdatesChanged`, `OnFinished` | W`MsUpdate.cs`, W`UpdateErrors.cs`, eventos de `WuMgr` |
| Mensajes de error de instalacion al usuario | W`WuAgent.cs`: `DescribeInstallationError`, `SetLastInstallationError`; W`WuMgr.cs`: `ShowDetailedInstallationError` | W`UpdateErrors.cs`: `GetErrorStr` (log) |
| Preparacion previa a instalar (.NET Framework, claves ClickOnce) | W`WuAgent.cs`: `RestoreNetFrameworkServicingKeys` (en `InstallUpdates` e `InstallUpdatesManually`); C`NetFxElevationPolicy.cs`: `IsNetFrameworkUpdate`, `RestoreMissingKeys` | `run-regressions.ps1` (rama temporal de HKCU, nunca HKLM) |
| Reinicio pendiente, aviso, reintento tras reiniciar (0x800F0823) | W`WuMgr.cs`: `CheckRebootState`, `OfferReboot`, `RestartWindows`, `RetryAfterReboot`, `OnFinished`; C`RebootRetry.cs` | W`Program.cs`: `ArmRebootRetry`, `DisarmRebootRetry`; W`WuAgent.cs`: `IsRebootPending`, `LoadRebootPending`, `OnInstalationCompleted`; `run-regressions.ps1` |
| Busqueda lenta, colgada o cancelada | W`WuAgent.cs`: `StartWindowsSearch`, `BeginWindowsSearch`, `PollSearchCompletion`, `CancelOperations`, `OnUpdatesFound` | C`WindowsUpdateServiceRecovery.cs`; `Source/tests/run-search-regressions.ps1` |
| Descarga manual o catalogo offline | W`WuAgent.cs`: `DownloadUpdatesManually`, `DownloadsFinished`, `SetupOffline`; W`UpdateDownloader.cs`: `DownloadNextFile`, `OnFinished` | C`HttpTask.cs`: `TryStartSegmented`, `RespCallback`, `ReadCallBack`, `Finish`; C`SegmentedHttpDownload.cs`: `DownloadAsync`, `Range`, `ChooseConnections` |
| Instalacion/desinstalacion manual, bloqueos de procesos | W`UpdateInstaller.cs`: `RunInstall`, `RunUnInstall`, `CheckCab`, `ExecTask` | W`WuAgent.cs`: `InstallItemFinished`, `InstallFinished`; `run-regressions.ps1` |
| Filtrado, agrupacion, seleccion Windows | W`WuMgr.cs`: `LoadList`, `GetUpdates`, `SwitchList`; W`ModernUi.cs`: `SyncModernUpdateList`, `UpdateMatchesModernCategory` | C`ModernUpdateList.cs`; conserva `ListViewItem.Checked` |
| Tema, botones, barra lateral, ventana, layout | W`ModernUi.cs`: `InitializeModernUi`, `BuildSidebar`, `BuildMainArea`, `StyleActionButton`, `actionButton_Paint`, `UpdateModernPage`, `ConfigureResponsiveActions` | W`WuMgr.Designer.cs` aporta controles; `run-ui-layout.ps1` |
| Filas, columnas, scroll, hit testing, texto truncado | C`ModernUpdateList.cs`: `SetItems`, `RebuildLayout`, `DrawRow`, `DrawCell`, `GetTruncatedText`, `HitTestEntry`, `OnMouseDown`, `OnKeyDown` | Lo usan las tres paginas; revisa las tres |
| Buscar/actualizar aplicaciones | W`PackageUpdates.cs`: `RefreshPackageUpdatesAsync`, `UpdateSelectedPackagesAsync`, `RebuildPackageUpdateList`, `SetPackageOperationBusy` | C`WinGetPackageManager.cs`: `FindAvailableUpdatesAsync`, `UpdatePackageAsync`, `RunAsync` |
| Parsing WinGet, argumentos, diagnosticos | C`WinGetPackageManager.cs`: `ParseAvailableUpdates`, `ParseRow`, `BuildPackageSelector`, `QuoteArgument`, `ExplainWinGetExitCode`, `BuildOperationDiagnostic` | W`PackageUpdateErrorDialog.cs`; probar salida real antes de cambiar el parser |
| OTAs: visibilidad, releases, cache, versiones | W`OtaUpdates.cs`: `HasOtaManifestRegistration`, `RefreshOtaUpdatesAsync`, `FetchOtaManifestAsync`, `FetchOtaReleasesFromApiAsync`, `OtaVersion.TryParse` | W`ModernUi.cs`: navegacion condicionada a `otaFeatureAvailable` |
| OTAs: descarga, integridad, ZIP, instalador | W`OtaUpdates.cs`: `ApplySelectedOtaAsync`, `VerifyOtaPackage`, `ExtractOtaPackageSafely`, `TryDeleteOtaOperationDirectory` | `Install_Update.exe` externo; no ejecutarlo como prueba |
| Directivas, Store, drivers, servicios | W`GPO.cs`: `ConfigAU`, `ConfigDriverAU`, `BlockMS`, `DisableAU`, `SetStoreAU`; C`ServiceHelper.cs` | Eventos `chk*`/`radGPO_CheckedChanged` de W`WuMgr.cs`; tocan HKLM/servicios |
| Traducciones y preferencias | W`Translate.cs`: `Load`, `fmt`; W`Program.cs`: `IniReadValue`, `IniWriteValue`; W`WuMgr.cs`: `GetConfig`, `SetConfig`, `Localize` | `Translation.ini`, `wumgr.ini`; muchos textos modernos son literales en espanol |
| Compilacion, dependencias, distribucion | `Compilar.cmd`; `Source/build-release.ps1`: `Find-MSBuild`, `$buildArguments`, `$required`; W`wumgr.csproj` | `run-regressions.ps1`; no usar el MSBuild antiguo del Framework |
| Fallo real de Windows Update en el equipo (codigo 0x8...) | Seccion "Diagnostico" de este mapa | Solo lectura; el codigo de la app no suele ser la causa |

## Dependencias

```text
Program -> WuMgr (+Designer, ModernUi, PackageUpdates, OtaUpdates: misma clase parcial), PipeIPC
WuMgr -> WuAgent -> WUApiLib + MsUpdate | UpdateDownloader -> HttpTask -> SegmentedHttpDownload | UpdateInstaller -> wusa/DISM/msiexec/EXE
WuMgr -> GPO + ServiceHelper
ModernUi -> ModernUpdateList (Windows, paquetes, OTAs) | PackageUpdates -> WinGetPackageManager -> winget.exe, PackageUpdateErrorDialog
OtaUpdates -> GitHub (manifiesto, API, ZIP) -> Install_Update.exe
Compilar.cmd -> build-release.ps1 -> wumgr.sln / wumgr.csproj
```

## Contratos que preservar

**Inicio / UI.** `Program.Main` configura version, rutas, idioma, log e IPC; inicia `WuAgent` y `Application.Run(new WuMgr())`. El constructor suscribe eventos, carga preferencias y controles heredados, registra `SetSearchUiContext`, inicia timer/IPC y llama `InitializeModernUi`. La UI moderna reutiliza controles y estado del Designer; `ModernUpdateList` dibuja `ListViewItem` (`Tag` = modelo, `LayoutEntry.ItemIndex` = indice original). Mantener seleccion, `Checked` y listas visibles sincronizados. `modernSettingsButton` y la pagina de configuracion heredada estan ocultos pero conservan consumidores y estado.

**Estetica.** Paleta `Ui*`, tipografia y medidas actuales son decisiones del usuario (p. ej. opciones laterales 42 px y paquetes/OTAs 50 px, iconos 18 px, indicador activo 2x18 px, progreso 14 px); no las normalices al optimizar. C`UiFonts.cs` carga una vez los cuatro TTF Ubuntu embebidos (memoria + GDI, no instala fuentes; licencia en `Source/THIRD_PARTY_NOTICES.md`); Segoe Fluent Icons solo para glifos de herramientas. Dibujo propio: `actionButton_Paint`, `navigationButton_Paint`, `choiceControl_Paint`/`RegisterChoicePainting`, `packageSelectionToggle_Paint`, `sidebarSection_Paint`, `DrawSidebarIcon`, `DarkComboBoxRenderer`, `RoundedPanel`, `ModernProgressBar`, `InstalledVersionBadge` (conserva contrato Label/Text). Sin timers nuevos para efectos; separadores rectos sin antialias, curvas e iconos con antialias; `CreateRoundedPath` limita el diametro y las regiones previas se liberan.

**Ventana / layout.** Minimo 1040x680. `ResizeHitTest` + `WndProc` (WM_NCHITTEST) + `WindowResizeFilter` (registrado una vez, retirado en Disposed); `ToggleMaximize` ajusta MaximizedBounds al WorkingArea. `ConfigureResponsiveActions` hace wrap de las barras de acciones con guarda de reentrada, recalculo agrupado por BeginInvoke y alturas de controles (no `Bottom` en layout transitorio). `AlignTrailingAction` coloca la insignia OTA a la derecha o en fila propia; `BuildOtaStatusBar` usa columnas 320/160/resto. Progreso OTA con Anchor horizontal, sin Dock Fill.

**Busqueda WUA.** `StartWindowsSearch(true)` (online) reinicia wuauserv con `WindowsUpdateServiceRecovery.Restart` (espera maxima 30 s, sin cambiar tipo de inicio) y recrea `IUpdateSearcher`; catalogo offline usa `StartWindowsSearch(false)`. `ConfigureOnlineSearcher`: Online=true; ssOthers+ServiceID con proveedor explicito, ssManagedServer si es gestionado, si no ssDefault. Callback nativo -> `CompleteSearchOnUi` (SynchronizationContext.Send); polling y errores -> `PostSearchToUi` (Post). `PollSearchCompletion` (desde `OnTimedEvent`): como maximo una consulta IsCompleted por segundo, exclusion Interlocked por job, aviso cada 30 s solo en actividad. `CancelOperations` con ISearchJob cancela logicamente al instante (Abborted, idle) y deja abort/CleanUp/EndSearch al worker; callbacks tardios se ignoran por identidad y la siguiente consulta usa searcher nuevo. `OnUpdatesFound` descarta resultados fallidos o cancelados antes de sustituir listas y siempre vuelve a idle. No reinicies servicios desde el polling ni declares exito por timeout.

**Windows / COM.** UI -> agente -> job COM -> `UpdateCallback` -> Dispatcher -> eventos `Progress`, `Finished`, `UpdatesChaged` (nombre heredado). `mCurOperation` gobierna busy/cancelacion; compruebalo antes de iniciar otro trabajo. `MsUpdate.Entry` puede invalidarse; se recupera con `GetUpdate`/`FindUpdate`. Instalar: `DownloadUpdates(Install=true)` -> `InstallUpdates` -> `OnInstalationCompleted`; el error por elemento va a `SetLastInstallationError`. Antes de instalar (WUA o manual), si hay una actualizacion .NET Framework, `RestoreNetFrameworkServicingKeys` crea solo las claves ClickOnce ausentes; nunca modifica las existentes ni bloquea la instalacion si falla. Un resultado con reinicio pendiente no garantiza exito: CBS puede revertir durante el reinicio y el fallo solo aparece en el historial. `EnableWuAuServ` deja wuauserv en manual; no anadas controles para deshabilitarlo.

**Reinicio y reintento.** Una instalacion WUA que pide reinicio guarda sus UUID en `wumgr.ini` (`[RebootRetry] Updates`) y registra la tarea `WinSlimUpdateAfterReboot` (inicio de sesion, caduca a los 7 dias, argumentos `-tray -after-reboot`). Sin reinicio pendiente y con mas de 3 min de arranque, una busqueda correcta reinstala solo lo guardado que siga pendiente y cuya ultima entrada del historial sea 0x800F0823; la marca se borra antes y lo que ya fallo con ese codigo no se rearma (un solo reintento). La tarea no lleva RunLevel elevado a proposito: WinSlim instala en `C:\WSCore\Components`, con escritura para usuarios autentificados; eleva UAC. Nunca reiniciar sin confirmacion ni con `/f`. Lo ya instalado que espera reinicio (`MsUpdate.IsRebootPending`, de `IUpdate2.RebootRequired`) sigue en `mPendingUpdates`, pero solo como informacion: grupo propio, sin casilla y fuera de `GetUpdates` y `AvailableCount`. Sin busqueda previa la trae `LoadRebootPending` (consulta WUA local, Online=false, en segundo plano) cuando `CheckRebootState` detecta el reinicio; no marca `mIsValid` ni escribe `updates.ini`. Modo manual: aviso si, reintento no.

**Modo manual.** `GetManualUpdates` (`WuMgr.cs`) avisa y excluye las que no cumplen `MsUpdate.SupportsManualDownload` (acumulativas con miles de archivos; solo WUA elige los necesarios). Tareas URL/KB -> descargador secuencial -> `HttpTask` escribe `.tmp` y publica al terminar -> `DownloadsFinished` filtra fallidos/inexistentes -> instalador secuencial -> `ItemFinished` actualiza listas -> `Finished` con resultado y reinicio. Lista sin archivos no es exito; un error HTTP con archivo previo no se anuncia como descarga correcta; catalogo offline fallido tampoco.

**HTTP segmentado.** Solo con `HttpTask(Update=true)`, CDN Microsoft permitido, >=64 MiB, ETag fuerte y sin Content-Encoding; WUA nativo, WinGet y OTA conservan sus motores. Muestras 2 MiB calentamiento, 2 MiB a 1 conexion, 4 MiB a 2, 8 MiB a 4 solo si 2 supera a 1 en 20%; `ChooseConnections` exige otro 20% para 4. Maximo 4 peticiones segmentadas por proceso (SemaphoreSlim). Cada rango exige 206, Content-Range y Content-Length exactos, mismo ETag (If-Range), offsets Int64; escritura en posiciones disjuntas del `.tmp` preasignado, publicado solo tras verificar todo. Cancelar aborta y borra parciales. Fallback unico a GET simple; 429/503 respeta el mayor Retry-After (5 s si falta) hasta 60 s cancelables, con cooldown en memoria por familia CDN; mas de 60 s no reintenta. Timeout de 30 s por rango. No sustituye la validacion del instalador. El benchmark de `Source/tests/http-download-benchmark.csv` no demostro ventaja estable del paralelo, y con tramos de 48 MiB en orden rotado tampoco la hay (la red varia mas que el metodo): no subas conexiones por el numero de partes.

**Procesos.** MSU=wusa, CAB=DISM, MSI=msiexec, EXE=argumentos heredados; ZIP usa el primer formato compatible. `ExecTask` y `CheckCab` drenan stdout/stderr a la vez. Cancelar no mata un instalador activo: impide continuar y no marca como correcta una instalacion interrumpida. Callbacks HTTP por Dispatcher; workers de instalacion vuelven con BeginInvoke. No hagas `Join` mientras el worker espera un `Invoke` sincrono.

**Paquetes.** UI async -> consulta WinGet -> parser de tabla -> `PackageUpdateInfo` -> filtro/checks -> actualizaciones secuenciales. `RunAsync` drena ambas salidas, registra cancelacion y usa TEMP propio para WinGet elevado. El diagnostico combina codigo, salida y logs; el dialogo permite copiar/reintentar. Busy y `CancellationTokenSource` se restauran en `finally`; no mezclar estado con Windows Update.

**OTA.** Visible si existe `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\OEMInformation\OTAManifestVersion` (REG_SZ, vistas 32/64). Solo tags `WS11OTA_X.Y.Z` de `Christianlg97/WinSlim11_OTAs`: manifiesto, respaldo API y cache local; comparacion numerica. Aplicar: descarga -> tamano/SHA256 si se publican (sin hash no hay SHA256) -> validacion de rutas de extraccion -> instalador -> espera de salida -> limpieza. No relajes validacion de rutas/URL ni borres el temporal con el instalador vivo.

## Archivos y datos de ejecucion

| Ruta | Uso |
|---|---|
| W`Properties/AssemblyInfo.cs` | Version; `Compilar.cmd` modifica AssemblyVersion y AssemblyFileVersion |
| W`App.config`, W`app.manifest` | Runtime 4.6.1, DPI, UAC obligatorio |
| W`Properties/Resources.resx`, W`WuMgr.resx`, W`wu.ico`, W`res/` | Recursos; `.Designer.cs` generados salvo el de la ventana |
| W`lib/Interop.WUApiLib.dll`, W`lib/Interop.TaskScheduler.dll` | COM incluidas; se restauran del repositorio, no se descargan |
| C`AppLog.cs`, `FileOps.cs`, `MiscFunc.cs`, `KnownFolders.cs`, `TokenManipulator.cs`, `WinConsole.cs`, `MultiValueDictionary.cs` | Log en memoria/consola, archivos/permisos, Win32, carpetas, privilegios, consola, archivos por KB |
| `Source/Tools/Defender Update/` | Scripts heredados de tareas programadas; sin menu moderno |
| `wumgr.ini`, `Translation.ini`, `Updates/updates.ini`, `ota-cache.json` | Datos bajo `Program.wrkPath` (carpeta del EXE o Downloads/WuMgr); no son codigo ni defaults |
| `%TEMP%/WinSlimUpdate/OTA_*/`, `%TEMP%/.../ElevatedWinGetTemp/` | Temporales OTA y WinGet elevado |

## Compilar y verificar

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Source/build-release.ps1 [-Configuration Release|Debug] [-NoInstall] [-CopyToRelease]
powershell -NoProfile -ExecutionPolicy Bypass -File Source/tests/run-regressions.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File Source/tests/run-ui-layout.ps1          # requiere bin/Release
powershell -NoProfile -ExecutionPolicy Bypass -File Source/tests/run-search-regressions.ps1 # requiere bin/Release
powershell -NoProfile -ExecutionPolicy Bypass -File Source/tests/run-segmented-downloads.ps1
```

MSBuild: vswhere -> rutas VS2022 -> instalador firmado de Build Tools. Referencias 4.6.1: targeting pack -> paquete NuGet oficial 1.0.3 en `.build-deps` con rutas explicitas; no usar GAC ni distribuir ensamblados de referencia. Salida obligatoria: EXE, config y las dos DLL. Cobertura: HTTP/descargador/instalador con servidor TCP local y procesos inocuos; claves ClickOnce sobre rama temporal de HKCU; seleccion del reintento tras reiniciar; layout WinForms aislado; busqueda con WUA simulado; segmentos con servidor/proxy local. Sin cobertura: instalaciones reales, COM real, WinGet, directivas y GUI completa. Vista sin agente: `-preview -preview-list|-preview-settings|-preview-packages|-preview-otas|-preview-reboot` (sigue pidiendo UAC; no es sandbox). Una compilacion correcta no verifica estetica ni sistema.

## Diagnostico de fallos reales de Windows Update

Solo lectura salvo permiso expreso; todo esto funciona sin elevacion:

1. Eventos `Setup`: "Package KB... failed to be changed to the Installed state. Status: 0x..." con hora. Si coincide con un reinicio, CBS fallo en la fase de apagado. `System`/`WindowsUpdateClient` 43 (inicio), 19 (ok), 20 (error).
2. Estado CBS en `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\Packages\<paquete>`: `CurrentState` 64 staged, 80 superseded, 112 installed.
3. `C:\Windows\servicing\Packages\*.mum`: XML legible; KB -> subpaquetes `Package_N_for_KB...` -> componentes y versiones.
4. `C:\Windows\WinSxS\Manifests\*.manifest` empiezan por `DCM\x01`: se descomprimen con `msdelta!ApplyDeltaB` usando como base el recurso tipo 0x266 id 1 de `wcp.dll` del servicing stack (saltando 4 bytes). Muestran claves/archivos que espera cada componente; comparalos con el sistema.
5. `C:\Windows\WinSxS\poqexec.log` (marcas FILETIME hex) y `Microsoft.NET\Framework*\v4.0.30319\ngen.old.log`.
6. En WinSlim, `CBS.log` y DISM se purgan en el siguiente mantenimiento: pide copiar `C:\Windows\Logs\CBS\CBS.log` justo tras el fallo.

Caso 2026-10 (confirmado): KB5127694 (.NET 3.5/4.8.1 para 26H2, componentes 4.0.15928) revierte con 0x800F0922 en el apagado cuando faltan las claves ClickOnce `HKLM\SOFTWARE[\Wow6432Node]\Microsoft\Internet Explorer\Low Rights\ElevationPolicy\{C8999AEC-...}`, `{C8999AED-...}` y `{1F1E561D-...}`; su componente `dfsvc` les anade `perUserVirtualization`. KB5127690 (24H2/25H2, 4.0.15920) instala sin ellas. Valores en los manifiestos `*_dfsvc_*`; C`NetFxElevationPolicy.cs` las recrea antes de instalar actualizaciones .NET Framework.

Caso 2026-11 (un equipo): KB5132061 (26100.9974) exige la SSU 26100.9971 (KB5132688) que trae dentro. Si CBS deja esa SSU en "A reboot is necessary" (evento Setup 4), la acumulativa no llega a prepararse y tras reiniciar figura con 0x800F0823; reinstalarla funciona. En 2026-12 la SSU se activo sin reinicio y no fallo. Causa probable, sin confirmar: .NET del mismo lote ya habia dejado un reinicio pendiente.
