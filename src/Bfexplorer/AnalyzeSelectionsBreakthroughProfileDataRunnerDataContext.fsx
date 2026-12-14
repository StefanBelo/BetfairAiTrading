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

let tryGetMarketMetricsBreakthroughProfileData (market : Market) =
    market.GetData<MarketMetrics> "MarketMetricsBreakthroughProfileData"

let tryGetSelectionsBreakthroughProfileData (market : Market) =
    market.GetData<SelectionBreakthroughProfileData list> "SelectionsBreakthroughProfileData"

let ofReadings (aReadings : BreakthroughProfileReadings option) =
    match aReadings with
    | Some readings -> 
    
        sprintf "CR %d RP %d FC %.2f S %.2f" readings.CandidateRuns readings.ReferenceProfiles 
            (defaultArg readings.FormConsistency 0.0)
            (defaultArg readings.Similarity 0.0)

    | None -> "no data"

(*
    Selection Criteria

    [Price] Between(2.0, 10.0) And 
    [Rank] <= 3 And 
    [RankDelta] > 0 And 
    [CandidateRuns] >= 3 And 
    [ReferenceProfiles] >= 4 And 
    [FormConsistency] > 0.1 And 
    [EvidenceMass] >= 0.7 And 
    [Similarity] >= 0.5
*)

let report (selectionData : SelectionBreakthroughProfileData) =
    let selection = selectionData.Selection
    let runnerDataContext = selectionData.RunnerDataContext

    sprintf "%d (%d) - %s - %.2f/%.2f | %s EM %.2f ~ %A" selectionData.Rank selectionData.RankDelta selection.Name 
        selectionData.StartPrice selection.PriceTradedHistory.MinimalPriceTraded
        (ofReadings selectionData.Readings)
        selectionData.EvidenceMass
        selection.Status

/// <summary>
/// Execute
/// </summary>
/// <param name="bfexplorer"></param>
let Execute (bfexplorer : IBfexplorerConsole) =
    tryGetSelectionsBreakthroughProfileData bfexplorer.ActiveMarket
    |> Option.iter (fun selectionsData -> 
            selectionsData
            |> List.sortByDescending (fun selectionData -> selectionData.ModelProbability)
            |> List.map report
            |> String.concat "\n"
            |> printf "%s"
        )