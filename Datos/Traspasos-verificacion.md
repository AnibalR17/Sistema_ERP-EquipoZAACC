# Inventario, movimientos y traspasos

## Preparacion

Usar una base de pruebas con el esquema 3FN instalado. Base de Datos/01_esquema_erp_3fn.sql es para una base vacia; no ejecutarlo sobre una base con datos. Instalar Base de Datos/Triggers2.sql en la misma base configurada para la aplicacion. El arranque instala Triggers2 si falta en una base 3FN reconocida; no ejecuta el esquema inicial sobre tablas existentes.

Se requieren los triggers de movimientos (validar, aplicar e inmutable), los de estados y operacion de traspasos y sus dependencias. Configurar nested triggers habilitado y RECURSIVE_TRIGGERS deshabilitado, como indica el script. No deshabilitar triggers para eludir errores de disponibilidad.

Iniciar sesion con una cuenta activa ligada a un empleado activo. Preparar dos tiendas activas, un proveedor activo y productos activos. Para cargar existencias de prueba, registrar y confirmar una compra desde Compras en la tienda de origen, siguiendo [Compras-verificacion.md](Compras-verificacion.md). Se pueden consultar productos sin saldo y registrar su primera entrada mediante la compra sin crear InventarioTienda manualmente.

## Comportamiento

- Inventario y movimientos abre su pantalla; Compras conserva una opcion independiente.
- Existencias muestra saldo fisico, reservado, disponible y minimo por tienda. Incluye productos activos sin saldo y productos inactivos con una fila de inventario. Las fechas no afectan al saldo actual.
- Movimientos muestra el libro por tienda, texto y fechas UTC, con 30 dias iniciales. Consultar o Enter ejecuta los filtros. El texto se interpreta literalmente mediante parametros y CHARINDEX.
- Inventario no permite ingresar, retirar ni revertir unidades manualmente. Las compras y ventas registran sus movimientos desde los documentos correspondientes; los traspasos mantienen su flujo documental entre tiendas.
- Guardar minimo cambia solo el umbral, con comprobacion de version. No registra entradas o salidas de unidades.
- Los movimientos historicos, incluidos los ajustes anteriores, permanecen consultables. No se editan, eliminan ni revierten desde Inventario.
- Solicitar y editar una pendiente exigen cantidades enteras positivas y saldo disponible suficiente en origen (existencia menos reservas). Guardar crea PENDIENTE sin reservar. Aprobar vuelve a comprobar el saldo y reserva en origen sin cambiar existencia. Enviar pasa APROBADO a EN_TRANSITO, libera reserva y genera TRASPASO_SALIDA. Recibir pasa EN_TRANSITO a RECIBIDO y genera TRASPASO_ENTRADA en destino.
- Rechazar una pendiente requiere motivo. Cancelar una pendiente no toca existencias; cancelar una aprobada libera reservas. No se cancela un envio ni se recibe dos veces.
- Los triggers registran historial, movimientos y notificaciones dentro de la misma transaccion. No se insertan eventos ni movimientos de traspaso desde C#.
- El operador es el usuario autenticado. Cada escritura verifica la sesion en SQL Server dentro de su transaccion; una sesion vencida, revocada, con otra version o con usuario/empleado inactivo no puede escribir. Ya no hay selector manual de usuarios.
- Las solicitudes y los saldos usan rowversion para impedir sobrescrituras de cambios concurrentes. Ante conflicto, actualizar el listado antes de reintentar.

## Pruebas funcionales con SQL Server pendientes

