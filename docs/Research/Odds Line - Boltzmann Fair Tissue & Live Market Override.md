# Odds Line — Boltzmann Fair Tissue & Live Market Override

**Research note derived from UK Betting Forum thread 183853**

| Field | Value |
|---|---|
| Source | https://www.theukbettingforum.co.uk/XenForo/threads/odds-line.183853/ |
| Target post | `#post-824415` (post id 824415) |
| Thread title | Odds Line |
| Forum section | The UK Betting Forum → The Inner Sanctum → Testing |
| Author | Chesham (all 3 posts) |
| Thread started | 2026-11-05 12:34 (as displayed by site) |
| Posts | 824378 (12:34), 824408 (17:23), 824415 (18:27) |
| Access | Members-only; retrieved from an authenticated session |
| Captured | Post text extracted verbatim from the rendered page |

> **Provenance caveat.** This thread sits in a restricted section and the author
> explicitly states he is avoiding a third party who lacks access to it. Treat this
> note as a private research digest. Do not republish the quoted content or
> attribute the method to its author in public.

---

## 1. What the thread is

Not an essay — a **running lab notebook**. The author is pressure-testing one
pipeline across consecutive races and posting each snapshot as he goes:

| Post | Stage | Race snapshot | Content |
|---|---|---|---|
| 824378 | T-10 min | Kempton, 11 rnrs, £47.8k matched, book 101.8% | Steamer/lay/drift triage, Shin de-vig table, execution plan |
| 824408 | T-5 min | different race, book 101.7% | Same triage, Shin de-vig table, 5% fractional Kelly slip |
| 824415 | pre-race | different race, 11 rnrs | **Pure-data Boltzmann fair tissue ladder** (no market input) |

Posts 824378 and 824408 are the *market* side (live Betfair book, de-vigged).
Post 824415 is the *model* side (market-free fair probabilities). The method is
the comparison of the two — hence the section heading repeated in both:
**"Live Shin Probabilities vs. Pure Data Boltzmann Tissue."**

---

## 2. The target post (824415) decoded

### 2.1 The formula

```
Pi = e^(−Di / 11.0) / Σ(j=1..11) e^(−Dj / 11.0)      ΣZ = 5.176
```

- `Di` = "RelDiff+1" — the runner's composite rating deficit relative to the
  top-rated runner, plus a floor of 1 so the best horse gets `D = 1.0`
  (not `0`, which would give probability `e^0 = 1`).
- `11.0` in the divisor: in post 824378 the identical construction is labelled
  **`T = 5.0`**, so the divisor is most likely the **softmax temperature**, not
  the field size. Here it is `11.0`, which coincidentally equals the number of
  runners — **pin this down before reimplementing** (see §4.2).
- `ΣZ` is the softmax partition function (denominator), published so the reader
  can audit the arithmetic.

**Why softmax at all:** it converts an ordinal rating scale into a proper
probability distribution that sums to 1, with `T` controlling sharpness. Low `T`
→ concentrate on the top-rated; high `T` → flatten toward the field. This is the
same family as a conditional-logit / Bradley–Terry choice model with a scaling
parameter.

### 2.2 The table as published

Composite ratings (EquiAnalytix + RaceIQ), then fair tissue:

