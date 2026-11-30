# ============================================================
# PROYECTO FINAL - AVANCE 2
# EXTRACCION Y LIMPIEZA DE DATOS
# Astrid Jissel Girón Diaz 0801200708358
# Anibal Adolfo Rovelo López 0801200410115
# Claudia Cristina Matamoros Flores 0801200705144
# ============================================================

# ------------------------------------------------------------
# BITACORA DE USO DE INTELIGENCIA ARTIFICIAL
# ------------------------------------------------------------

# ¿Se utilizó Inteligencia Artificial en este script?: [ SÍ / NO ]
# SI

# Se utilizó ChatGPT como herramienta de apoyo para:
# 1. La construccion del modelo de Machine Learning para analizar
#    las operaciones de ventas y compras.
# 2. La aplicacion de Regresion Logistica, Arbol de Decision
#    y Random Forest.
# 3. La combinacion de los tres modelos mediante voto mayoritario
#    y promedio de probabilidades.
# 4. La obtencion de predicciones y la evaluacion mediante
#    exactitud y matrices de confusion.

# Bloques especificos donde recibio asistencia:
# 1. Bloque 3: apoyo para preparar las variables que utiliza
#    el modelo a partir de los archivos CSV ya limpios.
# 2. Bloques 4 y 5: construccion y aplicacion de los modelos
#    glm(), rpart() y ranger(), junto con sus predicciones.
# 3. Bloque 4: implementacion del voto mayoritario y del promedio
#    de probabilidades para combinar los resultados.
# 4. Bloque 4: evaluacion de los modelos mediante exactitud
#    y matriz de confusion.
# 5. Bloque 6: apoyo con funciones adicionales para presentar
#    y comparar los resultados, como reorder(), coord_flip(),
#    position_dodge(), scale_y_continuous(), scale_fill_manual(),
#    geom_text(), element_text(), element_blank() y ggsave().

# Prompts utilizados:
# - Como puedo construir un modelo de Machine Learning para
#   analizar las operaciones de ventas y compras?
# - Como puedo aplicar Regresion Logistica, Arbol de Decision
#   y Random Forest a mis datos?
# - Como puedo combinar los modelos mediante voto mayoritario
#   y promedio de probabilidades?
# - Como puedo evaluar los modelos con exactitud y matriz
#   de confusion?

# Los graficos retoman funciones trabajadas en clase, como
# ggplot(), geom_col(), labs() y theme_minimal().
# La asistencia de IA en los graficos se concentro en funciones
# adicionales de formato, comparacion.

# ------------------------------------------------------------
# DESCRIPCION DEL SEGUNDO AVANCE
# ------------------------------------------------------------

# Objetivo:
# Predecir si una operacion esta ANULADA (SI/NO).
#
# Se utilizan los archivos limpios de ventas y compras
# generados durante el primer avance.
#
# El modelo utiliza tres algoritmos de Machine Learning
# y combina sus predicciones mediante dos estrategias:
#
# - Voto mayoritario.
# - Promedio de probabilidades.

# ============================================================
# COMITE DE MODELOS DE ML
# ============================================================

# Se utilizan 300 arboles para la creacion de este algoritmo.

# 1. LIBRERIAS

# Instalar solo lo que falte, sin pedir un servidor CRAN al ejecutar con Rscript.
paquetes <- c("tidyverse", "rpart", "ranger")
faltantes <- paquetes[!vapply(paquetes, requireNamespace, logical(1), quietly = TRUE)]
if (length(faltantes) > 0) {
  install.packages(faltantes, repos = "https://cloud.r-project.org")
}

library(tidyverse)
library(rpart)
library(ranger)

set.seed(123)

# 2. CARGAR DATOS LIMPIOS

ventas <- read.csv(
  "Ventas_limpias.csv",
  stringsAsFactors = FALSE
)

compras <- read.csv(
  "Compras_Limpias.csv",
  stringsAsFactors = FALSE
)

# 3. PREPARAR VARIABLES

# fecha_col: columna de fecha principal de cada archivo.
# Se excluyen identificadores y campos administrativos.

