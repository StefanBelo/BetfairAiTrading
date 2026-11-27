module BfexplorerScript

//(*
//#I @"E:\Projects\Bfexplorer\Development\Applications\BeloSoft.Bfexplorer.App\bin\Release\net10.0-windows"
#I @"E:\Projects\Bfexplorer\Development\Applications\BeloSoft.Bfexplorer.App\bin\Debug\net10.0-windows"

#r "BeloSoft.Data.dll"
#r "BeloSoft.Bfexplorer.Domain.dll"
#r "BeloSoft.Bfexplorer.Service.Core.dll"
#r "BeloSoft.Bfexplorer.DataIndicators.dll"
#r "BeloSoft.Bfexplorer.NigelsNotebookProvider.dll"
#r "BeloSoft.Bfexplorer.AiPromptBots.Bot.dll"
#r "BeloSoft.Bfexplorer.UKBettingForumBots.Bot.dll"
//*)

open BeloSoft.Bfexplorer.Domain
open BeloSoft.Bfexplorer.Service

open BeloSoft.Bfexplorer.UKBettingForumBots.BookmarkerExpectedValueModels
open BeloSoft.Bfexplorer.UKBettingForumBots.FirstPastThePostModels

let tryGetMySelectionBookmarkerExpectedValueData (selectionsData : SelectionBookmarkerExpectedValueData list) =
    selectionsData 
    |> List.sortByDescending (fun selectionData -> selectionData.ModelProbability)
    |> List.filter (fun selectionData -> selectionData.EV > 0.0)
    |> List.tryHead

let reportSelectionsBookmarkerExpectedValueData (tryGetWinnerSelectionIdentity : MarketId -> SelectionIdentity option) (market : Market) =
    market.GetData<SelectionBookmarkerExpectedValueData list> "SelectionsBookmarkerExpectedValueData"
    |> Option.bind tryGetMySelectionBookmarkerExpectedValueData
    |> Option.map (fun selectionData -> 
            let winnerStatus = 
                match tryGetWinnerSelectionIdentity market.Id with
                | Some selectionIdentity -> 

                    if selectionData.Selection.Identity = selectionIdentity 
                    then
                        "Winner"
                    else
                        "Loser"

                | None -> "Unknown"

            sprintf "%s: %A ~ %s" (market.MarketInfo.StartTime.ToString "HH:mm") selectionData winnerStatus
        )

let tryGetMySelectionFirstPastThePostData (selectionsData : SelectionFirstPastThePostData list) =
    selectionsData 
    |> List.tryFind (fun selectionData -> selectionData.Rank = 1uy)

let reportSelectionsFirstPastThePostData (tryGetWinnerSelectionIdentity : MarketId -> SelectionIdentity option) (market : Market) =
    market.GetData<SelectionFirstPastThePostData list> "SelectionsFirstPastThePostData"
    |> Option.bind tryGetMySelectionFirstPastThePostData
    |> Option.map (fun selectionData -> 
            let winnerStatus = 
                match tryGetWinnerSelectionIdentity market.Id with
                | Some selectionIdentity -> 

                    if selectionData.Selection.Identity = selectionIdentity 
                    then
                        "Winner"
                    else
                        "Loser"

                | None -> "Unknown"

            sprintf "%s: %A ~ %s" (market.MarketInfo.StartTime.ToString "HH:mm") selectionData winnerStatus
        )

/// <summary>
/// Execute
/// </summary>
/// <param name="bfexplorer"></param>
let Execute (bfexplorer : IBfexplorerConsole) =
    let closedMarkets = bfexplorer.OpenMarkets |> List.filter isClosedMarket

    let tryGetWinnerSelectionIdentity (marketId : MarketId) =
        closedMarkets 
        |> List.tryFind (fun aMarket -> aMarket.Id = marketId)
        |> Option.bind (fun aMarket -> 
                aMarket.Selections 
                |> Seq.tryFind isWinnerSelection
                |> Option.map (fun selection -> selection.Identity)
            )

    let reportStrategyResults (strategyName : string) reportFun =
        let markets = bfexplorer.GetMyStrategyMarkets (strategyName, fun market -> true) // market.Bets.HaveBets)

        if markets.IsEmpty
        then
            printfn "%s - No bets placed!" strategyName
        else
            markets
            |> List.choose (reportFun tryGetWinnerSelectionIdentity)
            |> String.concat "\n"
            |> printfn "%s\n\n%s\n" strategyName

    reportStrategyResults "Horse Racing - Bookmarker's Expected Value Strategy" reportSelectionsBookmarkerExpectedValueData
    reportStrategyResults "Horse Racing - 1ST Past The Post Strategy" reportSelectionsFirstPastThePostData

