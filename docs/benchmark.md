# Benchmark

[日本語](benchmark.ja.md)

## Settings comparison

Measured on December 16, 2026, on an Apple M2 Max running macOS 27.2.1, Unity 6000.3.11f1 and Metal. The utility window measured 620 × 900. We used a development build of BoiledInspector 0.1.

We displayed all 240 fields. The 60 conditional fields were configured to be visible. We counted the labels in BoiledInspector and the open-source inspector. For the paid asset we toggled each of the 60 conditions individually and checked that content height changed by one field (20 px) each time. Total heights differed slightly. The layouts were not pixel-identical.

We measured this fixture alongside a separate fixture, using all three inspectors in each of 100 independent Unity launches. Each of the two condition orders and six inspector orders was combined and repeated eight times, for 96 launches. We added four predetermined orders, so the 240-field fixture was measured first in 50 launches and second in 50. The charts and tables below show only the all-visible fixture. Bars show medians. Whiskers and ranges in parentheses show P10–P90 (10th to 90th percentile, interpolated linearly between adjacent sorted values), not confidence intervals. Times are in milliseconds.

On attempt 46, Unity stopped responding during setup, before any timings were collected. We retried with the same configuration and order. The analysis includes all 100 successful launches; no timing samples were discarded. First-draw results pool the first, second and third inspector positions.

<div class="benchmark-table" role="region" aria-label="Measurement results" tabindex="0" markdown="block">

<!-- timings -->

| Fixture | Inspector | Open after warmup (ms) | One repaint (ms) | First draw · fixture measured first (ms) | First draw · fixture measured second (ms) | Deferred build (ms) | Condition check (ms) |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| All 240 fields shown | BoiledInspector | 20.28 (19.67–21.17) | 0.39 (0.36–0.42) | 105.34 (77.19–300.71) | 21.79 (20.63–22.71) | 33.79 (31.52–37.09) | 0.04745 (0.04539–0.04932) |
| All 240 fields shown | Paid asset | 42.90 (40.84–46.29) | 7.70 (7.34–8.07) | 242.02 (232.65–447.60) | 44.77 (42.70–48.25) | N/A | N/A |
| All 240 fields shown | Open-source | 139.02 (134.30–145.43) | 1.28 (1.20–1.34) | 230.41 (180.37–438.03) | 148.53 (140.28–154.87) | N/A | N/A |

<!-- /timings -->

</div>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/benchmark-first-show-dark.svg">
  <img src="images/benchmark-first-show-light.svg" alt="Open after warmup (ms). See the table for each median." width="560">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/benchmark-repaint-dark.svg">
  <img src="images/benchmark-repaint-light.svg" alt="One repaint (ms). See the table for each median." width="560">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/benchmark-first-open-dark.svg">
  <img src="images/benchmark-first-open-light.svg" alt="First draw of the first fixture (ms). See the table for each median." width="560">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/benchmark-second-open-dark.svg">
  <img src="images/benchmark-second-open-light.svg" alt="First draw of the second fixture (ms). See the table for each median." width="560">
</picture>

- Open after warmup: median of nine opens after discarding two warmups.
- One repaint: mean of 300 synchronous repaints after 30 warmups, with no changes.
- First draw: the first measurement for each fixture and inspector in that process, split into 50 launches for each fixture position. It does not time Unity startup or script reload.
- Deferred build: BoiledInspector builds the visible area first. Display time excludes building the offscreen fields in one pass.
- Condition check: BoiledInspector periodically rechecks visibility. This cost is separate from repaint time. Each run reports the mean of 500 passes after 20 warmups.

Display time runs from inspector creation through synchronous painting in a Unity batch-mode utility window. It does not measure time to the display, input latency or FPS.

We excluded foldouts because their initial states differed. Tables and nested lists also lacked equivalent layouts.

