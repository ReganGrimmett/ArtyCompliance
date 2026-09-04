import {
  Stack,
  Card,
  CardContent,
  Typography,
  Chip,
  Box,
} from "@mui/material"

import {
  type ArtifactDefinitionRegistryState,
} from "../../../../services/api/artifactDefinitions"


type Props = {
  definitions: ArtifactDefinitionRegistryState[]
  viewMode?: "card" | "table"
  onSelect?:
    (
      definition: ArtifactDefinitionRegistryState
    ) => void
}


export default function ArtifactDefinitionInventory(
  props: Props,
){

  if(props.definitions.length === 0){

    return (
      <Typography
        color="text.secondary"
      >
        No artifact definitions available.
      </Typography>
    )

  }


  return (

    <Stack spacing={2}>

      {
        props.definitions.map(
          definition => (

            <Card
              key={
                definition.id
              }
              onClick={() =>
                props.onSelect?.(
                  definition,
                )
              }
              sx={{
                cursor:"pointer",
                transition:"0.2s",
                "&:hover":{
                  boxShadow:4,
                },
              }}
            >

              <CardContent>

                <Stack spacing={2}>

                  <Box>

                    <Typography
                      variant="h6"
                      sx={{
                        fontWeight:700,
                      }}
                    >
                      {
                        definition.key
                      }
                    </Typography>


                    <Typography
                      variant="body2"
                      color="text.secondary"
                    >
                      Governed evidence definition
                    </Typography>

                  </Box>


                  <Stack
                    direction="row"
                    spacing={1}
                  >

                    <Chip
                      label={
                        definition.status
                      }
                      size="small"
                    />


                    <Chip
                      label={
                        definition.sourceType
                      }
                      variant="outlined"
                      size="small"
                    />

                  </Stack>


                  <Box>

                    <Typography
                      variant="body2"
                    >
                      Published Version:
                      {" "}
                      {
                        definition.currentPublishedVersionNumber
                          ??
                          "None"
                      }
                    </Typography>


                    <Typography
                      variant="body2"
                    >
                      Draft Base:
                      {" "}
                      {
                        definition.draftBaseVersionNumber
                          ??
                          "None"
                      }
                    </Typography>

                  </Box>


                </Stack>

              </CardContent>

            </Card>

          )
        )
      }

    </Stack>

  )

}
