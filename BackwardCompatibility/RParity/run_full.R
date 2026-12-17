# Level-2 parity check: runs the complete upstream DDRP_v3.R command-line script
# (sections 1-6: argument parsing, parameter setup, raster discovery, cropping,
# parallel daily loop) on a 3x3-cell synthetic raster, then checks that its
# per-day outputs equal the level-1 golden files produced by run_point.R.
#
# Generated copy of the upstream scripts (the clone is never modified):
#   - Linux paths (library, sources, params, weather, results) point to a work dir
#   - "singleSine" branch in the DD dispatch (SineDD, see singlesine.R)
#   - "CTIFL_POINT" extent added to Assign_extent
#   - RegCluster(value) uses at least 2 workers (upstream passes round(ncores/16),
#     which is 0 on machines with fewer than 9 cores and silently skips the loop)
#   - the script stops before section 7 (map production, not compared)
# Upstream DailyLoop still writes DDtotal as INT2S, so DDtotal is compared within 1 DD.
#
# Usage:
#   Rscript run_full.R --spp <Species> --calctype <method> --reference <dir> --out <dir>
#     [--ddrp_v3 <dir>] [--lat 44.0] [--lon 4.9]
#   <dir> of --reference holds <Species>.params, weather.csv and <Species>/<method>/ (level-1 output).

local_lib <- file.path(Sys.getenv("LOCALAPPDATA"), "R", "win-library",
                       paste(R.version$major, sub("\\..*", "", R.version$minor), sep = "."))
if (dir.exists(local_lib)) .libPaths(c(local_lib, .libPaths()))
suppressPackageStartupMessages(library(terra))

args <- commandArgs(trailingOnly = TRUE)
opts <- list(lat = "44.0", lon = "4.9", ddrp_v3 = Sys.getenv("DDRP_V3_DIR", "D:/repos/ddrp_v3"))
for (i in seq(1, length(args), by = 2)) opts[[sub("^--", "", args[i])]] <- args[i + 1]
for (req in c("spp", "calctype", "reference", "out")) if (is.null(opts[[req]])) stop("Missing --", req)
harness_dir <- normalizePath(dirname(sub("^--file=", "",
  grep("^--file=", commandArgs(FALSE), value = TRUE)[1])), winslash = "/")
ref_dir <- normalizePath(opts$reference, winslash = "/")
work <- normalizePath(file.path(opts$out, paste0(opts$spp, "_", opts$calctype)), winslash = "/", mustWork = FALSE)
unlink(work, recursive = TRUE)
dir.create(file.path(work, "spp_params"), recursive = TRUE)
dir.create(file.path(work, "results"))
lat <- as.numeric(opts$lat); lon <- as.numeric(opts$lon)

replace_once <- function(lines, pattern, replacement, fixed = TRUE) {
  hits <- grep(pattern, lines, fixed = fixed)
  if (length(hits) != 1) stop("Pattern not found exactly once: ", pattern)
  lines[hits] <- sub(pattern, replacement, lines[hits], fixed = fixed)
  lines
}

# ---- Patched functions file ------------------------------------------------------
funcs <- readLines(file.path(opts$ddrp_v3, "DDRP_v3_funcs.R"), warn = FALSE)
anchor <- grep('^\\s*\\} else if \\(calctype == "triangle_vert"\\) \\{\\s*$', funcs)
if (length(anchor) != 1) stop("DD dispatch anchor not found")
funcs <- append(funcs, c('    } else if (calctype == "singleSine") { # CTIFL parity harness',
                         '      DDcalc <- SineDD'), after = anchor - 1) # before triangle_vert
extent_anchor <- grep('"EUROPE"       = ext(-11, 45, 35.5, 71.5),', funcs, fixed = TRUE)
if (length(extent_anchor) != 1) stop("Assign_extent anchor not found")
funcs <- append(funcs, sprintf('                "CTIFL_POINT"  = ext(%.2f, %.2f, %.2f, %.2f),',
                               lon - 0.15, lon + 0.15, lat - 0.15, lat + 0.15), after = extent_anchor)
funcs <- replace_once(funcs, "  if (value == 1) {", "  if (value <= 1) { # CTIFL harness: at least 2 workers")
funcs <- c(funcs, "", readLines(file.path(harness_dir, "singlesine.R")))
writeLines(funcs, file.path(work, "DDRP_v3_funcs_patched.R"))

# ---- Patched main script ------------------------------------------------------------
main <- readLines(file.path(opts$ddrp_v3, "DDRP_v3.R"), warn = FALSE)
main <- replace_once(main, 'lib.loc = "/usr/lib64/R/library/", ', "")
main <- replace_once(main, 'source("/usr/local/dds/DDRP_B1/DDRP_v3.1_funcs.R")',
                     sprintf('source("%s/DDRP_v3_funcs_patched.R")', work))
main <- replace_once(main, 'params_dir <- "/usr/local/dds/DDRP_B1/spp_params/"',
                     sprintf('params_dir <- "%s/spp_params/"', work))