| # | Horse (Stall) | Wgt | Pace × Draw A/E | PR% | Di | P Boltz | Fair odds | Verdict |
|---|---|---|---|---|---|---|---|---|
| 1 | National Pride (4) | 9-8 (-1) | PROM (1.05) | 71% | 1.0 | 17.6% | 5.68 (9/2) | Co-Primary Target |
| 2 | Roosike (12) | 9-8 (-1) | LED×High (1.90!) | 64% | 6.0 | 11.2% | 8.93 (8/1) | Co-Primary Engine Anchor |
| 3 | Absolute Diamond (7) | 9-1 (-8) | LED (1.58) | 76% | 8.0 | 9.3% | 10.75 (10/1) | Biomechanical Danger |
| 4 | Potters Margot (5) | 9-4 (-5) | LED (1.58) | 53% | 12.0 | 6.5% | 15.38 (14/1) | Tracker |
| 5 | Kigali (9) | 9-3 (-6) | LED×High (1.90) | 48% | 14.0 | 5.4% | 18.51 (18/1) | Value Saver |
| 6 | Californian Angel (11) | 9-8 (-1) | PROM (1.25) | 20% | 16.0 | 4.5% | 22.22 (21/1) | VETO Trap |
| 7 | Marhaba Ya Tayib (1) | 9-9 (Top) | LED×Low (1.42) | 17% | 17.0 | 4.1% | 24.39 (23/1) | Fade |
| 8 | Maliqui (3) | 8-13 (-10) | H/UP (0.66) | 60% | 19.0 | 3.4% | 29.41 (28/1) | Eliminated |

*Positions 9–11 omitted by the author "for brevity, all >30/1 Boltzmann Tissue."*

**Verdict taxonomy** (the reusable part — this is a rule vocabulary, not prose):

- **Co-Primary Target / Co-Primary Engine Anchor** — top-two, bettable, but split
  by *type*: one is form/class-driven, the other pace/draw-driven.
- **Biomechanical Danger** — best sectional index / speed figures but poor raw
  form; not a win bet, a threat to the selections.
- **Tracker** — mid-rank, monitor only.
- **Value Saver** — structural angle (draw + gate speed) at a price.
- **VETO Trap** — model likes the profile, structure says no (e.g. dead-last
  sectional index + 11th on speed).
- **Fade** — top weight and/or dead-last gate speed and/or unproven in the grade.
- **Eliminated** — hard structural disqualifier (hold-up run style vs. a
  front-runner-biased track, out of form).

### 2.3 The supporting vocabulary (from 824378 / 824408)

The whole method only makes sense with these terms, which are the author's own
labels — **none are defined formally anywhere in the thread**:

- **CONF (0–100)** — a conviction score combining drop magnitude and flow.
  Thresholds used: `≥55` = steamer grade; `≥55` on a *drifting* horse = veto.
- **Flow (£/min)** — turnover rate on the runner. `£918/min` was called
  "almost double the next closest" (`£513`) — verified: 1.79x.
- **BF PR** — market-to-tissue price ratio (e.g. `1.2x`, `3.0x`).
- **Sweet-Spot Drop** — drift/steam band of `12%–27%`; a drop inside it is
  treated as the institutional signature rather than noise.
- **Directional Drifter Veto** — rule: drifting **and** CONF ≥ 55 ⇒ active laying.
- **Stage 5 gatekeeper** — an unnamed multi-stage filter; stage 5 promotes a
  runner to executable.
- **FTH penalty** — first-time headgear, treated as a negative drift predictor.
- **Shin de-vig** — `Overround 101.8%, z ≈ 0.0018` (T-10) / `101.7%, z ≈ 0.0011`
  (T-5). Shin's method removes favourite–longshot bias rather than proportional
  vig. Very small `z` ⇒ essentially equivalent to normalising the book.
- **5% fractional Kelly** — stated stake-sizing frame for the T-5 slip.

---

## 3. The core claim

> "The market is violently overriding the pure handicap engine, forcing us to
> pivot to the smart money."

The pipeline deliberately builds two independent views and treats **disagreement
as the signal**:

1. **Tissue view** (this post) — market-free, derived from ratings only.
2. **Market view** (the Shin tables) — de-vigged live Betfair prices plus flow.

Three regimes fall out, and they are the actual tradable rules:

| Regime | Condition | Action |
|---|---|---|
| **Confirmed** | model and market agree, flow supports | back the steamer |
| **Override** | market disagrees hard, CONF very high (e.g. `CONF 80`) | **follow the money, discard the tissue** |
| **Veto** | model likes it, market drifts it directionally | fade/lay it |