1. Abrir Inventario y movimientos y Compras: comprobar que llevan a pantallas distintas. Seleccionar tienda, buscar producto con apostrofos, corchetes, porcentaje y asterisco; verificar busqueda literal, tablas y conteos. Cambiar fechas solo modifica Movimientos.
2. Producto sin saldo: registrar una compra de 20 unidades y guardarla como borrador. El saldo no cambia hasta confirmar. Al confirmarla debe crearse InventarioTienda con existencia 20, reservado 0 y disponible 20, y un solo movimiento COMPRA. Consultar nuevamente Inventario para comprobarlo.
3. Cambiar minimo y comprobar persistencia sin generar movimientos de unidades. Modificar saldo o minimo desde otra instancia antes de guardar: debe informar conflicto. Esto incluye la creacion concurrente de un saldo previamente inexistente.
4. Comprobar que Inventario no ofrece Registrar ajuste ni Revertir ajuste en ninguna pestana, y que ambas tablas son de solo lectura. Si existen ajustes de versiones anteriores, siguen visibles en Movimientos y no tienen accion de reversion. Guardar minimo no modifica existencia, reservado ni disponible.
5. Crear solicitud con productos y tiendas distintas: comprobar PENDIENTE, solicitante autenticado y evento unico. Nuevo guardado debe limpiar campos y mostrar el numero. Intentar productos repetidos, cantidad cero, precio negativo, campos vacios y tiendas iguales.
6. En Validacion revisar detalle e historial y editar una pendiente. Las tiendas y el solicitante no se cambian. Verificar precios historicos al abrir edicion y precio actual al cambiar de producto.
7. Aprobar con disponibilidad: aumenta reservado y conserva existencia. Aprobar sin disponible falla sin cambios parciales. Rechazar exige motivo y no reserva.
8. Enviar un aprobado: existencia y reservado en origen disminuyen por la cantidad, destino no cambia, estado EN_TRANSITO y un movimiento de salida por detalle. Recibir: aumenta existencia del destino, estado RECIBIDO, un movimiento de entrada por detalle. Actualizar filtro de estado para localizar cada etapa.
9. Cancelar pendiente y cancelar aprobado con motivo: verificar que solo el segundo libera reserva. Acciones de enviar, recibir, editar, aprobar y cancelar deben estar habilitadas unicamente para los estados aplicables. Reintentar envio o recepcion desde una ventana antigua debe fallar por version o estado, sin movimientos repetidos.
10. Abrir la misma solicitud en dos instancias. Resolver en una y editar o resolver desde la otra: debe informar conflicto. Comprobar que la transaccion revierte cabecera, detalles, inventario e historial ante cualquier error de trigger.
11. Desactivar tienda o producto despues de seleccionarlo para cambiar el minimo: guardar debe fallar. Los saldos historicos siguen consultables. Consultar de nuevo debe deshabilitar Guardar minimo para la entidad inactiva y conservar la consulta de movimientos anteriores.
12. Revocar/expirar la sesion o desactivar al usuario/empleado antes de confirmar una operacion: debe rechazarse. No debe poder atribuirse un movimiento a otra cuenta ni operar sin sesion.
13. Crear una sucursal desde la solicitud y verificar persistencia y actualizacion de selectores sin perder lineas o selecciones. Codigo duplicado o campos obligatorios vacios impiden guardarla.
14. Deshabilitar un trigger requerido en la base de pruebas: las escrituras deben mostrar que falta Triggers2.sql. Perder conexion no debe cerrar el programa ni confirmar una operacion fallida. Revisar tambien el desplazamiento y las acciones al reducir la ventana.

## Verificacion realizada

Tras la revisión de la captura del 3 de diciembre de 2026, los errores de traspasos usan exclusivamente `MessageBox.Show`, con título «Traspasos», icono de error, botón Aceptar y sonido de Windows. Se retiró de este flujo el formulario personalizado `dialogoError` y la etiqueta de error de la celda. El MessageBox queda vinculado a la ventana que produjo el error, incluidas las confirmaciones de cambios de estado y las recargas. La edición puede corregirse después de cerrar el cuadro, sin diálogos recursivos al cambiar el foco ni otra alarma añadida por la aplicación.

