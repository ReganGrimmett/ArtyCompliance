import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function EvidenceLibraryEnterprise(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Evidence Library
    </Typography>


    <Typography color="text.secondary">
     Evidence inventory, search, filters, views, and coverage.
    </Typography>


   </CardContent>

  </Card>

 )

}
