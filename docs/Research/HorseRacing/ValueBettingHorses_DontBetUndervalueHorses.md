---
title: "Value Betting Horses – Don't Bet Undervalue Horses (Forum Thread Analysis)"
aliases: ["Value Betting Horses Thread Analysis", "Don't Bet Undervalue Horses", "Undervalue Horses Theory"]
type: research
status: research
tags: [dutching, ev-analysis, forum, horse-racing, market-sentiment, research, staking, trading]
source: "https://www.theukbettingforum.co.uk/XenForo/threads/value-betting-horses.183874/page-4#post-825693"
data_contexts: [MarketSelectionsPriceHistoryData, MarketSelectionsTradedPricesData, WeightOfMoneyData]
date: 2026-11-19
---

# Value Betting Horses – "Don't Bet Undervalue Horses"

Analysis of a UK Betting Forum post in which a long-time form student posts a running list of
"value bets" at early bookmaker prices, cross-checks them against Betfair SP, and argues that the
real objective is not finding winners but **refusing to back horses whose price understates their
chance**.

**Reference:** [value betting horses. | Page 4 | The UK Betting Forum](https://www.theukbettingforum.co.uk/XenForo/threads/value-betting-horses.183874/page-4#post-825693)

---

## 1. What the post actually claims

| Claim | Evidence offered in the post |
| --- | --- |
| Value ≠ winners. The goal is to *not bet undervalued horses*, not to pick the most likely winner. | Author says he should have titled the thread "DON'T BET UNDERVALUE HORSES". |
| Bookmaker prices are structurally unusable: overround is applied at every stage of the show. | Rhetorical question "are they unbeatable?"; the author moved back to Betfair for this reason. |
| Betfair SP is the best public estimate of a horse's true chance. | "the betting public … gets it right with their final odds after race starts"; BSP has no margin built in. |
| Early selections move dramatically between posting and the off. | "selections early like this thread is fluctuating dramatically from time of putting them up till off". |
| The method is profitable so far. | 17 bets = +8.5 pts (running tally); 44 races bet, 20 winners, all dutched; shortest winner 7/4; only 3 of the 20 winners were under 5/2, the rest 3/1+. |
| 100 bets proves nothing. | Explicitly conceded twice: "100 bets is nothing", "even this list being behind after 100 bets is nothing". |

The author is candid that this is a curiosity project — "odds value in my eyes only … its bit of
fun putting them up" — not a validated system.

---

## 2. Sanity-checking the record keeping

The post runs **two scoreboards** and they are not reconciled:

- The posted list had **no winners on the day of the post**.
- "17 BETS = +8.5 PTS TOTAL" appears immediately after that, and is then followed by "not one
  winner on here yet **my system** was profitable today again" — so the +8.5 pts most likely belongs
  to the author's *private* system at Bet365 BOG, not to the thread's posted selections.
- Later he refers to "this list being behind after 100 bets", implying the public list is losing.

Two ordering checks matter more than the raw P&L:

1. **Strike-rate arithmetic.** 20 winners in 44 races is a 45.5% strike rate. With only 3 winners
   under 5/2 and 17 at 3/1 or bigger, a single-selection-per-race book would return roughly +80% to
   +100% before commission. Nothing at that scale survives; the number is either small-sample luck,
   a very loose definition of "winner", or prices recorded much shorter than quoted.
2. **Dutching breaks the mapping from strike rate to profit.** When several runners are dutched in
   the same race, a race is "won" whenever *any* selection lands, but the stake per race is a
   multiple of a single bet and a winning race only returns the dutched unit. A 45% race strike rate
   across dutched books is completely compatible with a loss.

**Conclusion:** the reported record cannot be used to infer edge. It is an anecdote, and a weak one.

---

## 3. The idea worth keeping

Strip out the record keeping and one testable hypothesis remains:

> A horse's price between the early bookmaker market and the Betfair SP contains information about
> its true chance. Selections whose price **shortens into the off** are being confirmed by money;
> selections whose price **drifts out** were over-bet early.

That is a **closing-line value (CLV)** hypothesis, and it is measurable without needing to know the
author's (undisclosed) selection method. It also reframes the author's "overround at every step"
complaint into something operational: the exchange's near-100% book is the benchmark you score
against, and the bookmaker's early price is the *opportunity*, not the truth.

Corollaries that follow from the post:

- **Favourite-longshot bias.** "Most likely winner" and "value" are independent. A 4/6 favourite can
  be the worst bet on the card if its true chance is 50%.
- **Timing is part of the edge.** If early prices genuinely fluctuate into the off, the timing of the
  bet is a decision variable, not an afterthought.
- **Dutching is variance control, not edge.** It smooths the P&L curve of a positive-EV set; it does
  nothing for a set with no edge. See [EVStakingForTop3Selections.md](./EVStakingForTop3Selections.md).
- **SP is a defensible benchmark but not a free lunch.** BSP is commission-free of bookmaker margin,
  yet it can be moved in thin markets and is unreliable as an execution price at size. See
  [BetfairSP.md](../BetfairSP.md).

---

## 4. What the post never provides

- No definition of "value" — no probability estimate, no fair-price model, no minimum-edge threshold.
- No selection criteria at all (form angle, ratings, market filter — none stated).
- No staking rules beyond "dutching".
- No closing-line record, so "profitable at BOG and therefore at BSP" is asserted, never shown.
- No account of commission, Premium Charge, or liquidity limits at the prices quoted.
- No distinction between the thread's public list and the private system in the running totals.

Any implementation must supply all of the above. Copying the post gives you a *label* ("value
betting"), not a method.

---

## 5. How to test this properly on Betfair

### 5.1 Capture the price path

For every runner, snapshot and store:

| Field | Purpose |
| --- | --- |
| `earlyPrice` at T-60 / T-30 / T-10 | The price available when the author would have posted |
| `bsp` | The benchmark fair price |
| `lastTradedPrice` pre-off | End-of-market consensus |
| `matchedVolume` / available size | Liquidity gate — a price you cannot get filled at is not a price |

Derived metrics:

```
driftPct  = (bsp - earlyPrice) / earlyPrice          # negative = shortened into the off
clv       = earlyPrice / bsp - 1                     # > 0 means you beat the closing price
```

Score selections on `clv`, never on winners. A bet that wins at a drifting price is a bad bet that
got lucky; a bet that loses after halving in price is a good bet that got unlucky.

### 5.2 Size the sample before you start

Per-bet return has standard deviation approximately `sd = sqrt(p(1-p)) * decimalOdds` with
`p = 1/decimalOdds`. To detect an edge of size `e` at roughly 95% confidence you need about
`n ≈ (2 * sd / e)^2` bets:

| Average price | sd per bet | Edge 5% | Edge 10% | Edge 20% |
| --- | --- | --- | --- | --- |
| 2.5 | 1.22 | ~2,400 bets | ~600 bets | ~150 bets |
| 4.0 | 1.73 | ~4,800 bets | ~1,200 bets | ~300 bets |

So a 100-bet trial at 3/1+ prices can only detect a completely implausible 30%+ edge. The author is
right that "100 bets is nothing" — but the consequence is that the thread can never settle the
question it was opened to answer.

### 5.3 Strategy shapes that follow

1. **Early back with CLV filter.** Back at the early price only when the model's fair price is
   shorter than the offered price by more than the commission-adjusted margin.
2. **Late confirmation.** Wait for the market to compress (T-5 to T-1) and back the runners whose
   price has shortened, using `MarketSelectionsPriceHistoryData` momentum.
3. **Lay the drifters.** The mirror trade: runners whose early price is materially shorter than the
   model's fair price and whose price is drifting are lay candidates — this is the closest
   expression of "don't bet undervalue horses".
4. **Dutch the top-k +EV set** with fractional Kelly or equal-profit dutching, sized on the CLV-filtered
   shortlist rather than on the number of bets.
5. **Whole-market pressure overlay.** Combine with `WeightOfMoneyData` so a shortening price is
   corroborated by traded volume rather than being a single-figure quote.
6. **Liquidity gate.** Reject the market if available size at the target price cannot absorb the
   stake at an acceptable slippage — thin-market BSP is the easiest way to fake a CLV number.

### 5.4 Guardrails

- Commission-aware break-even: at 2% commission the fair decimal price must be roughly 2% shorter
  than implied probability before the bet is worth taking; Premium Charge changes the threshold again.
- Cap the drift tolerance — a horse that shortens 60% into the off is usually news you did not have,
  not confirmation of your opinion.
- Record the market type and class; value patterns in 14-runner handicaps and 4-runner non-handicaps
  are not comparable.
- Freeze the selection rule before the trial. Retro-fitting "that one was obviously value" is exactly
  what makes forum records look profitable.

---

## 6. Verdict

| Dimension | Assessment |
| --- | --- |
| As a betting system | **Not usable as stated** — no selection rule, no staking rule, no threshold, unreconciled records. |
| As a hypothesis | **Useful** — the early-price → BSP drift is the only claim in the post with a measurable mechanism. |
| Effort to validate | Low. Price snapshots plus BSP are already available through `MarketSelectionsPriceHistoryData` / `MarketSelectionsTradedPricesData`. |
| Required sample | 300–5,000 bets depending on the edge size; 100 is nowhere near sufficient. |
| Most likely outcome | The "value" label will collapse into a generic price-movement filter; the edge, if any, will live in the drift model, not in the form study. |

**Practical takeaway:** treat this thread as a prompt to build a CLV measurement harness, not as a
strategy to port. If a signal survives CLV attribution over a few thousand bets, then dutching and
staking become interesting; before that, P&L is noise.

---

## 7. Related notes

- [BetfairSP.md](../BetfairSP.md) — what BSP is, its weaknesses, and market-impact effects.
- [HorseRacingWinnerRate.md](./HorseRacingWinnerRate.md) — empirical win rates by odds bucket, the
  baseline any value claim must beat.
- [EVStakingForTop3Selections.md](./EVStakingForTop3Selections.md) — Kelly vs dutching vs heuristic
  staking once a +EV set exists.
- [HorseRacing.md](./HorseRacing.md) — exchange-efficiency overview and where micro-structure edge lives.
- [HorseRacingTheResidualLiquidityGateAnalyst_V3.md](./HorseRacingTheResidualLiquidityGateAnalyst_V3.md)
  — liquidity-gated runner scoring for automated enable/disable decisions.
- [VanDerWheilBasePrinciples.md](./VanDerWheilBasePrinciples.md) — the form/class framework the author
  says he has been studying for 50 years.
