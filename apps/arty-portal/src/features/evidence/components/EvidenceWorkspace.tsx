import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function EvidenceWorkspace(){

 return (
  <Card variant="outlined">
   <CardContent>

    <Typography
     sx={{fontWeight:700}}
    >
     Evidence Workspace
    </Typography>

    <Typography color="text.secondary">
     Evidence collection, health, requests, and history.
    </Typography>

   </CardContent>
  </Card>
 )

}
