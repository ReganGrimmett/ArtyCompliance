import {
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import WorkspaceBoundaryGuard from "../../../shared/enterprise/components/WorkspaceBoundaryGuard"

import {
  assessmentExecutionObjectives,
  calculateAssessmentExecutionScore,
} from "../models/assessmentRequirementExecutionModel"


export default function AssessmentRequirementExecutionWorkspace(){

  const score=
    calculateAssessmentExecutionScore(
      assessmentExecutionObjectives,
    )

  return (
    <WorkspaceBoundaryGuard>

      <EnterpriseWorkspaceLayout
        title="Requirement Execution"
        description="Evaluate assessment objectives, evidence relationships, findings, and preliminary scoring."
      >

        <Stack spacing={2.5}>

          <Card variant="outlined">
            <CardContent>

              <Typography
                sx={{
                  fontWeight:700,
                }}
              >
                Preliminary Assessment Score
              </Typography>

              <Typography variant="h5">
                {score.earned} / {score.available}
              </Typography>

              <Typography color="text.secondary">
                {score.percentage}% preliminary completion score
              </Typography>

            </CardContent>
          </Card>

          {
            assessmentExecutionObjectives.map(
              objective=>(
                <Card
                  key={objective.id}
                  variant="outlined"
                >
                  <CardContent>

                    <Stack spacing={1.25}>

                      <Typography
                        variant="caption"
                        color="text.secondary"
                      >
                        {objective.domain}
                      </Typography>

                      <Typography
                        sx={{
                          fontWeight:700,
                        }}
                      >
                        {objective.requirementId} [{objective.objectiveId}]
                      </Typography>

                      <Typography>
                        {objective.objectiveText}
                      </Typography>

                      <Stack
                        direction="row"
                        spacing={1}
                        sx={{
                          flexWrap:"wrap",
                        }}
                      >
                        <Chip
                          size="small"
                          label={objective.status}
                        />

                        <Chip
                          size="small"
                          variant="outlined"
                          label={`${objective.evidenceCount} evidence`}
                        />

                        <Chip
                          size="small"
                          variant="outlined"
                          label={`${objective.findingCount} findings`}
                        />
                      </Stack>

                    </Stack>

                  </CardContent>
                </Card>
              ),
            )
          }

        </Stack>

      </EnterpriseWorkspaceLayout>

    </WorkspaceBoundaryGuard>
  )
}