preparar <- function(df, fecha_col) {

  # Se convierte la fecha principal para extraer sus componentes.

  fecha <- as.POSIXct(
    as.character(df[[fecha_col]]),
    tz = "UTC"
  )

  # La variable objetivo identifica las operaciones anuladas.

  base <- tibble(
    y = factor(
      ifelse(
        str_detect(toupper(trimws(df$estado)), "ANUL"),
        "SI",
        "NO"
      ),
      levels = c("NO", "SI")
    ),

    hora = as.numeric(format(fecha, "%H")),

    dia_semana = as.numeric(format(fecha, "%u")),

    mes = as.numeric(format(fecha, "%m"))
  )

  # Indicador de si tiene RTN (solo existe en ventas).
  # En el CSV recibido esta columna esta vacia, por lo que
  # no se utiliza como predictor si no aporta variacion.

  if ("rtn_cliente" %in% names(df)) {

    base$tiene_rtn <- as.numeric(
      !is.na(df$rtn_cliente) &
        trimws(as.character(df$rtn_cliente)) != ""
    )

  }

  # Se excluyen identificadores y campos administrativos.
  # No se usan como predictores porque no representan
  # caracteristicas propias de la operacion.

  excluir <- c(
    "id_venta",
    "id_compra",
    "id_tienda",
    "id_cliente",
    "id_usuario",
    "id_proveedor",
    "anulado_por",
    "numero",
    "numero_factura",
    "rtn_cliente"
  )

  # Se conservan solamente columnas numericas que tengan datos.
  # No se aplica drop_na() a toda la tabla porque hay columnas
  # vacias en los CSV, por ejemplo, anulado_por.

  numericas <- df %>%
    select(where(is.numeric)) %>%
    select(-any_of(excluir)) %>%
    select(where(~ !all(is.na(.x))))

  datos <- bind_cols(base, numericas) %>%
    drop_na(y, hora, dia_semana, mes) %>%
    select(
      y,
      where(~ n_distinct(.x, na.rm = TRUE) > 1)
    )

  return(datos)

}

# 4. FUNCION DEL COMITE

entrenar_comite <- function(df, nombre) {

  print(table(df$y))

  if (n_distinct(df$y) < 2) {
    warning(
      paste(
        "En",
        nombre,
        "solo existe una clase en 'y'. Se omite el entrenamiento."
      )
    )
    return(invisible(NULL))
  }

  # Division entrenamiento (70%) / prueba (30%).

  idx <- sample(
    nrow(df),
    floor(0.7 * nrow(df))
  )

  train <- df[idx, ]

  test <- df[-idx, ]

  # Miembros del comite.

  m_glm <- glm(
    y ~ .,
    data = train,
    family = binomial
  )

  m_tree <- rpart(
    y ~ .,
    data = train,
    method = "class"
  )

  m_rf <- ranger(
    y ~ .,
    data = train,
    probability = TRUE,
    num.trees = 300
  )

  # Probabilidades de la clase "SI" de cada modelo.

  p_glm <- suppressWarnings(
    predict(m_glm, test, type = "response")
  )

  p_tree <- predict(
    m_tree,
    test,
    type = "prob"
  )[, "SI"]

  p_rf <- predict(
    m_rf,
    test
  )$predictions[, "SI"]

  probs <- cbind(
    glm = p_glm,
    arbol = p_tree,
    rf = p_rf
  )

  # Decision del comite.

  clase <- function(p) {

    factor(
      ifelse(p >= 0.5, "SI", "NO"),
      levels = c("NO", "SI")
    )

  }

  voto_mayoritario <- clase(
    rowMeans(probs >= 0.5)
  )

  prom_probs <- clase(
    rowMeans(probs)
  )

  # Evaluacion.

  exactitud <- function(pred) {
    mean(pred == test$y)
  }

  resultados <- tibble(

    modelo = c(
      "Regresion logistica",
      "Arbol de decision",
      "Random forest",
      "Comite (voto mayoritario)",
      "Comite (promedio prob.)"
    ),

    exactitud = c(

      exactitud(clase(p_glm)),

      exactitud(clase(p_tree)),

      exactitud(clase(p_rf)),

      exactitud(voto_mayoritario),

      exactitud(prom_probs)

    )

  )

  print(resultados)

  print(
    table(
      Real = test$y,
      Prediccion = prom_probs
    )
  )

  invisible(
    list(
      modelos = list(
        glm = m_glm,
        arbol = m_tree,
        rf = m_rf
      ),

      resultados = resultados
    )
  )

}

# 5. EJECUTAR PARA VENTAS Y COMPRAS

df_ventas <- preparar(
  ventas,
  "fecha"
)

df_compras <- preparar(
  compras,
  "fecha_factura"
)

comite_ventas <- entrenar_comite(
  df_ventas,
  "VENTAS"
)

comite_compras <- entrenar_comite(
  df_compras,
  "COMPRAS"
)

# ============================================================
# 6. GRAFICOS EJECUTIVOS DEL SEGUNDO AVANCE
# ============================================================

