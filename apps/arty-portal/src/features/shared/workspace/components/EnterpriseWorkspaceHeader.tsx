import {
 Box,
 Typography,
} from "@mui/material"


interface Props {

 title:string

 subtitle?:string

}


export default function EnterpriseWorkspaceHeader({
 title,
 subtitle,
}:Props){

 return (

  <Box>

   <Typography
    variant="h5"
    sx={{
     fontWeight:700,
    }}
   >
    {title}
   </Typography>


   {
    subtitle &&
    <Typography
     color="text.secondary"
    >
     {subtitle}
    </Typography>
   }


  </Box>

 )

}
