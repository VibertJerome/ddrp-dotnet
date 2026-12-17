# Level-1 parity runner: executes the upstream ddrp_v3 code on a single cell.
#
# What is upstream (unmodified logic):
#   - DDRP_v3_funcs.R (DailyLoop, AvgDD, TriDD, CohortDistrib, Cond, ...)
#   - DDRP_v3.R section "Format threshold and DD params for Daily Loop" up to
#     the cohort matrix (extracted by markers and evaluated as is)
# What the harness changes (documented in README.md):
#   - a "singleSine" branch is added to the DD dispatch in DailyLoop (SineDD)
#   - SaveRaster writes FLT8S (upstream writes DDtotal as INT2S, losing decimals)
#   - "obligate_diapause <- 0" is dropped from params (upstream leaves
#     'progress' undefined in that case)
#   - Linux plumbing (paths, tiling, PRISM selection, maps) is bypassed
#
# Usage:
#   Rscript run_point.R --params <file.params> --weather <csv> --out <dir>
#     [--calctype average|triangle|singleSine] [--ncohort 7] [--ddrp_v3 <dir>]
#     [--lat 44.0] [--lon 4.9]

local_lib <- file.path(Sys.getenv("LOCALAPPDATA"), "R", "win-library",
                       paste(R.version$major, sub("\\..*", "", R.version$minor), sep = "."))
if (dir.exists(local_lib)) .libPaths(c(local_lib, .libPaths()))
suppressPackageStartupMessages({
  library(terra); library(dplyr); library(stringr)
})

# ---- Arguments ---------------------------------------------------------------
parse_args <- function(args) {
  opts <- list(calctype = NA, ncohort = "7", lat = "44.0", lon = "4.9",
               ddrp_v3 = Sys.getenv("DDRP_V3_DIR", "D:/repos/ddrp_v3"))
  i <- 1
  while (i <= length(args)) {
    key <- sub("^--", "", args[i]); opts[[key]] <- args[i + 1]; i <- i + 2
  }
  for (req in c("params", "weather", "out")) {
    if (is.null(opts[[req]])) stop("Missing --", req)
  }
  opts
}
opts <- parse_args(commandArgs(trailingOnly = TRUE))
harness_dir <- normalizePath(dirname(sub("^--file=", "",
  grep("^--file=", commandArgs(FALSE), value = TRUE)[1])), winslash = "/")
out_dir <- normalizePath(opts$out, winslash = "/", mustWork = FALSE)
gen_dir <- file.path(out_dir, "_generated")
rast_dir <- file.path(out_dir, "_rasters")
unlink(c(gen_dir, rast_dir), recursive = TRUE)
dir.create(gen_dir, recursive = TRUE); dir.create(rast_dir, recursive = TRUE)

# ---- Upstream functions, with the singleSine dispatch branch -------------------
funcs <- readLines(file.path(opts$ddrp_v3, "DDRP_v3_funcs.R"), warn = FALSE)
anchor <- grep('^\\s*\\} else if \\(calctype == "triangle_vert"\\) \\{\\s*$', funcs)
if (length(anchor) != 1) stop("DD dispatch anchor not found exactly once in DDRP_v3_funcs.R")
# Insert before the triangle_vert branch so that it keeps its own body.
funcs <- append(funcs, c('    } else if (calctype == "singleSine") { # CTIFL parity harness',
                         '      DDcalc <- SineDD'), after = anchor - 1)
writeLines(funcs, file.path(gen_dir, "DDRP_v3_funcs_patched.R"))
source(file.path(gen_dir, "DDRP_v3_funcs_patched.R"))
source(file.path(harness_dir, "singlesine.R"))

# Keep full precision in the per-day rasters read back below
SaveRaster <- function(r, cohort, tile_num, outnam, datatype) {
  writeRaster(r, file = paste0(outnam, "_cohort", cohort, ".tif"),
              datatype = "FLT8S", overwrite = TRUE)
}

# ---- Species parameters --------------------------------------------------------
params_lines <- readLines(opts$params, warn = FALSE, encoding = "UTF-8")
params_lines <- params_lines[!grepl("^\\s*obligate_diapause\\s*<-\\s*0\\s*(#.*)?$", params_lines)]
writeLines(params_lines, file.path(gen_dir, "species.params"), useBytes = TRUE)
source(file.path(gen_dir, "species.params"), encoding = "UTF-8")
if (!is.na(opts$calctype)) calctype <- opts$calctype
ncohort <- as.integer(opts$ncohort)

# ---- Upstream section 3 (thresholds, stage DD, cohorts) -------------------------
main <- readLines(file.path(opts$ddrp_v3, "DDRP_v3.R"), warn = FALSE)
from <- grep("^#### \\* Format threshold and DD params for Daily Loop ####", main)
to <- grep("^# \\(4\\)\\. METADATA OUTPUT FILE", main)
if (length(from) != 1 || length(to) != 1 || to <= from) stop("Section 3 markers not found")
eval(parse(text = main[from:(to - 1)]), envir = globalenv())

# ---- Weather and single-cell template --------------------------------------------
weather <- read.csv(opts$weather, stringsAsFactors = FALSE)
lat <- as.numeric(opts$lat); lon <- as.numeric(opts$lon)
templ_r <- rast(nrows = 1, ncols = 1, xmin = lon - 0.05, xmax = lon + 0.05,
                ymin = lat - 0.05, ymax = lat + 0.05, crs = "EPSG:4326", vals = 0)