Se aprobaron `dotnet build Pruebas/FlujoVentas.Integracion -c Release --no-restore` (sin errores ni advertencias) y las validaciones incluidas en `dotnet run --project Pruebas/FlujoVentas.Integracion -c Release --no-build -- --sin-bd`: 978 comprobaciones, incluidas 248 de captura y avisos. Se verificaron formulario vacío en ambos temas, cantidad cero, negativa y vacía, falta de existencias, exceso de cantidad, precio vacío, texto no numérico, cantidad fraccionaria y desbordamiento, así como un único MessageBox real con texto visible, su propietario y la recuperación tras corregir la celda. El observador nativo de pruebas está limitado al hilo de la suite y se retira al finalizar cada intento. Esta revisión usa controles reales y datos en memoria; no modifica SQL ni el instalador publicado.

El 3 de diciembre de 2026 se aprobaron 20 comprobaciones automatizadas nuevas en una base temporal: cero y negativos, producto sin saldo, saldo en otra tienda, exceso de cantidad, reservas, edición, datos desactualizados, rechazo directo desde el procedimiento, rollback de una segunda línea inválida y envío/recepción de exactamente todas las existencias. La base temporal se eliminó al terminar. La suite completa también verificó los flujos existentes. Comandos y alcance en [ValidacionFormularios-verificacion.md](ValidacionFormularios-verificacion.md).

El 2026-11-03 se verifico en SQL Server local el flujo de compra y traspaso dentro de una transaccion revertida al finalizar: guardar el borrador no cambia existencias; confirmar ingresa 20 unidades; aprobar un traspaso reserva 6; enviar deja 14 unidades en origen y libera la reserva; recibir ingresa 6 en destino. Repetir el estado confirmado o recibido no duplica movimientos: se comprobaron exactamente un movimiento COMPRA, una salida y una entrada. No quedaron registros de prueba (los contadores IDENTITY pueden avanzar).

Inventario recarga tiendas, existencias y movimientos al activar su ventana, incluyendo el regreso desde Compras o Validacion, conservando la tienda seleccionada y los filtros. La compilacion de este cambio termino sin errores ni advertencias. La comprobacion visual del regreso entre ventanas sigue pendiente.

Tras retirar los ajustes manuales, la compilacion termino sin errores ni advertencias y git diff --check no encontro errores de espacios. La revision de referencias C# confirmo la eliminacion de las acciones, el dialogo y los metodos de datos de ajuste y reversion manual. No se ejecutaron cambios contra SQL Server.

En la version anterior, antes de retirar los ajustes manuales de Inventario, se verificaron compilacion sin errores ni advertencias y git diff --check sin errores de espacios. Un ejecutable temporal realizo 41 comprobaciones de construccion de controles, estados de botones para las seis etapas, validaciones de ajustes/minimos/reversiones/fechas/traspasos y exigencia de sesion antes de enviar: todas aprobadas. Esta evidencia es historica y no valida las acciones de ajuste o reversion en la version actual, donde fueron eliminadas.

Se intento una conexion de solo lectura a la base configurada para verificar los seis triggers principales. Fallo con codigo SQL 20. No se escribieron datos ni se instalaron scripts; siguen pendientes las pruebas transaccionales y visuales con una conexion operativa.

## Limites

La consulta exige TRASPASOS.CONSULTAR o VALIDACION_TRASPASOS.CONSULTAR y las modificaciones exigen GESTIONAR del modulo correspondiente; no se filtran las filas por UsuarioTienda; las operaciones se atribuyen a la identidad autenticada y requieren una sesion vigente. No se implementa recepcion parcial ni diferencias de cantidades: cada envio y recepcion procesa todas las lineas del documento.

El indice unico de EventoTraspaso permite un evento por solicitud y estado. Las ediciones pendientes se protegen con rowversion, pero no generan eventos PENDIENTE adicionales. Las fechas se muestran y filtran en UTC para coincidir con el almacenamiento de SQL Server.
