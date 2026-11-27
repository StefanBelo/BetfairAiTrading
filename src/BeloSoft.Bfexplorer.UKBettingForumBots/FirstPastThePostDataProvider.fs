// Bfexplorer cannot be held responsible for any losses or damages incurred during the use of this betfair bot.
// It is up to you to determine the level of risk you wish to trade under. 
// Do not gamble with money you cannot afford to lose.

namespace BeloSoft.Bfexplorer.UKBettingForumBots
    
module internal FirstPastThePostDataProvider =

    open System

    open BeloSoft.Data
    open BeloSoft.Bfexplorer
    open BeloSoft.Bfexplorer.Domain
    open BeloSoft.Bfexplorer.Domain.Data

    open BeloSoft.Bfexplorer.FirstPastThePost
    open BeloSoft.Bfexplorer.FirstPastThePost.Models

    open BeloSoft.Bfexplorer.UKBettingForumBots.FirstPastThePostModels

    let isMyHorse (runnerName : string, selectionName : string) =
        String.Compare (runnerName.Replace ("'", ""), selectionName, true) = 0

    let toRunnerFirstPastThePostData (runner : Runner) =
        {
            RunnerFirstPastThePostData.Rank = byte runner.Rank                       
            RunnerFirstPastThePostData.OR = byte (defaultNullableArg runner.OR 0)
            RunnerFirstPastThePostData.FairPrice = runner.FairPrice
            RunnerFirstPastThePostData.ModelProbability = runner.WinProbability
        }                
        
    let tryGetRunnerFirstPastThePostData (selectionName : string) (runners : Runner []) =
        runners 
        |> Array.tryFind (fun runner -> isMyHorse (runner.Name, selectionName))        
        |> Option.map toRunnerFirstPastThePostData

    /// <summary>
    /// GetRaceSelectionsData
    /// </summary>
    /// <param name="market"></param>
    /// <param name="email"></param>
    /// <param name="password"></param>
    let GetRaceSelectionsData (market : Market) (email : string, password : string) = async {        
        let firstPastThePostDataProvider = FirstPastThePostDataProvider.GetInstance (email, password)

        match! firstPastThePostDataProvider.GetRacePicks market.MarketInfo with 
        | DataResult.Success race -> 
            
            let selectionsData =
                let runners = race.Runners
                let mutable favouriteIndex = 0uy

                getValidSelections market            
                |> List.choose (fun selection -> 
                        favouriteIndex <- favouriteIndex + 1uy                        

                        tryGetRunnerFirstPastThePostData selection.Name runners
                        |> Option.map (fun runnerDataContext -> SelectionFirstPastThePostData (selection, runnerDataContext, favouriteIndex))
                    )
                    
            return DataResult.Success selectionsData

        | DataResult.Failure failureMessage -> return DataResult.Failure failureMessage
    }

    /// <summary>
    /// GetHorsesFirstPastThePostRacePicksDataContext
    /// </summary>
    /// <param name="market"></param>
    /// <param name="marketDataContext"></param>
    let GetHorsesFirstPastThePostRacePicksDataContext (market : Market, marketDataContext : MarketDataContext) = async {
        match EnvironmentExtensions.GetCredentials ("MYEMAIL", "MYPASSWORD") with
        | Some (email, password) ->

            let firstPastThePostDataProvider = FirstPastThePostDataProvider.GetInstance (email, password)

            match! firstPastThePostDataProvider.GetRacePicks market.MarketInfo with
            | DataResult.Success race ->

                let runners = race.Runners
                let selections = getValidSelections market

                for selection in selections do
                    let selectionIdentity = selection.Identity                    

                    match marketDataContext.TryGetSelectionDataContextById selectionIdentity, tryGetRunnerFirstPastThePostData selection.Name runners with
                    | Some selectionData, Some runner ->

                        selectionData.AddDataContext ("firstPastThePostHorseData", runner)

                    | _ -> ()
        
                return Result.Success

            | DataResult.Failure errorMessage -> return Result.Failure errorMessage

        | None -> return Result.Failure "Set the enviroment variables MYEMAIL and MYPASSWORD to login to the 1ST Past The Post web site."
    }
