import {
  useRef,
  useEffect,
  useState,
} from "react"

import {
  Card,
  CardContent,
  CircularProgress,
  Divider,
  Stack,
  Typography,
  Button,
  TextField,
} from "@mui/material"

import {
  listArtifacts,
  getArtifactLifecycle,
  type Artifact,
  type ArtifactLifecycle,
} from "../../../../services/api/artifacts"

import {
  getAssessmentEvidenceQaPolicy,
  listEvidenceReuses,
} from "../../../../services/api/evidence"


interface Props {
  organizationId: string
  assessmentId: string
  initialArtifactId?: string | null
}


export default function AssessmentEvidenceWorkspace({
  organizationId,
  assessmentId,
  initialArtifactId,
}: Props) {

  const [
    artifacts,
    setArtifacts,
  ] = useState<Artifact[]>([])


  const [
    selectedArtifact,
    setSelectedArtifact,
  ] = useState<Artifact | null>(null)


  const [
    lifecycle,
    setLifecycle,
  ] = useState<ArtifactLifecycle | null>(null)


  const [
    qaRequired,
    setQaRequired,
  ] = useState(false)


  const [
    reuseCount,
    setReuseCount,
  ] = useState(0)


  const [
    search,
    setSearch,
  ] = useState("")


  const [
    loading,
    setLoading,
  ] = useState(true)


  const [
    error,
    setError,
  ] = useState(false)


    const appliedInitialArtifactIdRef =
    useRef<string | null>(null)

  /*
   * Step 234D.1S.E.3F.5F.1
   *
   * Consume Assessment workspace record focus exactly once
   * after the authorized Artifact collection finishes loading.
   * Missing or inaccessible records fail closed to no selection.
   */
  useEffect(() => {
    if (
      !initialArtifactId ||
      loading ||
      appliedInitialArtifactIdRef.current ===
        initialArtifactId
    ) {
      return
    }

    appliedInitialArtifactIdRef.current =
      initialArtifactId

    setSelectedArtifact(
      artifacts.find(
        artifact =>
          artifact.id ===
          initialArtifactId,
      ) ?? null,
    )
  }, [
    artifacts,
    initialArtifactId,
    loading,
  ])

useEffect(() => {

    let active = true

    Promise.all([
      listArtifacts(
        organizationId,
        assessmentId,
      ),
      getAssessmentEvidenceQaPolicy(
        organizationId,
        assessmentId,
      ),
      listEvidenceReuses(
        organizationId,
        assessmentId,
      ),
    ])
      .then(
        ([
          artifactResult,
          policyResult,
          reuseResult,
        ]) => {

          if (!active) {
            return
          }

          setArtifacts(
            artifactResult ?? [],
          )

          setQaRequired(
            Boolean(
              policyResult?.requireQaApproval,
            ),
          )

          setReuseCount(
            Array.isArray(reuseResult)
              ? reuseResult.length
              : 0,
          )

        },

      )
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

    if (!selectedArtifact) {
      return
    }

    getArtifactLifecycle(
      organizationId,
      assessmentId,
      selectedArtifact.id,
    )
      .then(result => {

        setLifecycle(result)

      })
      .catch(() => {

        setLifecycle(null)

      })

  }, [
    organizationId,
    assessmentId,
    selectedArtifact,
  ])


  const filteredArtifacts =
    artifacts.filter(
      artifact =>
        !search ||
        artifact.name
          .toLowerCase()
          .includes(
            search.toLowerCase(),
          ),
    )


  if (loading) {
    return <CircularProgress />
  }


  return (

    <Stack spacing={2}>

      <Typography
        variant="h6"
        sx={{
          fontWeight: 700,
        }}
      >
        Evidence Workspace
      </Typography>


      <Card variant="outlined">

        <CardContent>

          <Stack spacing={1}>

            <Typography>
              Evidence Health
            </Typography>

            <Typography color="text.secondary">
              QA Approval Required:
              {" "}
              {qaRequired ? "Yes" : "No"}
            </Typography>

            <Typography color="text.secondary">
              Evidence Reuse Relationships:
              {" "}
              {reuseCount}
            </Typography>

            {
              error &&
              <Typography color="error">
                Evidence data unavailable.
              </Typography>
            }

          </Stack>

        </CardContent>

      </Card>


      <TextField
        label="Search evidence"
        value={search}
        onChange={(event) =>
          setSearch(
            event.target.value,
          )
        }
      />


      <Card variant="outlined">

        <CardContent>

          <Typography>
            Evidence Inventory
          </Typography>

          <Stack spacing={1} sx={{ mt: 2 }}>

            {
              filteredArtifacts.map(
                artifact => (

                  <Button
                    key={artifact.id}
                    variant={
                      selectedArtifact?.id === artifact.id
                        ? "contained"
                        : "outlined"
                    }
                    onClick={() =>
                      setSelectedArtifact(
                        artifact,
                      )
                    }
                  >

                    {artifact.name}

                  </Button>

                ),
              )
            }

          </Stack>

        </CardContent>

      </Card>


      {
        selectedArtifact &&
        <>

          <Divider />

          <Card variant="outlined">

            <CardContent>

              <Typography>
                Evidence Details
              </Typography>

              <Typography color="text.secondary">
                Status:
                {" "}
                {selectedArtifact.status}
              </Typography>

              <Typography color="text.secondary">
                Lifecycle:
                {" "}
                {lifecycle?.currentVersion?.lifecycleState ?? "Unavailable"}
              </Typography>

            </CardContent>

          </Card>

        </>
      }

    </Stack>

  )
}
