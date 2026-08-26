import {
  useEffect,
  useState,
} from "react"

import {
  Alert,
  Box,
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"

import {
  useArtySession,
} from "../../../../auth/ArtySessionContext"

import {
  getEvidenceWorkspace,
  type EvidenceWorkspaceReadModel,
} from "../../../../services/api/evidenceWorkspace"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import WorkspaceBoundaryGuard from "../../../shared/enterprise/components/WorkspaceBoundaryGuard"


type MetricCardProps = {
  label:string
  value:string|number
}


function MetricCard({
  label,
  value,
}:MetricCardProps){
  return (
    <Card variant="outlined">
      <CardContent>
        <Typography
          variant="caption"
          color="text.secondary"
        >
          {label}
        </Typography>

        <Typography
          variant="h5"
          sx={{
            mt:0.5,
          }}
        >
          {value}
        </Typography>
      </CardContent>
    </Card>
  )
}


export default function EvidenceWorkspaceExperience(){
  const {
    context,
  }=useArtySession()

  const organizationId=
    context?.targetOrganizationId ??
    null

  const [
    workspace,
    setWorkspace,
  ]=
    useState<EvidenceWorkspaceReadModel|null>(
      null,
    )

  const [
    loading,
    setLoading,
  ]=
    useState(false)

  const [
    error,
    setError,
  ]=
    useState<string|null>(
      null,
    )


  useEffect(
    ()=>{

      if(!organizationId){
        setWorkspace(
          null,
        )

        setLoading(
          false,
        )

        return
      }

      let active=true

      async function load(){
        setLoading(
          true,
        )

        setError(
          null,
        )

        try{
          const result=
            await getEvidenceWorkspace(
              organizationId,
            )

          if(active){
            setWorkspace(
              result,
            )
          }
        }
        catch{
          if(active){
            setWorkspace(
              null,
            )

            setError(
              "Unable to load evidence workspace.",
            )
          }
        }
        finally{
          if(active){
            setLoading(
              false,
            )
          }
        }
      }

      void load()

      return ()=>{
        active=false
      }

    },
    [
      organizationId,
    ],
  )


  return (
    <WorkspaceBoundaryGuard>
      <EnterpriseWorkspaceLayout
        title="Evidence"
        description="Organization evidence health, collection coverage, and review posture."
      >
        <Stack spacing={2.5}>
          {
            !organizationId && (
              <Alert severity="info">
                Select an organization workspace to review evidence.
              </Alert>
            )
          }

          {
            organizationId &&
            loading && (
              <Alert severity="info">
                Loading evidence workspace.
              </Alert>
            )
          }

          {
            error && (
              <Alert severity="error">
                {error}
              </Alert>
            )
          }

          {
            workspace && (
              <>
                <Box
                  sx={{
                    display:"grid",
                    gridTemplateColumns:{
                      xs:"1fr",
                      sm:"repeat(2,minmax(0,1fr))",
                      lg:"repeat(3,minmax(0,1fr))",
                      xl:"repeat(5,minmax(0,1fr))",
                    },
                    gap:2,
                  }}
                >
                  <MetricCard
                    label="EVIDENCE HEALTH"
                    value={
                      `${workspace.evidenceHealthPercent}%`
                    }
                  />

                  <MetricCard
                    label="TOTAL EVIDENCE"
                    value={
                      workspace.totalEvidenceItems
                    }
                  />

                  <MetricCard
                    label="APPROVED"
                    value={
                      workspace.approvedEvidenceItems
                    }
                  />

                  <MetricCard
                    label="PENDING REVIEW"
                    value={
                      workspace.pendingReviewItems
                    }
                  />

                  <MetricCard
                    label="MISSING"
                    value={
                      workspace.missingEvidenceItems
                    }
                  />
                </Box>

                <Card variant="outlined">
                  <CardContent>
                    <Typography variant="h6">
                      Evidence Portfolio
                    </Typography>

                    <Typography
                      color="text.secondary"
                      sx={{
                        mt:0.5,
                      }}
                    >
                      Evidence metrics are resolved from the active organization.
                      Detailed portfolio filtering will use the governed evidence
                      collection read model rather than static browser preview data.
                    </Typography>
                  </CardContent>
                </Card>
              </>
            )
          }
        </Stack>
      </EnterpriseWorkspaceLayout>
    </WorkspaceBoundaryGuard>
  )
}
