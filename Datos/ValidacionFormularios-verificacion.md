# Validación de formularios y avisos de error

## Comandos y alcance

Las pruebas están en `Pruebas/FlujoVentas.Integracion`. Se usa Release para poder comprobar los cambios mientras el ejecutable de Debug está abierto.

| Cambio o comprobación | Comando | Alcance |
| --- | --- | --- |
| Compilación | `dotnet build Pruebas/FlujoVentas.Integracion -c Release --no-restore` | Aplicación y pruebas; errores y advertencias del compilador. |
| Captura y presentación de errores | `dotnet run --project Pruebas/FlujoVentas.Integracion -c Release -- --validaciones-formularios` | 978 comprobaciones de acciones, reglas compartidas, ceros, contactos y avisos; 248 comprueban captura, presentación y recuperación de errores en la interfaz. |
| Regresión de toda la interfaz | `dotnet run --project Pruebas/FlujoVentas.Integracion -c Release -- --sin-bd` | Incluye la validación anterior, ventas, lectores, filtros, temas, tablas, disposición y cierre de sesión. |
| Traspasos en SQL | `dotnet run --project Pruebas/FlujoVentas.Integracion -c Release -- --validacion-traspasos-bd` | 20 comprobaciones transaccionales específicas en una base temporal. |
| Integración completa | `dotnet run --project Pruebas/FlujoVentas.Integracion -c Release -- --solo-bd` | Catálogos, ventas, compras, apartados, devoluciones, inventario, traspasos, permisos, búsqueda, auditoría y preparación de la base. |

Los dos comandos de SQL necesitan acceso al servidor configurado y permiso para crear y eliminar una base de pruebas. Solo escriben en una base `CodexERP_Prueba_<guid>`; el bloque `finally` la elimina y restaura la conexión del proceso. Una conexión fallida no cuenta como prueba aprobada.

## Matriz de validación

| Formularios | Casos cubiertos |
| --- | --- |
| Acceso y conexión inicial | Usuario, contraseña y servidor obligatorios; confirmación de contraseña, bloqueo y sesión vigente. |
| Productos y categorías | Campos obligatorios, ceros, nombres, precio positivo, precisión monetaria, categoría/proveedor existentes, códigos únicos y lectura de códigos. |
| Clientes y proveedores | Nombre/empresa, correo, teléfono, documento fiscal, RTN, duplicados y estados activos/inactivos. |
| Directorio y altas rápidas | Datos obligatorios para clientes, proveedores y empleados; código y tienda para empleados. |
| Compras | Selección de producto, cantidad entera positiva, costo, líneas repetidas, factura, borrador, concurrencia, confirmación y anulación. |
| Ventas | Venta incompleta, RTN, cantidad cero/negativa/fraccionaria/vacía, existencia disponible, edición, escaneo, impuestos y pagos. |
| Apartados y devoluciones | Cliente, reservas, abonos y sobrepagos, cantidades devueltas, celdas vacías/DBNull, reintegro, reembolsos y estados del documento. |
| Inventario y traspasos | Mínimo, versiones de registros, selección de tiendas, cantidades, disponibilidad en origen, reservas, detalle parcial, edición y cambios de estado. |
| Usuarios, roles y permisos | Datos obligatorios, contraseñas, empleado, permisos activos, dependencia de consulta/gestión, presets y revocación. |
| Configuración y CAI | Código y nombre de tienda, selección de tienda fiscal, CAI, concurrencia y cambios de apariencia. |
| Motivos, passkeys y notificaciones | Motivo obligatorio, nombre de passkey, fallos de carga y mensajes de recuperación. Las operaciones de passkeys se prueban sin requerir un autenticador físico. |
| Búsqueda, historiales y diálogos | Fechas y filtros, permisos, navegación, mensajes modales, rojo en ambos temas y señal sonora al rechazar una acción. |

Las pantallas de consulta y confirmación sin campos editables se verifican mediante navegación, permisos, filtros, recargas y sus diálogos. Las pruebas de interfaz usan controles reales y catálogos en memoria; la persistencia y la autorización se comprueban por separado con SQL.

