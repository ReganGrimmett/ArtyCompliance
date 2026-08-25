import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function DocumentLibraryPreferencesPanel(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Library Preferences
    </Typography>


    <Typography color="text.secondary">
     Columns, saved views, sorting, and filters.
    </Typography>


   </CardContent>

  </Card>

 )

}
