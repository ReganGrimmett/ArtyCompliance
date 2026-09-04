import { Stack, Typography, Button, Tabs, Tab, Alert, CircularProgress } from "@mui/material"

import { useEffect, useState } from "react"
import { useNavigate, useSearchParams } from "react-router-dom"

import {
  listArtifactDefinitions,
  publishArtifactDefinition,
  retireArtifactDefinition,
  type ArtifactDefinitionRegistryState,
} from "../../../../services/api/artifactDefinitions"

import {
  useArtySession,
} from "../../../../auth/ArtySessionContext"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import WorkspaceToolbar from "../../../shared/enterprise/components/WorkspaceToolbar"
import WorkspaceViewSelector from "../../../shared/enterprise/components/WorkspaceViewSelector"
import WorkspaceSearchToolbar from "../../../shared/enterprise/components/WorkspaceSearchToolbar"

import { useWorkspaceQuery } from "../../../shared/enterprise/hooks/useWorkspaceQuery"
import { useWorkspacePreferences } from "../../../shared/enterprise/hooks/useWorkspacePreferences"
import { useWorkspaceCapability } from "../../../shared/enterprise/hooks/useWorkspaceCapability"

import ArtifactWorkspaceActionToolbar from "./ArtifactWorkspaceActionToolbar"
import ArtifactWorkspaceCommandSurface from "./ArtifactWorkspaceCommandSurface"
import ArtifactDefinitionDetailPanel from "./ArtifactDefinitionDetailPanel"


import ArtifactDefinitionInventory from "./ArtifactDefinitionInventory"

import ArtifactWorkspaceOverview from "./ArtifactWorkspaceOverview"
import ArtifactEvidenceWorkspaceExperience from "./ArtifactEvidenceWorkspaceExperience"
import ArtifactGovernancePanel from "./ArtifactGovernancePanel"
import { ArtifactWorkspaceService } from "../../services/artifactWorkspaceService"
import { type OrganizationArtifactLibraryItem } from "../../../../services/api/organizationArtifacts"
import { artifactLibraryItemToWorkspaceObject } from "../../models/artifactWorkspaceAdapters"