# Se consolidan los resultados de los dos conjuntos
# para facilitar la comparacion del desempeno.

resultados_ejecutivos <- bind_rows(

  if (!is.null(comite_ventas)) {
    mutate(
      comite_ventas$resultados,
      conjunto = "Ventas"
    )
  },

  if (!is.null(comite_compras)) {
    mutate(
      comite_compras$resultados,
      conjunto = "Compras"
    )
  }

)

if (!is.null(resultados_ejecutivos) &&
    nrow(resultados_ejecutivos) > 0) {

  # ----------------------------------------------------------
  # GRAFICO 1: COMPARACION DE EXACTITUD
  # ----------------------------------------------------------

  # Compara el porcentaje de predicciones correctas de los
  # cinco modelos en los conjuntos de ventas y compras.

  datos_g1 <- resultados_ejecutivos %>%
    mutate(modelo = as.character(.data$modelo))

  grafico_exactitud <- ggplot(
    datos_g1,
    aes(
      x = reorder(.data$modelo, .data$exactitud),
      y = .data$exactitud,
      fill = .data$conjunto
    )
  ) +

    geom_col(
      position = position_dodge(width = 0.8),
      width = 0.7
    ) +

    coord_flip() +

    scale_y_continuous(
      labels = scales::percent_format(accuracy = 1),
      limits = c(0, 1),
      expand = expansion(mult = c(0, 0.03))
    ) +

    scale_fill_manual(
      values = c(
        "Ventas" = "#245A81",
        "Compras" = "#D18B35"
      )
    ) +

    labs(
      title = "Comparación de exactitud de los modelos predictivos",
      subtitle = "Resultados obtenidos con el conjunto de prueba (30 %)",
      x = "Modelo de Machine Learning",
      y = "Exactitud",
      fill = "Conjunto de datos",
      caption = "Fuente: Grupo 1."
    ) +

    theme_minimal(base_size = 12) +

    theme(
      plot.title = element_text(face = "bold"),
      legend.position = "bottom",
      panel.grid.minor = element_blank()
    )

  # Exportacion automatica del primer grafico.

  ggsave(
    filename = "Grafico_1_Comparacion_Exactitud.png",
    plot = grafico_exactitud,
    width = 11,
    height = 7,
    dpi = 300
  )

  # ----------------------------------------------------------
  # GRAFICO 2: COMITE FRENTE AL MEJOR MODELO INDIVIDUAL
  # ----------------------------------------------------------

  mejor_individual <- resultados_ejecutivos %>%

    filter(
      .data$modelo %in% c(
        "Regresion logistica",
        "Arbol de decision",
        "Random forest"
      )
    ) %>%

    group_by(.data$conjunto) %>%

    slice_max(
      order_by = .data$exactitud,
      n = 1,
      with_ties = FALSE
    ) %>%

    ungroup() %>%

    transmute(
      conjunto = .data$conjunto,
      comparacion = "Mejor modelo individual",
      modelo_referencia = .data$modelo,
      exactitud = .data$exactitud
    )

  resultado_comite <- resultados_ejecutivos %>%

    filter(
      .data$modelo == "Comite (promedio prob.)"
    ) %>%

    transmute(
      conjunto = .data$conjunto,
      comparacion = "Comite por promedio de probabilidades",
      modelo_referencia = .data$modelo,
      exactitud = .data$exactitud
    )

  comparacion_comite <- bind_rows(
    mejor_individual,
    resultado_comite
  )

  grafico_comite <- ggplot(
    comparacion_comite,
    aes(
      x = .data$conjunto,
      y = .data$exactitud,
      fill = .data$comparacion
    )
  ) +

    geom_col(
      position = position_dodge(width = 0.75),
      width = 0.65
    ) +

    geom_text(
      aes(
        label = scales::percent(
          .data$exactitud,
          accuracy = 0.1
        )
      ),
      position = position_dodge(width = 0.75),
      vjust = -0.4,
      size = 3.5
    ) +

    scale_y_continuous(
      labels = scales::percent_format(accuracy = 1),
      limits = c(0, 1.12),
      expand = expansion(mult = c(0, 0.02))
    ) +

    scale_fill_manual(
      values = c(
        "Mejor modelo individual" = "#6B8E23",
        "Comite por promedio de probabilidades" = "#245A81"
      )
    ) +

    labs(
      title = "Desempeño del comité frente al mejor modelo individual",
      subtitle = "Comparación de exactitud en ventas y compras",
      x = "Conjunto de datos",
      y = "Exactitud",
      fill = "Estrategia predictiva",
      caption = "Fuente: Grupo 1"
    ) +

    theme_minimal(base_size = 12) +

    theme(
      plot.title = element_text(face = "bold"),
      legend.position = "bottom",
      panel.grid.minor = element_blank()
    )

  # Exportacion automatica del segundo grafico.

  ggsave(
    filename = "Grafico_2_Comite_vs_Modelo_Individual.png",
    plot = grafico_comite,
    width = 10,
    height = 6,
    dpi = 300
  )

  # Mostrar graficos en RStudio.

  print(grafico_exactitud)

  print(grafico_comite)

} else {

  warning(
    "No hay resultados disponibles para generar los graficos ejecutivos."
  )

}


