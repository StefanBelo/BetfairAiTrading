module BfexplorerScript

//  Checks the saved SelectionCriteria against the ACTIVE market's
//  SelectionsBreakthroughProfileData and reports which parameter(s) failed
//  for each runner.
//
//  The criteria string below is a copy of the strategy setting
//  "Horse Racing - Breakthrough Profile Strategy". Keep it in sync when the setting changes.
//
//  Run it from the Bfexplorer console after the strategy has produced the data context.

#I @"E:\Projects\Bfexplorer\Development\Applications\BeloSoft.Bfexplorer.App\bin\Release\net10.0-windows"

#r "DevExpress.Data.v25.2.dll"

#r "BeloSoft.Data.dll"
#r "BeloSoft.Bfexplorer.Domain.dll"
#r "BeloSoft.Bfexplorer.Trading.dll"
#r "BeloSoft.Bfexplorer.Service.Core.dll"
#r "BeloSoft.Bfexplorer.DataIndicators.dll"
#r "BeloSoft.Bfexplorer.NigelsNotebookProvider.dll"
#r "BeloSoft.Bfexplorer.RacingTvProvider.dll"
#r "BeloSoft.Bfexplorer.AiPromptBots.Bot.dll"

open System
open System.Reflection
open System.Text.RegularExpressions

open BeloSoft.Data
open BeloSoft.Bfexplorer.Domain
open BeloSoft.Bfexplorer.Service
open BeloSoft.Bfexplorer.Trading
open BeloSoft.Bfexplorer.AiPromptBots.BreakthroughProfileModels

/// The current saved SelectionCriteria. Edit this if the strategy setting changes.
let selectionCriteria =
    "[Rank] <= 3 And [CandidateRuns] >= 3 And [ReferenceProfiles] >= 4 And [FormConsistency] > 0.0 And [EvidenceMass] >= 0.7 And [Similarity] >= 0.5"

let criteriaClauses =
    selectionCriteria.Split([| " And " |], StringSplitOptions.RemoveEmptyEntries)
    |> Array.map (fun clause -> clause.Trim())
    |> Array.toList

let private criterionParameterRegex = Regex(@"\[([^\]]+)\]", RegexOptions.Compiled)

/// The bracketed parameter names in one clause. A clause with one parameter is the normal case;
/// a clause with several is reported as the SET it belongs to.
let private parameterNames (clause : string) =
    criterionParameterRegex.Matches clause
    |> Seq.cast<Match>
    |> Seq.map (fun matchValue -> matchValue.Groups.[1].Value)
    |> Seq.distinct
    |> List.ofSeq

let private formatBetType (betType : BetType option) =
    match betType with
    | Some BetType.Back -> "Back"
    | Some BetType.Lay -> "Lay"
    | Some _ -> "-"
    | None -> "-"

let private formatValue (value : obj) =
    match value with
    | null -> "null"
    | :? float as number -> sprintf "%.4f" number
    | :? int as number -> string number
    | :? bool as flag -> string flag
    | :? string as text -> text
    | :? System.Enum as enumValue -> string enumValue
    | _ -> string value

let private valueOf (selection : SelectionBreakthroughProfileData) (parameterName : string) =
    match typeof<SelectionBreakthroughProfileData>.GetProperty(parameterName, BindingFlags.Public ||| BindingFlags.Instance) with
    | null -> "?"
    | property ->
        let value = property.GetValue selection |> formatValue

        // Rank 0 is the strategy's "not ranked" sentinel, not a placing. Make that explicit in the
        // audit; the bot itself drops Rank <= 0 before the criteria are even considered.
        if parameterName = "Rank" && selection.Rank <= 0
        then value + " (unranked)"
        else value

let private describeClause (selection : SelectionBreakthroughProfileData) (clause : string) =
    let parameters = parameterNames clause

    if List.isEmpty parameters
    then clause
    else
        let actuals =
            parameters
            |> List.map (fun parameterName -> sprintf "%s=%s" parameterName (valueOf selection parameterName))

        sprintf "%s  [%s]" clause (String.Join(", ", actuals))

let private evaluateClause (clause : string) (selection : SelectionBreakthroughProfileData) =
    // Rank 0 is not a placing: the bot rejects Rank <= 0 before criteria. Evaluating "[Rank] <= 3"
    // against 0 would otherwise report a false PASS for an unranked runner.
    if parameterNames clause |> List.contains "Rank" && selection.Rank <= 0
    then false
    else
        try
            DataCriteriaEvaluator<SelectionBreakthroughProfileData>(clause).Evaluate selection
        with ex ->
            eprintfn "INVALID CRITERION: %s -> %s" clause (ex.Message.Replace("\r", " ").Replace("\n", " "))
            false

let private evaluateAll (criteria : string) (selection : SelectionBreakthroughProfileData) =
    try
        DataCriteriaEvaluator<SelectionBreakthroughProfileData>(criteria).Evaluate selection
    with ex ->
        eprintfn "INVALID CRITERIA: %s -> %s" criteria (ex.Message.Replace("\r", " ").Replace("\n", " "))
        false

