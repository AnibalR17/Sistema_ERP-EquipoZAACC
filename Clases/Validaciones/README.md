# Validaciones por acción

Cada acción reúne sus reglas en una clase `*Validacion`, compartida por sus pantallas y por el acceso a datos. Guardar un registro abarca su alta y edición cuando las reglas son comunes; las condiciones específicas se expresan en métodos como `Captura`, `Edicion`, `Estado` o `VersionActual` de esa misma clase.

| Acción | Clases principales |
| --- | --- |
| Guardar productos, clientes, proveedores, categorías o tiendas | `GuardarProductoValidacion`, `GuardarClienteValidacion`, `GuardarProveedorValidacion`, `GuardarCategoriaValidacion`, `GuardarTiendaValidacion` |
| Guardar directorio y cambiar su estado | `GuardarDirectorioValidacion`, `CambiarEstadoDirectorioValidacion`, `DesactivarRegistroValidacion`, `ReactivarRegistroValidacion` |
| Guardar, confirmar y anular compras | `AgregarLineaCompraValidacion`, `GuardarCompraValidacion`, `AnularCompraValidacion`, `ConsultarCompraValidacion` |
| Facturar y registrar pagos | `AgregarProductoVentaValidacion`, `EmitirVentaValidacion`, `RegistrarPagoValidacion`, `AsignarRtnVentaValidacion`, `CalcularIsvValidacion` |
| Imprimir etiquetas de producto | `ImprimirCodigoBarrasValidacion`; la lectura exacta y la codificación Code 128 se comparten en `CodigoBarras` |
| Crear, abonar, entregar y reembolsar apartados | `CrearApartadoValidacion`, `AgregarProductoApartadoValidacion`, `RegistrarAbonoApartadoValidacion`, `EntregarApartadoValidacion`, `ReembolsarApartadoValidacion`, `ConsultarApartadoValidacion` |
| Guardar, confirmar, anular y reembolsar devoluciones | `GuardarDevolucionValidacion`, `AnularDevolucionValidacion`, `ReembolsarDevolucionValidacion`, `ConsultarDevolucionValidacion` |
| Guardar y resolver traspasos | `GuardarTraspasoValidacion`, `ResolverTraspasoValidacion`, `ConsultarTraspasoValidacion` |
| Consultar inventario o cambiar stock mínimo | `ConsultarInventarioValidacion`, `GuardarMinimoInventarioValidacion` |
| Importar productos | `ImportarProductosValidacion`, con `CatalogosImportacion` como datos de referencia |
| Ingresar y cambiar contraseñas | `IniciarSesionValidacion`, `CrearClaveValidacion`, `CambiarClaveValidacion` |
| Guardar usuarios, roles o permisos y cambiar su estado | `GuardarUsuarioValidacion`, `GuardarRolValidacion`, `GuardarPermisoValidacion`, `GuardarRegistroSeguridadValidacion`, `CambiarEstadoSeguridadValidacion` |
| Asignar permisos y aplicar presets | `AsignarPermisoRolValidacion`, `AplicarPresetPermisosValidacion`, con `PermisoAsignable` como dato de entrada |
| Consultar historiales, buscar y elegir opciones | `ConsultarHistorialValidacion`, `BuscarContenidoValidacion`, `SeleccionarOpcionValidacion` |
| Guardar CAI, registrar motivos, cambiar apariencia y exportar | `GuardarCaiValidacion`, `RegistrarMotivoValidacion`, `CambiarTemaValidacion`, `ExportarCatalogoValidacion`, `ExportarReciboValidacion` |

## Organización del código

Los archivos fuente se agrupan por área funcional. Se conservan las clases con reglas propias y se retiran los envoltorios redundantes, actualizando sus consumidores y las comprobaciones de regresión:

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

Los archivos agrupados reúnen reglas por dominio. `RegistrarImporteValidacion` se sustituye por `ValidacionDatos.Importe`; `ConfirmarCompraValidacion.Estado` pasa a `GuardarCompraValidacion.Confirmar`; `ConfirmarDevolucionValidacion.Estado` pasa a `GuardarDevolucionValidacion.Borrador`; y el alias `GuardarPermisoValidacion.Captura` se sustituye por `GuardarPermisoValidacion.Validar`. Estas sustituciones conservan las condiciones, los mensajes y los tipos de error anteriores.

## Responsabilidades

Los formularios capturan valores, terminan la edición de sus controles, llaman a la acción correspondiente y presentan el resultado o error. Mantienen los eventos, la selección de filas, los estados de carga, las confirmaciones y la habilitación de botones. `ErrorCampoValidacion` permite indicar el campo que debe recibir el foco sin introducir controles visuales en la validación.

