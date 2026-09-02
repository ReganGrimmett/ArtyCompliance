import {
  Stack,
  TextField,
  Typography,
  Button,
} from "@mui/material"

import {
  useState,
} from "react"


type Props = {

  artifact?: {

    id:string

    name:string

    artifactType?:string

    description?:string

    applicability?:string

    version?:string

    frameworkMappings?:string[]

    owner?:string

    lifecycleState?:string

  }


  onSave?:
    (
      draft:unknown,
    )=>Promise<void>

}


export default function ArtifactDefinitionEditor(
  props:Props,
){

  const [
    name,
    setName,
  ] =
  useState(
    props.artifact?.name ?? "",
  )


  const [
    description,
    setDescription,
  ] =
  useState(
    props.artifact?.description ?? "",
  )


  const [
    artifactType,
    setArtifactType,
  ] =
  useState(
    props.artifact?.artifactType ?? "",
  )


  const [
    applicability,
    setApplicability,
  ] =
  useState(
    props.artifact?.applicability ?? "",
  )


  const [
    version,
    setVersion,
  ] =
  useState(
    props.artifact?.version ?? "",
  )


  const [
    frameworkMappings,
    setFrameworkMappings,
  ] =
  useState(
    props.artifact?.frameworkMappings?.join(", ")
    ?? "",
  )


  const save =
    async () => {

      await props.onSave?.({

        name,

        description,

        artifactType,

        applicability,

        version,

        frameworkMappings:
          frameworkMappings
            .split(",")
            .map(
              item => item.trim(),
            )
            .filter(Boolean),

      })

    }


  return (

    <Stack spacing={2}>

      <Typography variant="h6">
        Artifact Definition Editor
      </Typography>


      <TextField

        label="Artifact Name"

        value={name}

        onChange={
          event =>
            setName(
              event.target.value,
            )
        }

      />


      <TextField

        label="Description"

        multiline

        minRows={4}

        value={description}

        onChange={
          event =>
            setDescription(
              event.target.value,
            )
        }

      />


      <TextField

        label="Artifact Type"

        value={artifactType}

        onChange={
          event =>
            setArtifactType(
              event.target.value,
            )
        }

      />


      <TextField

        label="Applicability"

        value={applicability}

        onChange={
          event =>
            setApplicability(
              event.target.value,
            )
        }

      />


      <TextField

        label="Version"

        value={version}

        onChange={
          event =>
            setVersion(
              event.target.value,
            )
        }

      />


      <TextField

        label="Framework Mappings"

        helperText="Separate mappings with commas"

        value={frameworkMappings}

        onChange={
          event =>
            setFrameworkMappings(
              event.target.value,
            )
        }

      />


      <Typography variant="body2">

        Ownership:
        {
          " "
        }
        {
          props.artifact?.owner
          ?? "Unknown"
        }

      </Typography>


      <Typography variant="body2">

        Lifecycle:
        {
          " "
        }
        {
          props.artifact?.lifecycleState
          ?? "Draft"
        }

      </Typography>


      <Button

        variant="contained"

        onClick={save}

      >
        Save Draft

      </Button>


    </Stack>

  )

}
