---
title: "Agentic Bfexplorer: Auditing a Live Strategy and Simulating a Dutching Alternative"
aliases: ["Agentic Bfexplorer Dutching Counterfactual", "Execute Console Script Live Audit", "Agentic Live Debugging with Bfexplorer"]
type: post
tags: [automation, bfexplorer, dutching, fsharp, horse-racing, mcp, post, strategy, trading]
date: 2026-11-08
---

# Agentic Bfexplorer: Auditing a Live Strategy and Simulating a Dutching Alternative

![Agentic live debugging: Bfexplorer running the strategy on the left, the AI agent reading and writing settlement code on the right](images/AgenticBfexplorerLiveDebugging.png)

Most "AI + betting" demos stop at the analysis. This one is different: **the AI agent talked directly to a running Bfexplorer instance**, read the settlement data of strategies that were actually live, wrote its own F# settlement script, executed it inside the application, and returned a counterfactual — *"what would these same races have paid if we had dutched instead of backing a single winner?"*

No CSV export. No copy-paste. No manual script run.

---

## The short version

| Step | Who did it | What happened |
| :--- | :--- | :--- |
| 1 | Human | Started Bfexplorer with strategies already running (JIB Strategy, Handicapper, NRS) |
| 2 | Agent | Queried the app over MCP: which markets are open/monitored, what is matched, what the live pick is |
| 3 | Agent | Was asked: *"what if we had run dutching instead?"* |
| 4 | Agent | Wrote a new console script (`DutchSettlement.fsx`) using the `IBfexplorerConsole` API |
| 5 | Agent | Executed that script in the running app with the MCP tool **Execute Console Script** |
| 6 | Both | Read the returned table, compared single-pick vs dutch settlement, and opened a real hole in the entry criteria |

Result of that one loop: the same picks, settled as **2+ runner dutches, returned +17.6% ROI** where the **single-runner "dutches" returned −41.2%**.

---

## The setup

The market on screen was `Ffos Las 8th Nov - 17:12 2m Hcap` — a small, thin handicap with 4 runners in the window (Pure Carbon, Rula Bula, Cantara, Imperial Regal), £2,849 matched at the time of capture. That is exactly the kind of market where a single-winner strategy is fragile: one non-runner, one abandoned front-runner, or one market move and the entire pick collapses.

That is what made the dutching question worth asking. Not as a backtest on paper — as a comparison against **the strategies that were running right now**, on the races they had just traded.

---

## Step 1 — The agent reads the live app, not a report

The important architectural detail: the agent does not have a "model of Bfexplorer". It has **tools**. Roughly 25 of them, split into market discovery, data contexts, strategy management, results, and application control:

| MCP tool | What the agent used it for here |
| :--- | :--- |
| `getMonitoredMarkets` | See what Bfexplorer is currently watching |
| `getAllStrategySettings` / `getStrategySetting` | Identify the strategies that were running (`JIB Strategy`, `Handicapper Strategy`, `NRS Strategy`) |
| `getDataContext` | Pull the data context the running strategy had stored for a market/selection |
| `getAllBetResults` | Get settled bet results from closed markets |
| `executeConsoleScript` | **Run the agent's own F# scripts inside the live application** |

So the first exchange was not "here is a spreadsheet, analyse it". It was: *read the state of the running system*. That is what makes the second half of this post possible — the audit and the counterfactual are computed on the same data the live strategy produced.

---

## Step 2 — The question that started it

After a live strategy test, the ask was deliberately narrow:

> "Check the current data from the running strategy — and simulate what the results would be if we ran a dutching strategy instead."

Two things are being requested at once:

1. **An audit of what happened** — which races settled, how the picks did, where the losses came from.
2. **A counterfactual** — re-settle the *same* races under a *different* staking model.

Bfexplorer already has a native dutching strategy (`Place Dutching Bets`) with `DutchingType = RequiredProfit | TotalStake`, `NumberOfSelections`, and selection sorting. But you cannot re-run it against history from the strategy you just traded — so the honest way to answer is to **re-settle the settled picks** with dutch arithmetic. That requires code, run in the app, against the app's own settlement data.

---

## Step 3 — The agent writes the script

This is the part that surprises people. The agent did not need me to scaffold anything. It produced a runnable console script, `DutchSettlement.fsx`, in the scripts folder:

