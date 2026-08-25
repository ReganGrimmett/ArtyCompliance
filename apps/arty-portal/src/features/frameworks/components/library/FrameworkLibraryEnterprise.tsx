import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function FrameworkLibraryEnterprise(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Framework Library
    </Typography>


    <Typography color="text.secondary">
     Framework search, filters, versions, and usage.
    </Typography>


   </CardContent>

  </Card>

 )

}
