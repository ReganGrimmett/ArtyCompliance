import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"

import type {
  AssessmentExecutionWorkspace,
} from "../../../../services/api/assessmentExecution"

interface Props {
  execution: AssessmentExecutionWorkspace
  selectedNodeKey?: string
  onSelectNode?: (
    nodeKey: string,
  ) => void
}

export default function AssessmentRequirementsWorkspace({
  execution,
  selectedNodeKey,
  onSelectNode,
}: Props) {
  const requirements =
    execution.nodes.filter(
      node =>
        node.canonicalType === "Requirement",
    )

  return (
    <Card>
      <CardContent>
        <Stack spacing={2}>

          <Typography
            variant="h6"
            sx={{
              fontWeight: 700,
            }}
          >
            Requirements
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Review framework requirements, controls, and objectives within the assessment scope.
          </Typography>

          <Stack spacing={1}>
            {requirements.map(
              requirement => (
                <Card
                  key={requirement.nodeKey}
                  variant="outlined"
                  sx={{
                    borderColor:
                      selectedNodeKey === requirement.nodeKey
                        ? "primary.main"
                        : undefined,
                    cursor: "pointer",
                  }}
                  onClick={() =>
                    onSelectNode?.(
                      requirement.nodeKey,
                    )
                  }
                >
                  <CardContent>
                    <Typography
                      variant="subtitle2"
                    >
                      {requirement.title}
                    </Typography>

                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      {requirement.code}
                    </Typography>
                  </CardContent>
                </Card>
              ),
            )}
          </Stack>

        </Stack>
      </CardContent>
    </Card>
  )
}