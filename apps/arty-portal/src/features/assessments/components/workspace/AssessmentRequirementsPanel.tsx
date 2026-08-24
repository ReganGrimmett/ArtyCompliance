import {
  Card,
  CardContent,
  Typography,
} from "@mui/material"

import AssessmentFrameworkTree from "../AssessmentFrameworkTree"

import type {
  AssessmentExecutionWorkspace,
} from "../../../../services/api/assessmentExecution"


interface Props {
  execution: AssessmentExecutionWorkspace
}


export default function AssessmentRequirementsPanel({
  execution,
}: Props) {
  return (
    <Card>

      <CardContent>

        <Typography
          variant="h6"
          sx={{
            mb: 2,
          }}
        >
          Requirements
        </Typography>

        <AssessmentFrameworkTree
          nodes={execution.nodes}
          selectedNodeId={null}
          onSelect={() => {}}
        />

      </CardContent>

    </Card>
  )
}