Las clases de acción reciben valores, modelos o tablas; no reciben formularios ni controles, no muestran mensajes y no abren conexiones SQL. Las comprobaciones comunes de nombres, correos, ceros, identificadores, texto, ASCII, importes, líneas sin repetir, estados y comparación de versiones se definen una sola vez en `Clases/ValidacionDatos.cs`. Los máximos monetarios también se declaran allí: decimal 18,2 para importes y decimal 10,2 para precios del catálogo. La interpretación monetaria permanece en `ImporteMonetario`. La acción de importación también comprueba el archivo, sus columnas, filas y huella antes de persistirlo.

Las acciones específicas invocan las validaciones previas; no copian sus condiciones:

| Regla compartida | Clase que la define | Consumidores |
| --- | --- | --- |
| Código, nombre, precio y referencias de producto | `GuardarProductoValidacion` | Captura, `Producto.Validar`, previsualización e importación |
| Datos del proveedor | `GuardarProveedorValidacion` | Proveedores y directorio de proveedores |
| Costo y subtotal de compra | `AgregarLineaCompraValidacion` | Edición de líneas y guardado de compras |
| Cantidad acumulada frente a existencias | `AgregarProductoVentaValidacion` | Venta y apartado |
| Productos, cantidades, precios e ISV del detalle de venta | `CrearApartadoValidacion.Lineas` | Apartados y emisión de ventas |
| Importes positivos y precisión | `ValidacionDatos.Importe` | Costos, abonos y totales |
| Referencias manuales y de efectivo | `RegistrarPagoValidacion` | Ventas, abonos y entregas |
| Cobertura del saldo en efectivo | `EmitirVentaValidacion.Total` | Venta y entrega de apartado |
| Motivos obligatorios u opcionales | `RegistrarMotivoValidacion` | Anulación, desactivación, reembolso y resolución de traspasos |
| Intervalos de fechas | `ConsultarHistorialValidacion.Fechas` | Historiales, compras e inventario |
| Versión requerida para operar una compra | `ConsultarCompraValidacion.Version` | Consulta y actualización de compras |
| GESTIONAR requiere CONSULTAR activo en el mismo módulo | `AsignarPermisoRolValidacion` | Selección individual, por módulo, permisos nuevos y presets |
| Longitudes de credenciales | `IniciarSesionValidacion` | Pantalla de acceso, autenticación y verificación de claves |
| Política de nueva contraseña y confirmación | `CrearClaveValidacion`, `GuardarUsuarioValidacion.Confirmacion` | Alta/edición de usuarios y cambio de contraseña |
| Servidor, base de datos y credenciales SQL | `ConfigurarConexionValidacion` | Captura de conexión y `ValidadorConexion` antes de abrir SQL |

Los límites particulares se pasan como parámetros: un motivo de compra admite 500 caracteres, uno de desactivación 300 y la desactivación mediante `ClienteDatos` 250; un precio de referencia de traspaso permite cero. `ErrorCampoValidacion.Comprobar` adapta los errores compartidos para conservar el campo que debe corregirse en la pantalla.

El acceso a datos vuelve a invocar las reglas que necesita para proteger llamadas desde otras pantallas o servicios. Lee versiones, estados, existencias y referencias dentro de la transacción y pasa esos valores a la validación de la acción **antes** de escribir. Los bloqueos, las transacciones, los triggers y las restricciones SQL continúan en la base. La autorización y la vigencia de sesión siguen centralizadas en `AutorizacionDatos`, `SesionActual` y `AccesoDatos`; los fallos técnicos, la traducción de errores de restricciones y la liberación de recursos pertenecen al acceso a datos.

Al agregar una regla, ubicarla en la acción existente o crear una nueva clase para una acción nueva; reutilizar las comprobaciones comunes y llamar a la acción desde los consumidores. Evitar reimplementar la regla en eventos de formularios, modelos o repositorios. Los métodos `Validar` de los modelos y los adaptadores conservados para compatibilidad delegan en estas clases.

## Verificación

```powershell
dotnet run --project Pruebas/FlujoVentas.Integracion/FlujoVentas.Integracion.csproj -- --validaciones-acciones
dotnet run --project Pruebas/FlujoVentas.Integracion/FlujoVentas.Integracion.csproj -- --sin-bd
dotnet run --project Pruebas/FlujoVentas.Integracion/FlujoVentas.Integracion.csproj
```

La primera opción ejecuta las acciones directamente sin abrir formularios ni conectarse a SQL. Incluye `ValidacionesCompartidas.cs`, que comprueba valores límite y el rechazo consistente entre captura, modelos e importación, además de las dependencias entre acciones. La segunda comprueba además las validaciones existentes y los flujos visuales sin base de datos. La suite completa verifica persistencia, estados, versiones, permisos, importaciones y transacciones en una base temporal que elimina al terminar.
