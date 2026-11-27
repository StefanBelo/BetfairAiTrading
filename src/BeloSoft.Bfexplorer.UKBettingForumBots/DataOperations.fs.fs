// Bfexplorer cannot be held responsible for any losses or damages incurred during the use of this betfair bot.
// It is up to you to determine the level of risk you wish to trade under. 
// Do not gamble with money you cannot afford to lose.

namespace BeloSoft.Bfexplorer.UKBettingForumBots

[<AutoOpen>]
module internal HorseRacingDataOperations =

    open BeloSoft.Bfexplorer.Domain

    /// <summary>
    /// isHorseRacingMarket
    /// </summary>
    /// <param name="market"></param>
    let isHorseRacingMarket (market : Market) =
        market.MarketInfo.BetEventType.Id = 7 && market.MarketDescription.MarketType = "WIN"

module internal DataOperations =

    open DevExpress.Xpf.Editors.Filtering

    let SelectionCriteriaColumns = 
        [
            FilterColumn (FieldName = "Price", ColumnType = typeof<float>)

            FilterColumn (FieldName = "FavouriteIndex", ColumnType = typeof<byte>)
            FilterColumn (FieldName = "Rank", ColumnType = typeof<byte>)
            FilterColumn (FieldName = "RankDelta", ColumnType = typeof<sbyte>)
            
            FilterColumn (FieldName = "ModelProbability", ColumnType = typeof<float>)
            FilterColumn (FieldName = "EV", ColumnType = typeof<float>)
        ]
