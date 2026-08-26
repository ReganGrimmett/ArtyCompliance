import {
  useEffect,
  useState,
} from "react"

import {
  Alert,
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"

import {
  useArtySession,
} from "../../../../auth/ArtySessionContext"

import {
  getFindingsWorkspace,
  type FindingWorkspaceReadModel,
} from "../../../../services/api/findingsWorkspace"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import WorkspaceBoundaryGuard from "../../../shared/enterprise/components/WorkspaceBoundaryGuard"

import FindingRiskSummaryCards from "../FindingRiskSummaryCards"


export default function FindingWorkspaceExperience(){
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
    useState<FindingWorkspaceReadModel|null>(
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
            await getFindingsWorkspace(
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
              "Unable to load findings workspace.",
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
        title="Findings / POA&M"
        description="Manage findings, risk posture, remediation, accepted risk, and related compliance activity."
      >
        <Stack spacing={2.5}>
          {
            !organizationId && (
              <Alert severity="info">
                Select an organization workspace to review findings.
              </Alert>
            )
          }

          {
            organizationId &&
            loading && (
              <Alert severity="info">
                Loading findings workspace.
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
                <FindingRiskSummaryCards
                  summary={{
                    totalFindings:
                      workspace.totalFindings,

                    openFindings:
                      workspace.openFindings,

                    criticalFindings:
                      workspace.criticalFindings,

                    highRiskFindings:
                      workspace.highRiskFindings,

                    overdueRemediations:
                      workspace.overdueRemediations,

                    acceptedRiskItems:
                      workspace.acceptedRiskItems,
                  }}
                />

                <Card variant="outlined">
                  <CardContent>
                    <Typography variant="h6">
                      Finding Portfolio
                    </Typography>

                    <Typography
                      color="text.secondary"
                      sx={{
                        mt:0.5,
                      }}
                    >
                      Portfolio totals are derived from the active organization context.
                      Detailed cross-assessment inventory will be enabled by the governed
                      organization-level finding read model rather than fabricated client-side
                      records.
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
