import {
  Stack,
} from "@mui/material"

import type {
  AssessmentExecutionNode,
} from "../../../../services/api/assessmentExecution"

import AssessmentFindingCard from "./AssessmentFindingCard"

import AssessmentFindingDetailPanel from "./AssessmentFindingDetailPanel"

import AssessmentPOAMPanel from "./AssessmentPOAMPanel"


interface Props {
  node?: AssessmentExecutionNode | null
}


export default function AssessmentRequirementFindingsPanel({
  node,
}: Props) {

  return (
    <Stack
      spacing={2}
    >

      <AssessmentFindingCard />

      <AssessmentFindingDetailPanel
        node={node}
      />

      <AssessmentPOAMPanel />

    </Stack>
  )
}