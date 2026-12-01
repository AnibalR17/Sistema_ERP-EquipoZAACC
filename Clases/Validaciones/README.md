# Validaciones por acciÃ³n

Cada acciÃ³n reÃºne sus reglas en una clase `*Validacion`, compartida por sus pantallas y por el acceso a datos. Guardar un registro abarca su alta y ediciÃ³n cuando las reglas son comunes; las condiciones especÃ­ficas se expresan en mÃ©todos como `Captura`, `Edicion`, `Estado` o `VersionActual` de esa misma clase.

| AcciÃ³n | Clases principales |
| --- | --- |
| Guardar productos, clientes, proveedores, categorÃ­as o tiendas | `GuardarProductoValidacion`, `GuardarClienteValidacion`, `GuardarProveedorValidacion`, `GuardarCategoriaValidacion`, `GuardarTiendaValidacion` |
| Guardar directorio y cambiar su estado | `GuardarDirectorioValidacion`, `CambiarEstadoDirectorioValidacion`, `DesactivarRegistroValidacion`, `ReactivarRegistroValidacion` |
| Guardar, confirmar y anular compras | `AgregarLineaCompraValidacion`, `GuardarCompraValidacion`, `AnularCompraValidacion`, `ConsultarCompraValidacion` |
| Facturar y registrar pagos | `AgregarProductoVentaValidacion`, `EmitirVentaValidacion`, `RegistrarPagoValidacion`, `AsignarRtnVentaValidacion`, `CalcularIsvValidacion` |
| Imprimir etiquetas de producto | `ImprimirCodigoBarrasValidacion`; la lectura exacta y la codificaciÃ³n Code 128 se comparten en `CodigoBarras` |
| Crear, abonar, entregar y reembolsar apartados | `CrearApartadoValidacion`, `AgregarProductoApartadoValidacion`, `RegistrarAbonoApartadoValidacion`, `EntregarApartadoValidacion`, `ReembolsarApartadoValidacion`, `ConsultarApartadoValidacion` |
| Guardar, confirmar, anular y reembolsar devoluciones | `GuardarDevolucionValidacion`, `AnularDevolucionValidacion`, `ReembolsarDevolucionValidacion`, `ConsultarDevolucionValidacion` |
| Guardar y resolver traspasos | `GuardarTraspasoValidacion`, `ResolverTraspasoValidacion`, `ConsultarTraspasoValidacion` |
| Consultar inventario o cambiar stock mÃ­nimo | `ConsultarInventarioValidacion`, `GuardarMinimoInventarioValidacion` |
| Importar productos | `ImportarProductosValidacion`, con `CatalogosImportacion` como datos de referencia |
| Ingresar y cambiar contraseÃ±as | `IniciarSesionValidacion`, `CrearClaveValidacion`, `CambiarClaveValidacion` |
| Guardar usuarios, roles o permisos y cambiar su estado | `GuardarUsuarioValidacion`, `GuardarRolValidacion`, `GuardarPermisoValidacion`, `GuardarRegistroSeguridadValidacion`, `CambiarEstadoSeguridadValidacion` |
| Asignar permisos y aplicar presets | `AsignarPermisoRolValidacion`, `AplicarPresetPermisosValidacion`, con `PermisoAsignable` como dato de entrada |
| Consultar historiales, buscar y elegir opciones | `ConsultarHistorialValidacion`, `BuscarContenidoValidacion`, `SeleccionarOpcionValidacion` |
| Guardar CAI, registrar motivos, cambiar apariencia y exportar | `GuardarCaiValidacion`, `RegistrarMotivoValidacion`, `CambiarTemaValidacion`, `ExportarCatalogoValidacion`, `ExportarReciboValidacion` |

## Organización del código

Los archivos fuente se agrupan por área funcional, aunque se conservan los nombres y las firmas de las clases internas para no romper consumidores ni las comprobaciones de regresión:

| Archivo | Función |
| --- | --- |
| `ValidacionesCatalogos.cs` | Productos, clientes, proveedores, categorías, tiendas y directorio; incluye activar/desactivar. |
| `ValidacionesVentasApartados.cs` | Venta, pagos, códigos fiscales, apartados y reembolsos. |
| `ValidacionesComprasDevoluciones.cs` | Captura, consulta y cambios de estado de compras y devoluciones. |
| `ValidacionesInventarioTraspasos.cs` | Consultas de inventario, mínimos y flujo de traspasos. |
| `ValidacionesSeguridadPermisos.cs` | Acceso, contraseñas, usuarios, roles y asignación de permisos. |
| `ValidacionesConsultasConfiguracion.cs` | Búsqueda, historiales, opciones, conexión, apariencia, CAI y exportación. |
| `ValidacionesCodigoBarras.cs` | Validación para impresión de etiquetas. |
| `ValidacionesImportacion.cs` | Validación y datos de referencia de importación. |
| `ValidacionesCompartidas.cs` | Captura de motivos reutilizada en distintas acciones. |

Los archivos agrupados reúnen reglas por dominio, no por formulario. Las clases y sus nombres públicos internos se mantienen para que los formularios, el acceso a datos y las pruebas sigan llamando la misma API.
## Responsabilidades

Los formularios capturan valores, terminan la ediciÃ³n de sus controles, llaman a la acciÃ³n correspondiente y presentan el resultado o error. Mantienen los eventos, la selecciÃ³n de filas, los estados de carga, las confirmaciones y la habilitaciÃ³n de botones. `ErrorCampoValidacion` permite indicar el campo que debe recibir el foco sin introducir controles visuales en la validaciÃ³n.

