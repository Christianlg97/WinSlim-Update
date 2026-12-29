<h1 align="center">WinSlim Update</h1>

<h3 align="center">Control moderno y explícito de Windows, aplicaciones y WinSlim OTAs</h3>

<p align="center"><strong>Windows 10 / 11 · Windows Forms · .NET Framework 4.6.1 · Windows Update Agent · WinGet · GitHub Releases</strong></p>

<p align="center"><code>Versión 3.1.4</code> · <code>Any CPU</code> · <code>UAC obligatorio</code> · <code>GPL-3.0</code></p>

> [!IMPORTANT]
> WinSlim Update no instala actualizaciones por iniciativa propia. La búsqueda, selección e instalación siguen dependiendo de las acciones y de la configuración elegidas por el usuario.

---

<img width="1034" height="752" alt="image" src="https://github.com/user-attachments/assets/464ad523-9d1f-48dd-b1e3-b1b15958b8ab" />

<img width="1035" height="756" alt="image" src="https://github.com/user-attachments/assets/5b874aa6-fc7e-48bb-9a34-855891e5800e" />

<img width="1037" height="756" alt="image" src="https://github.com/user-attachments/assets/9b83acaa-ef27-4f3e-a0f0-2182d9f39775" />

<img width="1039" height="755" alt="image" src="https://github.com/user-attachments/assets/7b6c0510-c924-4c53-86e3-8574cbd8a648" />




---

## Índice

