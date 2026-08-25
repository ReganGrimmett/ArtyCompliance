import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactLibraryEnterprise(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Artifact Library
    </Typography>


    <Typography color="text.secondary">
     Search, filters, saved views, ownership, and applicability.
    </Typography>

   </CardContent>

  </Card>

 )

}