```fsharp
// DutchSettlement.fsx  (abridged)
let hit = if settlement.Profit > 0.0 then "WON " else "lost"

printfn "%-34s %-46s %-18s %s %s %+9.2f"
    settlement.Market.MarketFullName
    picks
    winnerName
    hit
    settlement.Profit

/// <summary>
/// Execute
/// </summary>
/// <param name="bfexplorer">bfexplorer</param>
let Execute (bfexplorer : IBfexplorerConsole) =
    match tryGetParameters () with
    | None ->
        printfn "Strategy setting '%s' was not found in MyBots." settingName
    | Some parameters ->
        let markets =
            bfexplorer.OpenMarkets
            |> Seq.filter isClosedMarket
            |> Seq.filter (isMarketEligible parameters)
            |> Seq.sortBy (fun market -> market.MarketInfo.StartTime)
            |> Seq.toList

        let settlements = markets |> List.choose (settleSeq parameters)

        printfn ""
        printfn "=== Settlement of the dutch bets, up to %d runners at StartPrice, %.2f staked per market ==="
            maximumSelections totalStake
        printfn "Criteria from '%s':" settingName
        printfn ""

        settlements
        |> List.sortBy (fun settlement -> settlement.Market.MarketInfo.StartTime)
        |> List.iter reportSettlement

        let staked  = totalStake * float settlements.Length
        let total   = settlements |> List.sumBy (fun settlement -> settlement.Profit)
        let won     = settlements |> List.filter (fun settlement -> settlement.Profit > 0.0) |> List.length

        let dutches = settlements |> List.filter (fun settlement -> settlement.Picks.Length > 1)
        let singles = settlements |> List.filter (fun settlement -> settlement.Picks.Length = 1)
```

![DutchSettlement.fsx written by the AI agent inside the project](images/CodeWrittenByAI.png)

What matters about this code, from a trader's point of view:

- **It runs inside the application.** `Execute (bfexplorer : IBfexplorerConsole)` is the console entry point — the same shape as any hand-written Bfexplorer script.
- **It reads real markets, not files.** `bfexplorer.OpenMarkets`, `isClosedMarket`, `StartTime` sorting — the script works on what the app knows.
- **It re-uses the running strategy's own criteria.** Parameters come from the strategy setting in `MyBots`, so the counterfactual is applied to *the picks the live strategy actually made*, not to picks invented for the experiment.
- **It splits the output** into `dutches` (`Picks.Length > 1`) and `singles`, so the two staking models are separated in the report — which is the entire point.

---

## Step 4 — Executing it in the live app

The execution step is a single MCP call — **Execute Console Script** with the file path. The script runs in the Bfexplorer console, prints to the console output panel, and the agent reads the text back as its tool result:

```
11/8/2026 17:10:13   The strategy execution of 'Bots PEACOCK' executed.
11/8/2026 17:10:56   Trade profit on market Ffos Las 8th Nov - 17:12 2m Hcap, selection: Pure Carbon. Bet position has been closed ...
11/8/2026 17:10:56   Trade profit on market Ffos Las 8th Nov - 17:12 2m Hcap, selection: Pure Carbon. Laying bet: 100.0 @ 3.54
...
=== Settlement of the dutch bets, up to 3 runners at StartPrice, 100.00 staked per market ===
```

No file round-trip, no "run this yourself and tell me the output". The loop is closed inside the application.

---

## Step 5 — The numbers

The settlement summary from that run (stake £100/market, up to 3 runners):

| Group | Bets | Staked | Won | Net | ROI |
| :--- | ---: | ---: | ---: | ---: | ---: |
| All bets | 25 | 2,500.00 | 9 | **+146.47** | **+5.9%** |
| Real dutches (2+ runners) | 20 | 2,000.00 | 8 | **+352.47** | **+17.6%** |
| — of which 3 runners | 13 | 1,300.00 | 4 | +220.72 | +17.0% |
| — of which 2 runners | 7 | 700.00 | 4 | +131.75 | +18.8% |
| Single-runner "dutches" | 5 | 500.00 | 1 | **−206.00** | **−41.2%** |

Read that table as a diagnosis, not a celebration:

1. **The multi-runner dutches carried the whole session.** +17.6% on 20 bets is the reason the aggregate is positive at all.
2. **The single-runner cases are the hole.** 5 bets, 1 win, −£206. A "dutch" of one selection is just a flat back at the pick price — and it lost money at −41.2% ROI. When the criteria allow a single runner, the strategy is silently reverting to the behaviour the dutching was supposed to replace.
3. **The 2-runner and 3-runner dutches behaved consistently** (+18.8% vs +17.0%). That consistency across different race shapes is more interesting than the headline ROI — it suggests the edge is in *coverage*, not in *selection*.
4. **Strike rate alone would have misled you.** 4 wins from 13 three-runner dutches (≈31%) sounds weak, yet it returned +17.0%. A dutch does not need to win often; it needs the covered prices to be collectively underpriced.