tmax_list <- lapply(weather$tmax, function(v) matrix(v, 1, 1))
tmin_list <- lapply(weather$tmin, function(v) matrix(v, 1, 1))
sublist <- seq_len(nrow(weather))
sample_pts <- sublist
region_param <- "CTIFL_POINT"
exclusions_stressunits <- 1
soil_moisture <- 0
# Pest event maps (PEMs): upstream needs every event parameter ("Event DD for all must be specified").
pems <- as.integer(exists("PEMnumgens") && PEMnumgens > 0 &&
  all(sapply(c("eggEventDD", "larvaeEventDD", "pupaeEventDD", "adultEventDD", "OWEventP"), exists)))
mapA <- mapE <- mapL <- mapP <- pems

# ---- Run the upstream daily loop per cohort ----------------------------------------
old_wd <- setwd(rast_dir)
for (cohort in seq_len(nrow(stage_dd))) {
  DailyLoop(cohort, NA, wrap(templ_r))
}
setwd(old_wd)

# ---- Export CSV ---------------------------------------------------------------------
read_layers <- function(name) as.numeric(values(rast(file.path(rast_dir, name))))
daily <- do.call(rbind, lapply(seq_len(nrow(stage_dd)), function(cohort) {
  data.frame(date = weather$date, cohort = cohort,
             lifestage = read_layers(paste0("Lifestage_cohort", cohort, ".tif")),
             numgen = read_layers(paste0("NumGen_cohort", cohort, ".tif")))
}))
cell <- data.frame(date = weather$date, tmin = weather$tmin, tmax = weather$tmax,
                   ddtotal = read_layers("DDtotal_cohort1.tif"),
                   cold_units = read_layers("Cold_Stress_Units_cohort1.tif"),
                   cold_excl = read_layers("Cold_Stress_Excl_cohort1.tif"),
                   heat_units = read_layers("Heat_Stress_Units_cohort1.tif"),
                   heat_excl = read_layers("Heat_Stress_Excl_cohort1.tif"),
                   all_excl = read_layers("All_Stress_Excl_cohort1.tif"))
larv <- which(stgorder == "L")
dd <- data.frame(date = weather$date, tmin = weather$tmin, tmax = weather$tmax,
                 ldt = stage_ldt[larv], udt = stage_udt[larv],
                 average = AvgDD(weather$tmax, weather$tmin, stage_ldt[larv], stage_udt[larv]),
                 triangle = TriDD(weather$tmax, weather$tmin, stage_ldt[larv], stage_udt[larv]),
                 singleSine = SineDD(weather$tmax, weather$tmin, stage_ldt[larv], stage_udt[larv]))
cohorts <- data.frame(cohort = seq_len(nrow(stage_dd)), ow_dd = stage_dd[, 1],
                      weight = if (ncohort == 1) 1 else cohort_distro$wts,
                      relpopsize = if (ncohort == 1) 1 else relpopsize)

# One row per cohort and PEM type (PEMe1 = egg event, generation 1); day is the 1-based index of the weather
# day the event is reached, 0 when it is not reached.
pem_files <- list.files(rast_dir, pattern = "^PEM[elpa][0-4]_cohort[0-9]+\\.tif$")
pem <- do.call(rbind, lapply(pem_files, function(f) {
  data.frame(cohort = as.integer(sub("^PEM.._cohort([0-9]+)\\.tif$", "\\1", f)), type = substr(f, 1, 5),
             day = as.integer(round(as.numeric(values(rast(file.path(rast_dir, f)))))))
}))
if (is.null(pem)) pem <- data.frame(cohort = integer(), type = character(), day = integer())
pem <- pem[order(pem$type, pem$cohort), ]

fmt <- function(df) { for (n in names(df)) if (is.double(df[[n]])) df[[n]] <- sprintf("%.17g", df[[n]]); df }
write.csv(fmt(daily), file.path(out_dir, "cohort_daily.csv"), row.names = FALSE, quote = FALSE)
write.csv(fmt(cell), file.path(out_dir, "cell_daily.csv"), row.names = FALSE, quote = FALSE)
write.csv(fmt(dd), file.path(out_dir, "degree_days.csv"), row.names = FALSE, quote = FALSE)
write.csv(fmt(cohorts), file.path(out_dir, "cohorts.csv"), row.names = FALSE, quote = FALSE)
write.csv(pem, file.path(out_dir, "pem_cohort.csv"), row.names = FALSE, quote = FALSE)
sha <- tryCatch(system2("git", c("-C", opts$ddrp_v3, "rev-parse", "HEAD"), stdout = TRUE),
                error = function(e) "unknown")
writeLines(c(paste0("ddrp_v3_commit=", sha), paste0("r_version=", R.version.string),
             paste0("params=", basename(opts$params)), paste0("calctype=", calctype),
             paste0("ncohort=", ncohort), "cohort_perc=0.99", paste0("pems=", pems),
             paste0("stgorder=", paste(stgorder, collapse = ",")),
             paste0("latitude=", lat), paste0("longitude=", lon)),
           file.path(out_dir, "run.properties"))
unlink(c(gen_dir, rast_dir), recursive = TRUE)
cat("OK", basename(opts$params), calctype, "->", out_dir, "\n")
