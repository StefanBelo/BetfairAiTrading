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
let Stake = 30.0

[<Literal>]
let NumberOfBets = 3

[<Literal>]
let MinimalPrice = 3.0

[<Literal>]
let MaximalPrice = 8.0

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

let isNotRemovedSelectionSelectionData (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelection selectionData.Selection

let myBackBetFilterSelectionData (selectionData : SelectionBreakthroughProfileData) =
    isNotRemovedSelectionSelectionData selectionData && 
    selectionData.ModelProbability > 0.0 // && selectionData.ProbabilityDifference > 0.0
    //selectionData.StartPrice > MinimalPrice

let reportMyTrade (market : Market) = maybe {
    if market.HaveMatchedBets
    then
        //let! marketMetrics = tryGetMarketMetricsBreakthroughProfileData market
        let! selectionsData = tryGetSelectionsBreakthroughProfileData myBackBetFilterSelectionData market
        let! selectionData = tryGetSelectionDataForOpenTrade (market, selectionsData)
        
        let selection = selectionData.Selection
        let tradeResult = defaultNullableArg market.SettledProfit 0.0

        let raceStartTime = market.MarketInfo.StartTime

        let closedTimeSpan =            
            let lastProfitTime =
                market.ProfitHistory.Values 
                |> Seq.last
                |> fun timeValue -> timeValue.Time

            raceStartTime - lastProfitTime

        let profitAtTime = 
            let aProfitAtTime = 
                let time = raceStartTime.AddSeconds -5.0

                market.ProfitHistory.Values
                |> Seq.tryFind (fun timeValue -> timeValue.Time >= time) 
                |> Option.map (fun timeValue -> timeValue.Value)

            defaultArg aProfitAtTime (market.ProfitHistory.Values |> Seq.last |> fun timeValue -> timeValue.Value)

        let isTradeClosedBeforeRaceStarts = closedTimeSpan.TotalSeconds < 0.0

        let reportText = 
            sprintf "%s | %d/%d - %s ~ %.2f | %A | %.2f | %.2f ~ %s ~ %.2f | %A" (toStartTime market) 
                selectionData.Rank selectionData.FavouriteIndex selection.Name selectionData.StartPrice
                selectionData.Trend 
                selectionData.ModelProbability
                tradeResult (sprintf "%s%s" (if isTradeClosedBeforeRaceStarts then "-" else "+") (closedTimeSpan.ToString "mm\\:ss"))
                profitAtTime
                selection.Status

        return tradeResult, profitAtTime, isTradeClosedBeforeRaceStarts, reportText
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
        let mutable totalTradeResult = 0.0
        let mutable totalTradeResultAtTime = 0.0

        let mutable totalTrades = 0
        let mutable totalTradesClosedBeforeRaceStarts = 0

        closedMarkets
        |> List.choose reportMyTrade
        |> List.map (fun (tradeResult, profitAtTime, isTradeClosedBeforeRaceStarts, reportText) -> 
                totalTradeResult <- totalTradeResult + tradeResult
                totalTradeResultAtTime <- totalTradeResultAtTime + profitAtTime

                totalTrades <- totalTrades + 1

                if isTradeClosedBeforeRaceStarts
                then 
                    totalTradesClosedBeforeRaceStarts <- totalTradesClosedBeforeRaceStarts + 1

                reportText
            )
        |> String.concat "\n"
        |> fun reportText -> 
            printfn "My Trades\n\n%s\n\nTotal trade result: %.2f (%.2f)\nTrades closed before race starts %d/%d" 
                reportText totalTradeResult totalTradeResultAtTime
                totalTradesClosedBeforeRaceStarts totalTrades