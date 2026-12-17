# Single-sine degree-day method with horizontal upper cutoff, added to ddrp_v3
# for the CTIFL parity harness (ddrp_v3 only ships average, triangle and
# triangle_vert). Written independently from the C# engine, from:
#   Baskerville G.L., Emin P. (1969) Ecology 50:514-517.
#   Zalom F.G. et al. (1983) Degree-days: the calculation and use of heat units
#   in pest management. UC DANR Leaflet 21373 (single sine, horizontal cutoff).
# Vectorized like the upstream AvgDD/TriDD functions (works on matrices).
SineDD <- function(tmax, tmin, LDT, UDT) {
  M <- (tmax + tmin) / 2   # mean temperature
  A <- (tmax - tmin) / 2   # half amplitude
  # Avoid division by zero when tmax == tmin (handled by the first branches)
  Asafe <- ifelse(A > 0, A, 1)
  th1 <- asin(pmin(1, pmax(-1, (LDT - M) / Asafe)))
  th2 <- asin(pmin(1, pmax(-1, (UDT - M) / Asafe)))
  # Case: curve entirely above the upper threshold
  above_udt <- UDT - LDT
  # Case: curve entirely between thresholds
  between <- M - LDT
  # Case: intercepted by the lower threshold only
  lower_only <- ((M - LDT) * (pi / 2 - th1) + A * cos(th1)) / pi
  # Case: intercepted by the upper threshold only
  upper_only <- ((M - LDT) * (th2 + pi / 2) + (UDT - LDT) * (pi / 2 - th2) -
                   A * cos(th2)) / pi
  # Case: intercepted by both thresholds
  both <- ((M - LDT) * (th2 - th1) + A * (cos(th1) - cos(th2)) +
             (UDT - LDT) * (pi / 2 - th2)) / pi
  ifelse(tmax <= LDT, 0,
    ifelse(tmin >= UDT, above_udt,
      ifelse(tmin >= LDT & tmax <= UDT, between,
        ifelse(tmin < LDT & tmax <= UDT, lower_only,
          ifelse(tmin >= LDT & tmax > UDT, upper_only, both)))))
}
