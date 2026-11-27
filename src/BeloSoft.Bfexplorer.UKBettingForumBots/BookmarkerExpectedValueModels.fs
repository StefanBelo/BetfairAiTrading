// Bfexplorer cannot be held responsible for any losses or damages incurred during the use of this betfair bot.
// It is up to you to determine the level of risk you wish to trade under. 
// Do not gamble with money you cannot afford to lose.

namespace BeloSoft.Bfexplorer.UKBettingForumBots.BookmarkerExpectedValueModels

open System
open System.ComponentModel
open System.ComponentModel.DataAnnotations
open System.Diagnostics
open System.Text.Json.Serialization

open BeloSoft.Bfexplorer.Domain
open BeloSoft.Bfexplorer.RacingTvProvider.Models

/// <summary>
/// BookmakerModelProbability — the de-vigged consensus MP from the bookmaker prices.
///
/// Complete books only; Betfair is excluded; proportional de-vig per book; median per runner;
/// renormalise. The result is in percentage points, matching the original ModelProbability field.
/// </summary>
module BookmakerModelProbability =

    let calculate (runners : HorseRunnerOdds list) =
        let runnerNames = runners |> List.map (fun runner -> runner.Name)

        let books =
            runners
            |> List.fold (fun (books : Map<BookmakerType, Map<string, float>>) runner ->
                    runner.OddsData
                    |> List.fold (fun books odds ->
                            if odds.Price > 1.0
                            then
                                let prices = books |> Map.tryFind odds.Bookmaker |> Option.defaultValue Map.empty

                                books |> Map.add odds.Bookmaker (prices |> Map.add runner.Name odds.Price)
                            else
                                books) books) Map.empty

        let completeBooks =
            books
            |> Map.toList
            |> List.filter (fun (bookmaker, prices) ->
                    bookmaker <> BookmakerType.Betfair &&
                    runnerNames |> List.forall (fun name -> prices |> Map.containsKey name))

        let perBook =
            completeBooks
            |> List.choose (fun (_, prices) ->
                    let quoted = prices |> Map.map (fun _ price -> 1.0 / price)
                    let overround = quoted |> Map.fold (fun total _ value -> total + value) 0.0

                    if overround <= 0.0
                    then
                        None
                    else
                        Some (quoted |> Map.map (fun _ value -> value / overround)))

        let median (values : float list) =
            let sorted = values |> List.sort

            if sorted.IsEmpty then
                0.0
            elif sorted.Length % 2 = 1 then
                sorted.[sorted.Length / 2]
            else
                (sorted.[sorted.Length / 2 - 1] + sorted.[sorted.Length / 2]) / 2.0

        if perBook.IsEmpty then
            Map.empty
        else
            let pooled =
                runnerNames
                |> List.map (fun name ->
                        let probability =
                            perBook
                            |> List.map (fun book -> book |> Map.tryFind name |> Option.defaultValue 0.0)
                            |> median

                        name, probability)
                |> Map.ofList

            let total =
                pooled |> Map.fold (fun total _ probability -> total + probability) 0.0

            if total <= 0.0
            then
                Map.empty
            else
                pooled |> Map.map (fun _ probability -> probability / total * 100.0)

/// <summary>
/// RunnerBookmarkerExpectedValueData
/// </summary>
[<NoEquality; NoComparison>]
type RunnerBookmarkerExpectedValueData =
    {
        Bookmaker : BookmakerType
        Price : float
        ModelProbability : float
        OddsDatas : OddsData list
    }

    static member Create (oddsDatas : OddsData list, bookmaker : BookmakerType, modelProbability : float) =
        let price =
            match oddsDatas |> List.tryFind (fun oddsData -> oddsData.Bookmaker = bookmaker) with
            | Some oddsData -> oddsData.Price
            | None -> OddsData.MaximalOdds

        let modelProbability =
            if modelProbability > 0.0 then modelProbability else 100.0 / price

        {
            RunnerBookmarkerExpectedValueData.Bookmaker = bookmaker
            RunnerBookmarkerExpectedValueData.Price = price
            RunnerBookmarkerExpectedValueData.ModelProbability = modelProbability
            RunnerBookmarkerExpectedValueData.OddsDatas = oddsDatas
        }

/// <summary>
/// SelectionBookmarkerExpectedValueData
/// </summary>
[<DebuggerDisplay ("{Name} - {Rank}")>]
type SelectionBookmarkerExpectedValueData (selection : Selection, runnerDataContext : RunnerBookmarkerExpectedValueData, favouriteIndex : byte) =
        
    let startPrice = selection.LastPriceTraded
    let ev = ((runnerDataContext.ModelProbability / 100.0) * startPrice - 1.0) * 100.0

    let mutable rank = 0uy
    
    [<JsonIgnore>]
    member _this.Selection
        with get () = selection

    [<JsonIgnore>]
    [<Browsable false>]
    member _this.RunnerDataContext
        with get () = runnerDataContext

    [<Browsable false>]
    member _this.SelectionId
        with get () = selection.Identity.ToString ()

    member _this.FavouriteIndex
        with get () = favouriteIndex

    member _this.StartPrice
        with get () = startPrice

    member _this.BookmakerPrice
        with get () = runnerDataContext.Price

    member _this.Price
        with get () = selection.LastPriceTraded

    member _this.Rank
        with get () = rank

    [<DisplayFormat (DataFormatString = "{0:+0;-0;0}")>]
    member this.RankDelta
        with get () = if this.Rank > 0uy then sbyte favouriteIndex - sbyte this.Rank else 0y

    [<DisplayFormat (DataFormatString = "{0:n2}")>]
    member _this.ModelProbability
        with get () = runnerDataContext.ModelProbability

    [<DisplayFormat (DataFormatString = "{0:n2}")>]
    member _this.EV
        with get () = ev

    member _this.IsWinner
        with get () = 
            if selection.Status = SelectionStatus.Active
            then
                Nullable ()
            else
                Nullable (selection.Status = SelectionStatus.Winner)

    member _this.SetRank (aRank : byte) =
        rank <- aRank

    override this.ToString () =
        sprintf "%s: %.2f ~ %d | %.2f ~ %.2f" selection.Name this.Price this.Rank this.ModelProbability this.EV
