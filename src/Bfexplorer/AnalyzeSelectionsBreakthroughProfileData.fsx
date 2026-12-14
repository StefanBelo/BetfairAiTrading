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

let marketMetricsFilterBestBack (marketMetrics : MarketMetrics) =
    marketMetrics.Runners = marketMetrics.RatableRunners &&
    marketMetrics.MarketAgreement >= 0.1 &&
    marketMetrics.StrongestDifference >= 3.0 && marketMetrics.MeanAbsDifference >= 1.0 &&
    marketMetrics.FavouriteProbability < 30.0

let isNotRemovedSelectionSelectionData (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelection selectionData.Selection

let filterSelectionDataBestBack (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData && 
    selectionData.Rank <= 3 && selectionData.RankDelta > 0 &&
    selectionData.ProbabilityDifference > 0.0 &&   
    selectionData.CandidateRuns >= 3 && selectionData.ReferenceProfiles >= 4 && 
    selectionData.FormConsistency > 0.0 && selectionData.EvidenceMass >= 0.7 && selectionData.Similarity >= 0.5

let filterSelectionDataByTrend (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData 
        && 
    (
        selectionData.Trend = MarketTrend.Shortening
            ||
        selectionData.FavouriteIndex = 1uy
    )

let filterSelectionDataByProbabilityDifference (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData && 
    selectionData.StartPrice < 100.0 &&
    selectionData.ProbabilityDifference > 0.0 && selectionData.RankDelta >= 0

let filterSelectionDataByBetterRankDelta (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData && 
    //(selectionData.Trend <> MarketTrend.Drifting || selectionData.PassesAllGates) &&
    selectionData.StartPrice < 100.0 &&
    selectionData.ModelProbability > 0.0 && selectionData.RankDelta >= 0

let filterSelectionDataByPriceAndBetterRankDelta (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData && 
    selectionData.StartPrice > 3.0 && selectionData.StartPrice < 100.0 &&
    selectionData.ModelProbability > 0.0 && selectionData.RankDelta >= 0

let filterSelectionDataByEqualRank (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData && 
    selectionData.Trend <> MarketTrend.Drifting &&
    selectionData.ModelProbability > 0.0 && selectionData.RankDelta >= 0

let filterSelectionDataByAI (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData &&
    //selectionData.Candidate && selectionData.Similarity > 0.0 &&
    //selectionData.Trend <> MarketTrend.Drifting &&
    selectionData.Rank > 0 && selectionData.ProbabilityDifference > 0.0 && selectionData.RankDelta >= 0

let myTradeFilterSelectionData (selectionData : SelectionBreakthroughProfileData) =
    true

let myBackBetFilterSelectionData (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData 
    && selectionData.ModelProbability > 0.0 && selectionData.ProbabilityDifference > 0.0 
    //&& selectionData.StartPrice > MinimalPrice

let myLayBetFilterSelectionDataByAI (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData
        &&
    selectionData.Trend <> MarketTrend.Shortening 
        && 
    (
        let rankDelta = selectionData.RankDelta

        rankDelta = 0 && (* abs rankDelta > 2 && *)
        selectionData.ModelProbability > 0.0 && selectionData.ProbabilityDifference < 0 && 
        selectionData.StartPrice <= MaximalPrice
    )

let getDutchBetResult numberOfDutchBets (filterSelectionData : SelectionBreakthroughProfileData -> bool) (selectionsData : SelectionBreakthroughProfileData list) = maybe {
    let mySelectionsData = selectionsData |> List.filter filterSelectionData    
    let numberOfDedicatedSelections = mySelectionsData.Length

    // The live strategy treats NumberOfDedicatedSelections as a MINIMUM:
    // `numberOfDedicatedSelections < required` is the only skip condition. Exactly the required
    // number of selections must therefore run, not only one more than that.
    if numberOfDedicatedSelections >= numberOfDutchBets
    then
        let dutchSelections =
            mySelectionsData
            |> List.sortByDescending (fun selectionData -> selectionData.ModelProbability)
            |> List.take (min numberOfDedicatedSelections numberOfDutchBets)
            |> List.map (fun selectionData ->          
                    let selectionBetPriceSize = SelectionBetPriceSize (selectionData.Selection, BetType.Back) 

                    selectionBetPriceSize.Odds <- selectionData.StartPrice
                    selectionBetPriceSize
                )

        let bookValue = DutchingCalculations.GetBookValue dutchSelections

        if DutchingCalculations.GetCanPlaceDutchingBets (bookValue, BetType.Back)
        then
            DutchingCalculations.CalculateForStakeToDutch (dutchSelections, Stake * float numberOfDutchBets) |> ignore

            let betResult =
                dutchSelections
                |> List.map (fun selectionData -> 
                        if isWinnerSelection selectionData.Selection
                        then
                            (selectionData.Odds - 1.0) * selectionData.Stake
                        else
                            -selectionData.Stake
                    )
                |> List.sum

            let dutchSelectionNames =
                dutchSelections 
                |> List.map (fun selectionData -> selectionData.Selection.Name)
                |> String.concat ", "

            return betResult, dutchSelectionNames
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
            let totalStake = DutchingCalculations.CalculateForStakeToDutch (dutchSelections, Stake)

            let betResult =
                match dutchSelections |> List.tryFind (fun selectionBetPriceSize -> isWinnerSelection selectionBetPriceSize.Selection) with
                | Some selectionBetPriceSize ->
                    let winnerStake = selectionBetPriceSize.Stake
                    let grossWinnerProfit = (selectionBetPriceSize.Odds - 1.0) * winnerStake
                    grossWinnerProfit - (totalStake - winnerStake)
                | None -> -totalStake

            return betResult, bookValue
}

let getBackBetResult numberOfBackBets (filterSelectionData : SelectionBreakthroughProfileData -> bool) (selectionsData : SelectionBreakthroughProfileData list) = maybe {
    let mySelectionsData = selectionsData |> List.filter filterSelectionData    
    let numberOfDedicatedSelections = mySelectionsData.Length

    if numberOfDedicatedSelections >= numberOfBackBets
    then
        let stake = Stake

        let backSelections =
            mySelectionsData
            |> List.sortBy (fun selectionData -> selectionData.Rank)                
            |> List.take (min numberOfDedicatedSelections numberOfBackBets)

        if backSelections |> List.forall (fun selectionData -> selectionData.StartPrice > MinimalPrice)
        then
            let betResult =
                backSelections
                |> List.map (fun selectionData -> 
                        if isWinnerSelection selectionData.Selection
                        then
                            (selectionData.StartPrice - 1.0) * stake
                        else
                            -stake
                    )
                |> List.sum

            let backSelectionNames =
                backSelections
                |> List.map (fun selectionData -> selectionData.Selection.Name)
                |> String.concat ", "

            return betResult, backSelectionNames
}

(*
    Best Back Results    
*)

let reportBestBack (market : Market) = maybe {
    let! marketMetrics = tryGetMarketMetricsBreakthroughProfileData market

    if marketMetricsFilterBestBack marketMetrics
    then
        let! selectionsData = tryGetSelectionsBreakthroughProfileData filterSelectionDataBestBack market

        let! selectionData =
            selectionsData 
            |> List.sortByDescending (fun selectionData -> selectionData.ModelProbability)
            |> List.tryHead
        
        let selection = selectionData.Selection
        
        let startPrice = selectionData.StartPrice
        let isWinner = isWinnerSelection selection
        let backResult = if isWinner then (startPrice - 1.0) * Stake else -Stake

        let reportText = 
            sprintf "%s | %d/%d - %s ~ %.2f | %A | %.2f | %.2f | %A" (toStartTime market) 
                selectionData.Rank selectionData.FavouriteIndex selection.Name startPrice
                selectionData.Trend 
                selectionData.ModelProbability
                backResult
                selection.Status

        return backResult, isWinner, reportText
}

let doReportBestBack (markets : Market list) =
    let mutable numberOfBets = 0
    let mutable numberOfWinners = 0
    let mutable totalBackBetResult = 0.0

    markets
    |> List.choose reportBestBack
    |> List.map (fun (backResult, isWinner, reportText) -> 
            totalBackBetResult <- totalBackBetResult + backResult
            numberOfBets <- numberOfBets + 1

            if isWinner
            then
                numberOfWinners <- numberOfWinners + 1

            reportText
        )
    |> String.concat "\n"
    |> fun reportText -> 
        printfn "Best Back Bets\n\n%s\n\nTotal bet result: %.2f | %d/%d" reportText 
            totalBackBetResult numberOfWinners numberOfBets

(*
    Trade Results    
*)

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
        let isWinner = isWinnerSelection selection
        let backResult = if isWinner then (startPrice - 1.0) * 100.0 else -100.0

        let reportText = 
            sprintf "%s | %d/%d - %s ~ %.2f | %A | %.2f | %.2f | %A" (toStartTime market) 
                selectionData.Rank selectionData.FavouriteIndex selection.Name startPrice
                selectionData.Trend 
                selectionData.ModelProbability
                tradeResult
                selection.Status

        return tradeResult, profitAtTime, isWinner, backResult, reportText
}

let doReportMyTrade (markets : Market list) =
    let mutable numberOfTrades = 0
    let mutable numberOfWinners = 0
    let mutable totalTradeResult = 0.0
    let mutable totalTradeResultAtTime = 0.0
    let mutable totalBackBetResult = 0.0

    markets
    |> List.choose reportMyTrade
    |> List.map (fun (tradeResult, profitAtTime, isWinner, backResult, reportText) -> 
            totalTradeResult <- totalTradeResult + tradeResult
            totalTradeResultAtTime <- totalTradeResultAtTime + profitAtTime
            totalBackBetResult <- totalBackBetResult + backResult
            numberOfTrades <- numberOfTrades + 1

            if isWinner
            then
                numberOfWinners <- numberOfWinners + 1

            reportText
        )
    |> String.concat "\n"
    |> fun reportText -> 
        printfn "My Trades\n\n%s\n\nTotal trade result: %.2f | %.2f | %d/%d\nTotal back bet result: %.2f" reportText 
            totalTradeResult totalTradeResultAtTime numberOfWinners numberOfTrades totalBackBetResult

(*
    Dutch Bet Results
*)

let reportDutchBet (marketMetricsfilter : MarketMetrics -> bool) (filterSelectionData : SelectionBreakthroughProfileData -> bool) (market : Market) = maybe {
    let! marketMetrics = tryGetMarketMetricsBreakthroughProfileData market
    let! selectionsData = tryGetSelectionsBreakthroughProfileData isNotRemovedSelectionSelectionData market
    let! selectionData = tryGetSelectionDataWinner (market, selectionsData)
    
    if marketMetricsfilter marketMetrics
    then
        let! (betResult, dutchSelectionNames) = getDutchBetResult NumberOfBets filterSelectionData selectionsData
        
        let reportText =
            sprintf "%s | %d/%d - %s ~ %.2f | %s | %.2f ~ %.2f/%d | %.2f" (toStartTime market) 
                selectionData.Rank selectionData.FavouriteIndex selectionData.Selection.Name selectionData.StartPrice
                dutchSelectionNames
                selectionData.ModelProbability marketMetrics.EffectiveRunners marketMetrics.RatableRunners
                betResult

        return betResult, reportText
}

let doReportDutchBet (markets : Market list) =
    let mutable numberOfBets = 0
    let mutable numberOfWinners = 0    
    let mutable totalDutchBetResult = 0.0

    markets
    |> List.choose (reportDutchBet myMarketMetricsFilter filterSelectionDataByBetterRankDelta)
    |> List.map (fun (betResult, reportText) -> 
            totalDutchBetResult <- totalDutchBetResult + betResult
            numberOfBets <- numberOfBets + 1

            if betResult > 0.0
            then
                numberOfWinners <- numberOfWinners + 1

            reportText
        )
    |> String.concat "\n"
    |> fun reportText -> 
        printfn "\n\nDutch Bets\n\n%s\n\nTotal dutch bet result: %.2f | %d/%d" reportText 
            totalDutchBetResult numberOfWinners numberOfBets

(*
    Dutch Bet Results - By Rank
*)

let reportDutchBetByRank (marketMetricsfilter : MarketMetrics -> bool) (filterSelectionData : SelectionBreakthroughProfileData -> bool) (market : Market) = maybe {
    let! marketMetrics = tryGetMarketMetricsBreakthroughProfileData market
    let! selectionsData = tryGetSelectionsBreakthroughProfileData isNotRemovedSelectionSelectionData market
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

let doReportDutchBetByRank (markets : Market list) =
    let mutable totalDutchBetResultByRank = 0.0

    markets
    |> List.choose (reportDutchBetByRank myMarketMetricsFilter filterSelectionDataByTrend (* filterSelectionDataByBetterRankDelta *))
    |> List.map (fun (betResult, reportText) -> 
            totalDutchBetResultByRank <- totalDutchBetResultByRank + betResult

            reportText
        )
    |> String.concat "\n"
    |> fun reportText -> printfn "\n\nDutch Bets by Rank\n\n%s\n\nTotal dutch bet result by rank: %.2f" reportText totalDutchBetResultByRank

(*
    Back Bet Results by Rank
*)

let reportBackBet (filterMarketMetrics : MarketMetrics -> bool) (filterSelectionData : SelectionBreakthroughProfileData -> bool) (market : Market) = maybe {
    let! marketMetrics = tryGetMarketMetricsBreakthroughProfileData market
    let! selectionsData = tryGetSelectionsBreakthroughProfileData isNotRemovedSelectionSelectionData market
    let! selectionData = tryGetSelectionDataWinner (market, selectionsData)
    
    if filterMarketMetrics marketMetrics
    then
        let! (betResult, backSelectionNames) = getBackBetResult NumberOfBets filterSelectionData selectionsData
        
        let reportText =
            sprintf "%s | %d/%d - %s ~ %.2f | %s | %.2f | %.2f" (toStartTime market) 
                selectionData.Rank selectionData.FavouriteIndex selectionData.Selection.Name selectionData.StartPrice
                backSelectionNames
                selectionData.ModelProbability
                betResult

        return betResult, reportText
}

let doReportBackBet (markets : Market list) =
    let mutable numberOfBets = 0
    let mutable numberOfWinners = 0    
    let mutable totalBetResult = 0.0

    markets
    |> List.choose (reportBackBet myMarketMetricsFilter filterSelectionDataByBetterRankDelta)
    |> List.map (fun (betResult, reportText) -> 
            totalBetResult <- totalBetResult + betResult
            numberOfBets <- numberOfBets + 1

            if betResult > 0.0
            then
                numberOfWinners <- numberOfWinners + 1

            reportText
        )
    |> String.concat "\n"
    |> fun reportText -> 
        printfn "\n\nBack Bets by Rank\n\n%s\n\nTotal back bet result: %.2f | %d/%d" reportText 
            totalBetResult numberOfWinners numberOfBets

(*
    Lay Bet Results
*)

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

let doReportLayBet (markets : Market list) =
    let mutable numberOfLayBets = 0
    let mutable numberOfLostBets = 0
    let mutable totalLayBetResult = 0.0
    let mutable layPrices = List.empty<float>

    markets
    |> List.choose (reportLayBet myMarketMetricsFilter myLayBetFilterSelectionDataByAI)
    |> List.map (fun (betResult, price, reportText) -> 
            totalLayBetResult <- totalLayBetResult + betResult
            layPrices <- price :: layPrices
            numberOfLayBets <- numberOfLayBets + 1

            if betResult < 0.0
            then
                numberOfLostBets <- numberOfLostBets + 1

            reportText
        )
    |> String.concat "\n"
    |> fun reportText -> 
            printfn "\n\nLay Bets\n\n%s\n\nTotal lay bet result: %.2f | %d/%d\nAverage price: %.2f" reportText totalLayBetResult 
                numberOfLostBets numberOfLayBets
                (if layPrices.IsEmpty then 0.0 else layPrices |> List.average)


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
        //doReportMyTrade closedMarkets
        doReportBestBack closedMarkets
        doReportDutchBet closedMarkets
        doReportBackBet closedMarkets
        doReportLayBet closedMarkets