The asymmetry is the interesting bit: the market is allowed to overrule the model
far more readily than the reverse. The model's job is to stop you backing a
steamer that the structure contradicts — not to generate bets on its own.

---

## 4. Audit findings

### 4.1 What reproduces exactly

All eight published percentages recompute to <0.1pp against `Z = 5.176`:

| Horse | Di | e^(−Di/11) | ÷ 5.176 | Published |
|---|---|---|---|---|
| National Pride | 1.0 | 0.91310 | 17.64% | 17.6% |
| Roosike | 6.0 | 0.57942 | 11.19% | 11.2% |
| Absolute Diamond | 8.0 | 0.48322 | 9.34% | 9.3% |
| Potters Margot | 12.0 | 0.33595 | 6.49% | 6.5% |
| Kigali | 14.0 | 0.28011 | 5.41% | 5.4% |
| Californian Angel | 16.0 | 0.23351 | 4.51% | 4.5% |
| Marhaba Ya Tayib | 17.0 | 0.21317 | 4.12% | 4.1% |
| Maliqui | 19.0 | 0.17774 | 3.43% | 3.4% |

Fractional-odds conversions are also internally consistent (17.6% → 9/2,
3.4% → 28/1, etc.).

### 4.2 `Z` does not reconcile with the omitted runners

Sum of the eight visible terms = **3.2162**. Published `Z = 5.176`, so the three
omitted runners must contribute **1.9598** — i.e. **37.9% of the book combined,
≈12.6% each (≈7/1)**.

But the author states those runners are **all >30/1** (≤3.2% each, ≈0.5 total).
If they are, `Z` should be **≈3.72**, which would inflate National Pride from
17.6% to **≈24.5%**.

**Three possible explanations, in order of likelihood:**

1. The `Di` ladder for runners 9–11 is far lower than the monotonic 19→ reading
   implies (they are not actually the longest shots on the rating gap).
2. `Z` was copied from a different run / different temperature than the `Di`
   column shown.
3. `11.0` is the **field size**, not the temperature, and the distribution was
   normalised differently.

**Consequence if (2) or (3):** every probability in the post is correct only
*relative* to a denominator that isn't the one documented — so the fair-odds
column is not independently reproducible, even though it is self-consistent.

### 4.3 Other inconsistencies

- **`T = 5.0` vs `11.0`** — post 824378 labels the same construction `T = 5.0`;
  post 824415 uses `11.0`. Different races may legitimately use different
  temperatures, but the thread never states how `T` is chosen. **This is the
  single biggest gap** — `T` fully determines the fair-odds ladder, and an
  unjustified `T` can manufacture or erase value at will.
- **Pre-race tissue vs live tissue are wildly divergent** and this is acknowledged,
  not resolved: Colombier `0.53%` pure → `27.15%` market. A 51x disagreement is
  not a model disagreement, it is evidence one of the inputs is broken or the two
  are measuring different things. The asterisk ("Global KL-Divergence is severe")
  is a label for the problem, not a diagnosis.
- **`KL-Divergence` is asserted qualitatively** ("severe", "extreme") with no
  value, no baseline, and no threshold. `BF PR` (market/tissue ratio) is
  introduced as the de facto proxy.
- **Directional asymmetry in the rules.** A drift with high CONF = institutional
  lay. A steam with high CONF = follow the money. But a *drift* with *low* CONF
  is also a fade ("Dead: +81.2% drift"). Almost every observation resolves to an
  actionable signal — there is no "no signal" bucket and no stated base rate, so
  the framework cannot be falsified from the posts alone.
- **No results.** No post says what happened. The thread has no P/L, no
  settled-race outcome, no hit rate. Every claim is ex-ante.
- **Unverifiable black boxes.** `RaceIQ`, `EquiAnalytix`, `OPER`, `PEAK`,
  `Stage 5`, `+45% Kempton Front-Runner bias`, `sweet-spot 12–27%`,
  `CONF 59`, `z ≈ 0.0018` — no definitions, no derivation, no data. The
  `+45%` bias and the `12–27%` band are the two load-bearing numeric parameters
  and both are bare assertions.

