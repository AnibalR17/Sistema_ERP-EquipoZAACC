# Albor

Gestión de ventas, compras e inventario.

## Versión 1.3.2a

- Resalta en naranja la cantidad modificable del DGV de traspasos al crear o editar solicitudes pendientes, también al seleccionar la fila y en los temas claro y oscuro.
- La ayuda de la celda indica que la cantidad debe ser un entero positivo y no superar las existencias disponibles en origen.
- Conserva los mensajes de error de traspasos en el MessageBox de Windows y el resaltado de cantidades de Punto de venta y Compras.
- El instalador **Albor_Setup_1.3.2a.exe** incluye .NET 10 para Windows x64 y actualiza las instalaciones anteriores. El nombre visible es **1.3.2a** y la versión binaria de Windows es **1.3.2.0**. Descarga en [GitHub Releases](https://github.com/AnibalR17/Sistema_ERP-EquipoZAACC/releases/tag/v1.3.2a).

## Versión 1.3.1

- Resalta en naranja las cantidades modificables de Punto de venta y Compras, incluso al seleccionar la fila, con colores adaptados a ambos temas. Compras conserva la edición desde el editor superior y Actualizar línea.
- Muestra los errores de traspasos únicamente en el MessageBox de Windows, con icono de error, botón Aceptar y sonido del sistema, sin el formulario personalizado ni otra etiqueta de error.
- Vincula el MessageBox a la ventana que produjo el error y permite corregir cantidades y precios sin duplicar avisos al cambiar el foco.
- Verifica cantidades cero, negativas, vacías, fraccionarias y fuera de rango, falta de existencias y exceso de cantidad. La suite de formularios incluye 978 comprobaciones aprobadas.
- El instalador **Albor_Setup_1.3.1.exe** se genera en `Instalador/salida/`, incluye .NET 10 para Windows x64 y conserva la identidad para actualizar versiones anteriores. La versión binaria es **1.3.1.0**. Descarga en [GitHub Releases](https://github.com/AnibalR17/Sistema_ERP-EquipoZAACC/releases/tag/v1.3.1).

## Versión 1.3.0.0

- Corrige la ortografía de formularios, etiquetas y mensajes.
- Rechaza traspasos con cantidades cero, negativas o superiores al saldo disponible en la tienda de origen, considerando las reservas y comprobando el inventario al guardar y editar.
- Valida celdas vacías antes de convertirlas a números y presenta los errores en rojo con señal sonora y recuperación del aviso al corregir el dato.
- Exporta el catálogo a PDF con logo, información general al principio, tabla de productos y páginas numeradas.
- El instalador **Albor_Setup_1.3.0.0.exe** incluye los cambios actuales y .NET 10 para Windows x64; conserva la identidad para actualizar versiones anteriores. Descarga en [GitHub Releases](https://github.com/AnibalR17/Sistema_ERP-EquipoZAACC/releases/tag/v1.3.0.0). La construcción local se guarda en `Instalador/salida/`.

## Versión 1.2.2

- Integra la rama `procedimientos` y agrupa las validaciones en nueve archivos por dominio funcional.
- Retira tres envoltorios de validación y un alias redundante, actualizando sus consumidores y pruebas y conservando las condiciones y los mensajes de error.
- Corrige la codificación y las referencias de la documentación de validaciones.
- El instalador **Albor_Setup_1.2.2.exe** instala **Albor.exe 1.2.2** para Windows x64 con .NET 10 incluido. Se genera localmente en `Instalador/salida/` y conserva la identidad de instalación para actualizar las versiones anteriores.

## Versión 1.2.1

- Agrega **Abrir carpeta de gráficos** en la ventana de gráficos de R para abrir `%LOCALAPPDATA%\Sistema_ERP\GraficosR` en el Explorador de archivos.
- Crea la carpeta de destino si todavía no existe y muestra un mensaje si no puede abrirse.
- El instalador **Albor_Setup_1.2.1.exe** instala **Albor.exe 1.2.1** para Windows x64 con .NET 10 incluido. Descargas en [GitHub Releases](https://github.com/AnibalR17/Sistema_ERP-EquipoZAACC/releases/tag/v1.2.1).

## Versión 1.2.0

- Migra las operaciones del programa a **230 procedimientos almacenados**. El código C# de aplicación utiliza llamadas parametrizadas con `CommandType.StoredProcedure`.
- Integra los procedimientos de `consultas2.sql` y los adicionales para ventas, compras, inventario, traspasos, acceso, permisos, auditoría y búsqueda global.
- Instala los procedimientos al preparar la base, comprueba su versión y repara los que falten. Las migraciones y los diagnósticos se distribuyen como recursos SQL del ejecutable.
- Conserva las validaciones y transacciones e incluye verificación del código y pruebas de integración en bases temporales.
- El instalador **Albor_Setup_1.2.0.exe** instala **Albor.exe 1.2.0** para Windows x64 con .NET 10 incluido. Descargas en [GitHub Releases](https://github.com/AnibalR17/Sistema_ERP-EquipoZAACC/releases/tag/v1.2.0).

## Versión 1.1.1

- Corrige el error `Parameter is not valid` del DataGridView al cargar inventario y validación de traspasos. El token binario `version_fila` permanece en los datos internos y no genera una columna de imagen.
- Conserva el token de concurrencia y admite los productos que aún no tienen un registro de inventario, cuya versión es nula.
- El instalador **Albor_Setup_1.1.1.exe** instala **Albor.exe 1.1.1**, con la identidad y los temas de Albor.

## Versión 1.1.0

- El programa se compila como **Albor.exe**, con producto y título **Albor**, versión **1.1.0** y el icono de la marca integrado.
- La identidad incluye el logo A azul con sol naranja y las paletas clara y oscura en blanco, azul y naranja.
- Las tablas comparten colores de cabeceras, filas alternas, selección y edición; conservan el tema al cargar o recargar datos. Las filas de error también se adaptan al modo oscuro.
- El instalador para Windows x64 se genera como **Albor_Setup_1.1.0.exe**. La receta local `Instalador/construir_instalador.ps1 -Version 1.1.0` guarda el commit, los datos de identidad y la huella SHA256 junto al instalador.

`Sistema_ERP.csproj` conserva el nombre del proyecto y los namespaces existentes para mantener sus referencias. `AssemblyName` define el ejecutable Albor y `Version` fija la versión predeterminada de compilación.


## Organizacion del proyecto

```text
Formularios/
  Acceso/          Inicio de sesion
  Principal/       Ventana MDI y navegacion compartida
  Productos/       Catalogo, productos, carga masiva y nuevo producto
  Proveedores/     Gestion de proveedores
  Compras/         Registro de compras
  Inventario/      Inventario, traspasos y validacion
  Ventas/          Punto de venta, apartados y devoluciones
  Administracion/  Usuarios, permisos, directorio, tiendas y auditoria
  Dialogos/        Confirmacion de venta y notificaciones
  Base/            Clases compartidas de pantallas y dialogos
Clases/            Modelos, tipos de dominio y operaciones compartidas
Datos/             Conexion y acceso a SQL Server
Presentacion/      Estilos y utilidades compartidas de interfaz
Controles/         Controles visuales reutilizables
Program.cs         Punto de entrada
```

Cada formulario conserva juntos sus archivos `.cs`, `.Designer.cs` y `.resx`, cuando existen. Los archivos `.Presentacion.cs` contienen la configuracion visual de esa misma clase y aparecen anidados bajo el formulario en Visual Studio. Los estilos compartidos se encuentran en `Presentacion/`.

Los namespaces originales (`Sistema_ERP`, `Sistema_ERP.Vistas` y `LoginERP`) se mantienen para conservar las referencias existentes. Al agregar o mover archivos del disenador, actualice las rutas y las relaciones `DependentUpon` en `Sistema_ERP.csproj`.

`connection.local.txt` permanece en la raiz y se copia al directorio de salida. No debe incluirse en Git.

## Acceso mediante procedimientos almacenados

Las operaciones del programa utilizan procedimientos almacenados con parámetros y `CommandType.StoredProcedure`. `Datos/Procedimientos.cs` centraliza la creación de comandos y admite únicamente nombres `dbo.usp_*`. Ventas, compras, inventario, traspasos, catálogos, directorio, permisos, acceso, passkeys, auditoría y búsqueda global conservan sus validaciones y transacciones.

- `Datos/Migraciones/007_catalogos_procedimientos.sql` integra los 32 procedimientos de `consultas2.sql`.
- `Datos/Migraciones/008_operaciones_procedimientos.sql` completa las demás operaciones y la verificación de los 230 procedimientos requeridos.

El inicio del ERP instala ambas migraciones en una transacción sobre la base configurada y repara procedimientos faltantes. Las instalaciones nuevas también los incluyen. Los scripts de esquema y los diagnósticos anteriores a la instalación están en recursos `.sql`; la preparación los ejecuta con el procedimiento del sistema `sys.sp_executesql` desde `Datos/ScriptsBaseDatos.cs`.

`SISTEMA_ERP_CONNECTION_STRING` tiene prioridad sobre la configuración protegida de Windows y `connection.local.txt`, lo que permite ejecutar las pruebas en bases temporales sin modificar la conexión guardada.

Verificación del código y de las referencias a procedimientos:

```powershell
dotnet run --project Pruebas/Procedimientos.Verificacion -- .
```

Pruebas de los flujos con SQL Server, CRUD, concurrencia, acceso, preparación automática y observación de comandos:

```powershell
dotnet run --project Pruebas/FlujoVentas.Integracion -- --solo-bd
```

La suite crea y elimina bases temporales. Sus consultas de preparación y comprobación pertenecen al proyecto de pruebas, excluido del ejecutable Albor.

Las validaciones de captura y negocio se organizan por acción en [`Clases/Validaciones`](Clases/Validaciones/README.md). Formularios, modelos y acceso a datos delegan en las mismas clases; los formularios presentan errores y enfocan campos, y los repositorios comprueban los valores actuales dentro de las transacciones. Consulte el mapa de acciones, la separación de responsabilidades y los comandos de prueba en esa guía.

Los campos, constantes, parámetros ordinarios y variables locales usan **camelCase**, sin guion bajo inicial y con acrónimos integrados como palabras (`idEditando`, `tablaPrevia`, `maximoImporte`, `versionSql`). `.editorconfig` define la regla para campos y variables locales. Los tipos, métodos, propiedades y parámetros posicionales de records que definen propiedades conservan PascalCase, siguiendo los contratos de C#. Los nombres de columnas SQL, recursos y enlaces de datos se conservan como identificadores de esos contratos.

## Acceso por roles y permisos

Para una base existente, **Roles → Pantallas y presets…** prepara automáticamente los permisos base que falten al abrirse con permiso para gestionar seguridad. También puede ejecutarse `Datos/Migraciones/005_permisos_contenido.sql`. Las bases nuevas incluyen el catálogo en el esquema. La preparación conserva las asignaciones y no otorga privilegios automáticamente.

Desde **Usuarios, roles y permisos**, una cuenta con el rol activo `ADMINISTRADOR` puede asignar a cada rol los permisos `MODULO.CONSULTAR` y `MODULO.GESTIONAR`. Gestionar requiere también consultar. Las cuentas sin permisos solo ven Inicio sin información de negocio. El menú, las acciones, el resumen y las consultas de datos aplican esas asignaciones; el administrador conserva acceso total. El alcance es por módulo, abarcando sus tiendas. Consultar [verificación y alcance de la autorización](Datos/Autorizacion-verificacion.md).

En **Roles → Pantallas y presets…**, selecciona cada pantalla por su nombre y marca `CONSULTAR` para abrirla o `GESTIONAR` para modificar y operar. El detalle indica qué incluye cada módulo; gestionar agrega la consulta y quitar la consulta retira la gestión. Puedes aplicar un preset y luego ajustar sus pantallas:

| Preset | Acceso inicial |
| --- | --- |
| Administrador | Consulta y gestión de las 12 pantallas / módulos. |
| Cajero | Gestiona ventas, apartados y devoluciones; consulta productos e inventario. |
| Gerente | Consulta y gestión de los 10 módulos operativos, incluida la validación de traspasos y el directorio. |
| Analista de datos | Consulta ventas, compras, inventario, productos, proveedores, traspasos, validación, apartados y devoluciones, con sus exportaciones disponibles. |

**Aplicar preset** reemplaza la selección completa sin guardar. **Aceptar** lleva los permisos al formulario; **Guardar** o **Actualizar** los conserva. Para configurar un rol existente, selecciona su fila primero. Para crear otro, pulsa **Nuevo**; al aceptar un preset se completan los campos vacíos y se propone un código disponible, incluso si ya existe un rol con ese código base. El preset Administrador propone `ADMIN_PERSONALIZADO`, que admite restricciones; el código reservado `ADMINISTRADOR` conserva siempre acceso total. Los presets no reactivan permisos ni conceden acciones desconocidas; si faltan permisos activos se informa la selección incompleta.

En **Usuarios**, elige un rol en el desplegable y pulsa **Agregar**. La lista conserva todos los roles asignados; selecciona uno y pulsa **Quitar** para retirarlo. En **Generar permisos…** puedes ajustar los mismos roles y consultar las pantallas que aportan. **Aceptar** aplica la selección al formulario; **Guardar** o **Actualizar** la conserva junto con el usuario. **Cancelar** conserva la selección anterior. Los roles inactivos ya asignados se conservan y pueden retirarse, pero no agregarse; no conceden permisos. `ADMINISTRADOR` muestra acceso total. La asignación requiere permiso para gestionar seguridad. Los permisos de varios roles se suman: para restringir una cuenta, retira los otros roles que concedan ese acceso.

En **Pantallas y presets…**, **Seleccionar módulo** incluye todos los permisos activos del módulo mostrado y **Quitar del módulo** retira solamente los de ese módulo. **Quitar todos** vacía la selección completa para empezar sin accesos.

## Códigos de barras y etiquetas

En **Catálogo → Nuevo producto**, se propone un código interno; **Generar código** permite crear otro. También puedes escanear el código del fabricante en ese campo. El código se guarda con el producto y debe ser único, incluso entre productos inactivos. Se conservan los ceros iniciales y los códigos existentes.

En el catálogo, enfoca **Escanear o escribir código** y lee con un lector USB en modo teclado configurado para terminar con **Enter**. La lectura localiza únicamente el código completo entre los productos cargados; puedes incluir inactivos con la casilla correspondiente. Selecciona un producto activo y pulsa **Imprimir etiquetas** para previsualizar e imprimir su nombre, precio y código. La impresión usa **Code 128** mediante [ZXing.Net](https://www.nuget.org/packages/ZXing.Net/0.16.11), admite códigos ASCII imprimibles de hasta 50 caracteres y conserva las barras y sus márgenes en blanco.

En **Ventas**, **F8** enfoca el lector. Cada código seguido de **Enter** agrega **una unidad**, aunque el selector manual de cantidad indique otra cifra o la búsqueda oculte ese producto. Las lecturas repetidas acumulan unidades y conservan la tasa ISV de la línea; los códigos desconocidos y las cantidades que superan el disponible no modifican la venta. La factura vuelve a comprobar precios y existencias en la base de datos. La impresión de etiquetas se realiza desde el catálogo de productos.

La columna **Cantidad** del carrito se puede editar directamente. Haz clic en la celda, escribe un entero positivo y pulsa **Enter**; el subtotal, el ISV, el total y el cambio se recalculan al aplicar la edición. Se rechazan cantidades que superen el stock disponible. **Escape** cancela la edición y conserva el valor anterior. El escaneo y la emisión de la factura aplican primero cualquier edición pendiente válida.

Configura el lector para **Code 128**, distribución de teclado de Windows y terminación **Enter**, sin prefijos adicionales. Para probar sin hardware, escribe el código y pulsa Enter. La prueba `dotnet run --project Pruebas/FlujoVentas.Integracion -- --codigos-barras` comprueba generación, decodificación de imágenes, lecturas y existencias sin SQL. Para el uso físico, selecciona la impresora y revisa una etiqueta con el lector antes de imprimir un lote.

## Busqueda global

La barra superior del MDI permite buscar en todos los módulos autorizados: nombres, códigos, contactos y números de documentos. Escribe dos caracteres o más; **Enter** busca inmediatamente, **Ctrl+K** enfoca la barra y **Escape** limpia la búsqueda. Los resultados permiten consultar detalles de solo lectura o abrir su módulo. El selector de tienda filtra los documentos y las existencias; los catálogos compartidos conservan su alcance. Ver [búsqueda global y verificación](Datos/BusquedaGlobal-verificacion.md).

## Conexion a la base de datos

Al iniciar, el sistema muestra una pantalla para configurar el servidor o instancia, la base de datos y el método de autenticación. La cadena se prueba y se guarda cifrada con DPAPI en el perfil de Windows actual. Después se solicita el usuario y la contraseña propios del ERP.

Para desarrollo también se admite `SISTEMA_ERP_CONNECTION_STRING` o `connection.local.txt`. La configuración guardada desde la pantalla tiene prioridad; luego se consulta la variable de entorno y finalmente el archivo local heredado. No incluya credenciales en archivos versionados.

En Inicio, **Abrir gráficos en R** ejecuta automáticamente `SegundoAvance.R` mediante `Rscript.exe` y muestra los dos gráficos en una ventana del ERP. Utiliza los archivos `Ventas_limpias.csv` y `Compras_Limpias.csv` de `ProyectoSegundoAvance`, junto al ejecutable; no consulta la base de datos ni actualiza esos CSV. El proyecto de R y sus entradas se incluyen al compilar o publicar, sin depender de una ruta personal. Requiere R y los paquetes `tidyverse`, `rpart` y `ranger`; el script instala solo los paquetes faltantes desde CRAN. Se busca R en `R_HOME`, las carpetas habituales de instalación y el `PATH` de Windows.

Los PNG se generan en una carpeta temporal y se guardan en `%LOCALAPPDATA%\Sistema_ERP\GraficosR` solo cuando el script termina correctamente y produce ambos gráficos. Esta ubicación permite usarlos sin permisos de administrador cuando el ERP está instalado en Archivos de programa. **Abrir carpeta de gráficos** abre ese destino en el Explorador de archivos y crea la carpeta si todavía no existe. **Generar de nuevo** repite el análisis; **Cerrar** cancela una ejecución pendiente. La ejecución tiene un límite de dos minutos y los errores de R se muestran en pantalla. **Abrir en RStudio** conserva el acceso al archivo `ProyectoSegundoAvance.Rproj`.

Descarga el instalador para Windows x64 desde [GitHub Releases](https://github.com/AnibalR17/Sistema_ERP-EquipoZAACC/releases). Incluye .NET 10 y comprueba las dependencias antes de instalar: detecta SQL Server local o permite indicar que se utilizará un servidor remoto. Los archivos del análisis en R se incluyen en el paquete; R y RStudio se instalan por separado.

La carpeta `Instalador/` se conserva solo de forma local y está excluida de Git. El ejecutable se publica como archivo adjunto del release.

Inicio muestra las ventas y compras confirmadas del dia y un grafico de los ultimos siete dias, filtrados por el selector de tienda de la cabecera. Las tarjetas abren los modulos correspondientes. El resumen se actualiza al regresar, al cambiar de tienda, con **Reiniciar** y cada minuto mientras Inicio esta visible. Consulte [Datos/Inicio-verificacion.md](Datos/Inicio-verificacion.md) para criterios y pruebas.

Todas las pantallas que consultan datos incluyen **Reiniciar** para recargarlos manualmente, también en sus pestañas y ventanas de detalle. La acción está disponible con permiso de consulta y vuelve a usar la autorización del módulo. En los editores de captura actualiza los catálogos; las ventanas de detalle consultan nuevamente el registro. Ver [alcance y pruebas de la recarga manual](Datos/RecargaManual-verificacion.md).

### Permisos para preparar la base

La pantalla verifica el acceso a SQL Server. Si la base indicada todavía no existe, la cuenta de conexión necesita permiso para crearla. Si la base existe, la cuenta debe poder conectarse a ella y tener los permisos requeridos para aplicar el esquema y las migraciones pendientes.

La opción **Confiar en un certificado local** está pensada para instancias de desarrollo con certificados autofirmados. En producción, utiliza un certificado válido del servidor.

Al iniciar, el programa prepara el esquema y los triggers faltantes en una base ERP vacia o 3FN reconocida. Los traspasos usan Base de Datos/Triggers2.sql; la base genera el historial y reserva inventario al aprobar. Consulte [Datos/Traspasos-verificacion.md](Datos/Traspasos-verificacion.md).

Aplicacion de escritorio desarrollada con C# y Windows Forms sobre .NET 10 para Windows.

## Pruebas

`dotnet run --project Pruebas/FlujoVentas.Integracion -c Release -- --validaciones-formularios` comprueba campos obligatorios, ceros, contactos, celdas vacías, cantidades y avisos de error en rojo con señal sonora. `--validacion-traspasos-bd` prueba disponibilidad, reservas, edición, rollback y flujo de traspasos en una base temporal de SQL Server. Ambas comprobaciones también se incluyen en las suites generales. Consultar [matriz, comandos y resultados de validación](Datos/ValidacionFormularios-verificacion.md).

`dotnet run --project Pruebas/FlujoVentas.Integracion -- --graficos-r` comprueba el login integrado sin SQL, ejecuta R con los CSV incluidos y verifica ambos PNG en el perfil del usuario, además de la cancelación sin sobrescribir resultados. Requiere R y sus paquetes instalados.

`dotnet run --project Pruebas/FlujoVentas.Integracion -- --sin-bd` verifica los formatos de precios, el selector de roles, los cambios de tema, el contraste, las preferencias de apariencia y la distribución de botones, etiquetas y campos sin conexión a SQL Server.

`dotnet run --project Pruebas/FlujoVentas.Integracion -- --temas` comprueba las tablas de 16 pantallas en modo claro y oscuro, incluidas pestañas ocultas, configuración posterior a la carga, recargas, columnas dinámicas, edición pendiente y filas de error de importación. Añade `--capturas` para guardar las vistas de una tabla en ambos temas en `capturas-temas`, dentro de la salida de las pruebas. No requiere SQL Server.

`dotnet run --project Pruebas/FlujoVentas.Integracion -- --inventario-tablas` verifica la carga, el formato y el dibujo de inventario y validación de traspasos con tokens binarios de concurrencia y versiones nulas, en ambos temas y sin SQL. Estas pantallas definen sus columnas de consulta antes de enlazar datos: `version_fila` permanece en los datos originales y no genera columnas de imagen en el DataGridView.

`dotnet run --project Pruebas/FlujoVentas.Integracion -- --disposicion` comprueba 14 pantallas con dos anchos de ventana y métricas simuladas de 100 %, 125 %, 150 % y 200 %. Añade `--rapida` para comprobar solo 900 px al 100 %, o `--capturas` para guardar imágenes de pantallas representativas en `capturas-disposicion` dentro de la salida de las pruebas. Estas comprobaciones no cambian la escala de Windows ni requieren SQL Server.

`dotnet run --project Pruebas/FlujoVentas.Integracion -- --cierre-sesion` verifica, sin SQL Server, el cierre por el botón y por la X con Compras en segundo plano. Las consultas pendientes permiten salir; una escritura en curso informa que debe terminar antes del cierre. Si el cierre se cancela, se conserva la sesión actual.

`dotnet run --project Pruebas/FlujoVentas.Integracion -- --validacion-ceros` verifica el rechazo de campos de texto formados únicamente por ceros, tanto en altas y actualizaciones como en la previsualización de Excel y los diálogos de motivo y cambio de contraseña, sin requerir SQL Server.

`dotnet run --project Pruebas/FlujoVentas.Integracion -- --validacion-contactos` comprueba el formato de los correos y el mínimo de tres letras en nombres, tanto al crear y actualizar registros como al previsualizar Excel, sin SQL Server.

`dotnet run --project Pruebas/FlujoVentas.Integracion` ejecuta también la integración completa. Requiere la conexión local configurada y permisos para crear una base temporal de pruebas, que se elimina al terminar.

## Validación de datos

Los nombres, códigos, datos de contacto, identificadores, números de factura, referencias de pago, motivos, observaciones, RTN, CAI y nuevas contraseñas rechazan valores compuestos solo por ceros. La comprobación también reconoce espacios y separadores habituales, como `0000-0000` o `(000) 000-0000`. Los mensajes indican el campo que debe corregirse y la carga masiva señala el error en cada fila. La validación se aplica antes de persistir los datos mediante `Clases/ValidacionDatos.cs`.

Se conservan los ceros iniciales de datos válidos, como `000123`. Los campos opcionales pueden permanecer vacíos y los valores numéricos conservan sus reglas de negocio: por ejemplo, el stock inicial, el mínimo de inventario y la tasa de un producto exento pueden ser cero. La consulta y el acceso a cuentas existentes siguen disponibles para corregir registros anteriores.

Los nombres de clientes, empleados, proveedores, contactos, productos, categorías, tiendas, usuarios y roles deben contener al menos tres letras. Se cuentan letras con acentos; los espacios, dígitos y signos no cuentan para el mínimo. Por ejemplo, `Ana`, `José` y `USB 2.0` son válidos; `Al` y `A12` requieren corrección. El contacto del proveedor continúa siendo opcional.

Los correos opcionales pueden quedar vacíos. Si se ingresan, deben ser una sola dirección con formato `usuario@dominio.com`, sin espacios internos, con usuario y dominio completos. Se admiten alias con `+`, subdominios y dominios internacionales. Se rechazan direcciones incompletas, puntos consecutivos, nombres de dominio mal formados y valores que excedan la longitud admitida por el campo. Los mismos criterios se aplican a clientes, proveedores y empleados.

## Estandar grafico

El estandar parte de `Formularios/Principal/Pagina_Central.Designer.cs` y `Formularios/Principal/Pagina_Central.cs`. Las variantes de captura, tablas y dialogos utilizadas por Configuracion y Directorio se documentan mas abajo para mantener coherencia entre pantallas.

### 1. Identidad visual

Interfaz de escritorio con blanco, azul cobalto y naranja amanecer; en modo oscuro utiliza superficies azul noche. Conserva tipografia Segoe UI, navegacion lateral y paneles con esquinas redondeadas. La jerarquia se establece mediante color, tamano, negrita y espaciado.

La marca es **Albor** y su lema es **Un nuevo día para tu negocio.** El símbolo combina una A azul con un sol naranja, como referencia al amanecer y al crecimiento del negocio. `Presentacion/IdentidadVisual.cs` presenta el logo y el nombre en el acceso, la configuración de conexión y la navegación principal. El símbolo PNG transparente (`Recursos/Marca/albor-simbolo.png`) y el icono ICO con siete tamaños (`Recursos/Marca/albor.ico`) están versionados para que el logo y los iconos se incorporen al ejecutable y a las ventanas al compilar un clon del repositorio.

Los demás archivos de `Recursos/`, incluidas las capturas, la paleta JSON y el prompt de generación, se conservan localmente y están excluidos de Git. Si los archivos de marca no están presentes, el programa también compila y muestra el nombre Albor con el icono estándar de Windows; las paletas se mantienen definidas en el código.

Las paletas clara y oscura se definen en `Presentacion/ProductoEstilo.cs`; `TemaAplicacion` las aplica al acceso, las pantallas MDI, sus controles dinamicos y los dialogos. `FormularioTematico` aplica el tema antes de mostrar cada ventana y `PestanasTematicas` adapta las cabeceras de las pestañas.

En **Configuración y auditoría → Apariencia**, selecciona **Albor claro (blanco, azul y naranja)** o **Albor oscuro (azul noche y naranja)** y pulsa **Aplicar tema**. Cambia las ventanas abiertas sin reiniciar ni perder la captura. La preferencia se guarda por usuario de Windows en `%LOCALAPPDATA%\Sistema_ERP\apariencia.json` y se recupera antes de mostrar el acceso. Si no existe o está dañada, se usa el tema claro. Si no se puede guardar, se conserva el tema anterior y se muestra un mensaje.

### 2. Paleta de colores

| Uso implementado | Claro | Oscuro |
| --- | --- | --- |
| Fondo principal | `#F4F7FC` | `#0E1726` |
| Tarjetas y botones secundarios | `#FFFFFF` | `#172338` |
| Navegación y barra superior | `#FFFFFF` | `#111D30` |
| Campos | `#FFFFFF` | `#1C2B43` |
| Texto principal | `#18263D` | `#F3F6FC` |
| Texto secundario | `#52627A` | `#A9B8CC` |
| Franja informativa y encabezados de tablas | `#EAF0FA` | `#21324D` |
| Acciones principales | `#2457D6` | `#3869DF` |
| Texto azul y enlaces | `#2457D6` | `#8DB5FF` |
| Acción principal al pasar el puntero | `#1D46AE` | `#2D59C2` |
| Naranja de marca e indicador de navegación seleccionada | `#F28A2E` | `#FFAB66` |
| Texto naranja | `#A6490B` | `#FFB875` |
| Fondo naranja suave | `#FFF0DF` | `#3B2B24` |
| Selección del menú y filas de tablas | `#E1EBFF` | `#263F66` |
| Texto de la selección | `#183C8A` | `#EAF2FF` |
| Bordes y separadores | `#BDCBDF` | `#49607F` |
| Fondo de botones deshabilitados | `#E5EBF5` | `#24324A` |
| Texto de botones deshabilitados | `#52627A` | `#A9B8CC` |

Las acciones principales usan texto blanco; el naranja identifica la marca y la navegación seleccionada. Para textos naranjas se usa `TextoNaranja`, que conserva contraste sobre los fondos claros y oscuros. Los mensajes de éxito y error mantienen sus colores semánticos verde y rojo.

`Presentacion/EstiloTablas.cs` mantiene una misma paleta para todos los DataGridView: fondo, separadores, cabeceras, filas alternas y selección. También la conserva cuando una pantalla configura colores durante la carga o recarga sus datos, sin cambiar formatos numéricos, alineación, selección ni edición pendiente. Las filas con errores de importación usan fondos y texto rojos adaptados a cada tema.

Los botones deshabilitados conservan `Enabled = false` y dibujan su texto con contraste en ambos temas para evitar el atenuado de WinForms. Al habilitarse recuperan el estilo del tema actual. `ColoresBoton` permite cambiar colores sin modificar las medidas del disenador.

Los controles nativos usan además el modo de color de Windows Forms cuando Windows lo admite. Las ventanas del sistema (por ejemplo, impresión y selección de archivos) conservan el estilo que ofrece Windows.

### 3. Tipografia

Familia: **Segoe UI**. Los tamanos declarados con `Font` estan en puntos (pt).

| Elemento | Tamano | Peso |
| --- | --- | --- |
| Titulo de pantalla: Inicio | 27 pt | Negrita |
| Valores de las tarjetas | 25 pt | Negrita |
| Letras de dias del grafico | 18 pt | Regular |
| Marca Albor | 16 pt | Negrita |
| Nombre de usuario | 14 pt | Negrita |
| Subtitulo, buscador y titulo del grafico | 12 pt | Regular |
| Texto general, navegacion y cuenta | 11 pt | Regular |
| Encabezados del menu e Inicio | 11 pt | Negrita |
| Titulos y detalles de las tarjetas | 10 pt | Regular |
| Rol del usuario | 9 pt | Regular |

Los textos se alinean principalmente a la izquierda y se centran verticalmente dentro de sus controles. Los botones de menu y notificaciones de la barra superior centran su simbolo.

### 4. Distribucion y medidas

Las medidas siguientes son valores de diseno de WinForms. La ventana utiliza `AutoScaleMode.Font`, por lo que el tamano visible puede variar con el escalado y la fuente.

Los botones de acción comparten una altura mínima de 44 y un ancho mínimo de 120 unidades a 96 DPI; el ancho aumenta según el texto. `DisposicionControles` adapta las filas a las fuentes, los márgenes y la altura nativa de los desplegables. Las barras de acciones pueden ocupar varias filas al reducir la ventana. La aplicación utiliza `PerMonitorV2` y vuelve a ajustar la distribución cuando cambia el DPI del monitor.

| Elemento | Medida base |
| --- | --- |
| Area cliente inicial | 1500 × 900 |
| Tamano minimo de ventana (`MinimumSize`) | 1050 × 720 |
| Ancho del menu lateral | 265 |
| Alto de la barra superior | 64 |
| Relleno del contenido: izquierda, arriba, derecha, abajo | 32, 34, 32, 36 |
| Fila de titulo y subtitulo | 86 de alto |
| Franja informativa | 42 de alto |
| Separacion despues de la franja | 20 |
| Fila de indicadores | 144 de alto |
| Distribucion de indicadores | 4 columnas, 25 % cada una |
| Separacion entre tarjetas | 20 |
| Margen inferior de las tarjetas | 20 |
| Desplazamiento horizontal del texto en tarjetas | 24 |
| Radio de tarjetas y panel del grafico | 30 |
| Radio de la franja informativa | 18 |

El menu se acopla a la izquierda; la barra superior, arriba; el contenido ocupa el area disponible. El grafico toma el espacio vertical restante. El bloque de usuario se ancla abajo a la izquierda.

La fila de tarjetas conserva cuatro columnas al reducir la ventana: no hay una distribucion alternativa para pantallas pequenas. El boton ☰ permite ocultar y mostrar el menu.

### 5. Componentes y estados

- **Navegacion lateral:** botones planos de 236 × 40, sin borde, fondo blanco y relleno izquierdo de 10. La pantalla actual se distingue con negrita, fondo `#DBEAFE` y texto `#1E3A8A`. Al pasar el puntero se aplica el mismo azul suave.
- **Grupos de navegacion:** Descubrir y Administracion, con encabezados en negrita.
- **Sesion:** nombre de usuario, rol en gris oscuro y boton Cerrar sesion de 216 × 38 con fondo blanco, texto azul y borde visible.
- **Barra superior:** boton ☰ de 36 × 30, buscador sin borde, nombre de cuenta con simbolo ⌄ y boton de notificaciones de 64 × 30 para mostrar campana y contador. Los botones de simbolos tienen borde de 1.
- **Buscador:** ancho ajustado al espacio disponible; texto de ayuda «Buscar en todo el ERP… (Ctrl+K)».
- **Franja informativa:** texto secundario, simbolo ℹ y relleno horizontal de 16 a la izquierda y 8 a la derecha.
- **Indicadores:** titulo gris, valor grande en negrita y detalle gris. El ejemplo monetario usa `L. 0.00`; no hay formateador monetario centralizado.
- **Grafico de Inicio:** ventas y compras confirmadas de los ultimos siete dias, con fechas, importes en lempiras, cuadricula y leyenda. Las ventas usan linea oscura continua y las compras una linea azul discontinua. Los valores se consultan en SQL Server para la tienda seleccionada o todas las tiendas.

Los simbolos son caracteres Unicode o emoji, no imagenes de una biblioteca de iconos. Su apariencia puede variar segun las fuentes disponibles.

### 6. Reglas para extender el diseno

Estas reglas se proponen a partir de los patrones existentes:

1. Usar Segoe UI y conservar la jerarquia tipografica descrita.
2. Mantener menu lateral, barra superior y margenes del contenido en las nuevas pantallas.
3. Usar blanco para superficies, gris oscuro para informacion secundaria y azul para acciones; reservar las negritas para titulos, valores y seleccion del menu.
4. Reutilizar radios de 30 en paneles principales y 18 en franjas informativas.
5. Mantener navegacion plana, texto a la izquierda y respuesta visual al pasar el puntero.
6. Declarar controles y propiedades editables en `InitializeComponent`, con sus campos en `.Designer.cs`; dejar comportamiento y dibujo personalizado en `.cs`.
7. Documentar cualquier nuevo color de estado, control o variante antes de extenderlo a otras pantallas.

### 7. Limites del estandar actual

- `Presentacion/ProductoEstilo.cs` concentra colores y botones compartidos. Las propiedades editables y los valores de distribucion se conservan en cada `.Designer.cs`.
- Las esquinas redondeadas y el grafico se dibujan durante la ejecucion y pueden no aparecer completos en el disenador.
- La implementacion no dibuja las sombras de la imagen de referencia.
- Las variantes de tablas, captura, dialogos, validacion y acciones principales se describen en la seccion 8. El tema oscuro se elige en Configuración → Apariencia.
- Las reglas visuales de esta sección acompañan los flujos implementados; la búsqueda global se describe en `Datos/BusquedaGlobal-verificacion.md`.

### 8. Variantes de captura y CRUD

- **Superficie:** fondo blanco, margenes de contenido de 32, 34, 32 y 36; el menu y el encabezado compartidos los aporta la ventana MDI. Configuracion y Directorio desplazan su contenido de forma independiente.
- **Captura:** campos distribuidos en tres columnas; etiquetas de 10 pt y entradas de 11 pt. Los campos obligatorios llevan `*`. El formulario cambia sus campos segun Clientes, Proveedores o Empleados.
- **Acciones:** Guardar, Actualizar, Desactivar, Reactivar y Nuevo. Botones planos de 110 x 44; la accion principal usa fondo `#1D4ED8` y texto blanco. Las acciones no disponibles usan fondo `#E2E8F0`, texto `#475569` y borde visible. Solo se habilitan las acciones aplicables al registro seleccionado.
- **Listados:** tabla de solo lectura dentro de un panel blanco de radio 30 y borde `#F7F7F7`, mediante `PanelDisenoInventario.ColorBorde`. Seleccion de una fila, encabezados de 10 pt en negrita y altura de filas de 42. Un buscador filtra el listado y una casilla permite incluir inactivos.
- **Pestanas:** Clientes, Proveedores y Empleados comparten la misma distribucion. La pestana seleccionada usa la variante principal de boton; no se duplica la navegacion MDI.
- **Estados:** exito `#006400` y error `#B22222`, centralizados en `ProductoEstilo.Exito` y `ProductoEstilo.Error`. Siempre se acompanan de un mensaje; el estado no depende solo del color.
- **Dialogos:** captura modal con Guardar y Cancelar; desactivacion con motivo obligatorio de hasta 300 caracteres, confirmacion explicita y Cancelar. El dialogo de motivo conserva el estilo sin bordes y esquinas redondeadas, mediante `DialogosMaqueta.Redondear`.

## Organizacion de los cambios de formularios

`ConfiguracionAuditoria`, `DirectorioRoles`, `AgregarDirectorio` y `MotivoDesactivacion` conservan sus controles, columnas y propiedades iniciales en `InitializeComponent`, dentro de `.Designer.cs`, con su `.resx` junto al formulario. Los eventos, validaciones y llamadas a datos permanecen en `.cs`. Las variantes de presentacion por tipo de registro y los ajustes visuales dinamicos se encuentran en `.Presentacion.cs`. Las relaciones `DependentUpon` del proyecto anidan estos archivos en Visual Studio.

`Datos/Conexion.cs` conserva el namespace `Sistema_ERP.Clases` para mantener las referencias existentes. `Datos/DirectorioDatos.cs` y `Datos/TiendaDatos.cs` contienen consultas y persistencia; `Clases/TipoDirectorio.cs` define los tipos del directorio. La construccion de formularios y sus eventos de carga comprueban el modo de diseno antes de consultar la base de datos o transformar la navegacion.

## Directorio y tiendas

En **Directorio y roles**, las pestanas Clientes, Proveedores y Empleados permiten crear, consultar, actualizar, desactivar y reactivar registros. Seleccionar una fila carga sus campos; **Nuevo** limpia la seleccion para crear otro registro. Los inactivos se muestran como solo lectura y pueden reactivarse. Se validan los campos obligatorios, las longitudes y el correo; SQL Server conserva las restricciones de unicidad de documentos, RTN y codigos.

En **Configuracion y auditoria**, el CRUD de tiendas usa el mismo flujo, con codigo y nombre obligatorios, direccion y telefono opcionales. Las tiendas activas alimentan el selector de empleados. Un empleado requiere codigo y tienda; no se permiten nuevas asignaciones a una tienda inactiva, pero se puede conservar una asignacion previa al editar sus otros datos. Registrar un empleado no crea una cuenta de usuario ni asigna roles de acceso.

## Compras y detalles

**Compras** abre una pantalla con las pestanas Captura e Historial dentro de la navegacion MDI. Selecciona proveedor y tienda activos, indica numero y fecha de factura y agrega productos activos con cantidad entera positiva y costo unitario positivo de hasta dos decimales. El costo de compra es independiente del precio de venta. Seleccionar una linea permite **Actualizar linea** o **Quitar linea**; los subtotales y el total se calculan automaticamente en lempiras. No se repiten productos ni se aceptan importes fuera de decimal(18,2). El esquema actual no contempla impuestos, descuentos ni pagos de compras.

**Guardar borrador** guarda cabecera y detalles en una sola transaccion sin mover inventario. Un borrador permite editar factura, fecha, observaciones y lineas; proveedor, tienda y autor se conservan segun los triggers. La factura admite 50 caracteres, las observaciones 500 y no puede repetirse el numero para un mismo proveedor, incluso si la compra anterior fue anulada. **Nuevo** limpia la captura y **Reiniciar** actualiza los catalogos e inicia otra captura; ambas acciones piden confirmacion si hay cambios pendientes.

**Confirmar compra** requiere un borrador guardado sin cambios pendientes, con proveedor, tienda y productos activos. Tras confirmar, los triggers registran las entradas COMPRA en inventario y el detalle queda de solo lectura. **Anular compra** requiere motivo de hasta 500 caracteres y confirmacion: un borrador no mueve inventario; una confirmada genera REVERSO de sus entradas. Si el stock disponible no alcanza para revertir sin afectar reservas, toda la anulacion se rechaza. No se eliminan documentos ni se editan compras confirmadas o anuladas.

En **Historial**, Consultar o Enter busca por numero, proveedor, tienda, observaciones o identificador, con filtro de estado y fechas de factura inclusivas (ultimos 30 dias por defecto). **Abrir detalle** o doble clic carga el documento completo, incluidos productos y referencias que luego fueron desactivados. Los costos guardados se conservan. Para resolver un conflicto, vuelve a consultar y abrir la compra; la aplicacion compara una huella SHA256 de cabecera y lineas bajo bloqueo transaccional porque Compra no tiene rowversion en el esquema proporcionado.

Las escrituras comprueban la sesion autenticada dentro de la transaccion y establecen SESSION_CONTEXT para movimientos y auditoria. El arranque instala los triggers faltantes en una base 3FN reconocida; las operaciones no duplican sus efectos. Los controles y columnas se declaran en `.Designer.cs`, los estilos compartidos se aplican desde `.Presentacion.cs` y la persistencia reside en `Datos/CompraDatos.cs`. La autorizacion granular por permiso y tienda sigue pendiente. Las comprobaciones locales y los casos SQL pendientes estan en [Datos/Compras-verificacion.md](Datos/Compras-verificacion.md).

## Inventario, movimientos y traspasos

**Inventario y movimientos** abre ahora su propia pantalla; **Compras** conserva una opcion independiente. Selecciona una tienda y pulsa Consultar o Enter en el buscador para actualizar. Existencias muestra productos, cantidades fisicas, reservas, disponibilidad y stock minimo, incluyendo productos activos sin saldo y productos inactivos que conservan inventario. Movimientos muestra el libro de esa tienda, filtrado por texto y fechas UTC (ultimos 30 dias por defecto). El intervalo de fechas solo afecta al historial; las existencias siempre son actuales.

Inventario permite consultar existencias y movimientos; no ofrece acciones para ingresar, retirar ni revertir unidades manualmente. Las entradas y salidas se registran desde Compras y Ventas, y los traspasos conservan su flujo documental entre tiendas. Seleccionar un producto activo de una tienda activa habilita **Guardar minimo**, que cambia exclusivamente el umbral de aviso de stock y no genera movimientos de unidades. El guardado verifica la version del saldo; ante cambios simultaneos hay que consultar otra vez.

La pestana Movimientos conserva el historial, incluidos los ajustes manuales anteriores. Los movimientos no se editan ni eliminan. Las correcciones de compras, ventas y traspasos se realizan desde sus respectivos documentos.

**Traspaso entre tiendas** crea solicitudes PENDIENTE con tiendas distintas, productos sin repetir, cantidades enteras positivas y precios de referencia. **Validacion de traspasos** consulta por estado, muestra detalle e historial, edita pendientes, aprueba, rechaza, cancela, envia y confirma recepcion. Las acciones se habilitan segun el estado: aprobar reserva en origen; enviar un APROBADO libera la reserva y registra la salida, pasando a EN_TRANSITO; recibir registra la entrada en destino y pasa a RECIBIDO. Cancelar un PENDIENTE no mueve inventario y cancelar un APROBADO libera su reserva. No se cancela un traspaso en transito ni se vuelve a recibir uno finalizado.

Estas pantallas usan el usuario autenticado sin selector de operador. Cada escritura verifica en la misma transaccion la sesion, su vigencia, version de seguridad y estados de usuario y empleado; cambiar el identificador del operador no permite atribuir traspasos a otra cuenta. Se establece SESSION_CONTEXT para los triggers. El arranque instala Triggers2 si falta en una base compatible. La autorizacion granular por rol/permiso y tienda sigue pendiente. Consulte [Datos/Traspasos-verificacion.md](Datos/Traspasos-verificacion.md).

## Notificaciones de inventario

La campana del encabezado consulta el inventario real y muestra la cantidad de alertas por producto y tienda; a partir de diez muestra `9+` y el total completo aparece al pasar el puntero. Se actualiza al iniciar la ventana principal, cada minuto y al abrir o actualizar Notificaciones. Una alerta corresponde a **stock disponible menor o igual al minimo**: disponible es existencia menos reservas. Incluye productos y tiendas activos con un saldo registrado en InventarioTienda; un saldo disponible de cero con minimo cero tambien genera alerta. El minimo se configura desde Inventario y no cambia las unidades.

El dialogo muestra tienda, codigo, producto, existencia, reservas, disponible y minimo en una tabla de solo lectura. Al reponer existencias, liberar reservas o cambiar el minimo, la alerta desaparece en la siguiente consulta si el disponible supera el umbral. Si falla la consulta, la campana muestra `?`, el dialogo informa el error y **Reiniciar** permite reintentar; una consulta fallida no se presenta como ausencia de alertas.

Son alertas actuales, sin estados de leido ni bandeja historica. La consulta valida la sesion y no crea eventos, notificaciones almacenadas ni movimientos; funciona sobre el esquema existente sin depender de destinatarios aun no asignados a EventoNotificacion. Las tiendas consultables siguen la misma visibilidad general de Inventario; la autorizacion granular por permiso y tienda permanece pendiente. Los controles y columnas del dialogo estan en `Notificaciones.Designer.cs`. La comprobacion local y los casos SQL pendientes se documentan en [Datos/Notificaciones-verificacion.md](Datos/Notificaciones-verificacion.md).

## Usuarios, roles y permisos

La opcion **Usuarios, roles y permisos** del menu abre dos pestanas: **Usuarios** y **Roles**, con captura en tres columnas, listado, buscador, inclusion de inactivos y las acciones Guardar, Actualizar, Desactivar, Reactivar y Nuevo. **Reiniciar** vuelve a consultar los datos. Sus controles estan en `UsuariosRolesPermisos.Designer.cs`, sus variantes en `.Presentacion.cs` y su comportamiento en `.cs`.

- **Usuarios:** nombre de hasta 50 caracteres y empleado obligatorios. Cada empleado solo puede tener una cuenta, incluso si esta inactiva. Una nueva asignacion requiere un empleado activo; se puede conservar el empleado anterior si fue desactivado. La contrasena inicial requiere entre 12 y 128 caracteres y confirmacion; al actualizar, dejar ambos campos vacios conserva la clave. Se almacena un hash PBKDF2-SHA256 con 600000 iteraciones, sal aleatoria de 16 bytes y resultado de 32 bytes, en formato `PBKDF2-SHA256$iteraciones$salBase64$hashBase64`. No se consulta ni muestra el hash. Una clave nueva establece `debe_cambiar_contrasena=1`.
- **Roles:** codigo ASCII de hasta 30 caracteres, nombre obligatorio de hasta 80 y descripcion opcional de hasta 300. Las casillas permiten asignar o retirar permisos. **Pantallas y presets…** ofrece las selecciones por pantalla y los cuatro perfiles.

Desde **Roles → Crear / editar permisos…** se pueden crear permisos con módulo, acción y descripción, buscar, actualizar, desactivar y reactivar registros del catálogo compartido. Módulo admite hasta 50 caracteres ASCII, acción hasta 30 y descripción hasta 300. El código `modulo.accion` es único. **Guardar permiso** conserva el permiso en el catálogo; **Volver a Roles** prepara la selección de los permisos nuevos sin borrar los datos del rol. **Guardar** o **Actualizar** en Roles conserva esa asignación. Una gestión nueva incluye la consulta activa de su módulo; si esta no existe, el permiso de gestión se conserva en el catálogo sin seleccionarse. Los permisos personalizados solo controlan operaciones que los validen en código; los accesos actuales usan `CONSULTAR` y `GESTIONAR`.

Las casillas de Usuarios asignan roles. Las asignaciones existentes a entidades inactivas aparecen identificadas y se pueden conservar o retirar; no se permiten nuevas asignaciones a entidades inactivas. Retirar una asignacion cambia su `activo` almacenado, sin borrar la relacion. Guardar los datos y sus asignaciones es una sola transaccion; las actualizaciones y cambios de estado comprueban `version_fila` para detectar cambios simultaneos. Un conflicto requiere **Reiniciar** antes de reintentar.

Desactivar requiere motivo y confirmacion mediante MotivoDesactivacion. Los inactivos son de solo lectura y conservan sus relaciones. Reactivar limpia fecha, usuario y motivo; no se escribe en el `activo` calculado de Usuario, Rol ni Permiso. El arranque prepara las tablas y los objetos faltantes del esquema 3FN reconocido; las pantallas tambien completan registros faltantes del catalogo de permisos. SQL Server conserva las restricciones de unicidad y claves foraneas.

Antes del login, el programa muestra el estado de preparacion y verifica la base configurada. Si falta, aplica el esquema completo; si la base 3FN ya existe, instala solo scripts faltantes. La aplicacion inicia en **Iniciar sesion** y abre la ventana principal solo despues de validar usuario y contrasena contra SQL Server. Los roles se obtienen de las asignaciones activas; no se eligen en el login. Se rechazan cuentas y empleados inactivos. Cinco fallos bloquean la cuenta durante 15 minutos; se registra cada intento en EventoAcceso. Una clave temporal exige cambiarla y confirmarla antes de entrar. Los hashes demo o de formatos distintos de PBKDF2-SHA256 no se aceptan.

Cada entrada completa crea una SesionUsuario de ocho horas y muestra el nombre del empleado y sus roles. Cada minuto se verifica vigencia, revocacion, estado del empleado y version de seguridad; si falla la verificacion se vuelve al acceso. **Cerrar sesion** revoca la sesion y permite ingresar otra cuenta. Cerrar la ventana principal termina la aplicacion. El arranque instala `Base de Datos/Triggers2.sql` si falta; sus triggers invalidan sesiones al cambiar claves, estados o asignaciones. La autorizacion por permiso de cada operacion y la atribucion de actores en los otros CRUD siguen pendientes; autenticar no restringe aun las pantallas por rol.

Una vez preparado el esquema, si no hay usuarios, el primer intento de ingreso crea automaticamente la cuenta temporal **usuario: `admin` / contrasena: `admin`**, con el rol ADMINISTRADOR. No se necesita un script de PowerShell. La clave se almacena con hash y **debe cambiarse antes de entrar** por una nueva de 12 a 128 caracteres, confirmada y diferente de `admin`.

El arranque crea el empleado `ADMIN-INICIAL` si no existe, asociado a la primera tienda activa; si no hay tiendas activas crea `INICIAL`. Tambien crea el rol ADMINISTRADOR si falta. No reactiva registros iniciales desactivados. Todo se realiza en una sola transaccion con bloqueo para evitar cuentas duplicadas al iniciar varias instancias. Si ya existe cualquier usuario, incluso inactivo, no crea ni restablece `admin` ni cambia sus claves. Las cuentas posteriores se crean con el CRUD. En el primer inicio se crea el esquema solo cuando la base no existe o esta vacia; en una base 3FN se aplican los objetos faltantes. Si encuentra objetos sin dbo.Usuario, se detiene para proteger esos datos. Consulte [Datos/Seguridad-verificacion.md](Datos/Seguridad-verificacion.md).

## Desactivacion de registros y esquema requerido

La version actual espera el esquema normalizado con `desactivado_en`, `desactivado_por`, `motivo_desactivacion`, `actualizado_en` y `activo` calculado a partir de `desactivado_en` en Producto, Categoria, Proveedor, Cliente, Empleado y Tienda. Categoria requiere `descripcion`; Proveedor requiere tambien `rtn`, `correo` y `direccion`. La consulta de productos utiliza `dbo.vw_ProductoStock` y las existencias de `InventarioTienda`.

El archivo `Datos/Migraciones/001_desactivar_registros.sql` corresponde al esquema anterior y no migra por completo a esta version. Una base anterior requiere una migracion que preserve sus datos. El arranque aplica `01_esquema_erp_3fn.sql` solo a una base inexistente o vacia; nunca ejecuta el esquema completo sobre tablas existentes.

**Desactivar** establece fecha y motivo de desactivacion; **Reactivar** limpia fecha, usuario y motivo. No se escribe directamente en la columna calculada `activo`. Se conservan los registros, sus relaciones y los identificadores reservados. Desactivar una entidad no desactiva en cascada sus registros relacionados ni modifica el historial. Los listados muestran activos por defecto; los CRUD de tiendas y directorio permiten incluir inactivos y reactivarlos.

La facturacion y la bitacora requieren `Datos/Migraciones/002_bitacora_sistema.sql`; el arranque la instala si falta en una base compatible. Consulte [Datos/Ventas-verificacion.md](Datos/Ventas-verificacion.md).

Ventas incluye **RTN del cliente (opcional)**, guardado por factura para imprimirlo y conservarlo al reimprimir. En una base existente, ejecute [Datos/Migraciones/003_rtn_ventas.sql](Datos/Migraciones/003_rtn_ventas.sql). El esquema inicial ya incluye el campo.

El ISV se suma al precio base: 15 % por defecto, con opciones de 18 % y exento por producto en ventas. Pantalla, recibo, historial, apartados y devoluciones usan los importes con impuesto. El CAI se guarda por tienda en **Configuración y auditoría → Facturación / CAI** y se conserva en cada nueva factura. Para bases existentes, aplicar [Datos/Migraciones/004_isv_cai.sql](Datos/Migraciones/004_isv_cai.sql). [Detalle y verificaciones de ISV y CAI](Datos/ISV-CAI-verificacion.md).

**Catálogo → Exportar PDF** guarda un reporte con logo, información general al principio y el listado de productos de la vista actual, respetando sus filtros y tienda. Si el catálogo es extenso, repite encabezados y numera las páginas. Para importar productos nuevos se utiliza la plantilla de Excel de Carga masiva. Los recibos de venta incluyen **Guardar PDF**, disponible también desde la última venta, el historial y las entregas de apartados. Las exportaciones se registran en bitácora. [Uso y pruebas de exportaciones](Datos/Exportaciones-verificacion.md).

## Apartados, devoluciones y carga masiva

Apartados y devoluciones incluye reservas, abonos, entrega con factura, cancelaciones, vencimientos y reembolsos, ademas del flujo de borrador, confirmacion y anulacion de devoluciones. Consulte [Datos/ApartadosDevoluciones-verificacion.md](Datos/ApartadosDevoluciones-verificacion.md) para uso y pruebas de integracion en una base temporal.

**Nuevo apartado** requiere elegir un cliente existente y activo. **Buscar cliente…** abre el directorio de clientes disponibles y permite localizar por código, nombre, teléfono, correo o RTN/documento fiscal, incluyendo clientes con el mismo nombre. El formulario comienza sin cliente seleccionado y vuelve a comprobar su estado al guardar. Para usar un cliente nuevo, primero debe registrarse en el directorio.

Los buscadores existentes de productos, proveedores, directorio, tiendas, usuarios, roles y permisos consultan todos sus campos visibles. Las tablas de clientes, categorías, compras, inventario, traspasos, apartados, devoluciones, notificaciones, carga masiva y detalles incluyen **Buscar en los datos cargados**, un selector de campo, contador y **Limpiar**. Admiten texto literal, números, fechas completas (`dd/MM/yyyy` o `yyyy-MM-dd`) y `sí`/`no` para casillas. Los filtros de tienda, estado, fechas y permisos siguen delimitando los datos disponibles; filtrar conserva las filas originales para guardar y calcular totales. Con el foco en una de estas tablas, `Ctrl+F` lleva al buscador. La búsqueda se conserva al recargar los datos de esa tabla.

La prueba `dotnet run --project Pruebas/FlujoVentas.Integracion/FlujoVentas.Integracion.csproj -- --busquedas` comprueba las búsquedas y la selección de clientes sin requerir SQL Server; también forma parte de la suite completa.

Todos los ComboBox permiten escribir para obtener sugerencias y autocompletar opciones de su lista, conservando la flecha para desplegarla completa. Esto incluye proveedores, tiendas y productos de compras, las tiendas y los productos de la tabla de traspasos, y los clientes y productos de nuevos apartados. Se conservan los identificadores y las opciones actuales al recargar; los campos de selección requieren una opción existente, mientras que los campos que ya admitían códigos libres mantienen ese comportamiento. Cancelar y Cerrar siguen disponibles con una búsqueda pendiente. La prueba `--combobox` de la misma suite comprueba este comportamiento sin SQL Server.

Los historiales de facturas, auditoría, traspasos, apartados, devoluciones y sus detalles con fechas permiten filtrar por **Desde** y **Hasta**. Marca la casilla de una o ambas fechas; usa el mismo día en ambas para consultar una fecha concreta. El día final se incluye completo y **Quitar fechas** recupera la consulta sin ese intervalo. Cuando hay varias columnas de fecha, el selector permite elegir cuál consultar. Los intervalos se combinan con el texto, el estado y los permisos, y se conservan al recargar la misma tabla. Las fechas corresponden a la columna del listado; las identificadas como UTC se consultan en UTC. Compras y movimientos de inventario conservan sus filtros de fechas existentes. En facturas y auditoría, el intervalo se aplica en SQL antes de limitar a 500 facturas o paginar de 200 en 200 eventos, de modo que permite recuperar registros antiguos. La prueba `--fechas` verifica los filtros sin SQL; la suite completa también comprueba registros antiguos y paginación en una base temporal.

La carga masiva acepta un `.xlsx` con las columnas `CodigoBarras`, `Nombre`, `Precio`, `StockInicial`, `NombreCategoria` y `RTNProveedor`. Usa [la plantilla de Excel](Datos/Plantillas/Plantilla_carga_masiva.xlsx) o el boton **Descargar plantilla** para generar ejemplos con los catalogos actuales. [Formato y requisitos](Datos/Plantillas/LEEME.md). El stock inicial se asigna a la tienda seleccionada mediante movimientos de inventario.


Las cuentas pueden registrar y revocar passkeys desde **Mis passkeys** y usarlos en el acceso con **Usar passkey del telefono**. El primer arranque prepara la base y aplica la migracion de passkeys que falte. Consulte [Datos/Passkeys-verificacion.md](Datos/Passkeys-verificacion.md) y [Datos/Seguridad-verificacion.md](Datos/Seguridad-verificacion.md).
