# Exportar catálogo y recibos

## Catálogo en PDF

En **Catálogo → Productos → Exportar PDF**, elegir dónde guardar el `.pdf`. Se exportan las filas del catálogo cargado, respetando la búsqueda, la tienda de la cabecera y Mostrar también productos inactivos. La exportación usa una copia de esa vista, de modo que cambiar el filtro mientras se escribe el archivo no cambia sus datos.

El reporte A4 tiene el símbolo de Albor, título centrado y separadores horizontales, siguiendo el formato de catálogo de referencia. La información general aparece al principio: tienda, búsqueda, inclusión de inactivos, cantidad de productos, fecha de Honduras y significado del precio y del stock. Debajo se muestran Producto (código), Descripción (nombre), Categoría, Stock, Precio base (L), Estado y Motivo de desactivación.

Los códigos conservan sus ceros iniciales y los importes muestran dos decimales. Los textos largos se ajustan dentro de sus columnas; el precio es el precio base antes del ISV. La información y los productos comparten un mismo reporte, sin una hoja informativa separada. Cuando el listado necesita varias páginas, repite los encabezados y muestra «Página N de M».

El botón se habilita cuando hay filas para exportar. Si falla la carga del catálogo se retiran los datos anteriores para no exportar otra tienda con un encabezado incorrecto. Para registrar productos nuevos se utiliza **Carga masiva → Descargar plantilla** en Excel; el PDF es un reporte de consulta y la importación sigue rechazando productos ya existentes.

## Recibo de venta en PDF

- Desde la pantalla de ventas: **Exportar recibo PDF** guarda la última factura emitida o abierta.
- Desde el recibo abierto: **Guardar PDF**, junto a Imprimir.
- Desde **Facturas registradas**: seleccionar la factura y pulsar **Exportar PDF**, incluyendo facturas de sesiones anteriores.
- Al entregar un apartado: el comprobante de la factura también incluye **Guardar PDF**.

El PDF se genera directamente, sin depender de una impresora virtual. Su contenido se consulta en la base de datos e incluye número, fecha, estado, tienda, cliente, RTN opcional, CAI guardado con la venta, productos, subtotal, exento, ISV del 15 % y 18 %, total, pagos, referencias, cambio y observaciones. Los recibos extensos se distribuyen en varias páginas A4, con ajuste de líneas y numeración de página. Se conservan acentos y ceros iniciales.

Se usa [PDFsharp-GDI 6.2.4](https://www.nuget.org/packages/PDFsharp-GDI/6.2.4), compatible con la aplicación Windows, con licencia MIT. La resolución de fuentes usa las fuentes de Windows según la [documentación del motor GDI](https://docs.pdfsharp.net/PDFsharp/Topics/Fonts/Font-Resolving.html).

## Guardado y bitácora

Se elige el destino mediante Guardar como. El archivo se genera primero en un temporal de la misma carpeta y se mueve al destino al terminar. Si el destino está bloqueado, se informa el error conservando el archivo anterior. No se abre el documento exportado automáticamente.

Después de guardar, la aplicación registra EXPORTAR en la bitácora con el usuario, módulo y factura o alcance del catálogo. No almacena la ruta personal de guardado. Si el archivo se guardó pero el registro en bitácora falla, el mensaje distingue ambas situaciones.

## Verificación

Se amplió la prueba `Pruebas/FlujoVentas.Integracion` usando una base temporal aislada. Se verificó:

- El catálogo PDF contiene únicamente la vista filtrada y conserva los ceros iniciales, precio, stock y metadatos de tienda, con la información general antes del listado.
- Un catálogo PDF bloqueado no se reemplaza parcialmente y conserva el archivo anterior.
- Una venta real se exporta a PDF y se lee de nuevo con PdfPig, comprobando RTN, CAI, ISV, identificador, subtotal, total, cambio y texto acentuado.
- Un recibo extenso se reparte en varias páginas, conserva el final y los caracteres de palabras muy largas y mantiene el texto dentro del ancho de página.
- Se registran ambas exportaciones con el usuario responsable.
- Continúan pasando los flujos de facturación, apartados, devoluciones, RTN, ISV, CAI y carga masiva.

La base temporal y archivos de prueba se eliminan al terminar. Compilación sin errores ni advertencias. No se guardaron ventas de prueba en la base de uso.

`dotnet run --project Pruebas/FlujoVentas.Integracion -c Release -- --catalogo-pdf` comprueba el diseño y contenido sin SQL, incluidos 100 productos con acentos, motivos extensos, encabezados repetidos, numeración y márgenes. `--muestra` conserva un ejemplo con datos ficticios en `output/pdf/Catalogo_productos_ejemplo.pdf` para inspeccionar el formato. El reporte corto se revisó visualmente tras renderizarlo; también se revisaron el inicio y el final del catálogo extenso.
