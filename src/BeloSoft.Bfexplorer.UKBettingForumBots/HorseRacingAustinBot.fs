// Bfexplorer cannot be held responsible for any losses or damages incurred during the use of this betfair bot.
// It is up to you to determine the level of risk you wish to trade under. 
// Do not gamble with money you cannot afford to lose.

namespace BeloSoft.Bfexplorer.UKBettingForumBots

open System
open System.ComponentModel.DataAnnotations

open BeloSoft.Data

open BeloSoft.Bfexplorer.Domain
open BeloSoft.Bfexplorer.Trading
open BeloSoft.Bfexplorer.Service

open BeloSoft.Bfexplorer.UKBettingForumBots.AustinModels

/// <summary>
/// HorseRacingAustinBotParameters
/// </summary>
[<Sealed>]
type HorseRacingAustinBotParameters () =
    inherit BotParameters ()

    [<Required>]
    [<Display (GroupName = DataGroup, Description = "This is the full path name for the Austin's spreadsheet file, for instance: 'E:\Data\AustinSelections\'.")>]
    member val DataPathName : string = @"E:\Data\AustinSelections\" with get, set

    [<Display (GroupName = BetGroup, Description = SelectionCriteriaDescription)>]
    member val SelectionCriteria : string = String.Empty with get, set

    [<Display (GroupName = StrategyGroup, Description = "If criteria set by the parameter SelectionCriteria are evaluated to be True, the strategy is executed on dedicated selection/s.")>]
    member val StrategyName : string = String.Empty with get, set

    interface ICriteriaParameters with

        member _this.GetParameters (parameterName : string) =
            if parameterName = "EntryCriteria"
            then
                BaseFilterCriteriaData.MarketCriteriaColumns
            else
                DataOperations.SelectionCriteriaColumns

/// <summary>
/// HorseRacingAustinBot
/// </summary>
[<Sealed>]
type HorseRacingAustinBot (market : Market, parameters : HorseRacingAustinBotParameters, bfexplorerService : IBfexplorerService) as this =
    inherit MarketBaseBot (market, parameters, bfexplorerService)

    let mutable allSelectionsData = nil<SelectionAustinData list>

    let report message =
        this.OutputMarketMessage message

    let reportSelectionsData (selectionsData : SelectionAustinData list) =
        report <|
            if selectionsData.IsEmpty        
            then
                "No selections!"
            else
                selectionsData 
                |> List.map (fun selectionData -> selectionData.ToString ())
                |> String.concat "\n"
                |> sprintf "\n%s"

    let doLoadRacingAustinData () = async {
        match! RacingAustinData.GetRaceCardData (market, parameters.DataPathName) with
        | DataResult.Success runnersAustinData ->

            let tryGetRunnerAustinData name =
                runnersAustinData 
                |> List.tryFind (fun (runnerName, _runnerAustinData) -> runnerName = name)
                |> Option.map snd

            let totalRating = 
                runnersAustinData
                |> List.map (fun (_runnerName, runnerAustinData) -> runnerAustinData.Rating)
                |> List.sum

            let toModelProbability (rating : float) =
                (rating * 100.0) / totalRating

            let selectionsData =
                let mutable index = 0uy

                getFavouriteSelections market
                |> List.choose (fun selection -> 
                        tryGetRunnerAustinData selection.Name
                        |> Option.map (fun runnerAustinData -> 
                                index <- index + 1uy

                                SelectionAustinData (
                                    selection, 
                                    { runnerAustinData with ModelProbability = toModelProbability runnerAustinData.Rating }, 
                                    byte index
                                )
                            )
                    )

            return DataResult.Success selectionsData
            
        | DataResult.Failure errorMessage -> return DataResult.Failure errorMessage
    }
        
    let initialize () =
        this.BetStatus <- BotBetStatus.MarketDataUpdating

        Async.StartWithContinuations (
            computation = doLoadRacingAustinData (),
            continuation = (fun result ->
                match result with
                | DataResult.Success selectionsData -> 
                
                    allSelectionsData <- selectionsData
                    
                | DataResult.Failure errorMessage -> 
                    
                    report errorMessage

                    this.Status <- BotStatus.ExecutionEnded
                                                        
                this.BetStatus <- BotBetStatus.MarketDataUpdated
            ),
            exceptionContinuation = (fun _ -> this.Status <- BotStatus.ExecutionEnded),
            cancellationContinuation = (fun _ -> this.Status <- BotStatus.ExecutionEnded)
        )

    let getMySelections () = maybe {
        let allMySelectionsData =
            let criteriaEvaluator = DataCriteriaEvaluator<SelectionAustinData> parameters.SelectionCriteria

            allSelectionsData
            |> List.filter (fun selectionData -> criteriaEvaluator.Evaluate selectionData)
            |> List.sortByDescending (fun selectionData -> selectionData.ModelProbability)

        if not allMySelectionsData.IsEmpty
        then
            return allMySelectionsData
    }

    let startMyBot (selectionsData : SelectionAustinData list) =
        let message =
            let strategyName = parameters.StrategyName
            let selections = selectionsData |> List.map (fun selectionData -> selectionData.Selection)

            match bfexplorerService.CreateMyBot (strategyName, market, selections.Head) with
            | Some (bot, botParameters) ->

                if botParameters :? PlaceDutchingBetsBotParameters
                then
                    (botParameters :?> PlaceDutchingBetsBotParameters).AcceptedSelections <- selections
                
                addBot bot market

                sprintf "The strategy %s has been started." bot.Name

            | None -> sprintf "Failed to create the strategy '%s'." strategyName

        report message

    /// <summary>
    /// Execute
    /// </summary>
    override this.Execute () =
        match this.Status with
        | BotStatus.InitializationInProgress ->
    
            this.Status <-
                if isHorseRacingMarket market
                then                
                    BotStatus.WaitingForEntryCriteria
                else
                    report "You can run this bot on a horse racing market only!"

                    BotStatus.ExecutionEnded

        | BotStatus.WaitingForEntryCriteria ->

            if this.EvaluateCriteria ()
            then
                initialize ()

                this.Status <- BotStatus.WaitingForOperation
            elif parameters.EvaluateEntryCriteriaOnlyOnce
            then
                this.Status <- BotStatus.ExecutionEnded

        | BotStatus.WaitingForOperation ->
            
            reportSelectionsData allSelectionsData

            getMySelections () 
            |> Option.iter (fun dedicatedSelections -> 
                    reportSelectionsData dedicatedSelections
                    startMyBot dedicatedSelections                
                )

            market.SetData ("SelectionsAustinData", allSelectionsData)

            this.Status <- BotStatus.ExecutionEnded

        | _ -> ()