main <- replace_once(main, 'base_dir <- paste0("/data/", forecast_data, "/")',
                     sprintf('base_dir <- paste0("%s/weather/", forecast_data, "/")', work))
main <- replace_once(main, 'output_dir <- paste0("/usr/local/dds/DDRP_B1/DDRP_results/", out_dir)',
                     sprintf('output_dir <- paste0("%s/results/", out_dir)', work))
stop_at <- grep("^#\\(7\\)\\. PROCESS DAILY LOOP RESULTS", main)
if (length(stop_at) != 1) stop("Section 7 marker not found")
main <- c(main[seq_len(stop_at - 1)], 'cat("\\nCTIFL harness: stopped before section 7\\n")')
writeLines(main, file.path(work, "DDRP_v3_patched.R"))

# ---- Species parameters (same preprocessing as run_point.R) ----------------------------
params <- readLines(file.path(ref_dir, paste0(opts$spp, ".params")), warn = FALSE, encoding = "UTF-8")
params <- params[!grepl("^\\s*obligate_diapause\\s*<-\\s*0\\s*(#.*)?$", params)]
params <- c(params, sprintf('calctype <- "%s" # CTIFL harness override', opts$calctype))
writeLines(params, file.path(work, "spp_params", paste0(opts$spp, ".params")), useBytes = TRUE)

# ---- Daily weather rasters: 3x3 cells, same values everywhere ---------------------------
weather <- read.csv(file.path(ref_dir, "weather.csv"), stringsAsFactors = FALSE)
year <- substr(weather$date[1], 1, 4)
wdir <- file.path(work, "weather", "SYNTH", year)
dir.create(wdir, recursive = TRUE)
grid <- rast(nrows = 3, ncols = 3, xmin = lon - 0.15, xmax = lon + 0.15,
             ymin = lat - 0.15, ymax = lat + 0.15, crs = "EPSG:4326")
for (i in seq_len(nrow(weather))) {
  stamp <- gsub("-", "", weather$date[i])
  for (v in c("tmin", "tmax")) {
    values(grid) <- weather[[v]][i]
    writeRaster(grid, file.path(wdir, sprintf("SYNTH_%s_%s.tif", v, stamp)), overwrite = TRUE)
  }
}

# ---- Run the upstream script ----------------------------------------------------------------
rscript <- file.path(R.home("bin"), "Rscript")
run_args <- c(shQuote(file.path(work, "DDRP_v3_patched.R")),
              "--spp", opts$spp, "--forecast_data", "SYNTH", "--start_year", year,
              "--start_doy", "1", "--end_doy", as.character(nrow(weather)), "--keep_leap", "0",
              "--region_param", "CTIFL_POINT", "--exclusions_stressunits", "1",
              "--soil_moisture", "0", "--pems", "0", "--mapA", "0", "--mapE", "0",
              "--mapL", "0", "--mapP", "0", "--out_dir", "run", "--out_option", "6",
              "--ncohort", "7", "--odd_gen_map", "0")
status <- system2(rscript, run_args, stdout = file.path(work, "ddrp_v3_stdout.txt"),
                  stderr = file.path(work, "ddrp_v3_stderr.txt"))
res <- file.path(work, "results", "run")
if (status != 0 || !file.exists(file.path(res, "Lifestage_cohort1.tif")))
  stop("Upstream run failed (status ", status, "); see ", work, "/ddrp_v3_*.txt and ",
       res, "/Logs_metadata")

# ---- Compare the centre cell with the level-1 golden outputs -----------------------------
centre <- function(file) as.numeric(values(rast(file.path(res, file)))[5, ])
level1 <- read.csv(file.path(ref_dir, opts$spp, opts$calctype, "cohort_daily.csv"))
cell1 <- read.csv(file.path(ref_dir, opts$spp, opts$calctype, "cell_daily.csv"))
issues <- character()
for (cohort in sort(unique(level1$cohort))) {
  ref <- level1[level1$cohort == cohort, ]
  st <- centre(sprintf("Lifestage_cohort%d.tif", cohort))
  ng <- centre(sprintf("NumGen_cohort%d.tif", cohort))
  bad <- which(st != ref$lifestage | ng != ref$numgen)
  if (length(bad)) issues <- c(issues, sprintf("cohort %d: %d day(s) differ, first %s", cohort,
                                               length(bad), ref$date[bad[1]]))
}
ddt <- centre("DDtotal_cohort1.tif")
bad <- which(abs(ddt - cell1$ddtotal) > 1)
if (length(bad)) issues <- c(issues, sprintf("DDtotal: %d day(s) differ by > 1 DD, first %s",
                                             length(bad), cell1$date[bad[1]]))
report <- c(sprintf("species=%s calctype=%s days=%d", opts$spp, opts$calctype, nrow(weather)),
            if (length(issues)) issues else "LEVEL2 OK: full ddrp_v3 script matches level-1 outputs")
writeLines(report, file.path(work, "level2_check.txt"))
cat(report, sep = "\n")
if (length(issues)) quit(status = 1)