## Correcciones verificadas

- Guardar y editar un traspaso exige saldo disponible suficiente en la tienda de origen. Se descuenta lo reservado; las existencias de otra tienda no sirven como saldo del origen.
- El procedimiento `usp_Traspaso_Guardar_5` vuelve a comprobar cantidad y disponibilidad con bloqueos dentro de la transacción. Un fallo en cualquier línea revierte cabecera, detalle y efectos asociados. La versión de procedimientos `20261203.1` permite instalar la corrección al iniciar el programa.
- Una solicitud pendiente no reserva unidades; la aprobación vuelve a comprobar y reservar el saldo actual.
- Las celdas vacías se validan antes de convertirlas a números, tanto en traspasos como en devoluciones. Cantidad cero en una devolución significa omitir esa línea; en un traspaso se rechaza.
- `MensajesInterfaz` presenta los errores de captura en rojo y solicita el sonido de error de Windows. Los errores modales también usan texto rojo. Los mensajes informativos recuperan su color normal.
- Traspasos usa directamente `MessageBox.Show` con icono de error y botón Aceptar. Sus errores se muestran exclusivamente en el cuadro de Windows, sin el formulario `dialogoError` ni una etiqueta adicional. La suite comprueba el MessageBox real, su título, contenido, propietario y una sola aparición por intento; no añade una alarma interna al sonido del cuadro nativo.
- La prueba sustituye temporalmente la salida de sonido por un contador para comprobar una notificación por intento, incluso cuando se repite el mismo error; restaura la salida de Windows al terminar. No es una medición del volumen ni del dispositivo de audio.

## Evidencia del 3 de diciembre de 2026

- Compilación Release sin errores ni advertencias.
- Suite sin base de datos aprobada, incluidas 172 comprobaciones de captura y avisos, 23 tablas en 16 pantallas y disposición en 14 pantallas a escalas de 100 %, 125 %, 150 % y 200 %.
- Suite completa de SQL aprobada: 222 procedimientos distintos observados y ningún comando SQL directo emitido por la aplicación; incluidas las 20 comprobaciones nuevas de traspasos.
- El primer intento de SQL dentro del entorno restringido falló al negociar el cifrado. Con acceso al servidor fuera de ese entorno, las pruebas terminaron correctamente sin cambiar las opciones de cifrado de la conexión.
- Las bases temporales se eliminaron al finalizar. El ejecutable de Debug abierto no se cerró para ejecutar las pruebas.

## Revisión adicional de todos los mensajes de error

Se revisaron los 76 archivos C# de formularios, sus controles compartidos y las rutas de error, información, confirmación y recuperación. El bloque de captura y avisos pasó de 108 a 172 comprobaciones.

- El lector del catálogo señala en rojo y con sonido los códigos vacíos, desconocidos o rechazados; una lectura correcta restablece el mensaje y no emite una alarma.
- Intentar editar sin seleccionar un producto, importar sin filas válidas o continuar con una sesión vencida se presenta como advertencia, con el diálogo rojo de errores.
- Los conflictos de estado de tiendas y directorio ya no se muestran como operaciones exitosas.
- Los contadores y resúmenes de cargas fallidas también aparecen en rojo. Las recargas, selecciones y ediciones correctas eliminan el estado de error.
- Las selecciones inválidas de listas desplegables conservan el texto para corregirlo y muestran un aviso emergente rojo, un icono y una explicación accesible, con una señal sonora. El mismo comportamiento se verifica dentro de una tabla, sin duplicar la alarma ni reemplazar el dato anterior.
- Los avisos que aparecen a la vez en la pantalla y en un diálogo emiten una sola señal. Los mensajes largos se conservan completos en el área de texto con desplazamiento.
- Se provoca un fallo de R mediante la dependencia inyectable del formulario para comprobar su aviso sin ejecutar R ni requerir sus paquetes. Los fallos de carga se prueban antes de conectar a ninguna base real.

Después de los ajustes volvieron a aprobarse las suites completas de interfaz y SQL Server; esta última observó 222 procedimientos distintos y eliminó su base temporal al finalizar.