- [Descripción](#descripción)
- [Principios del proyecto](#principios-del-proyecto)
- [Funciones principales](#funciones-principales)
- [Interfaz y navegación](#interfaz-y-navegación)
- [Arquitectura](#arquitectura)
- [Actualizaciones del sistema](#actualizaciones-del-sistema)
- [Actualizaciones de paquetes](#actualizaciones-de-paquetes)
- [Actualizaciones de WinSlim (OTAs)](#actualizaciones-de-winslim-otas)
- [Diagnóstico de errores](#diagnóstico-de-errores)
- [Configuración](#configuración)
- [Seguridad y privilegios](#seguridad-y-privilegios)
- [Datos, archivos y privacidad](#datos-archivos-y-privacidad)
- [Estructura del código](#estructura-del-código)
- [Compilación](#compilación)
- [Opciones de línea de comandos](#opciones-de-línea-de-comandos)
- [Limitaciones conocidas](#limitaciones-conocidas)
- [Historial reciente](#historial-reciente)
- [Créditos y licencias](#créditos-y-licencias)

---

## Descripción

WinSlim Update es una aplicación de escritorio para administrar desde una sola interfaz tres clases de mantenimiento claramente separadas:

1. **Actualizaciones del sistema**, obtenidas mediante la API nativa de Windows Update.
2. **Actualizaciones de aplicaciones**, detectadas e instaladas mediante WinGet.
3. **Actualizaciones de WinSlim (OTAs)**, publicadas como releases en el repositorio oficial de GitHub y disponibles únicamente en instalaciones WinSlim compatibles.

El proyecto parte de la base técnica de **WuMgr**, pero sustituye gran parte de su presentación por una interfaz moderna, oscura y completamente en español. La versión 3 incorpora el motor de aplicaciones inspirado en UniGetUI y el canal independiente de WinSlim OTAs, sin mezclar sus resultados con las actualizaciones del sistema.

| Dato | Valor |
|---|---|
| Versión documentada | 3.0.8 |
| Plataforma | Windows 10 y Windows 11 |
| Interfaz | Windows Forms personalizada |
| Runtime | .NET Framework 4.6.1 |
| Arquitectura de compilación | Any CPU, sin preferencia por 32 bits |
| Motor del sistema | Windows Update Agent mediante COM |
| Motor de aplicaciones | WinGet CLI |
| Motor de WinSlim OTAs | `ota-manifest.json` del repositorio de OTAs, con la API de releases de GitHub como respaldo |
| Elevación | Administrador obligatorio mediante manifiesto UAC |
| Licencia principal | GNU GPL v3 |

---

## Principios del proyecto

### Control explícito

Las acciones importantes se inician desde la interfaz. WinSlim Update permite revisar las actualizaciones encontradas, marcar elementos concretos y decidir si se descargan, instalan, ocultan o desinstalan.

### Separación de motores

Las actualizaciones de la base Windows, las aplicaciones y las WinSlim OTAs se muestran en apartados distintos. Cada motor conserva sus propios estados, operaciones, errores y registros.

### Diagnósticos comprensibles

Los errores se presentan con una explicación útil, conservando al mismo tiempo el código técnico, el comando ejecutado y la evidencia completa para facilitar soporte y depuración.

### Interfaz coherente

Listados, casillas, categorías, desplazamiento, estados vacíos, botones y diálogos comparten una estética oscura en negro, grafito, blanco y plata.

---

## Funciones principales

| Área | Capacidades |
|---|---|
| Windows Update | Buscar, descargar, instalar, ocultar, volver a mostrar y consultar actualizaciones |
| Historial | Mostrar operaciones anteriores y sus resultados |
| Instaladas | Consultar actualizaciones presentes y desinstalar solo las que Windows marque como extraíbles |
| Controladores | Incluirlos o excluirlos mediante la directiva correspondiente |
| Microsoft Update | Añadir productos de Microsoft además de Windows |
| Catálogo offline | Descargar y utilizar `wsusscn2.cab` para búsquedas sin conexión |
| Modo manual | Descargar archivos e instalarlos mediante el flujo manual de WinSlim Update |
| Aplicaciones | Detectar actualizaciones de paquetes instalados mediante WinGet |
| Selección de paquetes | Marcar paquetes individualmente, seleccionar todos y filtrar por texto o fuente |
| Diagnóstico WinGet | Interpretar HRESULT, códigos Win32, MSI y errores comunes de instaladores EXE |
| WinSlim OTAs | Detectar releases posteriores a la versión instalada, mostrar su fecha y aplicar el ZIP seleccionado |
| Filtros del sistema | Buscar por texto, filtrar por categoría, marcar todo y aplicar todas las actualizaciones encontradas |
| Actividad | Mostrar el registro de la sesión dentro de la propia aplicación |
| Directivas | Ajustar el comportamiento automático de Windows Update, Store y otros componentes relacionados |

---

## Interfaz y navegación

La barra lateral divide la aplicación en cuatro grupos conceptuales.

### Actualizaciones de la base Windows

- **Disponibles**: actualizaciones pendientes encontradas por Windows Update. Las ya instaladas que esperan un reinicio aparecen aparte, en **Pendientes de reinicio**, solo como información y sin necesidad de buscar.
- **Instaladas**: elementos ya presentes en el equipo.
- **Ocultas**: actualizaciones excluidas que pueden volver a mostrarse.
- **Historial**: resultado de operaciones anteriores.

### Aplicaciones

- **Actualizaciones de paquetes**: aplicaciones instaladas para las que WinGet ofrece una versión nueva.

### WinSlim OTAs

- **Actualizaciones de WinSlim**: releases OTA posteriores a la versión declarada por la instalación. Este grupo se omite por completo si el sistema no contiene un manifiesto OTA válido en el Registro.

### Configuración

- **Configuración**: origen, catálogo offline, Microsoft Update, automatización y directivas.

El botón de menú de la esquina superior izquierda se mantiene deliberadamente simple:

- **Acerca de**: versión, autoría, proyectos de origen y licencias.
- **Salir**: cierra la aplicación.

Desde la versión 3.0.3 no existe un submenú visual de herramientas ni un interruptor para desactivar el servicio de Windows Update.

---

## Arquitectura

WinSlim Update utiliza una interfaz común, pero mantiene tres recorridos de actualización independientes.

```mermaid
flowchart TB
    Start["Inicio de WinSlim Update"] --> UAC["Elevación UAC obligatoria"]
    UAC --> Service["Activar wuauserv y esperar estado Running"]
    Service --> UI["Interfaz moderna WinForms"]

    UI --> SystemPage["Actualizaciones del sistema"]
    UI --> PackagePage["Actualizaciones de paquetes"]
    UI --> OtaPage["Actualizaciones de WinSlim"]
    UI --> Settings["Configuración y directivas"]

    SystemPage --> Agent["WuAgent"]
    Agent --> WUA["Windows Update Agent / WUApiLib"]
    Agent --> Offline["Catálogo wsusscn2.cab"]
    Agent --> Manual["Descarga e instalación manual"]

    PackagePage --> PackageManager["WinGetPackageManager"]
    PackageManager --> WinGet["winget.exe"]
    WinGet --> Sources["Fuentes WinGet y servidores del fabricante"]
    WinGet --> Diagnostics["Salida, HRESULT y registros"]
    Diagnostics --> ErrorModal["Modal de diagnóstico y reintento"]

    OtaPage --> Registry["OTAManifestVersion (REG_SZ)"]
    OtaPage --> GitHub["ota-manifest.json / releases de WinSlim11_OTAs"]
    GitHub --> OtaInstaller["ZIP / Install_Update.exe"]

    Settings --> GPO["Registro, directivas y servicios auxiliares"]
```

### Capas principales

| Capa | Responsabilidad |
|---|---|
| Presentación | Navegación, tarjetas, controles modernos, estados y diálogos |
| Dominio Windows Update | Búsqueda, historial, descarga, instalación, ocultación y desinstalación |
| Dominio de paquetes | Consulta y actualización de aplicaciones mediante WinGet |
| Dominio WinSlim OTA | Consulta de releases, comparación semántica, descarga, extracción y ejecución del instalador |
| Diagnóstico | Traducción de códigos, lectura de registros y explicación de causas |
| Sistema | UAC, servicios, directivas, archivos, IPC y configuración INI |

---

## Actualizaciones del sistema

### Flujo de inicio

1. Windows solicita permisos de administrador mediante el manifiesto `requireAdministrator`.
2. La aplicación configura `wuauserv` con inicio manual.
3. Si el servicio está detenido o pausado, lo inicia o reanuda.
4. Espera hasta 15 segundos a que alcance el estado **Running**.
5. Inicializa Windows Update Agent y carga los proveedores disponibles.
6. Presenta la lista correspondiente o queda preparada para buscar.

> [!NOTE]
> Mantener `wuauserv` activo no obliga a Windows a instalar actualizaciones automáticamente. El servicio solo queda disponible para que el agente pueda atender las operaciones iniciadas desde WinSlim Update.

### Búsqueda

La búsqueda utiliza las interfaces COM de Windows Update. Según la configuración puede consultar:

- Windows Update.
- Microsoft Update, incluyendo otros productos de Microsoft.
- Un proveedor indicado mediante argumentos avanzados.
- El catálogo offline `wsusscn2.cab`.

### Acciones disponibles

- **Instalar**: solicita a Windows Update Agent la instalación de los elementos marcados.
- **Descargar**: descarga los archivos sin instalarlos.
- **Ocultar**: excluye una actualización de las búsquedas normales.
- **Volver a mostrar**: devuelve una actualización oculta al flujo normal.
- **Desinstalar**: solo está disponible cuando Windows indica que el paquete admite retirada.
- **Abrir soporte**: utiliza el enlace de soporte asociado a la actualización.
- **Copiar enlaces**: recupera los enlaces directos de descarga cuando están disponibles.

La barra auxiliar aparece cuando la búsqueda devuelve elementos pendientes. Incluye:

- Un menú emergente para mostrar todas las actualizaciones o limitar la lista a controladores, seguridad, componentes y .NET, definiciones o Seguridad de Windows.
- **Marcar todo** y **Aplicar todas las actualizaciones**.
- Accesos directos a los filtros más habituales.
- Un buscador plegable con el texto **Buscar actualización encontrada**.

Cuando se instala una selección múltiple mediante el flujo manual, cada actualización completada desaparece de la lista de pendientes inmediatamente. Los elementos fallidos permanecen disponibles para su revisión o reintento. Durante el proceso, el estado utiliza los mensajes **Descargando actualizaciones...** e **Instalando actualizaciones...**.

### Listado moderno

`ModernUpdateList` sustituye la presentación clásica de `ListView` por un control propio con:

- Doble búfer para reducir parpadeos.
- Casillas y filas dibujadas sobre una única superficie.
- Categorías plegables.
- Selección por ratón y teclado.
- Barras de desplazamiento integradas.
- Anchos de columna ajustables.
- Estados vacíos y tooltips adaptados al tema oscuro.

---

## Actualizaciones de paquetes

Este apartado es independiente de Windows Update y utiliza el ejecutable WinGet registrado para el usuario actual.

### Detección

El motor ejecuta una consulta equivalente a:

```powershell
winget upgrade --include-unknown --accept-source-agreements --disable-interactivity
```

La salida tabular se interpreta a partir de la posición de las columnas, reduciendo la dependencia del idioma de los encabezados. De cada paquete se conserva:

- Nombre.
- ID de WinGet.
- Versión instalada.
- Versión disponible.
- Fuente.
- Estado y selección.

### Interacción

El usuario puede:

- Buscar nuevamente.
- Filtrar por nombre, ID o versión.
- Agrupar o filtrar por fuente.
- Ordenar las columnas.
- Seleccionar uno, varios o todos los paquetes.
- Cancelar una operación en curso.
- Actualizar la selección de forma secuencial.

### Instalación

Para cada paquete se construye una orden equivalente a:

```powershell
winget upgrade --id <ID> --exact --source <FUENTE> `
  --include-unknown `
  --accept-source-agreements `
  --accept-package-agreements `
  --disable-interactivity `
  --silent `
  --verbose-logs
```

Las actualizaciones se procesan de una en una. Esto permite conocer el resultado concreto de cada paquete, reintentar únicamente el que falla y continuar con los siguientes.

> [!WARNING]
> Algunos instaladores diseñados exclusivamente para el ámbito del usuario prohíben ejecutarse desde un proceso elevado. WinSlim Update explica los códigos de WinGet correspondientes, pero no omite la elevación global exigida por la aplicación.

---

## Actualizaciones de WinSlim (OTAs)

Este apartado consulta automáticamente las releases publicadas en [Christianlg97/WinSlim11_OTAs](https://github.com/Christianlg97/WinSlim11_OTAs/releases). Es una categoría independiente de Windows Update y de las aplicaciones administradas por WinGet.

### Disponibilidad de la función

La sección **WINSLIM OTAS** solo se crea y puede abrirse cuando existe este valor del Registro:

```text
HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\OEMInformation
OTAManifestVersion (REG_SZ) = WS11OTA_2.1.4
```

Se comprueban las vistas de Registro de 64 y 32 bits cuando corresponda. Si la clave no existe, el valor falta o su tipo no es `REG_SZ`, el título, el acceso lateral y la página OTA no se muestran ni son accesibles.

### Detección y comparación de versiones

Solo se aceptan tags con el formato exacto `WS11OTA_X.Y.Z`. La comparación es numérica por versión mayor, menor y parche; no es una comparación alfabética. Se omiten borradores y prereleases, y solo se muestran versiones estrictamente posteriores a `OTAManifestVersion`.

Por ejemplo, si el Registro contiene `WS11OTA_2.1.4`, pueden aparecer `WS11OTA_2.1.5`, `WS11OTA_2.1.6` o `WS11OTA_2.2.0`, pero nunca la 2.1.4 ni versiones anteriores. La lista muestra el nombre, la versión sin repetir el tag informativo, la fecha, el ZIP, su tamaño y cuál es la última disponible.

### Origen de los datos y límite de GitHub

La lista se obtiene de `ota-manifest.json`, un índice que el build del repositorio de OTAs publica en `https://raw.githubusercontent.com/Christianlg97/WinSlim11_OTAs/main/ota-manifest.json` con el tag, el nombre, la fecha, el ZIP, su tamaño y su SHA-256 de cada release. Ese archivo no consume la cuota de la API de GitHub, que limita las consultas anónimas a 60 por hora y dirección IP, compartidas por todos los programas del equipo, y que provocaba el error `GitHub respondió 403 (rate limit exceeded)`. Solo si el manifiesto no se puede leer se recurre a la API de releases; si esta responde 403 o 429 por cuota, el mensaje explica el motivo y la hora a partir de la cual se puede reintentar.

Cada consulta correcta se guarda en `ota-cache.json`, junto a `wumgr.ini`. Cuando ni el manifiesto ni la API responden, la página muestra esa última lista buena indicando su fecha, en lugar de quedarse vacía.

### Aplicación de una OTA

Al seleccionar una release, **Aplicar actualización** realiza este flujo:

1. Descarga el ZIP de la release a una carpeta temporal exclusiva. Solo se aceptan archivos alojados en `https://github.com/Christianlg97/WinSlim11_OTAs/releases/download/`.
2. Comprueba que el archivo descargado tenga el tamaño publicado y, si la referencia procede del manifiesto, su huella SHA-256; si no coinciden, se detiene sin ejecutar nada.
3. Extrae su contenido validando que ninguna entrada pueda salir del directorio temporal.
4. Localiza y ejecuta `Install_Update.exe` con su propia carpeta como directorio de trabajo.
5. Espera a que el instalador termine y comprueba su código de salida.
6. Elimina el ZIP y todo el contenido temporal, también cuando se produce un error recuperable.
7. Si finaliza correctamente, vuelve a consultar las releases disponibles.

La página también permite abrir la release seleccionada en GitHub. La consulta requiere conexión con GitHub; la cuota de su API solo interviene cuando el manifiesto no está disponible.

---

## Diagnóstico de errores

### Windows Update

Cuando una instalación del sistema falla, se conserva:

- HRESULT devuelto por Windows.
- Actualización afectada.
- Descripción conocida del código.
- Resultado global y posibles instalaciones parciales.
- Indicación de reinicio cuando Windows la comunica.
- Botón **Reiniciar** y aviso de reinicio pendiente en la ventana y en la bandeja, y advertencia antes de instalar si ya hay un reinicio pendiente.
- Reintento automático, una sola vez, de las actualizaciones que Windows descarta al reiniciar con `0x800F0823`. Una tarea programada temporal (`WinSlimUpdateAfterReboot`) abre la aplicación al iniciar sesión; se elimina al terminar la comprobación o a los 7 días.

Entre los códigos reconocidos se incluyen errores del almacén de componentes, acceso denegado, archivos ausentes, actualización no aplicable, otra instalación en curso y reinicio pendiente.

### WinGet e instaladores

El diagnóstico de paquetes combina varias fuentes de evidencia, en este orden:

1. Causas específicas verificadas en el registro del instalador.
2. Patrones reconocibles en la salida: incompatibilidad, archivo en uso, falta de espacio, red, permisos, dependencias, políticas o reinicio.
3. Código interno del instalador MSI o EXE cuando WinGet lo expone.
4. Código HRESULT oficial de WinGet.
5. HRESULT de Win32 encapsulado, como `0x80070005`.
6. Salida y registros completos cuando no existe una interpretación estándar fiable.

El analizador conoce las familias principales `0x8A1500xx` y `0x8A1501xx`, además de códigos habituales de Windows Installer como `1603`, `1618`, `1638` y `3010`.

### Registros consultados

- Salida estándar y salida de error de WinGet.
- Registro reciente de WinGet en `DiagOutputDir`.
- Archivos `.log` mencionados por WinGet.
- Archivos `.txt` cuyo nombre identifica claramente un registro.
- Registros específicos conocidos, como `install-log-admin.txt` de Docker Desktop.

Cada archivo se limita a sus últimos 64 000 caracteres para evitar diálogos excesivamente grandes.

### Modal de error

Cuando un paquete falla, el modal muestra:

- Nombre del paquete.
- Causa resumida en lenguaje natural.
- Código WinGet en hexadecimal.
- Interpretación técnica.
- Comando ejecutado.
- Versiones, fuente y contexto de administrador.
- Salida y registros completos.

Acciones disponibles:

- **Reintentar**: repite únicamente el paquete afectado.
- **Copiar diagnóstico**: copia toda la evidencia al portapapeles.
- **Cerrar**: registra el fallo y continúa con el siguiente paquete.

---

## Configuración

### General

| Opción | Efecto |
|---|---|
| Origen | Selecciona Windows Update, Microsoft Update u otro proveedor disponible |
| Usar catálogo sin conexión | Cambia la búsqueda al catálogo `wsusscn2.cab` |
| Actualizar catálogo offline | Descarga una copia nueva antes de utilizarla |
| Usar modo manual | Emplea el flujo de descarga e instalación manual del proyecto |
| Incluir reemplazadas | Permite mostrar actualizaciones sustituidas por otras más recientes |
| Incluir Microsoft Update | Registra o retira el proveedor de Microsoft Update |
| Ejecutar en segundo plano | Inicia la aplicación minimizada en el área de notificación |
| Comprobación periódica | Configura la frecuencia de búsquedas automáticas |
| Ejecutar como administrador | Opción heredada; desde la versión 3 el manifiesto ya exige UAC siempre |

### Control de Windows Update

| Opción | Efecto |
|---|---|
| Bloquear servidores de Microsoft | Configura directivas para impedir la conexión normal a los servidores públicos |
| Desactivar actualización automática | Establece `NoAutoUpdate` mediante directiva |
| Solo avisar | Windows notifica antes de descargar o instalar |
| Descargar sin instalar | Permite la descarga automática, conservando la instalación manual |
| Instalación programada | Define día y hora para el comportamiento automático de Windows |
| Comportamiento automático | Devuelve la configuración al comportamiento predeterminado |
| Desactivar servicios auxiliares | Deshabilita Update Orchestrator y Windows Update Medic; es una opción avanzada y de alto impacto |
| Ocultar la página de Windows Update | Oculta esa página en la aplicación Configuración de Windows |
| Desactivar actualizaciones de Store | Modifica la directiva de descarga automática de Microsoft Store |
| Incluir controladores | Controla la directiva que excluye o incluye controladores en Windows Update |

> [!CAUTION]
> Las opciones de bloqueo y servicios auxiliares modifican directivas o claves del sistema. Deben utilizarse conociendo su efecto y pueden comportarse de forma distinta según la edición y compilación de Windows.

---

## Seguridad y privilegios

### UAC obligatorio

El manifiesto integrado utiliza:

```xml
<requestedExecutionLevel level="requireAdministrator" uiAccess="false" />
```

La elevación es necesaria para instalar o retirar actualizaciones, modificar servicios y aplicar directivas de máquina. Los procesos de WinGet iniciados por la aplicación heredan el token elevado.

### Servicio de Windows Update protegido desde la interfaz

Desde la versión 3.0.3:

- `wuauserv` se habilita internamente con inicio manual.
- La aplicación espera a que el servicio esté ejecutándose antes de iniciar el agente.
- No existe ningún control visual para detenerlo o deshabilitarlo.
- Se eliminaron las rutas heredadas de configuración que podían deshabilitarlo al cerrar.

### Ejecución única

`PipeIPC` evita mantener varias instancias normales simultáneas. Si se intenta abrir otra, la nueva instancia solicita a la existente que vuelva a mostrarse.

### Instalaciones explícitas

WinSlim Update no inicia una instalación de sistema, paquete u OTA sin una acción del usuario o una automatización previamente configurada. WinGet recibe automáticamente la aceptación de los acuerdos de fuente y paquete cuando el usuario inicia una actualización. Las OTAs requieren seleccionar una release y pulsar **Aplicar actualización**.

---

## Datos, archivos y privacidad

### Directorio de trabajo

La aplicación intenta utilizar su propia carpeta como directorio de trabajo. Si no puede escribir en ella, utiliza:

```text
%USERPROFILE%\Downloads\WuMgr
```

### Archivos principales

| Archivo o carpeta | Contenido |
|---|---|
| `wumgr.ini` | Preferencias generales de la aplicación |
| `Updates.ini` | Metadatos utilizados por algunos listados de la interfaz |
| `Updates\` | Descargas manuales y catálogo offline |
| `Updates\updates.ini` | Metadatos de actualizaciones descargadas |
| `Translation.ini` | Traducciones externas opcionales |
| `wsusscn2.cab` | Catálogo offline de Microsoft |
| `CHANGELOG.md` | Historial detallado de versiones |
| `%TEMP%\WinSlimUpdate\OTA_<identificador>\` | ZIP y extracción temporal de una OTA; se eliminan al terminar el instalador o al abortar por error |

### Registros de WinGet

WinGet mantiene sus registros normalmente bajo:

```text
%LOCALAPPDATA%\Packages\Microsoft.DesktopAppInstaller_8wekyb3d8bbwe\LocalState\DiagOutputDir
```

WinSlim Update lee el registro reciente relacionado con la operación para mostrarlo en el diagnóstico; no lo sube a ningún servidor propio.

### Privacidad

El proyecto no incluye telemetría propia, cuentas de usuario ni un backend de WinSlim Update. La información se procesa localmente. Las búsquedas y descargas sí establecen las conexiones normales necesarias con Microsoft, las fuentes de WinGet, los servidores de los fabricantes y, para WinSlim OTAs, con GitHub: el manifiesto en raw.githubusercontent.com, la API de releases como respaldo y las descargas de github.com.

Consulta también [PRIVACY_POLICY.md](PRIVACY_POLICY.md).

---

## Estructura del código

Para mantenimiento asistido por IA: [entrada breve](AGENTS.md) y [mapa de módulos, flujos y dependencias](docs/AI_MAP.md). Permiten localizar la parte relevante sin releer todo el código.

El código compilable y sus documentos complementarios se encuentran bajo `Source`:

```text
Source/
├── wumgr.sln
├── build-release.ps1
├── README.md
├── DOCUMENTACION.md
├── CHANGELOG.md
├── LICENSE
├── PRIVACY_POLICY.md
├── THIRD_PARTY_NOTICES.md
├── Tools/
│   └── Defender Update/          # Recursos heredados, sin menú visible
└── wumgr/
    ├── Program.cs                # Entrada, UAC, instancia única y directorios
    ├── WuMgr.cs                  # Coordinación principal de la ventana
    ├── WuMgr.Designer.cs         # Controles WinForms heredados
    ├── ModernUi.cs               # Composición y estilo de la interfaz moderna
    ├── WuAgent.cs                # Motor de Windows Update Agent
    ├── MsUpdate.cs               # Modelo de actualización del sistema
    ├── UpdateDownloader.cs       # Descarga manual
    ├── UpdateInstaller.cs        # Instalación manual
    ├── UpdateErrors.cs           # Descripciones de errores de Windows Update
    ├── GPO.cs                    # Directivas, Store, controladores y servicios
    ├── PackageUpdates.cs         # Página y flujo de paquetes
    ├── PackageUpdateErrorDialog.cs
    ├── OtaUpdates.cs             # Detección, presentación y aplicación de WinSlim OTAs
    ├── Common/
    │   ├── WinGetPackageManager.cs
    │   ├── ModernUpdateList.cs
    │   ├── AppLog.cs
    │   ├── PipeIPC.cs
    │   ├── ServiceHelper.cs
    │   └── ...
    ├── lib/
    │   ├── Interop.WUApiLib.dll
    │   └── Interop.TaskScheduler.dll
    ├── res/                      # Recursos gráficos de Icons8
    ├── app.manifest
    ├── App.config
    └── wumgr.csproj
```

### Módulos clave

| Archivo | Responsabilidad |
|---|---|
| `Program.cs` | Inicio, elevación, configuración INI, instancia única y ejecución de la ventana |
| `WuMgr.cs` | Estado principal, operaciones del sistema, configuración y eventos |
| `ModernUi.cs` | Diseño oscuro, navegación, tarjetas, barra superior y adaptación visual |
| `ModernUpdateList.cs` | Listado personalizado de actualizaciones y paquetes |
| `WuAgent.cs` | Integración COM con Windows Update Agent y control de `wuauserv` |
| `GPO.cs` | Escritura y lectura de directivas y servicios relacionados |
| `PackageUpdates.cs` | Presentación, selección, filtrado y actualización secuencial de paquetes |
| `WinGetPackageManager.cs` | Ejecución de WinGet, análisis de tablas, códigos y registros |
| `PackageUpdateErrorDialog.cs` | Modal de diagnóstico, copia y reintento |
| `OtaUpdates.cs` | Registro de disponibilidad, manifiesto OTA con respaldo en la API de GitHub, caché local, comparación de tags, verificación del ZIP y aplicación segura de OTAs |

---

## Compilación

### Requisitos

- Windows 10 u 11.
- Visual Studio o Visual Studio Build Tools.
- Carga de trabajo de desarrollo de escritorio con .NET.
- .NET Framework 4.6.1 Developer Pack o Targeting Pack.
- Símbolo del sistema para utilizar `Compilar.cmd` o PowerShell para el script auxiliar.

### Visual Studio

1. Abre `wumgr.sln`.
2. Selecciona `Release` y `Any CPU`.
3. Ejecuta **Recompilar solución**.
4. Recoge el resultado de `wumgr\bin\Release`.

### Compilador interactivo recomendado

Desde la raíz del repositorio, ejecuta:

```bat
Compilar.cmd
```

El compilador muestra la versión actual de archivo y pregunta si deseas cambiarla. Acepta versiones `X.Y.Z` o `X.Y.Z.W`, actualiza `AssemblyVersion` y `AssemblyFileVersion`, localiza MSBuild, recompila en modo Release y copia el ejecutable, el archivo de configuración y los símbolos disponibles a `Release`.

### PowerShell (alternativa)

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Source\build-release.ps1 -Configuration Release
```

Ambos scripts usan el MSBuild moderno de Visual Studio. Si falta, descargan el instalador oficial de Build Tools y verifican su firma de Microsoft antes de ejecutarlo (puede requerir UAC). Si faltan las referencias de .NET Framework 4.6.1, descargan el paquete oficial Microsoft.NETFramework.ReferenceAssemblies.net461 1.0.3 a Source/.build-deps; no cambian el framework de la aplicación. Las DLL COM están incluidas en el repositorio y se comprueba su presencia. Usa -NoInstall para impedir descargas e instalaciones y -CopyToRelease para copiar todos los archivos necesarios a Release.

### Salida

```text
wumgr\bin\Release\WinSlimUpdate.exe
```

Para distribuir una compilación, conserva junto al ejecutable su archivo `.config` y las bibliotecas de interoperabilidad generadas en la carpeta Release.

> [!TIP]
> Si MSBuild advierte que no encuentra los ensamblados de referencia de .NET Framework 4.6.1, instala el Developer Pack correspondiente. Compilar contra la GAC puede funcionar, pero no garantiza exactamente el mismo conjunto de referencias del framework de destino.

---

## Opciones de línea de comandos

Estas opciones proceden del flujo heredado de WuMgr.

| Opción | Función |
|---|---|
| `-tray` | Inicia en el área de notificación |
| `-update` | Busca actualizaciones al arrancar |
| `-console` | Muestra la consola de diagnóstico |
| `-help` | Muestra la ayuda disponible |
| `-onclose <comando>` | Ejecuta un comando al cerrar; opción avanzada que hereda el contexto elevado |

> [!WARNING]
> No utilices `-onclose` con comandos que no controles. La aplicación se ejecuta como administrador y el comando hereda ese contexto.

El código también contiene argumentos internos de vista previa usados para revisar la interfaz durante el desarrollo; no forman parte de la interfaz pública soportada.

---

## Limitaciones conocidas

- WinGet debe estar instalado y registrado para el usuario mediante **Instalador de aplicación**.
- Algunos paquetes de ámbito exclusivamente personal rechazan la ejecución desde un proceso administrador.
- Los instaladores EXE pueden devolver códigos privados del fabricante sin significado estándar.
- La calidad del diagnóstico depende de la salida o los registros que publique cada instalador.
- Una actualización puede desaparecer o dejar de ser aplicable entre la búsqueda y la instalación.
- Las directivas de Windows no se respetan de forma idéntica en todas las ediciones y compilaciones.
- El catálogo offline solo representa la información incluida por Microsoft en `wsusscn2.cab`.
- El proyecto utiliza .NET Framework 4.6.1 por compatibilidad con la base heredada.
- Las WinSlim OTAs dependen de que `OTAManifestVersion` sea un `REG_SZ` válido y de que GitHub esté accesible; sin acceso se muestra la última consulta guardada.
- Solo se reconocen releases estables con tags `WS11OTA_X.Y.Z` y al menos un recurso ZIP para poder aplicarlas.

---

## Historial reciente

### 3.0.8

- Nueva categoría independiente **WINSLIM OTAS**, visible solo en instalaciones con un manifiesto OTA válido.
- Consulta y comparación numérica de releases de GitHub posteriores a la versión instalada.
- Descarga, extracción segura, ejecución de `Install_Update.exe` y limpieza automática del paquete OTA.
- Barra de herramientas contextual para filtrar, buscar, marcar y aplicar actualizaciones de Windows.
- Eliminación inmediata de las actualizaciones manuales completadas de la lista de pendientes.
- Botones oscuros unificados, contornos redondeados y corrección del estado hover retenido.
- Nuevo `Compilar.cmd` interactivo para cambiar la versión y generar una compilación Release.

### 3.0.3

- Menú simplificado a **Acerca de** y **Salir**.
- Activación interna y espera del servicio Windows Update.
- Eliminación de rutas que permitían deshabilitar `wuauserv` desde WinSlim Update.

### 3.0.2

- Retirada de la opción heredada y confusa **Actualizar herramientas**.

### 3.0.1

- UAC obligatorio desde el manifiesto.
- Modal de errores de paquetes.
- Traducción de códigos WinGet, Win32 y MSI.
- Lectura de registros de WinGet e instaladores.
- Diagnóstico específico de incompatibilidad de Docker Desktop.

### 3.0.0

- Nuevo apartado **Actualizaciones de paquetes**.
- Detección y actualización de aplicaciones mediante WinGet.
- Selección, filtrado, agrupación y ordenación de paquetes.
- Integración claramente separada de Windows Update.

El historial completo está disponible en [CHANGELOG.md](CHANGELOG.md).

---

## Créditos y licencias

### WinSlim Update

- Dirección del proyecto: **Christian Luis González — WinSlim Team Project Leader**.
- Licencia del proyecto derivado: **GNU General Public License v3**.

### WuMgr

- Proyecto original de **David Xanatos**.
- Base del motor de Windows Update y de parte de la estructura histórica.
- Distribuido bajo GNU GPL v3.

### UniGetUI

- Proyecto de **Martí Climent**.
- Referencia y código adaptado para el flujo de consulta y actualización mediante WinGet.
- Distribuido bajo licencia MIT.

### Recursos gráficos

- Iconos originales procedentes de **Icons8**, según el aviso conservado en `wumgr/res/icons8.txt`.

Consulta los textos completos:

- [LICENSE](LICENSE)
- [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)
- [PRIVACY_POLICY.md](PRIVACY_POLICY.md)

---

<p align="center"><strong>WinSlim Update — actualizaciones visibles, separadas y bajo tu control.</strong></p>
