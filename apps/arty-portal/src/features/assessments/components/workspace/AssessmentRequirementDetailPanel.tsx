import {

  Button,
  Card,
  CardContent,
  Chip,
  Divider,
  Stack,
  Tab,
  Tabs,
  TextField,
  Typography,
} from "@mui/material"

import {
  useState,
} from "react"

import type {
  AssessmentExecutionNode,
} from "../../../../services/api/assessmentExecution"

import AssessmentRequirementEvidencePanel from "./AssessmentRequirementEvidencePanel"

import AssessmentRequirementDocumentationPanel from "./AssessmentRequirementDocumentationPanel"

import AssessmentObjectiveEvaluationPanel from "./AssessmentObjectiveEvaluationPanel"

import AssessmentRequirementFindingsPanel from "./AssessmentRequirementFindingsPanel"

import AssessmentRequirementActivityPanel from "./AssessmentRequirementActivityPanel"


interface Props {
  node: AssessmentExecutionNode | null
}


export default function AssessmentRequirementDetailPanel({
  node,
}: Props) {

  const [
    status,
    setStatus,
  ] = useState("Trending Met")

  const [
    determination,
    setDetermination,
  ] = useState("Pending")

  const [
    rationale,
    setRationale,
  ] = useState("")

  const [
    tab,
    setTab,
  ] = useState(0)


  if (!node) {
    return (
      <Card
        variant="outlined"
      >
        <CardContent>
          <Typography color="text.secondary">
            Select a requirement to view assessment details.
          </Typography>
        </CardContent>
      </Card>
    )
  }


  return (
    <Stack spacing={2}>

      <Card variant="outlined">
        <CardContent>

          <Typography
            variant="h6"
            sx={{
              fontWeight: 700,
            }}
          >
            {node.code} {node.title}
          </Typography>

          <Stack
            direction="row"
            spacing={1}
            sx={{
              mt: 2,
              flexWrap: "wrap",
            }}
          >
            <Chip label={`State: ${node.workflowState}`} />
            <Chip label={`Evaluation: ${node.evaluationState}`} />
            <Chip label={`Determination: ${node.determination ?? "Pending"}`} />
          </Stack>

        </CardContent>
      </Card>


      <Card variant="outlined">

        <Tabs
          value={tab}
          onChange={(_, value) => setTab(value)}
        >
          <Tab label="Overview" />
          <Tab label="Evidence" />
          <Tab label="Documentation" />
          <Tab label="Findings" />
          <Tab label="Activity" />
        </Tabs>


        <Divider />


        <CardContent>

          {
            tab === 0 &&
            <Stack spacing={2}>

              <Typography variant="subtitle1">
                Determination
              </Typography>

              <Stack direction="row" spacing={1}>

                <Button
                  variant={
                    status === "Trending Met"
                      ? "contained"
                      : "outlined"
                  }
                  onClick={() =>
                    setStatus("Trending Met")
                  }
                >
                  Trending Met
                </Button>

                <Button
                  variant={
                    status === "Needs Evidence"
                      ? "contained"
                      : "outlined"
                  }
                  onClick={() =>
                    setStatus("Needs Evidence")
                  }
                >
                  Needs Evidence
                </Button>

                <Button
                  variant={
                    status === "Trending Not Met"
                      ? "contained"
                      : "outlined"
                  }
                  onClick={() =>
                    setStatus("Trending Not Met")
                  }
                >
                  Trending Not Met
                </Button>

              </Stack>


              <Typography variant="subtitle1">
                Final Determination
              </Typography>

              <Stack direction="row" spacing={1}>

                <Button
                  variant={
                    determination === "Met"
                      ? "contained"
                      : "outlined"
                  }
                  onClick={() =>
                    setDetermination("Met")
                  }
                >
                  Met
                </Button>

                <Button
                  variant={
                    determination === "Not Met"
                      ? "contained"
                      : "outlined"
                  }
                  onClick={() =>
                    setDetermination("Not Met")
                  }
                >
                  Not Met
                </Button>

                <Button
                  variant={
                    determination === "Not Applicable"
                      ? "contained"
                      : "outlined"
                  }
                  onClick={() =>
                    setDetermination("Not Applicable")
                  }
                >
                  Not Applicable
                </Button>

              </Stack>


              <TextField
                label="Rationale"
                multiline
                minRows={4}
                value={rationale}
                onChange={(event) =>
                  setRationale(event.target.value)
                }
              />

            </Stack>
          }


          {
            tab === 1 &&
            <Stack spacing={1}>

              <AssessmentObjectiveEvaluationPanel />

            <AssessmentRequirementEvidencePanel
                node={node}
              />

              <Typography
                variant="subtitle1"
                sx={{
                  fontWeight: 700,
                }}
              >
                Evidence Workspace
              </Typography>

              <Stack spacing={1}>

                <Typography variant="body2">
                  Required Evidence:
                  {" "}
                  {node.evidenceRequirementCount}
                </Typography>

                <Typography variant="body2">
                  Collected Evidence:
                  {" "}
                  {node.collectedEvidenceCount}
                </Typography>

                <Typography variant="body2">
                  Evidence Status:
                  {" "}
                  {
                    node.collectedEvidenceCount >= node.evidenceRequirementCount
                      ? "Ready"
                      : "Needs Evidence"
                  }
                </Typography>

              </Stack>

              <Stack
                direction="row"
                spacing={1}
              >

                <Button variant="outlined">
                  Request Evidence
                </Button>

                <Button variant="outlined">
                  Link Artifact
                </Button>

                <Button variant="outlined">
                  View Evidence
                </Button>

              </Stack>

              <Divider />

              <Typography
                variant="body2"
                color="text.secondary"
              >
                Artifact relationships, validation history, and evidence provenance will appear here.
              </Typography>

            </Stack>
          }


          {
            tab === 2 &&
            <AssessmentRequirementDocumentationPanel
              node={node}
            />
          }


          {
            tab === 3 &&
            <AssessmentRequirementFindingsPanel
              node={node}
              organizationId={""}
              assessmentId={""}
            />
          }


          {
            tab === 99 &&
            <Stack spacing={2}>

              <Typography
                variant="subtitle1"
                sx={{
                  fontWeight: 700,
                }}
              >
                Findings & POA&M
              </Typography>

              <Card
                variant="outlined"
              >
                <CardContent>

                  <Typography variant="body2">
                    Open Findings: 0
                  </Typography>

                  <Typography variant="body2">
                    Severity: Not Assigned
                  </Typography>

                  <Typography variant="body2">
                    Status: Open
                  </Typography>

                </CardContent>
              </Card>


              <Button
                variant="outlined"
              >
                Create POA&M Item
              </Button>


              <Typography
                variant="body2"
                color="text.secondary"
              >
                Finding ownership, remediation tracking, and POA&M workflow will connect here.
              </Typography>

            </Stack>
          }


          {
            tab === 4 &&
            <AssessmentRequirementActivityPanel
              node={node}
            />
          }


          {
            tab === 99 &&
            <Stack spacing={2}>

              <Typography
                variant="subtitle1"
                sx={{
                  fontWeight: 700,
                }}
              >
                Activity History
              </Typography>


              <Typography variant="body2">
                Requirement created
              </Typography>

              <Typography variant="body2">
                Evidence updated
              </Typography>

              <Typography variant="body2">
                Determination changed
              </Typography>

              <Typography variant="body2">
                QA review performed
              </Typography>


            </Stack>
          }

        </CardContent>

      </Card>

    </Stack>
  )
}