That last point is the practical takeaway: a 32% strike rate covering 12–3.7× the stake can still be a losing session or a winning one — the staking model decides which. The agent's sentence in the screenshot says it well: *"The dutch rescued races the single bet lost."*

---

## Step 6 — Two structural losses the table exposed

The per-market report named the losers rather than hiding them in an aggregate:

- **Kelso 15:00** — dutched the 2.08 favourite with 8.40 and the race went to Golden Point.
- **Southwell 16:50** — dutched the 3.20 favourite with 7.60 and an 80.0 longshot won.
- **Palms Oasis** — a 2-runner dutch has *no cover* for "neither of ours".

Those are not staking failures. They are **selection failures that dutching cannot repair**: if the winner is outside the covered set, a dutch simply loses more slowly than a single big back. Which is why the same run produced the obvious next question — *was the single runner coming from the criteria, or from the market having only one eligible runner?* The follow-up in the same session was to test the script with `NumberOfSelections` forced to a minimum of 2, so the fallback path is removed rather than tolerated.

---

## Why this workflow is the actual feature

The image at the top of this post is worth reading twice. On the left: Bfexplorer, mid-session, strategies running, markets streaming. On the right: an AI agent with a settlement report and the source file it just wrote.

The capability is not "AI can do maths". It is:

| Old loop | Agentic loop |
| :--- | :--- |
| Export results to CSV | Agent reads results over MCP |
| Write a script, compile, load it | Agent writes the script and runs it |
| Run the script, copy output | Output returns as a tool result |
| Iterate tomorrow | Iterate in the same conversation |

The **Execute Console Script** tool is what closes it. Everything before it — the market list, the strategy settings, the data contexts, the bet results — was already reachable over MCP. Adding "and you may run your own F# inside the console" turns a read-only assistant into something that can *measure* an idea on live data in seconds.

---

## What this simulation is — and what it is not

Being precise here matters more than the ROI number:

- **It is a modelled settlement.** The picks and criteria are real; the settlement is recomputed at `StartPrice` with a fixed stake per market. These are *not* observed matched bets.
- **No slippage, no partial fills, no rule-4, no commission modelling** in the basic form — a real dutch on 3 runners at SP in a thin market will not fill exactly as arithmetically specified.
- **Stake rounding and the minimum bet size** can quietly break the arithmetic on small markets (a £0.30 leg is not placeable).
- **Sample size:** 25 settlements from one session. Enough to diagnose a structural hole, nowhere near enough to conclude an edge.
- **Selection leakage:** it uses the live strategy's picks, which is the right comparison, but it also inherits that strategy's biases.

Treat the output as a **decision-support instrument**, not a P&L promise. That is exactly the right use of an agentic loop: it makes the *question* cheap, so you can afford to ask it more often.

---

## Prompt patterns that worked

Short, tool-aware, and specific about the comparison being requested:

> "Check the current data from the running strategy — and simulate what the results would be if we ran a dutching strategy instead."

> "Run the settlement script again, but force a minimum of 2 runners, and split the totals into 2-runner and 3-runner groups."

> "Which markets in the report lost, and was the winner inside the covered set?"

Why these work: each one names an **action** (check, simulate, split, list) and an **object** the app already exposes (running strategy, settlement, markets). The agent can map that onto `getAllStrategySettings`, `executeConsoleScript`, and the values in the returned table.

---

## Where I would take this next

1. **Promote the counterfactual into a strategy setting** — run `Place Dutching Bets` with `NumberOfSelections = 3`, `DutchingType = TotalStake` as a live parallel strategy, and compare observed fills against this modelled baseline.
2. **Add commission and rule-4** to the settlement model so the comparison is net-of-cost.
3. **Log prediction → settlement → P&L** as a data context, so the agent's audits become inputs instead of one-off reports.
4. **Kill the single-runner fallback** — either require ≥2 eligible selections or refuse to bet. The −41.2% row is the argument.

---

*Tools and types referenced: Bfexplorer MCP `executeConsoleScript`, `getMonitoredMarkets`, `getAllStrategySettings`, `getDataContext`, `getAllBetResults`; console entry point `IBfexplorerConsole.Execute`; strategy templates `Place Dutching Bets`, `Dutch Bet Aggregation`. Screenshots from a live Bfexplorer session on `Ffos Las 8th Nov - 17:12 2m Hcap`.*
