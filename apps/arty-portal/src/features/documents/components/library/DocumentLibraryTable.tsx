import {
 Box,
 Typography,
} from "@mui/material"


export default function DocumentLibraryTable(){

 return (

  <Box>

   <Typography
    sx={{ fontWeight: 700 }}
   >
    Documents
   </Typography>


   <Typography
    color="text.secondary"
   >
    Enterprise document library table with filtering, sorting, and saved views.
   </Typography>


  </Box>

 )

}
