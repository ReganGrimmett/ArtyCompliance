import {
  Box,
  Typography,
} from "@mui/material"


export default function DocumentLibrary() {

  return (
    <Box>

      <Typography
        variant="h5"
        sx={{ fontWeight: 700 }}
      >
        Document Library
      </Typography>

      <Typography
        color="text.secondary"
      >
        Search, filter, manage, and govern compliance documents.
      </Typography>

    </Box>
  )
}
