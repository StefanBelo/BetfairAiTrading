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

open BeloSoft.Bfexplorer.RacingTvProvider
open BeloSoft.Bfexplorer.RacingTvProvider.Models

open BeloSoft.Bfexplorer.UKBettingForumBots.BookmarkerExpectedValueModels

/// <summary>
/// HorseRacingBookmarkerExpectedValueBotParameters
/// </summary>
[<Sealed>]
type HorseRacingBookmarkerExpectedValueBotParameters () =
    inherit BotParameters ()

    [<Display (GroupName = BetGroup, Description = SelectionCriteriaDescription)>]
    member val SelectionCriteria : string = String.Empty with get, set

    [<Display (GroupName = StrategyGroup, Description = "If criteria set by the parameter SelectionCriteria are evaluated to be True, the strategy is executed on dedicated selection/s.")>]
    member val StrategyName : string = String.Empty with get, set

    [<Display (GroupName = DataGroup, Description = "Set the bookmaker whose odds will be used.")>]
    member val Bookmaker : BookmakerType = BookmakerType.Bet365 with get, set

    interface ICriteriaParameters with

        member _this.GetParameters (parameterName : string) =
            if parameterName = "EntryCriteria"
            then
                BaseFilterCriteriaData.MarketCriteriaColumns
            else
                DataOperations.SelectionCriteriaColumns

/// <summary>
/// HorseRacingBookmarkerExpectedValueBot
/// </summary>
[<Sealed>]
type HorseRacingBookmarkerExpectedValueBot (market : Market, parameters : HorseRacingBookmarkerExpectedValueBotParameters, bfexplorerService : IBfexplorerService) as this =
    inherit MarketBaseBot (market, parameters, bfexplorerService)

    let mutable allSelectionsData = nil<SelectionBookmarkerExpectedValueData list>

    let report message =
        this.OutputMarketMessage message

    let reportSelectionsData (selectionsData : SelectionBookmarkerExpectedValueData list) =
        report <|
            if selectionsData.IsEmpty        
            then
                "No selections!"
            else
                selectionsData 
                |> List.map (fun selectionData -> selectionData.ToString ())
                |> String.concat "\n"
                |> sprintf "\n%s"

    let doLoadBookmakersOdds () =
        async {
            use racingTvProvider = new RacingTvProvider ()

            match! racingTvProvider.GetBookmakersOdds market.MarketInfo with
            | DataResult.Success bookmakersOdds ->

                let bookmarker = parameters.Bookmaker
                let runners = bookmakersOdds.Runners
                let modelProbabilities = BookmakerModelProbability.calculate runners

                let tryGetRunnerDataContext (name : string) =
                    runners 
                    |> List.tryFind (fun runner -> runner.Name = name)
                    |> Option.map (fun runner ->
                            let modelProbability =
                                modelProbabilities |> Map.tryFind name |> Option.defaultValue 0.0

                            RunnerBookmarkerExpectedValueData.Create (runner.OddsData, bookmarker, modelProbability))

                let selectionsData =
                    let mutable favouriteIndex = 0uy

                    getValidSelections market
                    |> List.choose (fun selection -> 
                            favouriteIndex <- favouriteIndex + 1uy                        

                            tryGetRunnerDataContext selection.Name
                            |> Option.map (fun runnerDataContext -> SelectionBookmarkerExpectedValueData (selection, runnerDataContext, favouriteIndex))
                        )

                let mutable rank = 1uy

                selectionsData
                |> List.sortByDescending (fun selectionData -> selectionData.ModelProbability)
                |> List.iter (fun selectionData -> 
                        selectionData.SetRank rank
                        rank <- rank + 1uy
                    )

                return DataResult.Success selectionsData

            | DataResult.Failure errorMessage -> return DataResult.Failure errorMessage
        }
        |> Async.StartAsTask
        |> Async.AwaitTask
        
    let initialize () =
        this.BetStatus <- BotBetStatus.MarketDataUpdating

        Async.StartWithContinuations (
            computation = doLoadBookmakersOdds (),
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
            let criteriaEvaluator = DataCriteriaEvaluator<SelectionBookmarkerExpectedValueData> parameters.SelectionCriteria

            allSelectionsData
            |> List.filter (fun selectionData -> criteriaEvaluator.Evaluate selectionData)
            |> List.sortByDescending (fun selectionData -> selectionData.ModelProbability)

        if not allMySelectionsData.IsEmpty
        then
            return allMySelectionsData
    }

    let startMyBot (selectionsData : SelectionBookmarkerExpectedValueData list) =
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

            market.SetData ("SelectionsBookmarkerExpectedValueData", allSelectionsData)

            this.Status <- BotStatus.ExecutionEnded

        | _ -> ()
