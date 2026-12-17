# Generates the deterministic synthetic weather fixture used by the parity
# harness. One non-leap year of daily tmin/tmax (degC, 0.1 precision) with an
# annual cycle, seeded noise and injected edge cases so that every branch of
# the degree-day formulas and of the climate-stress logic is exercised.
# Usage: Rscript make_weather.R <output.csv>
args <- commandArgs(trailingOnly = TRUE)
out <- if (length(args) >= 1) args[1] else "weather/synthetic_2023.csv"

set.seed(20261201)
dates <- seq(as.Date("2023-01-01"), as.Date("2023-12-31"), by = "day")
d <- seq_along(dates)
tmean <- 12.5 + 11 * sin(2 * pi * (d - 110) / 365) + rnorm(length(d), 0, 2.5)
half_range <- pmax(0.5, 5 + 2.5 * sin(2 * pi * (d - 80) / 365) + rnorm(length(d), 0, 1.2))
tmin <- round(tmean - half_range, 1)
tmax <- round(tmean + half_range, 1)

# Edge cases (day index -> tmin, tmax)
edge <- rbind(
  c(10, -18.0, -9.5),   # deep frost, tmax below every LDT
  c(11, -14.2, -2.0),
  c(40, 3.0, 3.0),      # tmax == tmin
  c(120, 10.0, 10.0),   # tmax == tmin == common LDT
  c(196, 31.0, 39.5),   # tmin above some UDT, heat stress
  c(197, 34.5, 41.2),   # tmin above every UDT
  c(198, 30.0, 30.0),   # tmax == tmin == common UDT
  c(199, 24.0, 38.0),   # crosses upper threshold only
  c(200, 8.0, 37.0),    # crosses both thresholds
  c(330, -6.0, 4.4)     # crosses lower threshold only, cold
)
tmin[edge[, 1]] <- edge[, 2]
tmax[edge[, 1]] <- edge[, 3]

dir.create(dirname(out), showWarnings = FALSE, recursive = TRUE)
write.csv(data.frame(date = format(dates, "%Y-%m-%d"), tmin = tmin, tmax = tmax),
          out, row.names = FALSE, quote = FALSE)
cat("Wrote", length(d), "days to", out, "\n")
