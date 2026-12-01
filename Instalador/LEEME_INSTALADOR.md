# Instalador de Sistema ERP (candidato)

Esta carpeta contiene la **receta para construir el instalador** de Sistema ERP.
Estado: **instalador candidato (K20). No esta validado**; la validacion es K21 (entorno limpio) y K28 (version final).

## Que hay aqui

| Archivo | Para que sirve |
|---|---|
| `construir_instalador.ps1` | Script que publica el programa y crea el instalador, todo en un paso |
| `SistemaERP.iss` | Instrucciones para Inno Setup (que copiar, donde instalar, accesos directos) |
| `LEEME_INSTALADOR.md` | Este archivo |

Las carpetas `publicado/` y `salida/` se generan solas y **no se suben a Git** (estan en `.gitignore`).

## Requisitos para construirlo (en tu computadora)

- Windows 10/11 de 64 bits
- .NET SDK 10 (`dotnet --version` debe mostrar 10.x)
- Git
- Inno Setup 6 o 7 (gratis): https://jrsoftware.org/isdl.php

## Como construirlo

1. Abre PowerShell en la carpeta del proyecto (donde esta `Sistema_ERP.csproj`).
2. Ejecuta:

```
powershell -ExecutionPolicy Bypass -File .\Instalador\construir_instalador.ps1
```

Para otra version: agrega `-Version 1.0.1`.

3. Al terminar, el instalador queda en `Instalador\salida\SistemaERP_Setup_<version>.exe`
   junto a `VERSION.txt` con la version, el commit de Git, la fecha y la huella SHA256.

El script verifica antes de crear el instalador que **no haya contrasenas** escritas en los archivos publicados.
Si las encuentra, se detiene.

## Version identificada

El instalador lleva la version en el nombre y en `VERSION.txt` junto al commit de Git del que salio.
Si hay cambios sin guardar en Git, el script avisa: en ese caso el instalador no corresponde exactamente al commit.

## Que incluye el paquete

- El programa publicado para Windows x64 con .NET incluido (`--self-contained`), por lo que
  **no hace falta instalar .NET** en la computadora destino.
- Los scripts de esquema, triggers y migraciones integrados en el ejecutable para preparar SQL Server.
- El proyecto de R, el script de análisis y sus CSV de entrada. R y RStudio se instalan por separado.
- No instala SQL Server ni distribuye una copia de la base de datos.
- No incluye contrasenas ni cadenas de conexion con secretos.

## Prerrequisitos para instalarlo

- Windows 10/11 de 64 bits.
- Acceso a un SQL Server (servidor, instancia y base de datos).
- Para generar gráficos: R y los paquetes `tidyverse`, `rpart` y `ranger`. El script intenta instalar los paquetes faltantes desde CRAN; esa primera ejecución necesita conexión a Internet y puede superar el límite de dos minutos. RStudio es opcional y se utiliza con **Abrir en RStudio**.

## Base de datos

En el primer arranque, la aplicación permite configurar y probar la conexión a SQL Server y guarda la configuración cifrada en el perfil de Windows. Prepara el esquema y los triggers faltantes en una base vacía o ERP 3FN reconocida; si la base no existe, la cuenta de conexión necesita permiso para crearla. Consulta el `README.md` del proyecto para los permisos y las opciones de conexión.

La publicación excluye `connection.local.txt`. Los PNG del análisis se guardan en `%LOCALAPPDATA%\Sistema_ERP\GraficosR`, fuera de Archivos de programa. Los gráficos utilizan los CSV incluidos, no consultas en tiempo real a SQL Server.

## Puntos a revisar en la validacion (K21 / K28)

- Que el programa abra en una computadora limpia (sin Visual Studio ni .NET instalado).
- Que la configuración y los gráficos se guarden en el perfil del usuario sin elevar permisos al ejecutar el programa desde `Archivos de programa`.
- Que el desinstalador quite el programa y los accesos directos.
