// Bfexplorer cannot be held responsible for any losses or damages incurred during the use of this betfair bot.
// It is up to you to determine the level of risk you wish to trade under. 
// Do not gamble with money you cannot afford to lose.

namespace BeloSoft.Bfexplorer.UKBettingForumBots
    
module internal RacingAustinData =

    open System
    open System.IO

    open FSharp.Interop.Excel

    open BeloSoft.Data
    open BeloSoft.Bfexplorer.Domain

    open BeloSoft.Bfexplorer.UKBettingForumBots.AustinModels

    /// <summary>
    /// AustinRaceCard
    /// </summary>
    type AustinRaceCard = ExcelFile<"./Data/AustinRacecard.xlsx", "FULL RACECARD">

    let getTodayRaceCardFilePathName (pathName : string) =
        let dateValue = DateTime.Today.ToString "yyyy-MM-dd"

        Directory.GetFiles (pathName, "*.xlsx")
        |> Array.tryFind (fun filePathName -> 
                let fileName = Path.GetFileNameWithoutExtension filePathName

                fileName.EndsWith dateValue
            )

    let gmtTimeZoneInfo = TimeZoneInfo.FindSystemTimeZoneById "GMT Standard Time"

    let toRaceStartTime (startTime : DateTime) =
        let startTime = TimeZoneInfo.ConvertTime (startTime, TimeZoneInfo.Local, gmtTimeZoneInfo)

        startTime.ToString "HH:mm"

    let isValidRunnerRow (row : AustinRaceCard.Row) =
        not (String.IsNullOrEmpty row.Track)

    let isMyRace (raceStartTime : string) (row : AustinRaceCard.Row) =
        isValidRunnerRow row && row.Time = raceStartTime
    
    let toHorseName (row : AustinRaceCard.Row) =
        let text = row.Horse
        let foreignIndex = text.IndexOf " ("

        if foreignIndex = -1
        then
            text
        else
            text.Substring (0, foreignIndex)

    let toRunnerAustinData (row : AustinRaceCard.Row) =
        {
            RunnerAustinData.StartPrice = row.Odds
            RunnerAustinData.Rank = byte row.Rank
            RunnerAustinData.Rating = row.Score
            RunnerAustinData.ModelProbability = 0.0
        }

    /// <summary>
    /// GetRaceCardData
    /// </summary>
    /// <param name="market"></param>
    /// <param name="spreadsheetPathName"></param>
    let GetRaceCardData (market : Market, spreadsheetPathName : string) = async {
        try
            match getTodayRaceCardFilePathName spreadsheetPathName with
            | Some filePathName ->

                let file = AustinRaceCard (filePathName)
                let raceStartTime = toRaceStartTime market.MarketInfo.StartTime
        
                let runnersAustinData =
                    file.Data
                    |> Seq.filter (isMyRace raceStartTime)
                    |> Seq.map (fun row -> toHorseName row, toRunnerAustinData row)
                    |> Seq.toList

                return DataResult.Success runnersAustinData
                    
            | None -> return DataResult.Failure "No Austin's spreadsheet file!"
        with
        | ex -> return DataResult.Failure (toFailureMessage ex)
    }



