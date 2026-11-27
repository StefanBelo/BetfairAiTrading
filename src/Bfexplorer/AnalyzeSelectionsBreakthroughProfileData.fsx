module BfexplorerScript

//(*
#I @"E:\Projects\Bfexplorer\Development\Applications\BeloSoft.Bfexplorer.App\bin\Release\net10.0-windows"
//#I @"E:\Projects\Bfexplorer\Development\Applications\BeloSoft.Bfexplorer.App\bin\Debug\net10.0-windows"

#r "BeloSoft.Data.dll"
#r "BeloSoft.Bfexplorer.Domain.dll"
#r "BeloSoft.Bfexplorer.Trading.dll"
#r "BeloSoft.Bfexplorer.Service.Core.dll"
#r "BeloSoft.Bfexplorer.DataIndicators.dll"
#r "BeloSoft.Bfexplorer.NigelsNotebookProvider.dll"
#r "BeloSoft.Bfexplorer.RacingTvProvider.dll"
#r "BeloSoft.Bfexplorer.AiPromptBots.Bot.dll"
//*)

open BeloSoft.Data
open BeloSoft.Bfexplorer.Domain
open BeloSoft.Bfexplorer.Trading
open BeloSoft.Bfexplorer.Service

open BeloSoft.Bfexplorer.AiPromptBots.Models
open BeloSoft.Bfexplorer.AiPromptBots.BreakthroughProfileModels

[<Literal>]
let Stake = 10.0

[<Literal>]
let NumberOfBets = 3

[<Literal>]
let MinimalPrice = 3.0

[<Literal>]
let MaximalPrice = 5.0

let tryGetMarketMetricsBreakthroughProfileData (market : Market) =
    market.GetData<MarketMetrics> "MarketMetricsBreakthroughProfileData"

let tryGetSelectionsBreakthroughProfileData (filterSelectionData : SelectionBreakthroughProfileData -> bool) (market : Market) =
    match market.GetData<SelectionBreakthroughProfileData list> "SelectionsBreakthroughProfileData" with
    | Some selectionsData ->

        let mySelectionsData = selectionsData |> List.filter filterSelectionData

        if mySelectionsData.IsEmpty
        then
            None
        else
            Some mySelectionsData

    | None -> None
    
let toStartTime (market : Market) =
    market.MarketInfo.StartTime.ToString "HH:mm"

let tryGetSelectionDataForOpenTrade (market : Market, selectionsData : SelectionBreakthroughProfileData list) =
    let selectionIdentity = 
        market.Bets 
        |> Seq.head
        |> fun bet -> bet.Selection.Identity

    selectionsData 
    |> List.tryFind (fun selectionData -> selectionData.Selection.Identity = selectionIdentity)
    |> Option.bind (fun selectionData -> if isNotRemovedSelection selectionData.Selection then Some selectionData else None)

let tryGetSelectionDataWinner (market : Market, selectionsData : SelectionBreakthroughProfileData list) =
    selectionsData |> List.tryFind (fun selectionData -> isWinnerSelection selectionData.Selection)

let noMarketMetricsFilter (marketMetrics : MarketMetrics) =
    true

let myMarketMetricsFilter (marketMetrics : MarketMetrics) =
    (* marketMetrics.Runners = marketMetrics.RatableRunners && *) marketMetrics.MarketAgreement >= 0.05

