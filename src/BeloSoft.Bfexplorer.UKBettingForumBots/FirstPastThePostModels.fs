// Bfexplorer cannot be held responsible for any losses or damages incurred during the use of this betfair bot.
// It is up to you to determine the level of risk you wish to trade under. 
// Do not gamble with money you cannot afford to lose.

namespace BeloSoft.Bfexplorer.UKBettingForumBots.FirstPastThePostModels

open System
open System.ComponentModel
open System.ComponentModel.DataAnnotations
open System.Diagnostics
open System.Text.Json.Serialization

open BeloSoft.Bfexplorer.Domain

/// <summary>
/// RunnerAustinData
/// </summary>
[<NoEquality; NoComparison>]
type RunnerFirstPastThePostData =
    {
        Rank : byte
        OR : byte
        FairPrice : float  
        ModelProbability : float
    }

/// <summary>
/// SelectionFirstPastThePostData
/// </summary>
[<DebuggerDisplay ("{Name} - {Rank}")>]
type SelectionFirstPastThePostData (selection : Selection, runnerDataContext : RunnerFirstPastThePostData, favouriteIndex : byte) =

    let startPrice = selection.LastPriceTraded
    let ev =
        let modelProbability = runnerDataContext.ModelProbability

        if modelProbability > 0.0 
        then 
            ((modelProbability / 100.0) * startPrice) - 1.0 
        else 
            0.0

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

    member _this.Price
        with get () = selection.LastPriceTraded

    member _this.Rank
        with get () = runnerDataContext.Rank

    [<DisplayFormat (DataFormatString = "{0:+0;-0;0}")>]
    member this.RankDelta
        with get () = if this.Rank > 0uy then sbyte favouriteIndex - sbyte this.Rank else 0y

    member _this.OR
        with get () = runnerDataContext.OR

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

    override this.ToString () =
        sprintf "%s: %.2f ~ %d | %.2f ~ %.2f" selection.Name this.Price this.Rank this.ModelProbability this.EV