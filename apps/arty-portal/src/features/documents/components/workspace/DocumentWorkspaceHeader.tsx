import {
  Box,
  Chip,
  Stack,
  Typography,
} from "@mui/material"

import type {
  DocumentWorkspaceState,
} from "../../models/documentWorkspaceModel"


interface Props {
  document: DocumentWorkspaceState
}


export default function DocumentWorkspaceHeader({
  document,
}: Props) {

  return (
    <Box
      sx={{
        border:"1px solid",
        borderColor:"divider",
        borderRadius:3,
        p:3,
      }}
    >

      <Stack spacing={2}>

        <Typography
          variant="h5"
          sx={{ fontWeight: 700 }}
        >
          {document.name}
        </Typography>


        <Stack
          direction="row"
          spacing={1}
          sx={{ flexWrap: "wrap" }}
        >

          <Chip
            label={`Status: ${document.status}`}
          />

          <Chip
            label={`Version: ${document.version}`}
          />

        </Stack>

      </Stack>

    </Box>
  )
}