# ============================================================
# 7. COMENTARIOS ANALITICOS
# ============================================================

# 1. RENDIMIENTO EN EL CONJUNTO DE VENTAS:
#
# En el conjunto de ventas, los cinco modelos evaluados
# obtuvieron una exactitud del 100 % en los datos de prueba.
# Los resultados fueron los siguientes:
#
# - Regresion logistica: 100 %.
# - Arbol de decision: 100 %.
# - Random forest: 100 %.
# - Comite (voto mayoritario): 100 %.
# - Comite (promedio de probabilidades): 100 %.
#
# Esto indica que, durante esta evaluacion, todos los modelos
# clasificaron correctamente los registros del conjunto de
# prueba. No se observaron diferencias de exactitud entre
# los algoritmos individuales y el comite de modelos.
#
# 2. RENDIMIENTO EN EL CONJUNTO DE COMPRAS:
#
# En el conjunto de compras, los cinco modelos tambien
# alcanzaron una exactitud del 100 %.
#
# - Regresion logistica: 100 %.
# - Arbol de decision: 100 %.
# - Random forest: 100 %.
# - Comite (voto mayoritario): 100 %.
# - Comite (promedio de probabilidades): 100 %.
#
# Esto demuestra que los modelos clasificaron correctamente
# todos los registros incluidos en el conjunto de prueba.
# Sin embargo, este resultado debe interpretarse con cautela,
# debido a que el archivo de compras contiene pocos registros
# y solamente dos operaciones anuladas.
#
# 3. COMITE POR PROMEDIO DE PROBABILIDADES VS. MEJOR
# MODELO INDIVIDUAL:
#
# De acuerdo con el segundo grafico, el comite por promedio
# de probabilidades obtuvo un 100 % de exactitud tanto en
# ventas como en compras.
#
# El mejor modelo individual tambien alcanzo un 100 % en
# ambos conjuntos de datos.
#
# Por lo tanto, en esta evaluacion el comite no presento
# una mejora en exactitud frente al mejor modelo individual,
# pero logro igualar su resultado.
#
# 4. INTERPRETACION DE LOS RESULTADOS:
#
# Los dos graficos muestran resultados favorables, ya que
# todos los algoritmos alcanzaron una exactitud del 100 %
# en los datos utilizados para la prueba.
#
# Sin embargo, una exactitud del 100 % no garantiza que
# el modelo pueda identificar correctamente todas las
# operaciones anuladas en nuevos registros.
#
# Esto es importante porque existe un desequilibrio entre
# las clases: en ventas hay cinco operaciones anuladas y
# en compras solamente dos. Por esta razon, es necesario
# analizar tambien las matrices de confusion para comprobar
# si los modelos identificaron correctamente ambas clases.
#
# 5. IMPLICACION PARA EL SOFTWARE:
#
# Los resultados muestran que los modelos pueden servir
# como una herramienta de apoyo para el analisis de las
# operaciones de ventas y compras.
#
# Su aplicacion podria ayudar a identificar operaciones
# que presenten una mayor probabilidad de anulacion y
# facilitar su revision por parte del personal administrativo.
#
# No obstante, debido a la cantidad reducida de operaciones
# anuladas, se recomienda ampliar los datos de entrenamiento
# y realizar nuevas evaluaciones antes de utilizar el modelo
# como mecanismo de prediccion en un entorno real.
#
# CONCLUSION GENERAL:
#
# El comite de modelos alcanzo un 100 % de exactitud en
# ventas y compras, igualando los resultados de los mejores
# modelos individuales. Esto demuestra un resultado favorable
# en la evaluacion realizada. Sin embargo, la cantidad limitada
# de operaciones anuladas representa una restriccion importante,
# por lo que se requiere contar con mas registros para comprobar
# la capacidad de generalizacion del modelo.
