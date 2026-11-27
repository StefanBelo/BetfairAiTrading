// Bfexplorer cannot be held responsible for any losses or damages incurred during the use of this betfair bot.
// It is up to you to determine the level of risk you wish to trade under. 
// Do not gamble with money you cannot afford to lose.

namespace BeloSoft.Bfexplorer.UKBettingForumBots

open BeloSoft.Bfexplorer.Domain
open BeloSoft.Bfexplorer.Domain.Data
open BeloSoft.Bfexplorer.Service
open BeloSoft.Bfexplorer.Trading

module private Bots =

    let MyBots = [
            //{ BotDescriptor.BotId = { BotId.Id = 17000; BotId.Name = "Horse Racing - Austin Strategy" }; BotDescriptor.Parameters = HorseRacingAustinBotParameters (Category = CategoryHorseRacing) }
            { BotDescriptor.BotId = { BotId.Id = 17000; BotId.Name = "Horse Racing - 1ST Past The Post Strategy" }; BotDescriptor.Parameters = HorseRacingFirstPastThePostBotParameters (Category = CategoryHorseRacing) }
            { BotDescriptor.BotId = { BotId.Id = 17001; BotId.Name = "Horse Racing - Bookmarker's Expected Value Strategy" }; BotDescriptor.Parameters = HorseRacingBookmarkerExpectedValueBotParameters (Category = CategoryHorseRacing) }
        ]

    let MyBotsCreators : (Market * Selection * BotParameters * IBfexplorerService -> Bot) list = [
            (*
            fun (market : Market, _selection : Selection, botParameters : BotParameters, bfexplorerService : IBfexplorerService)
                -> HorseRacingAustinBot (market, botParameters :?> HorseRacingAustinBotParameters, bfexplorerService) :> Bot
            *)

            fun (market : Market, _selection : Selection, botParameters : BotParameters, bfexplorerService : IBfexplorerService)
                -> HorseRacingFirstPastThePostBot (market, botParameters :?> HorseRacingFirstPastThePostBotParameters, bfexplorerService) :> Bot

            fun (market : Market, _selection : Selection, botParameters : BotParameters, bfexplorerService : IBfexplorerService)
                -> HorseRacingBookmarkerExpectedValueBot (market, botParameters :?> HorseRacingBookmarkerExpectedValueBotParameters, bfexplorerService) :> Bot
        ]

/// <summary>
/// BfexplorerBotCreator
/// </summary>
[<Sealed>]
type BfexplorerBotCreator () =

    let isMyBot (botId : BotId) =
        botId.Id >= 17000 && botId.Id <= 17001

    do
        MyDataProviders.Register (MyDataProvider.CreateMarketDataContextExecutor ("Horses1STPastThePostRacePicks", FirstPastThePostDataProvider.GetHorsesFirstPastThePostRacePicksDataContext, DataProviderType.HorseRacing))

    interface IBotCreator with

        member _this.Bots
            with get () = Bots.MyBots

        member _this.GetIsMyBot (botId : BotId) =
            isMyBot botId

        member _this.GetBotCreator (botId : BotId) =
            if isMyBot botId
            then
                Some Bots.MyBotsCreators.[botId.Id - 17000]
            else
                None