---

## 5. Relevance to this project (BetfairAiTrading)

The value here is **architectural, not numerical**. The thread is a worked
example of a two-model divergence system. Mapping to components:

| Thread concept | Project analogue |
|---|---|
| Pure-data Boltzmann tissue (§2.1) | fair-value / no-vig price model, independent of market |
| Shin de-vig (`z ≈ 0.0018`) | book normalisation; Shin vs proportional vs logarithmic |
| `Flow (£/min)` | traded-volume rate as a momentum feature |
| `CONF` score | composite conviction feature — the thing actually being traded |
| `Di` (RelDiff+1) | ordinal rating → cardinal probability transform |
| Sweet-spot drop 12–27% | price-movement band filter (needs independent calibration) |
| Directional Drifter Veto | rule layer: movement direction × conviction |
| Verdict taxonomy | explainable per-runner label set for logging/audit |
| Override vs Veto asymmetry | decision policy between model and market |

**What is worth taking:**

1. **The regime split** (Confirmed / Override / Veto) — a clean three-state policy
   that is easy to implement and easy to log.
2. **Publishing the partition function** — the author's habit of exposing `ΣZ`
   and the `Di` ladder is what made the audit in §4 possible. Adopt it: every
   generated price should be reproducible from logged inputs.
3. **Verdict labels over prose** — an enumerable taxonomy makes backtest slicing
   trivial ("how did VETO Trap runners actually fare?").
4. **Softmax for rating→probability** — appropriate, and the `RelDiff+1` floor is
   a real implementation detail worth copying.

**What is worth rejecting / must be rebuilt from scratch:**

1. **Any fixed magic number** — `12–27%`, `CONF ≥ 55`, `+45% bias`. These are
   curve-fit to unstated data. Derive them from our own settled-race corpus.
2. **Unjustified softmax temperature.** `T` must be **fitted** (e.g. maximise
   out-of-sample log-loss of fair tissue vs results), not chosen per race by hand.
3. **Directionless evidence.** We need the post-hoc hit rate the thread never
   supplies. Any implementation must log prediction → settlement → P/L.
4. **Vendor-signal dependency.** `RaceIQ`/`EquiAnalytix` cannot be imported.
   Only publicly derivable inputs (official ratings, weights, sectional times,
   draw, Betfair price/volume history) are usable.

**Suggested first experiment:** reproduce the §2.1 softmax on our own data with
`T` fitted rather than asserted, then measure how often the three regimes
(Confirmed / Override / Veto) actually separate in outcomes. That single test
either validates the framework or kills it — and it costs nothing but settled
results we already hold.

---

## 6. Open questions

1. How is `T` selected? Fixed per market type? Fitted? Changed intraday?
2. What exactly feeds `Di`, and how are the EquiAnalytix and RaceIQ scores weighted
   into one number? (The `Di` ladder skips values: 1, 6, 8, 12, 14, 16, 17, 19 —
   irregular, so the composition rule is unknown.)
3. What are the three omitted runners' `Di` values? Needed to close §4.2.
4. Is `CONF` a score, a percentile, or a likelihood? The thresholds `55`, `58`,
   `80` are used as if absolute.
5. What is the actual hit rate of each verdict class?

---

## 7. Status

- **Post text captured:** complete, verbatim, all 3 posts.
- **Verified:** all 8 published probabilities reproduce against the stated `Z`;
  all percentage-move arithmetic checked (e.g. 4.3 → 3.6 = −16.3% ✓,
  3.55 → 3.95 = +11.3% ✓, `£918` = 1.79x `£513` ✓).
- **Failed to verify:** `Z = 5.176` vs the omitted runners (§4.2); temperature
  selection; every proprietary score; every outcome claim (none exist).
- **Assessment:** coherent, internally consistent in its arithmetic, and
  **wholly unvalidated**. Useful as a design pattern. Not usable as evidence.

---