export default function ArtifactWorkspaceExperience() {

  const navigate = useNavigate()

  const [searchParams, setSearchParams] =
    useSearchParams()

  const {
    context,
  } = useArtySession()

  const organizationId =
    context?.targetOrganizationId ?? ""

  const artifactWorkspaceService =
    new ArtifactWorkspaceService()

  const [
    search,
    setSearch,
  ] = useState("")

  const [
    viewMode,
    setViewMode,
  ] = useState<"table"|"card">("card")
const [workspaceSection,setWorkspaceSection] = useState(0)

  const [workspaceDefinitions, setWorkspaceDefinitions] =
    useState<OrganizationArtifactLibraryItem[]>([])


  const [
    definitionInventory,
    setDefinitionInventory,
  ] = useState<ArtifactDefinitionRegistryState[]>([])


  const [workspaceLoading,setWorkspaceLoading] =
    useState(false)


  const [workspaceError,setWorkspaceError] =
    useState<string | null>(null)


    const [
    selectedWorkspaceArtifact,
    setSelectedWorkspaceArtifact,
  ] = useState<ArtifactDefinitionRegistryState | undefined>(undefined)

const refreshWorkspace = async () => {

    if (!organizationId) {
      return
    }

    setWorkspaceLoading(true)

    setWorkspaceError(null)

    try {

      const [
        workspaceResult,
        definitionResult,
      ] = await Promise.all([

        artifactWorkspaceService
          .loadInventory(
            organizationId,
          ),

        listArtifactDefinitions(
          organizationId,
        ),

      ])


      setWorkspaceDefinitions(
        workspaceResult,
      )


      setDefinitionInventory(
        definitionResult,
      )


      if(selectedWorkspaceArtifact){

        const refreshed =
          definitionResult.find(
            definition =>
              definition.id ===
              selectedWorkspaceArtifact.id,
          )


        if(refreshed){

          setSelectedWorkspaceArtifact(
            refreshed,
          )

        }

      }


    } catch(error) {

      console.error(
        "Artifact workspace inventory loading failed",
        error,
      )


      setWorkspaceError(
        "Unable to load artifact workspace inventory.",
      )


      setWorkspaceDefinitions(
        [],
      )


      setDefinitionInventory(
        [],
      )


      setSelectedWorkspaceArtifact(
        undefined,
      )


    } finally {

      setWorkspaceLoading(
        false,
      )

    }

  }

    useEffect(() => {

    if (!organizationId) {
      return
    }

    refreshWorkspace()

  }, [organizationId])


  useEffect(() => {

    if(searchParams.get("refresh") === "true"){

      refreshWorkspace()

      setSearchParams(
        {},
        {
          replace:true,
        },
      )

    }

  }, [searchParams])


  useEffect(() => {

    if(!organizationId){
      return
    }

    listArtifactDefinitions(
      organizationId,
    )
    .then(
      result => {



        setDefinitionInventory(
          result,
        )

      },
    )
    .catch(
      error => {

        console.error(
          "Artifact definition inventory loading failed",
          error,
        )

      },
    )

  }, [organizationId])


  useWorkspaceQuery(
    workspaceDefinitions.map(
      artifactLibraryItemToWorkspaceObject,
    ),
  )

  useWorkspacePreferences()

  useWorkspaceCapability("artifacts")

  return (

    <EnterpriseWorkspaceLayout
      title="Artifacts"
      description="Manage artifact definitions, evidence relationships, ownership, versions, and lifecycle."
    >

      <Stack spacing={3} sx={{ width:"100%" }}>
<WorkspaceToolbar />

        <Tabs
          value={workspaceSection}
          onChange={
            (_, value) =>
              setWorkspaceSection(value)
          }
        >
          <Tab label="Overview" />
          <Tab label="Definitions" />
          <Tab label="Evidence" />
          <Tab label="Governance" />
        </Tabs>

        <Stack
  direction={{
    xs:"column",
    lg:"row",
  }}
  spacing={2}
  sx={{
    justifyContent:"space-between",
    alignItems:{
      xs:"stretch",
      lg:"center",
    },
  }}
>

  <ArtifactWorkspaceCommandSurface

selected={
!!selectedWorkspaceArtifact
}

onCreate={() =>
navigate("/artifacts/create")
}

onUpload={() =>
navigate(
selectedWorkspaceArtifact
?
`/artifacts/create?definitionId=${selectedWorkspaceArtifact.id}`
:
"/artifacts/create"
)
}

onPublish={async () => {

if(
organizationId &&
selectedWorkspaceArtifact?.id &&
selectedWorkspaceArtifact?.concurrencyToken
){

await publishArtifactDefinition(
organizationId,
selectedWorkspaceArtifact.id,
selectedWorkspaceArtifact.concurrencyToken,
)

await refreshWorkspace()

}

}}

onRetire={async () => {

if(
organizationId &&
selectedWorkspaceArtifact?.id &&
selectedWorkspaceArtifact?.concurrencyToken
){

await retireArtifactDefinition(
organizationId,
selectedWorkspaceArtifact.id,
selectedWorkspaceArtifact.concurrencyToken,
)

await refreshWorkspace()

}

}}

/>

<ArtifactWorkspaceActionToolbar
    organizationId={organizationId}
    assessmentId={undefined}
    selectedDefinitionId={selectedWorkspaceArtifact?.id}
    selectedConcurrencyToken={selectedWorkspaceArtifact?.concurrencyToken}
  />

  <Stack
    direction="row"
    spacing={2}
  >

    <WorkspaceSearchToolbar
      search={search}
      onSearch={setSearch}
    />

    <WorkspaceViewSelector
      viewMode={viewMode}
      onChange={setViewMode}
    />

  </Stack>

  <Button
    variant="contained"
    onClick={() => navigate("/artifacts/create")}
  >
    Create Artifact Definition
  </Button>

</Stack>






        {
          workspaceSection === 0 && (
            <ArtifactWorkspaceOverview />
          )
        }

        {
          workspaceLoading && (
            <Stack
              direction="row"
              spacing={2}
              sx={{
                alignItems:"center",
              }}
            >
              <CircularProgress size={20} />
              <Typography>
                Loading artifact workspace...
              </Typography>
            </Stack>
          )
        }


        {
          workspaceError && (
            <Alert
              severity="error"
            >
              {workspaceError}
            </Alert>
          )
        }


        {
          !workspaceLoading &&
          !workspaceError &&
          definitionInventory.length === 0 && (
            <Alert
              severity="info"
            >
              No governed artifacts are available. Create an artifact definition to begin managing evidence, relationships, and lifecycle governance.
            </Alert>
          )
        }

        {
          workspaceSection === 1 && (

            <Stack spacing={2}>

              <ArtifactDefinitionInventory

                definitions={
                  definitionInventory
                }

                onSelect={
                  setSelectedWorkspaceArtifact
                }

              />

              {
                selectedWorkspaceArtifact && (

                  <ArtifactDefinitionDetailPanel

                    artifact={
                      selectedWorkspaceArtifact
                    }


                    onEdit={
                      () => {

                        navigate(
                          `/artifacts/create?definitionId=${selectedWorkspaceArtifact.id}`,
                        )

                      }
                    }


                    onPublish={
                      async () => {

                        if(
                          !organizationId ||
                          !selectedWorkspaceArtifact?.id ||
                          !selectedWorkspaceArtifact?.concurrencyToken
                        ){
                          return
                        }


                        await publishArtifactDefinition(
                          organizationId,
                          selectedWorkspaceArtifact.id,
                          selectedWorkspaceArtifact.concurrencyToken,
                        )


                        await refreshWorkspace()

                      }
                    }


                    onRetire={
                      async () => {

                        if(
                          !organizationId ||
                          !selectedWorkspaceArtifact?.id ||
                          !selectedWorkspaceArtifact?.concurrencyToken
                        ){
                          return
                        }


                        await retireArtifactDefinition(
                          organizationId,
                          selectedWorkspaceArtifact.id,
                          selectedWorkspaceArtifact.concurrencyToken,
                        )


                        await refreshWorkspace()

                      }
                    }

                  />

                )
              }

            </Stack>

          )
        }


        {workspaceSection === 2 && (
            <ArtifactEvidenceWorkspaceExperience />
          )
        }


        {
          workspaceSection === 3 && (
            <ArtifactGovernancePanel />
          )
        }


      </Stack>

    </EnterpriseWorkspaceLayout>

  )

}