Las clases de acciÃ³n reciben valores, modelos o tablas; no reciben formularios ni controles, no muestran mensajes y no abren conexiones SQL. Las comprobaciones comunes de nombres, correos, ceros, identificadores, texto, ASCII, importes, lÃ­neas sin repetir, estados y comparaciÃ³n de versiones se definen una sola vez en `Clases/ValidacionDatos.cs`. Los mÃ¡ximos monetarios tambiÃ©n se declaran allÃ­: decimal 18,2 para importes y decimal 10,2 para precios del catÃ¡logo. La interpretaciÃ³n monetaria permanece en `ImporteMonetario`. La acciÃ³n de importaciÃ³n tambiÃ©n comprueba el archivo, sus columnas, filas y huella antes de persistirlo.

Las acciones especÃ­ficas invocan las validaciones previas; no copian sus condiciones:

| Regla compartida | Clase que la define | Consumidores |
| --- | --- | --- |
| CÃ³digo, nombre, precio y referencias de producto | `GuardarProductoValidacion` | Captura, `Producto.Validar`, previsualizaciÃ³n e importaciÃ³n |
| Datos del proveedor | `GuardarProveedorValidacion` | Proveedores y directorio de proveedores |
| Costo y subtotal de compra | `AgregarLineaCompraValidacion` | EdiciÃ³n de lÃ­neas y guardado de compras |
| Cantidad acumulada frente a existencias | `AgregarProductoVentaValidacion` | Venta y apartado |
| Productos, cantidades, precios e ISV del detalle de venta | `CrearApartadoValidacion.Lineas` | Apartados y emisiÃ³n de ventas |
| Importes positivos y precisiÃ³n | `ValidacionDatos.Importe` | Costos, abonos y totales; usa `ValidacionDatos.Importe` |
| Referencias manuales y de efectivo | `RegistrarPagoValidacion` | Ventas, abonos y entregas |
| Cobertura del saldo en efectivo | `EmitirVentaValidacion.Total` | Venta y entrega de apartado |
| Motivos obligatorios u opcionales | `RegistrarMotivoValidacion` | AnulaciÃ³n, desactivaciÃ³n, reembolso y resoluciÃ³n de traspasos |
| Intervalos de fechas | `ConsultarHistorialValidacion.Fechas` | Historiales, compras e inventario |
| VersiÃ³n requerida para operar una compra | `ConsultarCompraValidacion.Version` | Consulta y actualizaciÃ³n de compras |
| GESTIONAR requiere CONSULTAR activo en el mismo mÃ³dulo | `AsignarPermisoRolValidacion` | SelecciÃ³n individual, por mÃ³dulo, permisos nuevos y presets |
| Longitudes de credenciales | `IniciarSesionValidacion` | Pantalla de acceso, autenticaciÃ³n y verificaciÃ³n de claves |
| PolÃ­tica de nueva contraseÃ±a y confirmaciÃ³n | `CrearClaveValidacion`, `GuardarUsuarioValidacion.Confirmacion` | Alta/ediciÃ³n de usuarios y cambio de contraseÃ±a |
| Servidor, base de datos y credenciales SQL | `ConfigurarConexionValidacion` | Captura de conexiÃ³n y `ValidadorConexion` antes de abrir SQL |

Los lÃ­mites particulares se pasan como parÃ¡metros: un motivo de compra admite 500 caracteres, uno de desactivaciÃ³n 300 y la desactivaciÃ³n mediante `ClienteDatos` 250; un precio de referencia de traspaso permite cero. `ErrorCampoValidacion.Comprobar` adapta los errores compartidos para conservar el campo que debe corregirse en la pantalla.

El acceso a datos vuelve a invocar las reglas que necesita para proteger llamadas desde otras pantallas o servicios. Lee versiones, estados, existencias y referencias dentro de la transacciÃ³n y pasa esos valores a la validaciÃ³n de la acciÃ³n **antes** de escribir. Los bloqueos, las transacciones, los triggers y las restricciones SQL continÃºan en la base. La autorizaciÃ³n y la vigencia de sesiÃ³n siguen centralizadas en `AutorizacionDatos`, `SesionActual` y `AccesoDatos`; los fallos tÃ©cnicos, la traducciÃ³n de errores de restricciones y la liberaciÃ³n de recursos pertenecen al acceso a datos.

Al agregar una regla, ubicarla en la acciÃ³n existente o crear una nueva clase para una acciÃ³n nueva; reutilizar las comprobaciones comunes y llamar a la acciÃ³n desde los consumidores. Evitar reimplementar la regla en eventos de formularios, modelos o repositorios. Los mÃ©todos `Validar` de los modelos y los adaptadores conservados para compatibilidad delegan en estas clases.

## VerificaciÃ³n

```powershell
dotnet run --project Pruebas/FlujoVentas.Integracion/FlujoVentas.Integracion.csproj -- --validaciones-acciones
dotnet run --project Pruebas/FlujoVentas.Integracion/FlujoVentas.Integracion.csproj -- --sin-bd
dotnet run --project Pruebas/FlujoVentas.Integracion/FlujoVentas.Integracion.csproj
```

La primera opciÃ³n ejecuta las acciones directamente sin abrir formularios ni conectarse a SQL. Incluye `ValidacionesCompartidas.cs`, que comprueba valores lÃ­mite y el rechazo consistente entre captura, modelos e importaciÃ³n, ademÃ¡s de las dependencias entre acciones. La segunda comprueba ademÃ¡s las validaciones existentes y los flujos visuales sin base de datos. La suite completa verifica persistencia, estados, versiones, permisos, importaciones y transacciones en una base temporal que elimina al terminar.
