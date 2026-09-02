import { Stack, Typography, Button, Tabs, Tab, Alert, CircularProgress } from "@mui/material"

import { useEffect, useState } from "react"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import WorkspaceToolbar from "../../../shared/enterprise/components/WorkspaceToolbar"
import WorkspaceViewSelector from "../../../shared/enterprise/components/WorkspaceViewSelector"
import WorkspaceSearchToolbar from "../../../shared/enterprise/components/WorkspaceSearchToolbar"

import { useWorkspaceQuery } from "../../../shared/enterprise/hooks/useWorkspaceQuery"
import { useWorkspacePreferences } from "../../../shared/enterprise/hooks/useWorkspacePreferences"
import { useWorkspaceCapability } from "../../../shared/enterprise/hooks/useWorkspaceCapability"

import ArtifactWorkspaceActionToolbar from "./ArtifactWorkspaceActionToolbar"
import ArtifactDefinitionDetailPanel from "./ArtifactDefinitionDetailPanel"
import ArtifactWorkspaceInventory from "./ArtifactWorkspaceInventory"
import ArtifactWorkspaceSurface from "./ArtifactWorkspaceSurface"
import ArtifactWorkspaceOverview from "./ArtifactWorkspaceOverview"
import ArtifactEvidenceWorkspaceExperience from "./ArtifactEvidenceWorkspaceExperience"
import ArtifactGovernancePanel from "./ArtifactGovernancePanel"
import CreateArtifactDefinitionDialog from "./CreateArtifactDefinitionDialog"

import { ArtifactWorkspaceService } from "../../services/artifactWorkspaceService"
import {
  createArtifactWorkspaceDefinition,
  createArtifactWorkspaceArtifact,
  deleteArtifactWorkspaceDefinition,
} from "../../models/artifactWorkspaceCommands"
export default function ArtifactWorkspaceExperience() {

  const organizationId = ""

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

  const [createDialogOpen,setCreateDialogOpen] = useState(false)
  const [workspaceSection,setWorkspaceSection] = useState(0)

  const [workspaceDefinitions, setWorkspaceDefinitions] =
    useState<any[]>([])


  const [workspaceLoading,setWorkspaceLoading] =
    useState(false)


  const [workspaceError,setWorkspaceError] =
    useState<string | null>(null)


  const refreshWorkspace = () => {

    if (!organizationId) {
      return
    }

    setWorkspaceLoading(true)

    setWorkspaceError(null)

    artifactWorkspaceService
      .loadInventory(organizationId)
      .then(
        result => {

          setWorkspaceDefinitions(
            result,
          )

        },
      )
      .catch(
        error => {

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

          setSelectedWorkspaceArtifact(
            undefined,
          )

        },
      )
      .finally(
        () => {

          setWorkspaceLoading(false)

        },
      )

  }

  useEffect(() => {

    if (!organizationId) {
      return
    }

    refreshWorkspace()

  }, [organizationId])

  const {
    objects,
  } = useWorkspaceQuery(workspaceDefinitions)

  useWorkspacePreferences()

  useWorkspaceCapability("artifacts")

  const [
    selectedWorkspaceArtifact,
    setSelectedWorkspaceArtifact,
  ] = useState<any>(undefined)

  return (

    <EnterpriseWorkspaceLayout
      title="Artifacts"
      description="Manage artifact definitions, evidence relationships, ownership, versions, and lifecycle."
    >

      <Stack spacing={3}>

        <Typography variant="h6">
          Artifact Workspace
        </Typography>

        <WorkspaceToolbar />

        <Tabs
          value={workspaceSection}
          onChange={
            (_, value) =>
              setWorkspaceSection(value)
          }
        >
          <Tab label="Overview" />
          <Tab label="Library" />
          <Tab label="Evidence" />
          <Tab label="Governance" />
        </Tabs>

        <WorkspaceSearchToolbar
  search={search}
  onSearch={setSearch}
/>

        <WorkspaceViewSelector
  viewMode={viewMode}
  onChange={setViewMode}
/>

        <ArtifactWorkspaceActionToolbar
          organizationId={organizationId}
          assessmentId={undefined}
          selectedDefinitionId={selectedWorkspaceArtifact?.id}
          selectedConcurrencyToken={undefined}
        />


        <Button
          variant="contained"
          onClick={() => setCreateDialogOpen(true)}
        >
          Create Artifact Definition
        </Button>


        <CreateArtifactDefinitionDialog

          open={createDialogOpen}

          onClose={() =>
            setCreateDialogOpen(false)
          }

          onCreate={
            async input => {

              if (!organizationId) {
                return
              }


              const created =
                await createArtifactWorkspaceDefinition(
                  organizationId,
                  input,
                )


              setCreateDialogOpen(false)

              refreshWorkspace()

              setSelectedWorkspaceArtifact(
                created,
              )

            }
          }

        />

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
          objects.length === 0 && (
            <Alert
              severity="info"
            >
              No artifact definitions are available. Create an artifact definition to begin managing governed artifacts.
            </Alert>
          )
        }

        {
          workspaceSection === 1 && (
<ArtifactWorkspaceSurface

          inventory={
            <ArtifactWorkspaceInventory
              artifacts={
                objects.map((object:any)=> ({
                  id: object.id,
                  name: object.name,
                  owner:
                    object.owner ??
                    object.organizationName ??
                    "Unknown",

                  artifactType:
                    object.artifactType ??
                    "Artifact",

                  lifecycleState:
                    object.lifecycleState ??
                    object.status ??
                    "Draft",

                  version:
                    object.version ??
                    "1.0",

                  frameworkMappings:
                    object.frameworkMappings ??
                    [],

                  assessmentUsageCount:
                    object.assessmentUsageCount ??
                    0,
                }))
              }
              onSelect={
                setSelectedWorkspaceArtifact
              }
            />
          }

          detail={
            <ArtifactDefinitionDetailPanel
              artifact={
                selectedWorkspaceArtifact
              }

              onUpload={
                async input => {

                  if (!selectedWorkspaceArtifact?.id) {
                    return
                  }

                  if (!organizationId) {
                    return
                  }

                  await createArtifactWorkspaceArtifact({
                    organizationId,
                    artifactDefinitionId:
                      selectedWorkspaceArtifact.id,
                    file:
                      input.file,
                    version:
                      input.version,
                    notes:
                      input.notes,
                  })

                  refreshWorkspace()

                }
              }

              onDelete={
                async () => {

                  if (!selectedWorkspaceArtifact?.id) {
                    return
                  }

                  if (!organizationId) {
                    return
                  }

                  await deleteArtifactWorkspaceDefinition(
                    organizationId,
                    selectedWorkspaceArtifact.id,
                    "workspace",
                  )

                  setSelectedWorkspaceArtifact(
                    undefined,
                  )

                  refreshWorkspace()

                }
              }

            />
          }

        />

          )
        }


        {
          workspaceSection === 2 && (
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