let private printReport (market : Market) (selections : SelectionBreakthroughProfileData list) =
    printfn ""
    printfn "=== %s / %s (market %s) ==="
        market.MarketInfo.EventName
        market.MarketInfo.MarketName
        market.MarketInfo.Id

    printfn "SelectionCriteria: %s" selectionCriteria
    printfn "Clauses: %d" criteriaClauses.Length
    printfn ""

    let header =
        [ "Horse"; "Rank"; "RankD"; "Cand"; "Runs"; "Refs"; "Sim"; "Cons"; "Evid"; "Price"; "PT"; "Model%"; "Mkt%"; "Diff"; "Pass"; "Failed parameters" ]

    let widths = [ 24; 5; 6; 5; 5; 5; 6; 6; 6; 7; 4; 7; 7; 7; 5; 55 ]

    printfn "%s" (String.Join(" | ", List.map2 (fun (value : string) (width : int) -> value.PadRight width) header widths))
    printfn "%s" (String('-', 180))

    let sorted =
        selections
        |> List.sortBy (fun selection ->
            let rank = if selection.Rank > 0 then selection.Rank else Int32.MaxValue
            rank, selection.Selection.Name)

    for selection in sorted do
        let failedClauses =
            criteriaClauses
            |> List.filter (fun clause -> not (evaluateClause clause selection))

        let failedParameters =
            failedClauses
            |> List.collect parameterNames
            |> List.distinct

        let passes = selection.Rank > 0 && evaluateAll selectionCriteria selection

        let values =
            [ selection.Selection.Name
              string selection.Rank
              sprintf "%+d" selection.RankDelta
              string selection.Candidate
              string selection.CandidateRuns
              string selection.ReferenceProfiles
              sprintf "%.3f" selection.Similarity
              sprintf "%.2f" selection.FormConsistency
              sprintf "%.2f" selection.EvidenceMass
              sprintf "%.2f" selection.Price
              string selection.ProfitTarget
              sprintf "%.2f" selection.ModelProbability
              sprintf "%.2f" selection.MarketProbability
              sprintf "%+.2f" selection.ProbabilityDifference
              (if passes then "YES" else "NO")
              (if List.isEmpty failedParameters then "-" else String.Join(", ", failedParameters)) ]

        printfn "%s" (String.Join(" | ", List.map2 (fun (value : string) (width : int) -> value.PadRight width) values widths))

    printfn ""
    printfn "=== Per-selection failure detail ==="

    for selection in sorted do
        let failedClauses =
            criteriaClauses
            |> List.filter (fun clause -> not (evaluateClause clause selection))

        let passedClauses =
            criteriaClauses
            |> List.filter (fun clause -> evaluateClause clause selection)

        let passes = selection.Rank > 0 && evaluateAll selectionCriteria selection

        printfn ""
        printfn "%s | Rank %d | PASS %s" selection.Selection.Name selection.Rank (if passes then "YES" else "NO")

        if failedClauses.IsEmpty
        then
            printfn "  All clauses passed."
        else
            printfn "  FAILED:"

            failedClauses
            |> List.iter (fun clause ->
                printfn "    - %s" (describeClause selection clause))

        if not passedClauses.IsEmpty
        then
            printfn "  PASSED: %s" (String.Join(", ", passedClauses))

    printfn ""
    printfn "=== Clause failure counts (parameter sets) ==="

    for clause in criteriaClauses do
        let failed =
            selections
            |> List.filter (fun selection -> not (evaluateClause clause selection))
            |> List.length

        let parameters = parameterNames clause

        printfn "  %-55s failed %d / %d  params: %s"
            clause
            failed
            selections.Length
            (String.Join(", ", parameters))

    printfn ""
    printfn "=== Parameter failure summary ==="

    let allParameters =
        criteriaClauses
        |> List.collect parameterNames
        |> List.distinct

    for parameterName in allParameters do
        let failed =
            selections
            |> List.filter (fun selection ->
                criteriaClauses
                |> List.exists (fun clause ->
                    parameterNames clause |> List.contains parameterName
                    && not (evaluateClause clause selection)))
            |> List.length

        let clauseCount =
            criteriaClauses
            |> List.filter (fun clause -> parameterNames clause |> List.contains parameterName)
            |> List.length

        printfn "  %-24s failed %d / %d  (in %d clause(s))" parameterName failed selections.Length clauseCount

    let passing =
        selections
        |> List.filter (fun selection -> selection.Rank > 0 && evaluateAll selectionCriteria selection)

    printfn ""
    if passing.IsEmpty
    then printfn "No selection passes the full SelectionCriteria."
    else
        printfn "Passing selections:"
        passing
        |> List.iter (fun selection ->
            printfn "  %s (rank %d, model %.2f%%, market %.2f%%, diff %+.2f, %s)"
                selection.Selection.Name
                selection.Rank
                selection.ModelProbability
                selection.MarketProbability
                selection.ProbabilityDifference
                (formatBetType selection.BetType))

let Execute (bfexplorer : IBfexplorerConsole) =
    let market = bfexplorer.ActiveMarket

    if isNullObj market
    then
        printfn "No active market."
    else
        match market.GetData<SelectionBreakthroughProfileData list>("SelectionsBreakthroughProfileData") with
        | Some selections when not selections.IsEmpty ->
            printReport market selections
        | Some _ ->
            printfn "The active market has an empty SelectionsBreakthroughProfileData context."
        | None ->
            printfn "The active market has no SelectionsBreakthroughProfileData context. Run the strategy first."
