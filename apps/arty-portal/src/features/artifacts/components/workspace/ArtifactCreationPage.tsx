import {
  Alert,
  Box,
  Breadcrumbs,
  CircularProgress,
  Link,
  Typography,
} from "@mui/material"

import {
  useNavigate,
} from "react-router-dom"

import {
  useState,
} from "react"

import {
  useArtySession,
} from "../../../../auth/ArtySessionContext"

import ArtifactDefinitionCreationWizard from "./creation/ArtifactDefinitionCreationWizard"

import {
  createArtifactWorkspaceDefinition,
} from "../../models/artifactWorkspaceCommands"

import {
  mapArtifactDefinitionCreationDraft,
} from "../../models/artifactDefinitionCreationWizardModel"

import type {
  ArtifactDefinitionCreationDraft,
} from "../../models/artifactDefinitionCreationWizardModel"


export default function ArtifactCreationPage(){

  const navigate =
    useNavigate()

  const {
    context,
  } = useArtySession()

  const organizationId =
    context?.actorOrganizationId ?? ""

  console.log("ARTIFACT PROVIDER CONTEXT", {
    actorOrganizationId:
      context?.actorOrganizationId,

    targetOrganizationId:
      context?.targetOrganizationId,

    accessPath:
      context?.accessPath,

    designation:
      context?.designation,

    accessGrantId:
      context?.accessGrantId,
  })

  const [creationError,setCreationError] =
    useState<string | null>(null)

  const [creating,setCreating] =
    useState(false)


  return (

    <Box
      sx={{
        width:"100%",
        maxWidth:"1440px",
        mx:"auto",
        px:{
          xs:2,
          md:3,
        },
        py:3,
      }}
    >

      <Breadcrumbs
        sx={{
          mb:2,
        }}
      >

        <Link
          underline="hover"
          color="inherit"
          onClick={() =>
            navigate("/artifacts")
          }
          sx={{
            cursor:"pointer",
          }}
        >
          Artifacts
        </Link>

        <Typography
          color="text.primary"
        >
          Create Artifact Definition
        </Typography>

      </Breadcrumbs>


      <Typography
        variant="h4"
        sx={{
          fontWeight:700,
        }}
      >
        Create Artifact Definition
      </Typography>


      <Typography
        color="text.secondary"
        sx={{
          mt:1,
          mb:3,
        }}
      >
        Define governed evidence requirements,
        collection behavior, mappings, and
        lifecycle configuration.
      </Typography>


      {
        creationError &&
        <Alert
          severity="error"
          sx={{
            mb:2,
          }}
        >
          {creationError}
        </Alert>
      }


      {
        creating &&
        <Alert
          severity="info"
          icon={<CircularProgress size={18}/>}
          sx={{
            mb:2,
          }}
        >
          Creating artifact definition...
        </Alert>
      }


      <ArtifactDefinitionCreationWizard

        open={true}

        onClose={() =>
          navigate("/artifacts")
        }


        onCreate={
          async (
            draft:ArtifactDefinitionCreationDraft,
          ) => {

            if(!organizationId){

              setCreationError(
                "No organization context is available."
              )

              return

            }


            try{

              setCreating(true)

              setCreationError(null)


              await createArtifactWorkspaceDefinition(
                organizationId,
                mapArtifactDefinitionCreationDraft(
                  draft,
                ),
              )


              navigate(
                "/artifacts?refresh=true",
              )

            }
            catch(error){

              console.error(
                "Artifact creation failed",
                error,
              )


              setCreationError(
                "Unable to create artifact definition."
              )

            }
            finally{

              setCreating(false)

            }

          }
        }

      />

    </Box>

  )

}

