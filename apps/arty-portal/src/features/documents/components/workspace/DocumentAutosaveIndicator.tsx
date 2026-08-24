import {
 Typography,
} from "@mui/material"


interface Props {

 dirty:boolean

}


export default function DocumentAutosaveIndicator({
 dirty,
}:Props){

 return (

  <Typography
   color="text.secondary"
  >

   {
    dirty
    ? "Unsaved changes"
    : "All changes saved"
   }

  </Typography>

 )

}
