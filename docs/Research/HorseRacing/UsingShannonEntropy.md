---
title: "Using Shannon Entropy and HHI in Betfair Horse Racing Markets"
aliases: ["Using Shannon Entropy and HHI in Betfair Horse Racing Markets"]
type: research
tags: [horse-racing, market-sentiment, research]
source: "https://www.theukbettingforum.co.uk/XenForo/threads/uk-betting-forum-%E2%80%93-start-here-ask-share-tip.183901/#post-827274"
---


# Using Shannon Entropy and HHI in Betfair Horse Racing Markets

## Overview

Shannon Entropy and the Herfindahl-Hirschman Index (HHI) are market structure metrics that measure how probability is distributed across runners in a race.

Neither metric predicts the winner directly.

Their primary purpose is to classify races according to market competitiveness, concentration of probability, and overall race structure.

These metrics are best viewed as market-state indicators rather than horse-selection systems.

---

# Core Concepts

## Shannon Entropy

Shannon Entropy measures the uncertainty within a probability distribution.

In horse racing markets:

- High entropy indicates an open and competitive race.
- Low entropy indicates a concentrated market with one or two dominant contenders.

Typical interpretation:

| Entropy Level | Meaning |
|--------------|----------|
| Low | Strong favourite(s), concentrated market |
| Medium | Moderately competitive market |
| High | Open race with many realistic contenders |

Entropy provides a normalized measure of how evenly market probability is distributed across all runners.

---

## Herfindahl-Hirschman Index (HHI)

HHI measures market concentration.

Characteristics:

- High HHI = concentrated market.
- Low HHI = competitive market.

The relationship with entropy is largely inverse:

| Market Structure | Entropy | HHI |
|-----------------|----------|-----|
| Strong favourite | Low | High |
| Open handicap | High | Low |

Both metrics describe similar aspects of race structure from different perspectives.

---

## Effective Number of Runners

An alternative interpretation of entropy is the "effective number of runners."

Rather than focusing on how many horses are declared, the metric estimates how many runners have meaningful winning chances according to the market.

Example:

- 20 runners declared
- Effective runners = 6.5

Interpretation:

The market behaves as if only 6.5 runners possess realistic winning probabilities.

This can often be more intuitive than using raw entropy values.

---

# What Entropy Does NOT Measure

A common misconception is that entropy measures how informed a market is.

This is incorrect.

Entropy only measures the distribution of probabilities.

It does not measure:

- Market efficiency
- Market accuracy
- Information quality
- Forecast correctness

Two races may have identical entropy values while one market is highly efficient and the other poorly informed.

Entropy describes structure, not accuracy.

---

# Practical Betting Applications

## 1. Race Classification

The most straightforward use of entropy is race classification.

Example:

| Entropy Range | Race Type |
|--------------|------------|
| 0.00 - 0.30 | Strongly concentrated |
| 0.30 - 0.50 | Moderately concentrated |
| 0.50 - 0.70 | Competitive |
| 0.70 - 1.00 | Highly competitive |

This allows strategies to be evaluated separately across different market conditions.

---

## 2. Favourite Backing Strategy

### Idea

Strong favourites may perform differently in low-entropy races compared to high-entropy races.

### Process

- Identify races with low entropy.
- Focus on market leaders.
- Test whether favourites outperform expectations in these environments.

### Rationale

Low entropy indicates strong market agreement regarding likely winners.

---

## 3. Favourite Laying Strategy

### Idea

Short-priced favourites may be vulnerable when overall race entropy remains relatively high.

### Process

- Identify favourites trading at short odds.
- Compare races with similar favourite prices but different entropy values.
- Assess whether high-entropy races produce weaker favourite performance.

### Rationale

A short-priced favourite inside a competitive race may be more vulnerable than the odds imply.

---

## 4. Value-Hunting in Competitive Markets

### Idea

Value opportunities may exist more frequently in highly competitive races.

### Process

- Restrict analysis to high-entropy races.
- Search for runners whose estimated probability exceeds market probability.
- Ignore races with low entropy.

### Rationale

Open races create greater uncertainty and may allow pricing inefficiencies to emerge.

---

## 5. Entropy Regime Switching

### Idea

Different betting systems may perform better under different market structures.

### Process

- Calculate entropy for every race.
- Group historical results by entropy levels.
- Measure strategy performance within each category.

### Rationale

A profitable edge may only exist within specific market conditions.

Example findings:

- Strategy A performs best in low-entropy races.
- Strategy B performs best in high-entropy races.

Entropy becomes a strategy-selection mechanism.

---

## 6. Entropy Change Analysis

### Idea

Changes in entropy can reveal shifts in market confidence.

### Process

Calculate entropy at:

- 60 minutes before the off
- 10 minutes before the off
- BSP

Track:

- Increasing entropy
- Decreasing entropy

### Rationale

If entropy falls significantly, market probability is becoming concentrated around fewer runners.

This may indicate strengthening market conviction.

---

## 7. Probability Gain Strategy

### Idea

Combine entropy changes with individual runner probability changes.

### Process

- Monitor races where entropy declines.
- Identify runners gaining the most market probability.
- Track their performance separately.

### Rationale

A runner attracting probability while the entire market becomes more concentrated may represent the focal point of market opinion.

This is typically more actionable than entropy alone.

---

# Recommended Market Features

Entropy should generally be considered part of a broader market-analysis framework.

Useful companion metrics include:

- Shannon Entropy
- HHI
- Effective Number of Runners
- Favourite Probability
- Top-3 Probability Share
- Top-5 Probability Share
- Probability Rank
- Probability Change
- Entropy Change
- Number of Runners

Together these metrics provide a detailed description of market structure.

---

# Key Conclusion

Shannon Entropy and HHI are not horse-selection systems.

They will not tell you which horse to back.

Their greatest value lies in:

1. Classifying market structure.
2. Identifying race competitiveness.
3. Segmenting historical data.
4. Determining when particular strategies are most effective.
5. Measuring changes in market concentration over time.

The most practical use of entropy in Betfair trading is as a market-state filter and strategy-switching variable rather than as a direct predictor of race winners.