let isNotRemovedSelectionSelectionData (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelection selectionData.Selection

let filterSelectionDataByBetterRankDelta (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData && selectionData.ModelProbability >= 10.0 && selectionData.RankDelta > 0

let filterSelectionDataByEqualRank (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData && selectionData.ModelProbability > 0.0 && selectionData.RankDelta = 0

let filterSelectionDataByAI (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData 
    //&& selectionData.Candidate && selectionData.Similarity > 0.0 
    && selectionData.ProbabilityDifference > 0.0 && selectionData.RankDelta > 0

let myTradeFilterSelectionData (selectionData : SelectionBreakthroughProfileData) =
    true

let myBackBetFilterSelectionData (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData 
    && selectionData.ModelProbability > 0.0 && selectionData.ProbabilityDifference > 0.0 
    //&& selectionData.StartPrice > MinimalPrice

let myLayBetFilterSelectionDataByAI (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData 
        && 
    (
        let rankDelta = selectionData.RankDelta

        rankDelta < 0 && (* abs rankDelta > 2 && *)
        selectionData.ModelProbability > 0.0 && selectionData.ProbabilityDifference < 0 && 
        selectionData.StartPrice <= MaximalPrice
    )

let reportMyTrade (market : Market) = maybe {
    if market.HaveMatchedBets
    then
        //let! marketMetrics = tryGetMarketMetricsBreakthroughProfileData market
        let! selectionsData = tryGetSelectionsBreakthroughProfileData myTradeFilterSelectionData market
        let! selectionData = tryGetSelectionDataForOpenTrade (market, selectionsData)
        
        let selection = selectionData.Selection
        
        let profitAtTime = 
            let aProfitAtTime = 
                let raceStartTime = market.MarketInfo.StartTime
                let time = raceStartTime.AddSeconds -5.0

                market.ProfitHistory.Values
                |> Seq.tryFind (fun timeValue -> timeValue.Time >= time) 
                |> Option.map (fun timeValue -> timeValue.Value)

            defaultArg aProfitAtTime (market.ProfitHistory.Values |> Seq.last |> fun timeValue -> timeValue.Value)

        let tradeResult = defaultNullableArg market.SettledProfit 0.0

        let startPrice = selectionData.StartPrice
        let backResult = if isWinnerSelection selection then (startPrice - 1.0) * 100.0 else -100.0

        let reportText = 
            sprintf "%s | %d/%d - %s ~ %.2f | %A | %.2f | %.2f | %A" (toStartTime market) 
                selectionData.Rank selectionData.FavouriteIndex selection.Name startPrice
                selectionData.Trend 
                selectionData.ModelProbability
                tradeResult
                selection.Status

        return tradeResult, profitAtTime, backResult, reportText
}

let getDutchBetResult numberOfDutchBets (selectionsData : SelectionBreakthroughProfileData list) = maybe {
    let numberOfSelections = selectionsData.Length

    if numberOfSelections > numberOfDutchBets
    then
        let mySelectionsData =
            selectionsData
            |> List.sortByDescending (fun selectionData -> selectionData.ModelProbability)                
            |> List.take (min numberOfSelections numberOfDutchBets)

        let dutchSelections =
            mySelectionsData
            |> List.map (fun selectionData ->          
                    let selectionBetPriceSize = SelectionBetPriceSize (selectionData.Selection, BetType.Back) 

                    selectionBetPriceSize.Odds <- selectionData.StartPrice
                    selectionBetPriceSize
                )

        let bookValue = DutchingCalculations.GetBookValue dutchSelections

        if DutchingCalculations.GetCanPlaceDutchingBets (bookValue, BetType.Back)
        then
            let totalStake = DutchingCalculations.CalculateForStakeToDutch (dutchSelections, Stake * float numberOfDutchBets)

            let betResult =
                match dutchSelections |> List.tryFind (fun selectionBetPriceSize -> isWinnerSelection selectionBetPriceSize.Selection) with
                | Some selectionBetPriceSize -> (selectionBetPriceSize.Odds - 1.0) * selectionBetPriceSize.Stake
                | None -> -totalStake

            return betResult, bookValue
}

let reportDutchBet (marketMetricsfilter : MarketMetrics -> bool) (market : Market) = maybe {
    let! marketMetrics = tryGetMarketMetricsBreakthroughProfileData market
    let! selectionsData = tryGetSelectionsBreakthroughProfileData myBackBetFilterSelectionData market
    let! selectionData = tryGetSelectionDataWinner (market, selectionsData)
    
    if marketMetricsfilter marketMetrics
    then
        let! (betResult, _bookValue) = getDutchBetResult NumberOfBets selectionsData
        
        let reportText =
            sprintf "%s | %d/%d - %s ~ %.2f | %.2f | %.2f" (toStartTime market) 
                selectionData.Rank selectionData.FavouriteIndex selectionData.Selection.Name selectionData.StartPrice
                selectionData.ModelProbability
                betResult

        return betResult, reportText
}

let getDutchBetResultByRank numberOfDutchBets (filterSelectionData : SelectionBreakthroughProfileData -> bool) (selectionsData : SelectionBreakthroughProfileData list) = maybe {
    let mySelectionsData = selectionsData |> List.filter filterSelectionData

    let numberOfSelections = mySelectionsData.Length

    if numberOfSelections >= numberOfDutchBets
    then
        let dutchSelections =
            mySelectionsData
            |> List.sortBy (fun selectionData -> selectionData.Rank)                
            |> List.take (min numberOfSelections numberOfDutchBets)
            |> List.map (fun selectionData ->          
                    let selectionBetPriceSize = SelectionBetPriceSize (selectionData.Selection, BetType.Back) 

                    selectionBetPriceSize.Odds <- selectionData.StartPrice
                    selectionBetPriceSize
                )

        let bookValue = DutchingCalculations.GetBookValue dutchSelections

        if DutchingCalculations.GetCanPlaceDutchingBets (bookValue, BetType.Back)
        then
            let totalStake = DutchingCalculations.CalculateForStakeToDutch (dutchSelections, Stake * float numberOfDutchBets)

            let betResult =
                match dutchSelections |> List.tryFind (fun selectionBetPriceSize -> isWinnerSelection selectionBetPriceSize.Selection) with
                | Some selectionBetPriceSize -> (selectionBetPriceSize.Odds - 1.0) * selectionBetPriceSize.Stake
                | None -> -totalStake

            return betResult, bookValue
}

let reportDutchBetByRank (marketMetricsfilter : MarketMetrics -> bool) (filterSelectionData : SelectionBreakthroughProfileData -> bool) (market : Market) = maybe {
    let! marketMetrics = tryGetMarketMetricsBreakthroughProfileData market
    let! selectionsData = tryGetSelectionsBreakthroughProfileData myBackBetFilterSelectionData market
    let! selectionData = tryGetSelectionDataWinner (market, selectionsData)
    
    if marketMetricsfilter marketMetrics
    then
        let! (betResult, _bookValue) = getDutchBetResultByRank NumberOfBets filterSelectionData selectionsData
        
        let reportText =
            sprintf "%s | %d/%d - %s ~ %.2f | %.2f | %.2f" (toStartTime market) 
                selectionData.Rank selectionData.FavouriteIndex selectionData.Selection.Name selectionData.StartPrice
                selectionData.ModelProbability
                betResult

        return betResult, reportText
}

let getBackBetResult numberOfBackBets (selectionsData : SelectionBreakthroughProfileData list) = maybe {
    let numberOfSelections = selectionsData.Length

    if numberOfSelections > numberOfBackBets
    then
        let mySelectionsData =
            selectionsData
            |> List.sortBy (fun selectionData -> selectionData.Rank)                
            |> List.take (min numberOfSelections numberOfBackBets)

        let minimalPriceToBack = float numberOfBackBets

        if mySelectionsData |> List.forall (fun selectionData -> selectionData.StartPrice > minimalPriceToBack)
        then
            let betResult =
                mySelectionsData
                |> List.map (fun selectionData -> 
                        if isWinnerSelection selectionData.Selection
                        then
                            (selectionData.StartPrice - 1.0) * Stake
                        else
                            -Stake
                    )
                |> List.sum

            return betResult
}

let reportBackBet (filterMarketMetrics : MarketMetrics -> bool) (filterSelectionData : SelectionBreakthroughProfileData -> bool) (market : Market) = maybe {
    let! marketMetrics = tryGetMarketMetricsBreakthroughProfileData market
    let! selectionsData = tryGetSelectionsBreakthroughProfileData filterSelectionData market
    let! selectionData = tryGetSelectionDataWinner (market, selectionsData)
    
    if filterMarketMetrics marketMetrics
    then
        let! betResult = getBackBetResult NumberOfBets selectionsData
        
        let reportText =
            sprintf "%s | %d/%d - %s ~ %.2f | %.2f | %.2f" (toStartTime market) 
                selectionData.Rank selectionData.FavouriteIndex selectionData.Selection.Name selectionData.StartPrice
                selectionData.ModelProbability
                betResult

        return betResult, reportText
}

let reportLayBet (filterMarketMetrics : MarketMetrics -> bool) (filterSelectionData : SelectionBreakthroughProfileData -> bool) (market : Market) = maybe {
    let! marketMetrics = tryGetMarketMetricsBreakthroughProfileData market
    let! selectionsData = tryGetSelectionsBreakthroughProfileData filterSelectionData market
    
    if filterMarketMetrics marketMetrics
    then
        let! selectionData =
            selectionsData
            |> List.sortBy (fun selectionData -> selectionData.Rank)                
            |> List.tryHead

        let price = selectionData.StartPrice

        let betResult =
            if isWinnerSelection selectionData.Selection
            then
                -(price - 1.0) * Stake
            else
                Stake
        
        let reportText =
            sprintf "%s | %d/%d - %s ~ %.2f | %.2f | %.2f" (toStartTime market) 
                selectionData.Rank selectionData.FavouriteIndex selectionData.Selection.Name selectionData.StartPrice
                selectionData.ModelProbability
                betResult

        return betResult, price, reportText
}

/// <summary>
/// Execute
/// </summary>
/// <param name="bfexplorer"></param>
let Execute (bfexplorer : IBfexplorerConsole) =
    let closedMarkets = bfexplorer.OpenMarkets |> List.filter isClosedMarket
    
    if closedMarkets.IsEmpty
    then
        printf "No closed markets."
    else
        (*
            Trade Results    
        *)

        let mutable totalTradeResult = 0.0
        let mutable totalTradeResultAtTime = 0.0
        let mutable totalBackBetResult = 0.0

        closedMarkets
        |> List.choose reportMyTrade
        |> List.map (fun (tradeResult, profitAtTime, backResult, reportText) -> 
                totalTradeResult <- totalTradeResult + tradeResult
                totalTradeResultAtTime <- totalTradeResultAtTime + profitAtTime
                totalBackBetResult <- totalBackBetResult + backResult

                reportText
            )
        |> String.concat "\n"
        |> fun reportText -> 
            printfn "My Trades\n\n%s\n\nTotal trade result: %.2f (%.2f)\nTotal back bet result: %.2f" reportText 
                totalTradeResult totalTradeResultAtTime totalBackBetResult

        (*
            Dutch Bet Results
        *)

        let mutable totalDutchBetResult = 0.0

        closedMarkets
        |> List.choose (reportDutchBet myMarketMetricsFilter)
        |> List.map (fun (betResult, reportText) -> 
                totalDutchBetResult <- totalDutchBetResult + betResult

                reportText
            )
        |> String.concat "\n"
        |> fun reportText -> printfn "\n\nDutch Bets\n\n%s\n\nTotal dutch bet result: %.2f" reportText totalDutchBetResult

        (*
            Dutch Bet Results - By Rank
        *)

        let mutable totalDutchBetResultByRank = 0.0

        closedMarkets
        |> List.choose (reportDutchBetByRank noMarketMetricsFilter filterSelectionDataByAI)
        |> List.map (fun (betResult, reportText) -> 
                totalDutchBetResultByRank <- totalDutchBetResultByRank + betResult

                reportText
            )
        |> String.concat "\n"
        |> fun reportText -> printfn "\n\nDutch Bets by Rank\n\n%s\n\nTotal dutch bet result by rank: %.2f" reportText totalDutchBetResultByRank

        (*
            Back Bet Results by Rank
        *)

        let mutable totalBetResult = 0.0

        closedMarkets
        |> List.choose (reportBackBet noMarketMetricsFilter filterSelectionDataByAI)
        |> List.map (fun (betResult, reportText) -> 
                totalBetResult <- totalBetResult + betResult

                reportText
            )
        |> String.concat "\n"
        |> fun reportText -> printfn "\n\nBack Bets by Rank\n\n%s\n\nTotal back bet result: %.2f" reportText totalBetResult

        (*
            Lay Bet Results
        *)

        let mutable totalLayBetResult = 0.0
        let mutable layPrices = List.empty<float>

        closedMarkets
        |> List.choose (reportLayBet noMarketMetricsFilter myLayBetFilterSelectionDataByAI)
        |> List.map (fun (betResult, price, reportText) -> 
                totalLayBetResult <- totalLayBetResult + betResult
                layPrices <- price :: layPrices

                reportText
            )
        |> String.concat "\n"
        |> fun reportText -> printfn "\n\nLay Bets\n\n%s\n\nTotal lay bet result: %.2f\nAverage price: %.2f" reportText totalLayBetResult (if layPrices.IsEmpty then 0.0 else layPrices |> List.average)


