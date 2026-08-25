import {
 Typography,
} from "@mui/material"


interface Props {

 message:string

}


export default function EnterpriseEmptyState({
 message,
}:Props){

 return (

  <Typography
   color="text.secondary"
  >
   {message}
  </Typography>

 )

}
