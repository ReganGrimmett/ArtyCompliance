import {
  useRef,
  useEffect,
  useMemo,
  useState,
} from "react"

import {
  Card,
  CardContent,
  Divider,
  Stack,
  TextField,
  Typography,
  MenuItem,
  Button,
} from "@mui/material"

import {
  listAssessmentFindings,
  getAssessmentFindingHistory,
  type AssessmentFindingSummary,
} from "../../../../services/api/findings"

import {
  listAssessmentPoamPlans,
  type AssessmentPoamSummary,
} from "../../../../services/api/poam"

import AssessmentFindingDetailPanel from "./AssessmentFindingDetailPanel"



interface Props {
  organizationId: string
  assessmentId: string
  initialFindingId?: string | null
}


export default function AssessmentFindingsWorkspace({
  organizationId,
  assessmentId,
  initialFindingId,
}: Props) {

  const [findings, setFindings] =
    useState<AssessmentFindingSummary[]>([])

  const [poamPlans, setPoamPlans] =
    useState<AssessmentPoamSummary[]>([])

  const [selectedFinding, setSelectedFinding] =
    useState<AssessmentFindingSummary | null>(null)

  const [, setHistory] =
    useState<unknown[]>([])

  const [search, setSearch] =
    useState("")

  const [severity, setSeverity] =
    useState("")

  const [status, setStatus] =
    useState("")

  const [loading, setLoading] =
    useState(true)

  const [error, setError] =
    useState(false)


    const appliedInitialFindingIdRef =
    useRef<string | null>(null)

  /*
   * Step 234D.1S.E.3F.5F.1
   *
   * Select only a Finding returned by the authorized
   * Assessment Findings projection. Missing or inaccessible
   * records fail closed without opening another record.
   */
  useEffect(() => {
    if (
      !initialFindingId ||
      loading ||
      appliedInitialFindingIdRef.current ===
        initialFindingId
    ) {
      return
    }

    appliedInitialFindingIdRef.current =
      initialFindingId

    setSelectedFinding(
      findings.find(
        finding =>
          finding.id ===
          initialFindingId,
      ) ?? null,
    )
  }, [
    findings,
    initialFindingId,
    loading,
  ])

useEffect(() => {

    let active = true

    Promise.all([
      listAssessmentFindings(
        organizationId,
        assessmentId,
      ),
      listAssessmentPoamPlans(
        organizationId,
        assessmentId,
      ),
    ])
      .then(([findingResult, poamResult]) => {

        if (!active) {
          return
        }

        setFindings(
          findingResult ?? [],
        )

        setPoamPlans(
          poamResult ?? [],
        )

        setError(false)

      })
      .catch(() => {

        if (active) {
          setError(true)
        }

      })
      .finally(() => {

        if (active) {
          setLoading(false)
        }

      })


    return () => {
      active = false
    }

  }, [
    organizationId,
    assessmentId,
  ])


  useEffect(() => {

    if (!selectedFinding) {
      return
    }

    getAssessmentFindingHistory(
      organizationId,
      assessmentId,
      selectedFinding.id,
    )
      .then(result => {

        setHistory(
          Array.isArray(result)
            ? result
            : [],
        )

      })
      .catch(() => {

        setHistory([])

      })

  }, [
    organizationId,
    assessmentId,
    selectedFinding,
  ])


  const filteredFindings =
    useMemo(() => {

      return findings.filter(finding => {

        const matchesSearch =
          !search ||
          finding.title
            ?.toLowerCase()
            .includes(
              search.toLowerCase(),
            )

        const matchesSeverity =
          !severity ||
          finding.severity === severity

        const matchesStatus =
          !status ||
          finding.status === status

        return (
          matchesSearch &&
          matchesSeverity &&
          matchesStatus
        )

      })

    }, [
      findings,
      search,
      severity,
      status,
    ])


  if (loading) {

    return (
      <Typography>
        Loading findings workspace...
      </Typography>
    )

  }


  if (error) {

    return (
      <Typography color="error">
        Unable to load findings workspace.
      </Typography>
    )

  }


  return (
    <Stack spacing={2}>

      <Typography
        variant="h6"
        sx={{
          fontWeight: 700,
        }}
      >
        Findings / POA&M
      </Typography>


      <Card variant="outlined">
        <CardContent>

          <Stack spacing={2}>

            <TextField
              label="Search findings"
              value={search}
              onChange={(event) =>
                setSearch(event.target.value)
              }
            />


            <TextField
              select
              label="Severity"
              value={severity}
              onChange={(event) =>
                setSeverity(event.target.value)
              }
            >
              <MenuItem value="">
                All
              </MenuItem>

              <MenuItem value="High">
                High
              </MenuItem>

              <MenuItem value="Medium">
                Medium
              </MenuItem>

              <MenuItem value="Low">
                Low
              </MenuItem>

            </TextField>


            <TextField
              select
              label="Status"
              value={status}
              onChange={(event) =>
                setStatus(event.target.value)
              }
            >

              <MenuItem value="">
                All
              </MenuItem>

              <MenuItem value="Open">
                Open
              </MenuItem>

              <MenuItem value="Closed">
                Closed
              </MenuItem>

            </TextField>

          </Stack>

        </CardContent>
      </Card>


      <Card variant="outlined">
        <CardContent>

          <Typography>
            Findings ({filteredFindings.length})
          </Typography>


          <Stack spacing={1} sx={{ mt: 2 }}>

            {filteredFindings.map(finding => (

              <Button
                key={finding.id}
                variant={
                  selectedFinding?.id === finding.id
                    ? "contained"
                    : "outlined"
                }
                onClick={() =>
                  setSelectedFinding(finding)
                }
              >

                {finding.title ?? finding.id}

              </Button>

            ))}

          </Stack>

        </CardContent>
      </Card>


      <Divider />


      <Card variant="outlined">
        <CardContent>

          <Typography>
            POA&M Plans ({poamPlans.length})
          </Typography>

        </CardContent>
      </Card>


      {selectedFinding && (

        <AssessmentFindingDetailPanel
          node={null}
        />

      )}

    </Stack>
  )
}
