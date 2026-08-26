import type {
  AssessmentWorkspaceReadModel,
} from "../../../services/api/assessmentWorkspace"


export type AssessmentDatePresentation = {
  dateLabel:string
  countdownLabel:string
}


export function getAssessmentScoreLabel(
  workspace:AssessmentWorkspaceReadModel,
){
  return workspace.assessment.scoringComplete
    ? "Score"
    : "Preliminary Score"
}


export function getAssessmentScoreValue(
  workspace:AssessmentWorkspaceReadModel,
){
  const current=
    workspace.assessment.currentScore

  const maximum=
    workspace.assessment.maximumScore

  if(current === null){
    return "Not available"
  }

  if(maximum === null){
    return String(current)
  }

  return `${current} / ${maximum}`
}


function utcDayNumber(
  value:Date,
){
  return Math.floor(
    Date.UTC(
      value.getUTCFullYear(),
      value.getUTCMonth(),
      value.getUTCDate(),
    ) /
    86_400_000,
  )
}


export function getAssessmentDatePresentation(
  assessmentDate:string|null,
  now:Date=new Date(),
):AssessmentDatePresentation {
  if(!assessmentDate){
    return {
      dateLabel:"Not scheduled",
      countdownLabel:"Assessment date has not been set",
    }
  }

  const parsed=
    new Date(
      assessmentDate,
    )

  if(Number.isNaN(parsed.getTime())){
    return {
      dateLabel:"Unavailable",
      countdownLabel:"Assessment date is unavailable",
    }
  }

  const difference=
    utcDayNumber(
      parsed,
    ) -
    utcDayNumber(
      now,
    )

  let countdownLabel:string

  if(difference === 0){
    countdownLabel=
      "Assessment is today"
  }
  else if(difference === 1){
    countdownLabel=
      "1 day remaining"
  }
  else if(difference > 1){
    countdownLabel=
      `${difference} days remaining`
  }
  else if(difference === -1){
    countdownLabel=
      "1 day past assessment date"
  }
  else{
    countdownLabel=
      `${Math.abs(difference)} days past assessment date`
  }

  return {
    dateLabel:
      new Intl.DateTimeFormat(
        undefined,
        {
          year:"numeric",
          month:"short",
          day:"numeric",
          timeZone:"UTC",
        },
      ).format(
        parsed,
      ),

    countdownLabel,
  }
}
